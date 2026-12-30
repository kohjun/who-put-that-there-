using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Numerics;
using System.Threading;
using NUnit.Framework;

namespace WhoPutThatThere.Tests
{
    // 한 프로세스에서 실제 TCP 소켓을 쓰되 Unity의 씬과 물리 시뮬레이션은 사용하지 않는다.
    public sealed class RoomSessionTests
    {
        private readonly List<RoomSession> sessions = new List<RoomSession>();
        private RoomSession host;

        [SetUp]
        public void SetUp()
        {
            host = new RoomSession();
            sessions.Add(host);
            host.Host("방장", 0, 0);
            Assert.That(host.State, Is.EqualTo(RoomState.Lobby), host.Message);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var session in sessions) session.Dispose();
            sessions.Clear();
        }

        private RoomSession Join(string name = "민트")
        {
            var client = new RoomSession();
            sessions.Add(client);
            client.Join(name, 0, host.Port);
            Assert.That(client.State, Is.EqualTo(RoomState.Connecting), client.Message);
            return client;
        }

        private void Until(Func<bool> done)
        {
            var timer = Stopwatch.StartNew();
            while (!done())
            {
                foreach (var session in sessions) session.Poll(.001);
                if (timer.ElapsedMilliseconds > 5000)
                    Assert.Fail($"방 상태 동기화 시간 초과 ({host.State}, {host.Count}명)");
                Thread.Sleep(1);
            }
        }

        private void SkipCards()
        {
            Until(() => sessions.TrueForAll(s => s.State == RoomState.Menu ||
                (s.State == RoomState.Building && s.Players[s.LocalSlot].Cards.Length == 3)));
            foreach (var s in sessions)
                if (s.State == RoomState.Building) s.SkipBuild();
        }

        private void Start(RoomSession client)
        {
            Until(() => client.State == RoomState.Lobby);
            client.ToggleReady();
            Until(() => host.CanStart);
            host.StartRace();
            SkipCards();
            Until(() => client.State == RoomState.Racing);
        }

        [Test]
        public void OnlyHostCanStartAndOnlyAfterEveryoneIsReady()
        {
            host.StartRace();
            Assert.That(host.State, Is.EqualTo(RoomState.Lobby));
            var client = Join("  민트_1  ");
            Until(() => client.State == RoomState.Lobby);
            Assert.That(client.LocalSlot, Is.EqualTo(1));
            Assert.That(client.Players[0].Name, Is.EqualTo("방장"));
            Assert.That(host.Players[1].Name, Is.EqualTo("민트_1"));
            Assert.That(client.Players[1].Color, Is.Not.EqualTo(client.Players[0].Color));
            host.StartRace();
            Assert.That(host.State, Is.EqualTo(RoomState.Lobby));

            client.ToggleReady();
            Until(() => host.CanStart && client.Players[1].Ready);
            client.StartRace();
            Assert.That(client.State, Is.EqualTo(RoomState.Lobby));
            client.ToggleReady();
            Until(() => !host.CanStart && !client.Players[1].Ready);
            Start(client);
            Assert.That(client.RaceId, Is.EqualTo(host.RaceId));
            client.ReturnToLobby();
            Assert.That(client.State, Is.EqualTo(RoomState.Racing));
        }

        [Test]
        public void ReadyAndCancelBeforeAcknowledgementDoesNotStartAnUnwantedRace()
        {
            var first = Join();
            Until(() => first.State == RoomState.Lobby);
            var second = Join("둘째");
            Until(() => second.Count == 3);
            first.ToggleReady();
            first.ToggleReady();
            // 둘째의 명단 갱신을 기다려 첫째의 두 입력이 순서대로 처리됐는지 확인한다.
            first.Poll(0);
            host.Poll(0);
            second.ToggleReady();
            Until(() => first.Players[second.LocalSlot]?.Ready == true);
            Assert.That(host.ReadyCount, Is.EqualTo(2));
            Assert.That(first.Players[first.LocalSlot].Ready, Is.False);
            host.StartMatch();
            Assert.That(host.State, Is.EqualTo(RoomState.Lobby));
            first.ToggleReady();
            Until(() => host.CanStart);
        }

