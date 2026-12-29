using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Numerics;
using System.Threading;
using NUnit.Framework;

namespace WhoPutThatThere.Tests
{
    // 독립된 방 세션을 실제 루프백 소켓으로 연결한다. Unity 물리와 렌더링은 대상 밖이다.
    public sealed class BuildSessionTests
    {
        private readonly List<RoomSession> sessions = new List<RoomSession>();
        private RoomSession host;

        [SetUp]
        public void SetUp()
        {
            // 시드 57100의 첫 참가자에게 포털과 가짜 바닥이 함께 배정된다.
            host = Create(true);
            host.Host("방장", 0, 0);
            Assert.That(host.State, Is.EqualTo(RoomState.Lobby), host.Message);
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var session in sessions) session.Dispose();
            sessions.Clear();
        }

        private RoomSession Create(bool isHost = false)
        {
            var room = isHost ? new RoomSession(57100) : new RoomSession();
            sessions.Add(room);
            var field = new BuildField();
            field.AddDeck(-10f, 10f, 10f, 30f, 0f);
            var specs = new DeviceSpec[DeviceSpec.Count];
            for (int i = 0; i < specs.Length; ++i) specs[i] = DeviceSpec.Default((DeviceKind)i);
            if (isHost)
            {
                specs[(int)DeviceKind.JumpPad].Force = 8.5f;
                specs[(int)DeviceKind.RotatingHammer].AngularSpeed = -240f;
            }
            room.ConfigureBuild(field, specs);
            return room;
        }

