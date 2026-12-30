using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using NUnit.Framework;

namespace WhoPutThatThere.Tests
{
    // 실제 루프백을 사용하되 대전 시계는 단계 경계를 정확히 확인하도록 직접 전진시킨다.
    public sealed class MatchSessionTests
    {
        private readonly List<RoomSession> rooms = new List<RoomSession>();
        private RoomSession host, guest;

        [SetUp]
        public void SetUp()
        {
            host = NewRoom();
            host.SelectOutfit(35);
            host.Host("방장", 0, 0);
            Assert.That(host.SetOptions(MatchOptions.Classic), Is.True);
            Assert.That(host.State, Is.EqualTo(RoomState.Lobby), host.Message);
            guest = Join();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var room in rooms) room.Dispose();
            rooms.Clear();
        }

        private RoomSession NewRoom()
        {
            var room = new RoomSession(59);
            var field = new BuildField();
            field.AddDeck(-20, 14, 9, 99, 0);
            var specs = new DeviceSpec[DeviceSpec.Count];
            for (int i = 0; i < specs.Length; ++i) specs[i] = DeviceSpec.Default((DeviceKind)i);
            room.ConfigureBuild(field, specs);
            rooms.Add(room);
            return room;
        }

        private RoomSession Join()
        {
            var client = NewRoom();
            client.SelectOutfit(9);
            client.Join("손님" + rooms.Count, 0, host.Port);
            Until(() => client.State == RoomState.Lobby);
            return client;
        }

        private void Poll(double elapsed)
        {
            foreach (var room in rooms) room.Poll(elapsed);
        }

        private void Until(Func<bool> done)
        {
            var timer = Stopwatch.StartNew();
            while (!done())
            {
                Poll(0);
                if (timer.ElapsedMilliseconds > 5000)
                    Assert.Fail($"대전 동기화 실패 {host.Round}라운드, 방장 {host.State}, 손님 {guest?.State}");
                Thread.Sleep(1);
            }
        }

        private void Advance(double seconds)
        {
            while (seconds > 0)
            {
                double step = Math.Min(1, seconds);
                Poll(step);
                seconds -= step;
                Poll(0);
                Poll(0);
                Thread.Sleep(1);
            }
        }

        private void Start()
        {
            foreach (var room in rooms)
                if (!room.IsHost) room.ToggleReady();
            Until(() => host.CanStart);
            host.StartMatch();
            WaitForDeal(1);
        }

        private void WaitForDeal(int round)
        {
            Until(() => rooms.TrueForAll(r => r.State == RoomState.Building && r.Round == round &&
                r.Players[r.LocalSlot].Cards.Length == 3));
        }

        private void RaceAfterCountdown()
        {
            Until(() => rooms.TrueForAll(r => r.State == RoomState.Countdown));
            Assert.That(host.Remaining, Is.EqualTo(3));
            Advance(2.875);
            Assert.That(host.State, Is.EqualTo(RoomState.Countdown));
            Advance(.125);
            Until(() => rooms.TrueForAll(r => r.State == RoomState.Racing));
            Assert.That(host.Remaining, Is.EqualTo(90));
        }

        private void StartWithJumpPad()
        {
            Start();
            Assert.That(host.Players[0].Cards, Does.Contain(DeviceKind.JumpPad));
            host.Place(DeviceKind.JumpPad, 0, 20, 0, 0, 0);
            guest.SkipBuild();
            RaceAfterCountdown();
            Assert.That(guest.Devices[0].Owner, Is.Zero);
        }

        private RunnerPose Launch(int slot, int tick)
        {
            var simulation = new DeviceSimulation(host);
            var pose = new RunnerPose { Position = host.Devices[0].Position, Grounded = true };
            Assert.That(simulation.Resolve(tick, slot, ref pose, out _), Is.True);
            return pose;
        }

        [TestCase(60, 0, 170)]
        [TestCase(61, -1, 150)]
        public void EliminationUsesCreditWindowOnceAndBlocksFurtherFinish(int age, int device, int score)
        {
            host.Scores.CreditSeconds = 2;
            StartWithJumpPad();
            var pose = Launch(1, 10);
            host.SetResult(1, pose, true, false, false, 10 + age);
            host.SetResult(1, pose, true, false, false, 10 + age);
            host.SetResult(1, pose, false, false, true, 11 + age);
            host.Publish(72);
            Until(() => guest.SnapshotTick == 72);
            var victim = guest.Players[1];
            Assert.That(victim.Eliminated, Is.True);
            Assert.That(victim.EliminatedBy, Is.EqualTo(device));
            Assert.That(victim.Respawns, Is.Zero);
            Assert.That(victim.Falls, Is.EqualTo(1));
            Assert.That(victim.FinishPlace, Is.Zero);

            host.SetResult(0, default, false, false, true);
            Until(() => guest.State == RoomState.RoundResult);
            Advance(2);
            Assert.That(guest.Players[0].RoundScore, Is.EqualTo(score));
            Assert.That(host.Players[0].Score, Is.EqualTo(score));
            Assert.That(guest.Players[1].Score, Is.Zero);
        }