        [Test]
        public void ClientInputBelongsToItsSlotAndHostPublishesAcknowledgedPoses()
        {
            var client = Join();
            Start(client);
            var command = new MoveInput(1, .6f, -.8f, MoveButtons.Sprint | MoveButtons.Jump | MoveButtons.Dive);
            host.Submit(command);
            client.Submit(command);
            MoveInput received = default;
            Until(() => (received = host.Players[1].Consume()).Sequence == 1);
            Assert.That(received, Is.EqualTo(command));
            Assert.That(host.Players[0].Consume(), Is.EqualTo(default(MoveInput)));
            Assert.That(host.Players[1].Consume().Buttons, Is.EqualTo(MoveButtons.Sprint));

            var pose = new RunnerPose
            {
                Position = new Vector3(2, 3, 4), Velocity = new Vector3(-2, 6, 1), Yaw = 134,
                Planar = new Vector3(7, 0, 8), Vertical = -3, Coyote = .1f, Buffer = .2f, Stun = .3f,
                Dive = .4f, Recovery = .5f, UsedDive = true
            };
            var leader = new RunnerPose { Position = Vector3.UnitY, Grounded = true };
            client.SetResult(0, pose, true, false, true);
            client.Publish(900);
            Assert.That(client.SnapshotTick, Is.Zero);
            Assert.That(client.Players[0].Falls, Is.Zero);
            host.SetResult(0, leader, false, false, false);
            host.SetResult(1, pose, false, false, false);
            host.Publish(2);
            Until(() => client.SnapshotTick == 2);
            Assert.That(client.Players[0].Pose, Is.EqualTo(leader));
            Assert.That(client.Players[1].Pose, Is.EqualTo(pose));
            Assert.That(client.Players[1].Acknowledged, Is.EqualTo(1));
            Assert.That(client.Players[0].Acknowledged, Is.Zero);
        }

        [Test]
        public void FallsAndManualResetsAreDistinctAndFinishesAreCountedOnce()
        {
            var client = Join();
            Start(client);
            host.SetResult(1, default, true, false, true);
            host.SetResult(1, default, false, true, false);
            host.Publish(2);
            Until(() => client.SnapshotTick == 2);
            Assert.That(client.Players[1].Falls, Is.EqualTo(1));
            Assert.That(client.Players[1].Respawns, Is.EqualTo(2));
            Assert.That(client.Players[1].FinishPlace, Is.Zero);

            host.SetResult(1, default, false, false, true);
            host.SetResult(1, default, false, false, true);
            host.SetResult(0, default, false, false, true);
            host.Publish(4);
            Until(() => client.SnapshotTick == 4);
            Assert.That(client.Players[1].FinishPlace, Is.EqualTo(1));
            Assert.That(client.Players[0].FinishPlace, Is.EqualTo(2));
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(4)]
        [TestCase(6)]
        public void BatchedClientTicksKeepActionOrderAndMovementDirection(int batch)
        {
            var client = Join();
            Start(client);
            var commands = new[]
            {
                new MoveInput(1, 0, 1, MoveButtons.Jump | MoveButtons.Sprint),
                new MoveInput(2, 1, 0, MoveButtons.Dive),
                new MoveInput(3, 0, 0, MoveButtons.Reset),
                new MoveInput(4, 0, -1, MoveButtons.Sprint),
                new MoveInput(5, -1, 0, MoveButtons.None),
                new MoveInput(6, 0, 0, MoveButtons.None)
            };
            var player = host.Players[client.LocalSlot];
            // 낮은 프레임률에서는 30Hz 입력 여러 건을 한 번의 TCP 송신으로 넘긴다.
            for (int start = 0; start < commands.Length; start += batch)
            {
                int end = Math.Min(start + batch, commands.Length);
                for (int i = start; i < end; i++) client.Submit(commands[i]);
                client.Poll((end - start) / (double)RoomSession.TickRate);
                host.Poll((end - start) / (double)RoomSession.TickRate);
                for (int i = start; i < end; ++i)
                {
                    MoveInput received = default;
                    Until(() => (received = player.Consume()).Sequence >= commands[i].Sequence);
                    Assert.That(received.Sequence, Is.EqualTo(commands[i].Sequence));
                    Assert.That(received, Is.EqualTo(commands[i]));
                }
            }
            host.Publish(6);
            Until(() => client.SnapshotTick == 6);
            Assert.That(client.Players[client.LocalSlot].Acknowledged, Is.EqualTo(6));
        }