        private RoomSession Join()
        {
            var client = Create();
            client.Join("손님" + sessions.Count, 0, host.Port);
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
                    Assert.Fail($"설치 상태 동기화 시간 초과 ({host.State}, {host.BuiltCount}/{host.Count}명)");
                Thread.Sleep(1);
            }
        }

        private void StartBuild(bool match = false)
        {
            Until(() => sessions.TrueForAll(s => s.State == RoomState.Lobby && s.Count == sessions.Count));
            foreach (var session in sessions)
                if (!session.IsHost) session.ToggleReady();
            Until(() => host.CanStart);
            if (match) host.StartMatch();
            else host.StartRace();
            Until(() => sessions.TrueForAll(s => s.State == RoomState.Building &&
                Hand(s).Length == (match ? DeviceSpec.Count : 3)));
        }

        private static DeviceKind[] Hand(RoomSession room) => room.Players[room.LocalSlot].Cards;

        // 이 시험 시드의 카드 중 빈틈 전용 장치를 건너뛴다.
        private static DeviceKind DeckCard(RoomSession room) => Array.Find(Hand(room),
            kind => kind != DeviceKind.MovingPlatform && kind != DeviceKind.FakeFloor && kind != DeviceKind.BlinkPlatform);

        [Test]
        public void DealSendsOnlyOwnThreeUniqueCardsAndHostSettings()
        {
            Join();
            Join();
            StartBuild();
            foreach (var session in sessions)
            {
                Assert.That(new HashSet<DeviceKind>(Hand(session)).Count, Is.EqualTo(3));
                Assert.That(Hand(session), Is.EqualTo(host.Players[session.LocalSlot].Cards));
                Assert.That(session.Spec(DeviceKind.JumpPad).Force, Is.EqualTo(8.5f));
                Assert.That(session.Spec(DeviceKind.RotatingHammer).AngularSpeed, Is.EqualTo(-240));
                if (session.IsHost) continue;
                for (int i = 0; i < sessions.Count; ++i)
                    if (i != session.LocalSlot) Assert.That(session.Players[i].Cards, Is.Empty);
            }
        }

        [Test]
        public void HostOverridesAreLimitedToOneConnectionAndRejectedConfigurationIsAtomic()
        {
            var guest = Join();
            float own = guest.Spec(DeviceKind.JumpPad).Force;
            StartBuild();
            Assert.That(guest.Spec(DeviceKind.JumpPad).Force, Is.EqualTo(8.5f));
            guest.Leave();
            Assert.That(guest.Spec(DeviceKind.JumpPad).Force, Is.EqualTo(own));
            var bad = new DeviceSpec[DeviceSpec.Count];
            for (int i = 0; i < bad.Length; ++i) bad[i] = DeviceSpec.Default((DeviceKind)i);
            bad[(int)DeviceKind.JumpPad].Force = 11;
            bad[(int)DeviceKind.IceFloor].Width = 0;
            Assert.Throws<ArgumentException>(() => guest.ConfigureBuild(new BuildField(), bad));
            bad[(int)DeviceKind.IceFloor] = DeviceSpec.Default(DeviceKind.IceFloor);
            bad[(int)DeviceKind.IceFloor].AngularSpeed = float.NaN;
            Assert.Throws<ArgumentException>(() => guest.ConfigureBuild(new BuildField(), bad));
            Assert.Throws<ArgumentException>(() => guest.ConfigureBuild(new BuildField(), Array.Empty<DeviceSpec>()));
            Assert.That(guest.Spec(DeviceKind.JumpPad).Force, Is.EqualTo(own));
        }

        [Test]
        public void PracticeResetClearsRecentContactWithoutDeletingTheTrap()
        {
            var client = Join();
            StartBuild();
            host.Place(DeviceKind.RotatingHammer, 0, 20, 0, 0, 0);
            client.SkipBuild();
            Until(() => client.State == RoomState.Racing);
            var effects = new DeviceSimulation(host);
            var pose = new RunnerPose { Position = host.Devices[0].Position, Grounded = true };
            Assert.That(effects.Resolve(1, 0, ref pose, out _), Is.True);
            host.SetResult(0, pose, false, false, false, 1);
            host.Publish(1);
            Until(() => client.SnapshotTick == 1);
            Assert.That(client.Players[0].LastDevice, Is.Zero);
            host.SetResult(0, default, false, true, false, 2);
            host.Publish(2);
            Until(() => client.SnapshotTick == 2);
            Assert.That(client.Players[0].LastDevice, Is.EqualTo(-1));
            Assert.That(client.Players[0].LastDeviceTick, Is.Zero);
            Assert.That(client.Players[0].Respawns, Is.EqualTo(1));
            Assert.That(client.Devices.Count, Is.EqualTo(1));
        }

        [Test]
        public void HostRejectsUndealtCardAndAcceptsOnlyOneDeviceThenSkipStartsRace()
        {
            var client = Join();
            StartBuild();
            var unowned = Array.Find(new[] { DeviceKind.RotatingHammer, DeviceKind.JumpPad,
                DeviceKind.IceFloor, DeviceKind.TeleportPortal }, card => Array.IndexOf(Hand(client), card) < 0);
            client.Place(unowned, 0, 20, 0, 6, 20);
            Assert.That(client.BuildPending, Is.True);
            Until(() => !client.BuildPending);
            Assert.That(client.BuildMessage, Is.Not.Empty);
            Assert.That(host.Devices, Is.Empty);
            Assert.That(host.BuiltCount, Is.Zero);

            var owned = DeckCard(client);
            client.Place(owned, 0, 20, 3, 6, 20);
            Until(() => client.BuiltCount == 1);
            Assert.That(client.BuildMessage, Is.Empty);
            client.Place(owned, 0, 26, 3, 6, 26);
            Assert.That(client.BuildPending, Is.False);
            Assert.That(host.State, Is.EqualTo(RoomState.Building));
            host.SkipBuild();
            Until(() => client.State == RoomState.Racing);
            Assert.That(host.Devices.Count, Is.EqualTo(1));
            var device = host.Devices[0];
            Assert.That(device.Owner, Is.EqualTo(client.LocalSlot));
            Assert.That(device.Round, Is.EqualTo(host.Round));
            Assert.That(device.Kind, Is.EqualTo(owned));
            Assert.That(device.Rotation, Is.EqualTo(3));
            Assert.That(client.Devices[0], Is.EqualTo(device));
        }

        [Test]
        public void PortalPreviewDoesNotReserveEntryAndRequiresApprovedExit()
        {
            var client = Join();
            StartBuild();
            const DeviceKind portal = DeviceKind.TeleportPortal;
            Assert.That(Hand(client), Does.Contain(portal));
            Assert.That(client.CanPlace(portal, -2, 20, 1, float.NaN, float.NaN, out _, out _), Is.True);
            Assert.That(client.CanPlace(portal, -2, 20, 1, -1, 20, out _, out _), Is.False);
            client.Place(portal, -2, 20, 1, float.NaN, float.NaN);
            Until(() => !client.BuildPending);
            Assert.That(client.BuildMessage, Is.Not.Empty);
            Assert.That(host.Devices, Is.Empty);

            client.Place(portal, -2, 20, 1, 5, 22);
            Until(() => client.Devices.Count == 1);
            Assert.That(host.Devices[0].Position, Is.EqualTo(new Vector3(-2f, 0f, 20f)));
            Assert.That(host.Devices[0].Exit, Is.EqualTo(new Vector3(5f, 0f, 22f)));
            Assert.That(client.Devices[0], Is.EqualTo(host.Devices[0]));

            host.SkipBuild();
            Until(() => client.State == RoomState.Racing);
            var runner = new RunnerPose { Position = host.Devices[0].Position, Grounded = true };
            var preview = new DeviceSimulation(client);
            Assert.That(preview.Resolve(12, 0, ref runner, out _), Is.False);
            var simulation = new DeviceSimulation(host);
            Assert.That(simulation.Resolve(12, 0, ref runner, out bool warped), Is.True);
            Assert.That(warped, Is.True);
            host.SetResult(0, runner, false, false, false);
            host.Publish(12);
            Until(() => client.SnapshotTick == 12);
            Assert.That(client.Players[0].Warps, Is.EqualTo(1));
            Assert.That(client.Players[0].Pose.Position, Is.EqualTo(new Vector3(5f, 0.1f, 22f)));
            Assert.That(client.Devices[client.Players[0].LastDevice].Owner, Is.EqualTo(client.LocalSlot));
        }

        [Test]
        public void ConcurrentRequestsForSameCellHaveOneWinner()
        {
            var a = Join();
            var b = Join();
            StartBuild();
            foreach (var client in new[] { a, b })
            {
                var card = DeckCard(client);
                Assert.That(client.CanPlace(card, 0, 20, 0, 6, 20, out _, out _), Is.True);
                client.Place(card, 0, 20, 0, 6, 20);
            }
            Until(() => !a.BuildPending && !b.BuildPending && a.BuiltCount == 1 && b.BuiltCount == 1);
            Assert.That(host.Devices.Count, Is.EqualTo(1));
            var winner = host.Devices[0].Owner == a.LocalSlot ? a : b;
            var other = winner == a ? b : a;
            Assert.That(winner.Players[winner.LocalSlot].Built, Is.True);
            Assert.That(other.Players[other.LocalSlot].Built, Is.False);
            Assert.That(other.BuildMessage, Is.Not.Empty);
            other.Place(DeckCard(other), -6, 20, 0, -6, 26);
            host.SkipBuild();
            Until(() => sessions.TrueForAll(s => s.State == RoomState.Racing));
            Assert.That(host.Devices.Count, Is.EqualTo(2));
            Assert.That(other.Devices, Is.EqualTo(host.Devices));
        }

        [Test]
        public void LastUnbuiltGuestLeavingStartsRaceForRemainingMembers()
        {
            var staying = Join();
            var leaving = Join();
            StartBuild();
            host.SkipBuild();
            staying.SkipBuild();
            Until(() => host.BuiltCount == 2);
            Assert.That(host.State, Is.EqualTo(RoomState.Building));
            leaving.Leave();
            Until(() => staying.State == RoomState.Racing);
            Assert.That(host.Count, Is.EqualTo(2));
            Assert.That(staying.Count, Is.EqualTo(2));
            Assert.That(staying.Devices, Is.Empty);
        }

        [Test]
        public void TimeoutStartsRaceWithoutForcingADeviceOrLosingConnection()
        {
            var client = Join();
            StartBuild();
            // 1초씩 시간을 전진시키며 생존 확인과 시계 패킷도 실제로 교환한다.
            for (int i = 0; i < RoomSession.BuildDuration; ++i)
            {
                Assert.That(host.State, Is.EqualTo(RoomState.Building));
                foreach (var session in sessions) session.Poll(1);
                for (int j = 0; j < 3; j++)
                    foreach (var session in sessions) session.Poll(0);
                Thread.Sleep(1);
            }
            Until(() => client.State == RoomState.Racing);
            Assert.That(host.Count, Is.EqualTo(2));
            Assert.That(client.Devices, Is.Empty);
            Assert.That(host.BuildRemaining, Is.Zero);
        }

        [Test]
        public void FakeFloorTriggerSurvivesSnapshotAndClearsOnLobbyReturn()
        {
            var client = Join();
            StartBuild();
            int round = host.RaceId;
            Assert.That(Hand(client), Does.Contain(DeviceKind.FakeFloor));
            client.Place(DeviceKind.FakeFloor, -11, 18, 0, 0, 0);
            host.SkipBuild();
            Until(() => client.State == RoomState.Racing);
            Assert.That(client.Devices[0].Kind, Is.EqualTo(DeviceKind.FakeFloor));
            Assert.That(client.TriggerTicks[0], Is.EqualTo(-1));
            var simulation = new DeviceSimulation(host);
            var runner = new RunnerPose { Position = host.Devices[0].Position, Grounded = true };
            // 가짜 바닥은 모터 상태를 덮어쓰지 않고 공용 발동 틱만 기록한다.
            Assert.That(simulation.Resolve(42, 0, ref runner, out _), Is.False);
            host.Publish(44);
            Until(() => client.SnapshotTick == 44);
            Assert.That(client.TriggerTicks[0], Is.EqualTo(42));
            Assert.That(client.Players[0].LastDevice, Is.Zero);
            Assert.That(client.Players[0].LastDeviceTick, Is.EqualTo(42));
            var replica = new DeviceSimulation(client);
            Assert.That(replica.Motion(0, 44).Shaking, Is.True);
            Assert.That(replica.Motion(0, 60).Solid, Is.False);

            host.ReturnToLobby();
            Until(() => client.State == RoomState.Lobby);
            Assert.That(client.TriggerTicks[0], Is.EqualTo(-1));
            Assert.That(client.Devices, Is.Empty);
            Assert.That(Hand(client), Is.Empty);
            StartBuild();
            Assert.That(client.RaceId, Is.EqualTo(round + 1));
            Assert.That(client.BuiltCount, Is.Zero);
            host.SkipBuild();
            client.SkipBuild();
            Until(() => client.State == RoomState.Racing);
            Assert.That(client.Devices, Is.Empty);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void JumpAndHammerCombineForBothOwnersRegardlessOfApprovalOrder(bool hammerFirst)
        {
            var client = Join();
            StartBuild();
            if (hammerFirst) host.Place(DeviceKind.RotatingHammer, 0, 18, 0, 0, 0);
            client.Place(DeviceKind.JumpPad, 0, 20, 0, 0, 0);
            if (!hammerFirst)
            {
                Until(() => host.Devices.Count == 1);
                host.Place(DeviceKind.RotatingHammer, 0, 18, 0, 0, 0);
            }
            Until(() => client.State == RoomState.Racing);
            var effects = new DeviceSimulation(host);
            for (int slot = 0; slot < 2; ++slot)
            {
                var pose = new RunnerPose { Position = new Vector3(0, 0, 20), Grounded = true };
                Assert.That(effects.Resolve(1, slot, ref pose, out _), Is.True);
                host.SetResult(slot, pose, false, false, false);
            }
            host.Publish(2);
            Until(() => client.SnapshotTick == 2);
            for (int slot = 0; slot < 2; ++slot)
            {
                var player = client.Players[slot];
                Assert.That(player.Pose.Vertical, Is.EqualTo(19f));
                Assert.That(player.Pose.Stun, Is.GreaterThan(0f));
                Assert.That(client.Devices[player.LastDevice].Kind, Is.EqualTo(DeviceKind.RotatingHammer));
                Assert.That(client.Devices[player.LastDevice].Owner, Is.Zero);
            }
        }

        [Test]
        public void IceAndAlreadyShakingFloorCreditTheLastSurfaceWithoutRestartingDelay()
        {
            var client = Join();
            StartBuild();
            host.Place(DeviceKind.IceFloor, -9, 18, 0, 0, 0);
            client.Place(DeviceKind.FakeFloor, -11, 18, 0, 0, 0);
            Until(() => client.State == RoomState.Racing);
            var effects = new DeviceSimulation(host);
            var pose = new RunnerPose { Position = host.Devices[0].Position, Grounded = true };
            effects.Resolve(2, 0, ref pose, out _);
            Assert.That(host.Players[0].LastDevice, Is.Zero);
            pose.Position = host.Devices[1].Position;
            effects.Resolve(10, 1, ref pose, out _);
            effects.Resolve(14, 0, ref pose, out _);
            Assert.That(host.Players[0].LastDevice, Is.EqualTo(1));
            Assert.That(host.Players[0].LastDeviceTick, Is.EqualTo(14));
            Assert.That(host.TriggerTicks[1], Is.EqualTo(10));
        }

        [Test]
        public void AllSixKindsShareOneRaceAndTheHammerOwnerAlsoTakesTheHit()
        {
            for (int i = 1; i < 6; i++) Join();
            var options = MatchOptions.Default;
            options.Elimination = true;
            Assert.That(host.SetOptions(options), Is.True);
            StartBuild(true);
            // 각자 기존 여섯 장치 중 하나를 설치한다. 설치 요청이 도착하는 순서는 가정하지 않는다.
            var kinds = new[] { DeviceKind.JumpPad, DeviceKind.TeleportPortal, DeviceKind.IceFloor,
                DeviceKind.RotatingHammer, DeviceKind.FakeFloor, DeviceKind.MovingPlatform };
            float[] xs = { 0, -6, 6, 0, 11, -11 };
            float[] zs = { 20, 20, 21, 18, 18, 18 };
            foreach (var session in sessions)
            {
                int slot = session.LocalSlot;
                Assert.That(Hand(session), Does.Contain(kinds[slot]));
                session.Place(kinds[slot], xs[slot], zs[slot], 0, 6, 25);
            }
            Until(() => sessions.TrueForAll(s => !s.BuildPending && s.Devices.Count == 6));
            foreach (var session in sessions) session.SkipBuild();
            Until(() => sessions.TrueForAll(s => s.State == RoomState.Countdown));
            host.Poll(RoomSession.CountdownDuration);
            Until(() => sessions.TrueForAll(s => s.State == RoomState.Racing));
            var index = new int[6];
            for (int i = 0; i < 6; i++) index[host.Devices[i].Owner] = i;
            var effects = new DeviceSimulation(host);
            for (int i = 0; i < 6; i++)
            {
                // 점프 발판과 망치의 설치자는 둘 다 같은 점프 발판 위에서 망치에 맞는다.
                int contact = i == 3 ? index[0] : index[i];
                var pose = new RunnerPose { Grounded = true, Position = effects.Motion(contact, 1).Position };
                effects.Resolve(1, i, ref pose, out _);
                host.SetResult(i, pose, false, false, false, 1);
            }
            host.Publish(1);
            Until(() => sessions.TrueForAll(s => s.SnapshotTick == 1));
            foreach (var session in sessions)
            {
                Assert.That(session.Devices, Is.EqualTo(host.Devices));
                for (int i = 0; i < 6; ++i)
                {
                    var runner = session.Players[i];
                    Assert.That(runner.LastDevice, Is.EqualTo(index[i == 0 ? 3 : i]));
                    Assert.That(runner.Pose, Is.EqualTo(host.Players[i].Pose));
                }
                var simulation = new DeviceSimulation(session);
                simulation.Grip(session.Players[2].Pose, out float steering, out _);
                Assert.That(steering, Is.EqualTo(.15f));
                Assert.That(session.Players[0].Pose.Vertical, Is.EqualTo(19));
                Assert.That(session.Players[3].Pose.Stun, Is.GreaterThan(0));
                Assert.That(session.Players[1].Warps, Is.EqualTo(1));
                Assert.That(simulation.Motion(index[4], 19).Solid, Is.False);
                Assert.That(simulation.Motion(index[5], 1).Position, Is.EqualTo(session.Players[5].Pose.Position));
            }

            for (int i = 0; i < 6; i++)
            {
                bool fell = i == 0 || i == 3;
                host.SetResult(i, host.Players[i].Pose, fell, false, !fell, 20);
            }
            Until(() => sessions.TrueForAll(s => s.State == RoomState.RoundResult));
            foreach (var session in sessions)
            {
                Assert.That(session.Players[0].EliminatedBy, Is.EqualTo(index[3]));
                Assert.That(session.Players[3].EliminatedBy, Is.EqualTo(index[3]));
                Assert.That(session.Players[3].Breakdown.Hit, Is.EqualTo(5));
                Assert.That(session.Players[3].RoundScore, Is.EqualTo(20 + 5 - 10));
            }
        }

        [Test]
        public void SixteenSessionsAgreeOnDeviceOrderAndOwners()
        {
            for (int i = 1; i < RoomSession.Capacity; ++i) Join();
            StartBuild();
            foreach (var session in sessions)
            {
                int slot = session.LocalSlot;
                var kind = Array.Find(Hand(session), card => card != DeviceKind.MovingPlatform &&
                    card != DeviceKind.FakeFloor && card != DeviceKind.BlinkPlatform &&
                    card != DeviceKind.MovingWall && card != DeviceKind.TeleportPortal);
                // 긴 이동 경로를 차지하는 장치나 포털 대신 옆길의 발판을 고른다.
                if (kind == default)
                {
                    kind = Array.Find(Hand(session), card => card == DeviceKind.FakeFloor || card == DeviceKind.BlinkPlatform);
                    if (kind == DeviceKind.MovingPlatform)
                        session.Place(kind, -7, 32, 1, 0, 0);
                    else session.Place(kind, slot < 8 ? -11 : 11, 11 + slot % 8 * 2.5f, 0, 0, 0);
                }
                else
                    session.Place(kind, -8 + slot % 4 * 5, 12 + slot / 4 * 5, 0, 0, 0);
            }

            Until(() => sessions.TrueForAll(s => s.State == RoomState.Racing));
            var owners = new HashSet<int>();
            foreach (var device in host.Devices) Assert.That(owners.Add(device.Owner), Is.True);
            Assert.That(owners.Count, Is.EqualTo(RoomSession.Capacity));
            foreach (var session in sessions) Assert.That(session.Devices, Is.EqualTo(host.Devices));
        }
    }
}