        [Test]
        public void OwnDeviceCanEliminateOwner()
        {
            StartWithJumpPad();
            host.SetResult(0, Launch(0, 1), true, false, false, 20);
            host.SetResult(1, default, false, false, true);
            Until(() => guest.State == RoomState.RoundResult);
            Assert.That(guest.Players[0].EliminatedBy, Is.Zero);
            Assert.That(guest.Players[0].Score, Is.EqualTo(-10));
            Assert.That(guest.Players[1].Score, Is.EqualTo(150));
            // 호스트와 손님이 동일한 정산 패킷으로 두 특별상을 재현한다.
            foreach (var room in rooms)
            {
                var first = SpecialPrize.Pick(room.Players, room.Standings);
                var second = SpecialPrize.Pick(room.Players, room.Standings, first);
                Assert.AreEqual(PrizeKind.Self, first.Kind);
                Assert.AreEqual(-10, first.Value);
                Assert.AreEqual(0, first.Slot);
                Assert.AreEqual(PrizeKind.Solo, second.Kind);
                Assert.AreEqual(50, second.Value);
                Assert.AreEqual(1, second.Slot);
            }
        }

        [Test]
        public void PreviousRoundDeviceCreditsKnockoutOfPriorLeader()
        {
            StartWithJumpPad();
            host.SetResult(1, default, false, false, true);
            host.SetResult(0, default, false, false, true);
            Until(() => guest.State == RoomState.RoundResult);
            Advance(7);
            WaitForDeal(2);
            Assert.That(guest.Devices[0].Round, Is.EqualTo(1));
            Assert.That(guest.Players[1].Score, Is.EqualTo(100));
            Assert.That(guest.Players[1].RoundScore, Is.Zero);
            host.SkipBuild();
            guest.SkipBuild();
            RaceAfterCountdown();
            host.SetResult(1, Launch(1, 5), true, false, false, 15);
            host.SetResult(0, default, false, false, true);
            Until(() => guest.State == RoomState.RoundResult);
            Assert.That(guest.Players[0].RoundScore, Is.EqualTo(100 + 50 + 20 + 30));
            Assert.That(guest.Players[0].Score, Is.EqualTo(280));
            var points = guest.Players[0].Breakdown;
            Assert.That(points.Base, Is.EqualTo(100));
            Assert.That(points.Leader, Is.EqualTo(30));
            Assert.That(points.Trap, Is.EqualTo(20));
            Assert.That(points.Solo, Is.EqualTo(50));
            Assert.That(points.Self, Is.Zero);
        }

        [Test]
        public void BuildAndRaceTimeoutsDoNotInventTrapKills()
        {
            Start();
            host.Place(DeviceKind.JumpPad, 0, 20, 0, 0, 0);
            Advance(29);
            Assert.That(host.State, Is.EqualTo(RoomState.Building));
            Advance(1);
            RaceAfterCountdown();
            Assert.That(guest.Devices.Count, Is.EqualTo(1));
            Advance(89);
            host.SetResult(1, Launch(1, 2670), false, false, false, 2670);
            host.SetResult(0, default, false, false, true);
            Advance(1);
            Until(() => guest.State == RoomState.RoundResult);
            Assert.That(guest.Players[1].Eliminated, Is.True);
            Assert.That(guest.Players[1].EliminatedBy, Is.EqualTo(-1));
            Assert.That(guest.Players[1].TimedOut, Is.True);
            Assert.That(guest.Players[0].TimedOut, Is.False);
            Assert.That(guest.Players[0].Score, Is.EqualTo(150));
        }