        [Test]
        public void BacklogDropsOldSteeringButKeepsEachActionOnItsOwnTick()
        {
            var client = Join();
            Start(client);
            // 방향이 계속 바뀐 24틱을 한 번에 보낸다. 단발 입력은 각각 원래 방향을 유지해야 한다.
            for (int i = 1; i <= 24; ++i)
            {
                var buttons = i == 4 ? MoveButtons.Jump : i == 9 ? MoveButtons.Dive :
                    i == 14 ? MoveButtons.Reset : MoveButtons.Sprint;
                client.Submit(new MoveInput(i, i / 24f, 0, buttons));
            }
            client.Poll(0);
            host.Publish(2);
            Until(() => client.SnapshotTick == 2);

            var player = host.Players[1];
            Assert.That(player.Consume(), Is.EqualTo(new MoveInput(4, 4 / 24f, 0, MoveButtons.Jump)));
            Assert.That(player.Consume(), Is.EqualTo(new MoveInput(9, 9 / 24f, 0, MoveButtons.Dive)));
            Assert.That(player.Consume(), Is.EqualTo(new MoveInput(14, 14 / 24f, 0, MoveButtons.Reset)));
            for (int i = 0; i < 6; ++i)
                Assert.That(player.Consume().Buttons, Is.EqualTo(MoveButtons.Sprint));
            Assert.That(player.Acknowledged, Is.EqualTo(24));
        }

        [Test]
        public void MissingTicksHoldOnlyContinuousInputsForThreeTicks()
        {
            var client = Join();
            Start(client);
            var player = host.Players[1];
            client.Submit(new MoveInput(1, 0, 1, MoveButtons.Sprint | MoveButtons.Jump));
            Until(() => player.Consume().Sequence == 1);
            for (int i = 0; i < 3; ++i)
                Assert.That(player.Consume(), Is.EqualTo(new MoveInput(1, 0, 1, MoveButtons.Sprint)));
            Assert.That(player.Consume(), Is.EqualTo(default(MoveInput)));
            Assert.That(player.Acknowledged, Is.EqualTo(1));
            client.Submit(new MoveInput(2, 1, 0, MoveButtons.Dive));
            MoveInput received = default;
            Until(() => (received = player.Consume()).Sequence == 2);
            Assert.That(received.Buttons, Is.EqualTo(MoveButtons.Dive));
            Assert.That(received.X, Is.EqualTo(1f));
        }

        [Test]
        public void HostAndGuestCanReopenSamePortWithoutCarryingInputs()
        {
            int port = host.Port;
            var client = Join();
            Start(client);
            client.Submit(new MoveInput(1, 0, 1, MoveButtons.Sprint | MoveButtons.Jump));
            Until(() => host.Players[1].Consume().Sequence == 1);
            host.Leave();
            Until(() => client.State == RoomState.Menu);

            host.Host("새방장", 1, port);
            Assert.That(host.State, Is.EqualTo(RoomState.Lobby), host.Message);
            client.Join("새참가자", 2, port);
            Start(client);
            Assert.That(host.Players[1].Consume(), Is.EqualTo(default(MoveInput)));
            client.Submit(new MoveInput(1, -1, 0, MoveButtons.Dive));
            MoveInput received = default;
            Until(() => (received = host.Players[1].Consume()).Sequence == 1);
            Assert.That(received.Buttons, Is.EqualTo(MoveButtons.Dive));
            Assert.That(received.X, Is.EqualTo(-1f));
        }

        [Test]
        public void LeavingBetweenFinishAndNextSnapshotPreservesLivePlace()
        {
            var other = Join();
            Until(() => other.State == RoomState.Lobby);
            var leaving = Join("완주자");
            Until(() => leaving.State == RoomState.Lobby);
            other.ToggleReady();
            leaving.ToggleReady();
            Until(() => host.CanStart);
            host.StartLocalPractice();
            Until(() => leaving.State == RoomState.Racing);
            host.SetResult(leaving.LocalSlot, default, false, false, true);
            leaving.Leave();
            Until(() => host.Count == 2);
            host.Publish(2);
            Until(() => other.SnapshotTick == 2);
            Assert.That(RaceOrder.Position(other, 0), Is.EqualTo(2));
            Assert.That(other.FinishCount, Is.EqualTo(host.FinishCount));
            host.ReturnToLobby();
            Until(() => other.State == RoomState.Lobby);
            Assert.That(other.FinishCount, Is.Zero);
        }

        [Test]
        public void DuplicateOrOlderPublishCannotDisconnectRemainingPlayers()
        {
            var client = Join();
            Start(client);
            host.Publish(4);
            Until(() => client.SnapshotTick == 4);
            host.Publish(4);
            host.Publish(2);
            host.Publish(6);
            Until(() => client.State == RoomState.Menu || client.SnapshotTick == 6);
            Assert.That(client.State, Is.EqualTo(RoomState.Racing));
            Assert.That(client.SnapshotTick, Is.EqualTo(6));
        }