        [Test]
        public void SpectatorCyclesOnlyLiveSlotsAndRecoversFromTargetDisconnect()
        {
            var third = Join();
            var fourth = Join();
            Start();
            foreach (var session in rooms) session.SkipBuild();
            RaceAfterCountdown();
            Assert.That(guest.SpectatorTarget(-1, 0), Is.EqualTo(-1));
            host.SetResult(1, default, true, false, false);
            host.Publish(1);
            Until(() => guest.SnapshotTick == 1);
            Assert.That(guest.Players[1].TimedOut, Is.False);
            Assert.That(guest.SpectatorTarget(-1, 0), Is.EqualTo(2));
            Assert.That(guest.SpectatorTarget(2, -1), Is.Zero);
            Assert.That(guest.SpectatorTarget(0, -1), Is.EqualTo(3));
            Assert.That(guest.SpectatorTarget(3, 1), Is.Zero);

            third.Leave();
            Until(() => guest.Count == 3);
            Assert.That(guest.SpectatorTarget(2, 0), Is.EqualTo(3));
            host.SetResult(fourth.LocalSlot, default, false, false, true);
            host.Publish(2);
            Until(() => guest.SnapshotTick == 2);
            Assert.That(guest.SpectatorTarget(3, 0), Is.Zero);
            Assert.That(guest.SpectatorTarget(0, 1), Is.Zero);
            host.SetResult(0, default, false, false, true);
            Until(() => guest.State == RoomState.RoundResult);
            Assert.That(guest.SpectatorTarget(0, 0), Is.EqualTo(-1));
        }

        [Test]
        public void HostScoringOverridesAreSentAsDetailsAndClearedForTheNextRound()
        {
            host.Scores.First = 83;
            host.Scores.SoleBonus = 18;
            host.Scores.Failed = 4;
            host.Scores.SelfPenalty = -23;
            StartWithJumpPad();
            host.SetResult(0, Launch(0, 1), true, false, false, 2);
            host.SetResult(1, default, false, false, true);
            Until(() => guest.State == RoomState.RoundResult);
            Assert.That(guest.Players[0].Breakdown.Base, Is.EqualTo(4));
            Assert.That(guest.Players[0].Breakdown.Self, Is.EqualTo(-23));
            Assert.That(guest.Players[0].RoundScore, Is.EqualTo(-19));
            Assert.That(guest.Players[1].Breakdown.Solo, Is.EqualTo(18));
            Assert.That(guest.Players[1].Score, Is.EqualTo(101));
            Advance(7);
            WaitForDeal(2);
            Assert.That(guest.Players[0].Breakdown, Is.EqualTo(default(ScoreBreakdown)));
            Assert.That(guest.Players[0].Score, Is.EqualTo(-19));
            Assert.That(guest.Players[1].Score, Is.EqualTo(101));
        }

        [Test]
        public void DepartingUnfinishedRacerDoesNotBlockSettlementOrLobbyReturn()
        {
            var third = Join();
            Start();
            foreach (var session in rooms) session.SkipBuild();
            RaceAfterCountdown();
            host.SetResult(0, default, false, false, true);
            host.SetResult(1, default, true, false, false);
            third.Leave();
            Until(() => guest.State == RoomState.RoundResult);
            Assert.That(guest.Count, Is.EqualTo(2));
            Assert.That(guest.Players[0].Score, Is.EqualTo(150));
            guest.Leave();
            Until(() => host.State == RoomState.Lobby);
            Assert.That(host.IsMatch, Is.False);
            Assert.That(host.Players[0].Score, Is.Zero);
        }

        [TestCase(true, 80, 0, 0)]
        [TestCase(false, 100, 50, 20)]
        public void LeavingAfterFinishOrEliminationPreservesAlreadyDecidedBonuses(
            bool escaped, int basePoints, int solo, int trap)
        {
            var leaving = Join();
            Start();
            host.Place(DeviceKind.JumpPad, 0, 20, 0, 0, 0);
            leaving.SkipBuild();
            guest.SkipBuild();
            RaceAfterCountdown();

            int slot = leaving.LocalSlot;
            if (escaped) host.SetResult(slot, default, false, false, true);
            else host.SetResult(slot, Launch(slot, 1), true, false, false, 2);
            host.Publish(2);
            Until(() => guest.SnapshotTick == 2);
            Assert.That(guest.Players[slot].Done, Is.True);
            leaving.Leave();
            Until(() => guest.Count == 2);
            Assert.That(host.Players[slot], Is.Null);
            foreach (var room in new[] { host, guest })
            {
                Assert.That(room.FinishCount, Is.EqualTo(escaped ? 1 : 0));
                Assert.That(RaceOrder.Position(room, 0), Is.EqualTo(escaped ? 2 : 1));
            }
            host.SetResult(0, default, false, false, true);
            host.SetResult(1, default, true, false, false);
            Until(() => guest.State == RoomState.RoundResult);

            foreach (var room in new[] { host, guest })
            {
                var winner = room.Players[0];
                Assert.That(room.Standings, Is.EqualTo(new[] { 0, 1 }));
                Assert.That(room.SnapshotTick, Is.EqualTo(2));
                Assert.That(winner.Breakdown.Base, Is.EqualTo(basePoints));
                Assert.That(winner.Breakdown.Solo, Is.EqualTo(solo));
                Assert.That(winner.Breakdown.Trap, Is.EqualTo(trap));
                Assert.That(winner.Score, Is.EqualTo(basePoints + solo + trap));
            }

            // 다음 라운드에는 퇴장자가 남긴 완주·탈락 기록을 다시 적용하지 않는다.
            Advance(7);
            Until(() => guest.Round == 2 && guest.State == RoomState.Building);
            Assert.That(guest.FinishCount, Is.Zero);
            Assert.That(guest.SnapshotTick, Is.Zero);
            host.SkipBuild();
            guest.SkipBuild();
            Until(() => guest.State == RoomState.Countdown);
            Advance(3);
            Until(() => guest.State == RoomState.Racing);
            host.SetResult(0, default, false, false, true);
            host.SetResult(1, default, true, false, false);
            Until(() => guest.State == RoomState.RoundResult);
            Assert.That(guest.Players[0].RoundScore, Is.EqualTo(150));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void FiveRoundsKeepDevicesThenHostCanRematchOrReturnToLobby(bool rematch)
        {
            StartWithJumpPad();
            for (int round = 1; round <= 5; ++round)
            {
                if (round > 1)
                {
                    WaitForDeal(round);
                    host.SkipBuild();
                    guest.SkipBuild();
                    RaceAfterCountdown();
                }
                Assert.That(guest.IsMatch, Is.True);
                Assert.That(guest.Devices.Count, Is.EqualTo(1));
                host.SetResult(0, default, false, false, true);
                host.SetResult(1, default, false, false, true);
                Until(() => guest.State == RoomState.RoundResult);
                Assert.That(guest.Players[0].Score, Is.EqualTo(100 * round));
                Assert.That(guest.Players[1].Score, Is.EqualTo(80 * round));
                Advance(7);
            }
            Until(() => guest.State == RoomState.FinalResult);
            Assert.That(host.Standings, Is.EqualTo(new[] { 0, 1 }));
            Assert.That(guest.Standings, Is.EqualTo(host.Standings));
            guest.Rematch();
            Assert.That(guest.State, Is.EqualTo(RoomState.FinalResult));
            if (rematch)
            {
                host.Rematch();
                WaitForDeal(1);
                Assert.That(guest.Round, Is.EqualTo(1));
            }
            else
            {
                host.ReturnToLobby();
                Until(() => guest.State == RoomState.Lobby);
                Assert.That(guest.Round, Is.Zero);
                Assert.That(guest.Players[1].Ready, Is.False);
            }
            Assert.That(guest.Devices, Is.Empty);
            Assert.That(guest.Players[0].Score, Is.Zero);
            Assert.That(guest.Players[1].Score, Is.Zero);
            Assert.That(guest.Players[0].Outfit, Is.EqualTo(35));
            Assert.That(host.Players[1].Outfit, Is.EqualTo(9));
        }

        [Test]
        public void SixteenSessionsAccumulateEightyDevicesAndReceiveFullSnapshot()
        {
            while (rooms.Count < RoomSession.Capacity) Join();
            Start();
            int bridge = 0;
            for (int round = 1; round <= 5; ++round)
            {
                WaitForDeal(round);
                foreach (var room in rooms)
                {
                    int slot = room.LocalSlot;
                    int cell = (round - 1) * 16 + slot;
                    var hand = room.Players[slot].Cards;
                    var kind = Array.Find(hand, d => d != DeviceKind.MovingPlatform &&
                        d != DeviceKind.FakeFloor && d != DeviceKind.BlinkPlatform &&
                        d != DeviceKind.MovingWall && d != DeviceKind.TeleportPortal);
                    if (kind == default)
                    {
                        kind = Array.Find(hand, d => d == DeviceKind.FakeFloor || d == DeviceKind.BlinkPlatform);
                        room.Place(kind, -21, 11 + 6 * bridge++, 0, 0, 0);
                    }
                    else room.Place(kind, -18 + 4 * (cell % 8), 14 + 4 * (cell / 8), 0, 0, 0);
                }
                RaceAfterCountdown();
                Assert.That(host.Devices.Count, Is.EqualTo(16 * round));
                host.Publish(2);
                Until(() => rooms.TrueForAll(r => r.SnapshotTick == 2));
                foreach (var room in rooms)
                {
                    Assert.That(room.Devices, Is.EqualTo(host.Devices));
                    host.SetResult(room.LocalSlot, default, false, false, true);
                }
                Until(() => rooms.TrueForAll(r => r.State == RoomState.RoundResult));
                Advance(7);
            }
            Until(() => rooms.TrueForAll(r => r.State == RoomState.FinalResult));
            Assert.That(guest.Devices.Count, Is.EqualTo(80));
            Assert.That(guest.Devices[79].Round, Is.EqualTo(5));
        }
    }
}