        [Test]
        public void MidRaceReturnClearsStateAndNextRaceRestartsSequence()
        {
            var client = Join();
            Start(client);
            int race = host.RaceId;
            host.SetResult(1, default, true, false, false);
            host.Publish(8);
            Until(() => client.SnapshotTick == 8);
            client.Submit(new MoveInput(1, 0, 1, MoveButtons.Jump));
            host.ReturnToLobby();
            Until(() => client.State == RoomState.Lobby);
            Assert.That(host.CanStart, Is.False);
            Assert.That(host.SnapshotTick, Is.Zero);
            Assert.That(client.Players[1].Ready, Is.False);
            Assert.That(client.Players[1].Falls, Is.Zero);

            Start(client);
            Assert.That(client.RaceId, Is.EqualTo(race + 1));
            Assert.That(host.SnapshotTick, Is.Zero);
            Assert.That(client.SnapshotTick, Is.Zero);
            Assert.That(host.Players[1].Consume(), Is.EqualTo(default(MoveInput)));
            client.Submit(new MoveInput(1, 1, 0, MoveButtons.Reset));
            Until(() => host.Players[1].Consume().Buttons == MoveButtons.Reset);
        }

        [Test]
        public void LateJoinFailsAndLastGuestLeavingAllowsRejoin()
        {
            var client = Join();
            Start(client);
            var late = Join("지각");
            Until(() => late.State == RoomState.Menu);
            Assert.That(late.Message, Does.Contain("레이스"));
            Assert.That(host.Count, Is.EqualTo(2));
            client.Leave();
            Until(() => host.State == RoomState.Lobby);
            Assert.That(host.Count, Is.EqualTo(1));
            Assert.That(host.Players[1], Is.Null);

            client.Join("귤", 3, host.Port);
            Until(() => client.State == RoomState.Lobby);
            Assert.That(host.Players[1].Name, Is.EqualTo("귤"));
            Assert.That(client.Players[1].Ready, Is.False);
            host.Leave();
            Until(() => client.State == RoomState.Menu);
            Assert.That(client.Count, Is.Zero);
            Assert.That(client.LocalSlot, Is.EqualTo(-1));
        }

        [Test]
        public void SixteenSessionsReceiveDistinctSlotsAndSnapshotsAfterRejectingSeventeenth()
        {
            for (int i = 1; i < 16; i++) Join("손님" + i);
            Until(() => sessions.TrueForAll(s => s.Count == 16 && s.State == RoomState.Lobby));
            var slots = new HashSet<int>();
            var colors = new HashSet<int>();
            foreach (var session in sessions)
            {
                Assert.That(slots.Add(session.LocalSlot), Is.True);
                Assert.That(colors.Add(session.Players[session.LocalSlot].Color), Is.True);
            }
            var extra = Join("초과");
            Until(() => extra.State == RoomState.Menu);
            Assert.That(extra.Message, Does.Contain("가득"));
            Assert.That(host.Count, Is.EqualTo(16));

            for (int i = 1; i < 16; i++) sessions[i].ToggleReady();
            Until(() => host.CanStart);
            host.StartRace();
            SkipCards();
            Until(() => sessions.TrueForAll(s => s == extra || s.State == RoomState.Racing));
            for (int slot = 0; slot < 16; slot++)
                host.SetResult(slot, new RunnerPose { Yaw = 10 + slot }, false, false, true);
            host.Publish(2);
            Until(() => sessions.TrueForAll(s => s == extra || s.SnapshotTick == 2));
            for (int i = 1; i < 16; i++)
            for (int slot = 0; slot < 16; slot++)
            {
                var player = sessions[i].Players[slot];
                Assert.That(player.Pose.Yaw, Is.EqualTo(10 + slot));
                Assert.That(player.FinishPlace, Is.EqualTo(slot + 1));
            }
            Assert.That(extra.SnapshotTick, Is.Zero);
        }

        [Test]
        public void SixteenSimultaneousShovesKeepBothEndsOfEachPairOverTcp()
        {
            for (int i = 1; i < RoomSession.Capacity; ++i) Join("주자" + i);
            Until(() => sessions.TrueForAll(s => s.Count == RoomSession.Capacity && s.State == RoomState.Lobby));
            for (int i = 1; i < RoomSession.Capacity; ++i) sessions[i].ToggleReady();
            Until(() => host.CanStart);
            host.StartRace();
            SkipCards();
            Until(() => sessions.TrueForAll(s => s.State == RoomState.Racing));
            var interaction = new TrapInteraction(host, (a, b) => true);
            // 모든 참가자의 입력을 먼저 실제 TCP로 받은 뒤 호스트의 같은 틱에 판정한다.
            for (int i = 1; i < sessions.Count; ++i)
                sessions[i].Submit(new MoveInput(1, 0, 0, MoveButtons.Shove));
            var commands = new MoveButtons[RoomSession.Capacity];
            commands[host.LocalSlot] = MoveButtons.Shove;
            Until(() =>
            {
                for (int i = 1; i < commands.Length; ++i)
                {
                    if (commands[i] == MoveButtons.None) commands[i] = host.Players[i].Consume().Buttons;
                    if (commands[i] != MoveButtons.Shove) return false;
                }
                return true;
            });
            for (int i = 0; i < RoomSession.Capacity; ++i)
            {
                bool right = (i & 1) != 0;
                host.Players[i].Pose = new RunnerPose
                {
                    Grounded = true, Yaw = right ? 180 : 0,
                    Position = new Vector3((i / 2) * 4, 0, right ? 1.4f : 0)
                };
                interaction.Record(i, commands[i], 61, false);
            }
            Assert.That(interaction.Resolve(61), Is.EqualTo(65535));
            host.Publish(61);
            Until(() => sessions.TrueForAll(s => s.SnapshotTick == 61));
            foreach (var session in sessions)
            for (int i = 0; i < RoomSession.Capacity; ++i)
            {
                var player = session.Players[i];
                Assert.That(player.Contact.Actor, Is.EqualTo(i ^ 1));
                Assert.That(player.Contact.BodyShove, Is.True);
                Assert.That(player.Pose, Is.EqualTo(host.Players[i].Pose));
                Assert.That(player.ActionCooldown, Is.EqualTo(TrapInteraction.ShoveCooldown));
            }
        }

        [Test]
        public void DepartureDoesNotRenumberPlayersOrEndThreePlayerRace()
        {
            var first = Join("첫째");
            Until(() => first.State == RoomState.Lobby);
            var second = Join("둘째");
            Until(() => second.Count == 3);
            first.ToggleReady();
            second.ToggleReady();
            Until(() => host.CanStart);
            host.StartRace();
            SkipCards();
            Until(() => first.State == RoomState.Racing && second.State == RoomState.Racing);
            first.Leave();
            Until(() => second.Count == 2);
            Assert.That(host.State, Is.EqualTo(RoomState.Racing));
            Assert.That(second.Players[1], Is.Null);
            Assert.That(second.LocalSlot, Is.EqualTo(2));
            second.Submit(new MoveInput(1, 1, 0, MoveButtons.Dive));
            Until(() => host.Players[2].Consume().Buttons == MoveButtons.Dive);
            host.Publish(2);
            Until(() => second.SnapshotTick == 2);
            Assert.That(second.Players[2].Acknowledged, Is.EqualTo(1));
        }

        [Test]
        public void NonresponsiveClientIsRemovedAndCanJoinAgain()
        {
            var client = Join();
            Until(() => client.State == RoomState.Lobby);
            host.Poll(14);
            Until(() => host.Count == 1 && client.State == RoomState.Menu);
            client.Join("재입장", 2, host.Port);
            Until(() => host.Count == 2 && client.State == RoomState.Lobby);
        }

        [TestCase(2, 0f, 0f, 0)]
        [TestCase(1, float.NaN, 0f, 0)]
        [TestCase(1, 0f, 1.2f, 0)]
        [TestCase(1, 0f, 0f, 16)]
        public void InvalidCommandsDisconnectSender(int sequence, float x, float z, int flags)
        {
            var client = Join();
            Start(client);
            client.Submit(new MoveInput(sequence, x, z, (MoveButtons)flags));
            Until(() => client.State == RoomState.Menu && host.Count == 1);
            Assert.That(host.State, Is.EqualTo(RoomState.Lobby));
        }

        [TestCase("", 0, 2000)]
        [TestCase("금지!", 0, 2000)]
        [TestCase("닉네임", 16, 2000)]
        [TestCase("닉네임", 0, 0)]
        public void InvalidJoinIsRejectedLocally(string name, int color, int port)
        {
            using var client = new RoomSession();
            client.Join(name, color, port);
            Assert.That(client.State, Is.EqualTo(RoomState.Menu));
            Assert.That(client.Message, Is.Not.Empty);
        }
    }
}
