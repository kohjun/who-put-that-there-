using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Numerics;
using System.Threading;
using NUnit.Framework;

namespace WhoPutThatThere.Tests
{
    // 로컬 TCP로 승인 순서와 양쪽 예산을 확인한다. 방의 시간만 명시적으로 전진시킨다.
    public sealed class CreditMatchTests
    {
        private readonly List<RoomSession> rooms = new List<RoomSession>();
        private RoomSession host, guest;

        [SetUp]
        public void SetUp()
        {
            host = Create();
            host.Host("방장", 0, 0);
            guest = Join();
        }

        [TearDown]
        public void TearDown()
        {
            foreach (var room in rooms) room.Dispose();
            rooms.Clear();
        }

        private RoomSession Create()
        {
            var field = new BuildField();
            field.AddDeck(-21, 14, 9, 101, 0);
            var specs = new DeviceSpec[DeviceSpec.Count];
            for (int i = 0; i < specs.Length; ++i) specs[i] = DeviceSpec.Default((DeviceKind)i);
            var room = new RoomSession();
            room.ConfigureBuild(field, specs);
            rooms.Add(room);
            return room;
        }

        private RoomSession Join()
        {
            var client = Create();
            client.Join("손님" + rooms.Count, 1, host.Port);
            Until(() => client.State == RoomState.Lobby);
            return client;
        }

        private void Until(Func<bool> condition)
        {
            var timer = Stopwatch.StartNew();
            while (!condition())
            {
                foreach (var room in rooms) room.Poll(0);
                if (timer.ElapsedMilliseconds > 5000)
                    Assert.Fail($"대기 시간 초과 {host.State} / {guest?.State} {host.BuildMessage} {guest?.BuildMessage}");
                Thread.Sleep(1);
            }
        }

        private void Advance(int seconds)
        {
            // 생존 패킷이 정상적으로 전달되도록 1초 단위로 양쪽을 폴링한다.
            for (int i = 0; i < seconds; ++i)
            {
                foreach (var room in rooms) room.Poll(1);
                foreach (var room in rooms) room.Poll(0);
            }
        }

        private void Begin()
        {
            Until(() => rooms.TrueForAll(r => r.RaceId == host.RaceId && r.Count == rooms.Count));
            foreach (var room in rooms) if (!room.IsHost) room.ToggleReady();
            Until(() => host.CanStart);
            host.StartMatch();
            WaitForStore(1);
        }

        private void WaitForStore(int round) => Until(() => rooms.TrueForAll(room =>
            room.State == RoomState.Building && room.Round == round &&
            room.Players[room.LocalSlot].Cards.Length == DeviceSpec.Count));

        private void Race()
        {
            foreach (var room in rooms) room.SkipBuild();
            Until(() => rooms.TrueForAll(room => room.State == RoomState.Countdown));
            Advance(3);
            Until(() => rooms.TrueForAll(room => room.State == RoomState.Racing));
        }

        [Test]
        public void SixteenPeersSeeTheSameBubbleAndReleaseWithoutAwardingHits()
        {
            while (rooms.Count < RoomSession.Capacity) Join();
            var map = OfficialCourses.Create(CourseTheme.Bubble);
            Assert.That(host.SelectCourse(map, out var reason), Is.True, reason);
            Begin();
            Race();
            int index = host.Layout.Tiles.FindIndex(tile => tile.Kind == TileKind.Bubble);
            var trap = host.Layout.Tiles[index];
            int slot = guest.LocalSlot;
            var pose = new RunnerPose { Position = new Vector3(trap.X, trap.Height, trap.Z), Grounded = true };
            var simulation = new DeviceSimulation(host);
            Assert.That(simulation.Resolve(25, slot, pose, ref pose, out _), Is.True);
            void Check(int tick, int remaining, int cooldown)
            {
                host.SetResult(slot, pose, false, false, false, tick);
                host.Publish(tick);
                Until(() => rooms.TrueForAll(room => room.SnapshotTick == tick));
                foreach (var room in rooms)
                {
                    var received = room.Players[slot].Pose;
                    Assert.That(received.TrapTicks, Is.EqualTo(remaining));
                    Assert.That(received.TrapCooldown, Is.EqualTo(cooldown));
                    Assert.That(received.TrapIndex, Is.EqualTo(remaining > 0 ? index : 0));
                    Assert.That(received.Trap, Is.EqualTo(remaining > 0 ? TileKind.Bubble : default));
                    foreach (var player in room.Players) Assert.That(player.HitPoints, Is.Zero);
                }
            }
            Check(25, 45, 0);
            for (int i = 0; i < 5; ++i) MapTrapRules.Advance(map, ref pose, true, out _);
            Check(30, 0, 24);
            for (int i = 0; i < 24; ++i) MapTrapRules.Advance(map, ref pose, false, out _);
            Check(54, 0, 0);
        }

        [Test]
        public void ReportCountsApprovedDevicesAndRealElapsedTimeWithoutNicknames()
        {
            var options = MatchOptions.Default;
            options.Rounds = 1;
            host.SetOptions(options);
            Begin();
            guest.Place(DeviceKind.JumpPad, 0, 20, 0, 0, 0);
            Until(() => !guest.BuildPending);
            host.Place(DeviceKind.IceFloor, 0, 20, 0, 0, 0);
            Assert.That(host.Devices.Count, Is.EqualTo(1), "같은 자리의 두 번째 구매는 거절");
            Race();
            Assert.IsFalse(guest.Cheer(1));
            Assert.IsTrue(host.Cheer(1));
            Assert.IsFalse(host.Cheer(2));
            Assert.AreEqual(1, host.Report.Rounds[0].Cheers);
            Assert.That(host.Report.ToTsv(), Does.Contain("\tWings\t1"));
            Advance(4);
            host.SetResult(0, default, false, false, true);
            host.SetResult(0, default, false, false, true);
            host.SetResult(1, default, true, false, false, 2);
            Advance(3);
            host.SetResult(1, default, false, false, true);
            Until(() => guest.State == RoomState.RoundResult);
            var report = host.Report;
            Assert.That(guest.Report, Is.Null);
            Assert.That(report.Rounds.Count, Is.EqualTo(1));
            var r = report.Rounds[0];
            Assert.That(r.Starts, Is.EqualTo(2));
            Assert.That(r.FinishRate, Is.EqualTo(100));
            Assert.That(r.First, Is.EqualTo(4));
            Assert.That(r.Last, Is.EqualTo(7));
            Assert.That(r.Respawns, Is.EqualTo(1));
            Assert.That(r.Issued, Is.EqualTo(16));
            Assert.That(r.Spent, Is.EqualTo(3));
            Assert.That(report.Device(DeviceKind.IceFloor), Is.Null);
            Assert.That(report.Device(DeviceKind.JumpPad).Placed, Is.EqualTo(1));
            string table = report.ToTsv();
            Assert.That(table, Does.Contain("1\t2\t2\t4000\t7000\t1\t16\t3"));
            Assert.That(table, Does.Contain("JumpPad\t1\t3"));
            Assert.That(table, Does.Not.Contain("방장").And.Not.Contain("손님"));
            Advance(7);
            Until(() => guest.State == RoomState.FinalResult);
            host.Rematch();
            WaitForStore(1);
            Assert.That(host.Report, Is.Not.SameAs(report));
            Assert.That(host.Report.Rounds[0].Spent, Is.Zero);
            host.ReturnToLobby();
            Assert.That(host.Report, Is.Null);
        }

        [Test]
        public void ReportKeepsStartersAfterDepartureAndLeavesMissingFinishesBlank()
        {
            var other = Join();
            Begin();
            Race();
            other.Leave();
            Until(() => host.Count == 2);
            Advance(1);
            var r = host.Report.Rounds[0];
            Assert.That(r.Starts, Is.EqualTo(3));
            Assert.That(host.Report.ToTsv(), Does.Contain("1\t3\t0\t\t\t0"));
            host.SetResult(0, default, false, false, true);
            Assert.That(r.FinishRate, Is.EqualTo(33));
        }

        [Test]
        public void InputTimingIgnoresDuplicateAndOverwrittenAcknowledgmentsAndResets()
        {
            var timing = new RoomTiming();
            timing.Reset();
            timing.Input(1, 1);
            timing.Snapshot(1, 1.12);
            timing.Snapshot(1, 1.30);
            timing.Input(2, 1.31);
            timing.Input(122, 2.0);
            timing.Snapshot(2, 2.1);
            timing.Snapshot(122, 2.2);
            timing.Correction(.31f, .02f);
            timing.Correction(.02f, 0);
            Assert.That(timing.Samples, Is.EqualTo(2));
            Assert.That(timing.AverageMs, Is.EqualTo(160));
            Assert.That(timing.MaxGapMs, Is.EqualTo(800));
            Assert.That(timing.MaxCorrectionCm, Is.EqualTo(31));
            Assert.That(timing.MaxVisualStepCm, Is.EqualTo(2));
            timing.Reset();
            timing.Snapshot(122, 3);
            Assert.That(timing.Samples, Is.Zero);
            Assert.That(timing.MaxGapMs + timing.MaxCorrectionCm + timing.MaxVisualStepCm + timing.AverageMs, Is.Zero);
        }

        [Test]
        public void DefaultRaceRunsThreeRoundsRestoresFundsAndRespawnsUntilFinish()
        {
            Begin();
            for (int round = 1; round <= 3; ++round)
            {
                WaitForStore(round);
                foreach (var room in rooms)
                {
                    Assert.That(room.CreditBuild, Is.True);
                    Assert.That(room.EliminationRace, Is.False);
                    Assert.That(room.Options.Rounds, Is.EqualTo(3));
                    Assert.That(room.Players[room.LocalSlot].Cards, Is.EqualTo(Enum.GetValues(typeof(DeviceKind))));
                    Assert.That(room.Devices.Count, Is.EqualTo(round - 1));
                    Assert.That(room.Players[1].Credits, Is.EqualTo(8));
                }
                guest.Place(DeviceKind.JumpPad, round * 3, 30, 0, 0, 0);
                Until(() => !guest.BuildPending);
                Assert.That(guest.Players[1].Credits, Is.EqualTo(5));
                Race();
                Assert.That(guest.Remaining, Is.EqualTo(600));
                Assert.That(host.BoostActive || guest.BoostActive, Is.False);
                host.SetResult(1, default, true, false, false);
                host.Publish(1);
                Until(() => guest.SnapshotTick == 1);
                Assert.That(guest.Players[1].Respawns, Is.EqualTo(1));
                Assert.That(guest.Players[1].Done, Is.False);
                host.SetResult(1, default, false, false, true);
                host.SetResult(0, default, false, false, true);
                Until(() => guest.State == RoomState.RoundResult);
                Assert.That(guest.Players[1].Score, Is.EqualTo(round * 100));
                Advance(7);
            }
            Until(() => guest.State == RoomState.FinalResult);
            host.Rematch();
            WaitForStore(1);
            Assert.That(guest.Devices, Is.Empty);
            Assert.That(guest.Players[1].Credits, Is.EqualTo(8));
            Assert.That(guest.Players[1].Score, Is.Zero);
        }

        [Test]
        public void OnlyApprovedPlacementsSpendCreditsAndPortalCostsOnePurchase()
        {
            Begin();
            Assert.That(guest.CanPlace(DeviceKind.TeleportPortal, -6, 20, 0, float.NaN, float.NaN,
                out _, out _), Is.True);
            guest.Place(DeviceKind.TeleportPortal, -6, 20, 0, -5, 20);
            Until(() => !guest.BuildPending);
            Assert.That(guest.BuildMessage, Is.Not.Empty);
            Assert.That(host.Players[1].Credits, Is.EqualTo(8));
            guest.Place(DeviceKind.TeleportPortal, -6, 20, 0, 6, 20);
            Until(() => !guest.BuildPending);
            Assert.That(guest.Players[1].Credits, Is.EqualTo(3));
            Assert.That(guest.Players[1].Built, Is.False);

            // UI 미리보기를 통과하지 못하는 요청도 소켓에서 다시 거절한다.
            Assert.That(guest.CanPlace(DeviceKind.RotatingHammer, 0, 30, 0, 0, 0,
                out _, out var reason), Is.False);
            Assert.That(reason, Does.Contain("설치 코인"));
            guest.Place(DeviceKind.RotatingHammer, 0, 30, 0, 0, 0);
            Until(() => !guest.BuildPending);
            Assert.That(guest.BuildMessage, Is.EqualTo(reason));
            Assert.That(host.Players[1].Credits, Is.EqualTo(3));
            Assert.That(host.Devices.Count, Is.EqualTo(1));
            guest.Place(DeviceKind.JumpPad, 0, 30, 0, 0, 0);
            Until(() => !guest.BuildPending);
            guest.Place(DeviceKind.IceFloor, 0, 40, 0, 0, 0);
            foreach (var room in rooms)
            {
                Assert.That(room.Players[0].Credits, Is.EqualTo(8));
                Assert.That(room.Players[1].Credits, Is.Zero);
                Assert.That(room.Players[1].Built, Is.True);
                Assert.That(room.Devices.Count, Is.EqualTo(2));
                Assert.That(room.Devices[1].Owner, Is.EqualTo(1));
            }
            host.SkipBuild();
            Until(() => guest.State == RoomState.Countdown);
        }

        [Test]
        public void ConflictingRequestDoesNotSpendAndOneRemainingCreditEndsShopping()
        {
            Begin();
            guest.Place(DeviceKind.IceFloor, 0, 20, 0, 0, 0);
            host.Place(DeviceKind.IceFloor, 0, 20, 0, 0, 0);
            Until(() => !guest.BuildPending);
            Assert.That(guest.BuildMessage, Is.Not.Empty);
            Assert.That(guest.Players[0].Credits, Is.EqualTo(6));
            Assert.That(guest.Players[1].Credits, Is.EqualTo(8));
            host.Place(DeviceKind.Cannon, 5, 30, 0, 0, 0);
            Until(() => guest.Players[0].Built);
            Assert.That(guest.Players[0].Credits, Is.EqualTo(1));
            guest.SkipBuild();
            Until(() => guest.State == RoomState.Countdown);
            Assert.That(guest.Devices.Count, Is.EqualTo(2));
        }

        [Test]
        public void BoostStartsOnTheSameSnapshotDespiteAccumulatedClockRounding()
        {
            var options = MatchOptions.Default;
            options.RaceSeconds = 61;
            Assert.That(host.SetOptions(options), Is.True);
            Begin();
            Race();
            // 누적 시계에 남은 미세한 오차가 스냅샷 전송 때 반올림되는 경계를 재현한다.
            host.Poll(.9999999);
            host.Publish(30);
            Until(() => guest.SnapshotTick == 30);
            Assert.That(guest.Remaining, Is.EqualTo(RoomSession.BoostSeconds));
            Assert.That(guest.BoostActive, Is.True);
            Assert.That(host.BoostActive, Is.EqualTo(guest.BoostActive));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void HostOptionsInvalidateReadinessAndControlBothClocksAndBoost(bool boost)
        {
            guest.ToggleReady();
            var options = MatchOptions.Default;
            options.Rounds = 1;
            options.Credits = 4;
            options.RaceSeconds = 61;
            options.BuildSeconds = 15;
            options.FinalBoost = boost;
            Assert.That(guest.SetOptions(options), Is.False);
            Assert.That(host.SetOptions(options), Is.True);
            Until(() => guest.Options.Equals(options));
            Assert.That(host.CanStart, Is.False);
            var late = Join();
            Assert.That(late.Options, Is.EqualTo(options));
            int revision = host.RaceId;
            Assert.That(host.SetOptions(options), Is.True);
            Assert.That(host.RaceId, Is.EqualTo(revision));
            Begin();
            Assert.That(host.SetOptions(MatchOptions.Classic), Is.False);
            Assert.That(guest.BuildRemaining, Is.EqualTo(15));
            Assert.That(guest.Players[2].Credits, Is.EqualTo(4));
            Advance(14);
            Assert.That(host.State, Is.EqualTo(RoomState.Building));
            Advance(1);
            Race();
            Assert.That(host.Remaining, Is.EqualTo(61));
            Assert.That(host.BoostActive, Is.False);
            Advance(1);
            host.Publish(30);
            Until(() => late.SnapshotTick == 30);
            Assert.That(host.BoostActive, Is.EqualTo(boost));
            Assert.That(late.BoostActive, Is.EqualTo(boost));
            Advance(60);
            Until(() => late.State == RoomState.RoundResult);
            Assert.That(late.Players[1].TimedOut, Is.True);
            Assert.That(late.BoostActive, Is.False);
            Advance(7);
            Until(() => guest.State == RoomState.FinalResult);
            guest.Leave();
            Assert.That(guest.Options, Is.EqualTo(MatchOptions.Default));
        }

        [Test]
        public void HitsAreCappedPerOwnerDeduplicatedAcrossRespawnsAndResetNextRound()
        {
            var other = Join();
            Begin();
            for (int i = 0; i < 4; ++i) host.Place(DeviceKind.IceFloor, i * 3, 20, 0, 0, 0);
            Assert.That(host.Players[0].Built, Is.True);
            Race();
            var effects = new DeviceSimulation(host);
            void Slide(int slot, int index, int tick)
            {
                var pose = new RunnerPose
                {
                    Grounded = true, Position = host.Devices[index].Position, Velocity = Vector3.UnitX
                };
                effects.Resolve(tick, slot, ref pose, out _);
            }
            Slide(0, 0, 1);
            Assert.That(host.Players[0].HitPoints, Is.Zero, "자기 장치 제외");
            Slide(1, 0, 2);
            host.SetResult(1, default, true, false, false);
            Slide(1, 0, 3);
            host.Publish(3);
            Until(() => guest.SnapshotTick == 3);
            Assert.That(guest.Players[0].HitPoints, Is.EqualTo(5));
            Assert.That(guest.Players[1].Respawns, Is.EqualTo(1));
            Slide(2, 0, 4);
            Assert.That(host.Players[0].HitPoints, Is.EqualTo(10), "상대별 한 번");
            host.SetResult(0, default, false, false, true);
            for (int i = 1; i < 4; ++i)
            {
                Slide(1, i, 4 + i);
                Slide(2, i, 4 + i);
            }
            Assert.That(host.Players[0].HitPoints, Is.EqualTo(30));
            host.SetResult(1, default, false, false, true);
            host.SetResult(2, default, false, false, true);
            Until(() => other.State == RoomState.RoundResult);
            Assert.That(other.Players[0].Breakdown.Hit, Is.EqualTo(30));
            Assert.That(other.Players[0].Score, Is.EqualTo(130));
            var data = host.Report.Device(DeviceKind.IceFloor);
            Assert.That(data.Placed, Is.EqualTo(4));
            Assert.That(data.Hits, Is.EqualTo(8));
            Assert.That(data.Chains, Is.EqualTo(5));
            Assert.That(data.Points, Is.EqualTo(30));
            Assert.That(host.Report.Rounds[0].Points, Is.EqualTo(30));
            Advance(7);
            WaitForStore(2);
            Assert.That(guest.Players[0].HitPoints, Is.Zero);
            Race();
            effects = new DeviceSimulation(host);
            Slide(1, 0, 1);
            Assert.That(host.Players[0].HitPoints, Is.EqualTo(5), "이전 라운드 장치 재활성화");
            Assert.That(data.Placed, Is.EqualTo(4));
            Assert.That(data.Points, Is.EqualTo(35));
            Assert.That(host.Report.Rounds[1].Spent, Is.Zero);
            Assert.That(host.Report.Rounds[1].Points, Is.EqualTo(5));
        }

        [TestCase(1)]
        [TestCase(0)]
        [TestCase(-1)]
        public void RouteCheckpointsRequireLandingSyncToOthersAndExpireNextRound(int direction)
        {
            var layout = direction > 0 ? CourseRoutes.Climb() :
                direction < 0 ? CourseRoutes.Descent() : CourseRoutes.Straight();
            Assert.That(host.SelectCourse(layout, out var reason), Is.True, reason);
            Begin();
            Assert.That(guest.Layout.Tiles, Is.EqualTo(layout.Tiles));
            Assert.That(layout.Tiles[1].Height - layout.Tiles[0].Height, Is.EqualTo(14 * direction));
            var checkpoints = layout.Tiles.FindAll(tile => tile.Kind == TileKind.Checkpoint);
            Assert.That(checkpoints.Count, Is.EqualTo(2));
            var first = checkpoints[0];
            Assert.That(host.CanPlace(DeviceKind.IceFloor, first.X, first.Z, 0, 0, 0, out _, out _), Is.False);
            Race();
            var pose = new RunnerPose { Position = new Vector3(first.X, first.Height, first.Z) };
            host.SetResult(1, pose, false, false, false);
            Assert.That(host.Players[1].CheckpointIndex, Is.EqualTo(-1), "공중에서 통과");
            pose.Grounded = true;
            pose.Position.Y -= 1;
            host.SetResult(1, pose, false, false, false);
            Assert.That(host.Players[1].CheckpointIndex, Is.EqualTo(-1), "상판 아래에서 통과");
            pose.Position.Y += 1;
            guest.SetResult(1, pose, false, false, false);
            Assert.That(guest.Players[1].CheckpointIndex, Is.EqualTo(-1), "참가자 단독 변경 불가");
            int tick = 0;
            foreach (var tile in checkpoints)
            {
                pose.Position = new Vector3(tile.X, tile.Height, tile.Z);
                host.SetResult(1, pose, false, false, false);
                host.SetResult(1, pose, true, false, false);
                host.Publish(++tick);
                Until(() => guest.SnapshotTick == tick);
                Assert.That(guest.Players[1].CheckpointIndex, Is.EqualTo(layout.Tiles.IndexOf(tile)));
                Assert.That(guest.Players[1].Respawns, Is.EqualTo(tick));
                Assert.That(guest.Players[0].CheckpointIndex, Is.EqualTo(-1));
            }
            host.SetResult(1, default, false, false, true);
            host.SetResult(0, default, false, false, true);
            Until(() => guest.State == RoomState.RoundResult);
            Advance(7);
            WaitForStore(2);
            Assert.That(guest.Players[1].CheckpointIndex, Is.EqualTo(-1));
        }

        [Test]
        public void CheckpointsAreIgnoredInEliminationAndResetManuallyInPractice()
        {
            var layout = CourseRoutes.Climb();
            Assert.That(host.SelectCourse(layout, out var reason), Is.True, reason);
            var tile = layout.Tiles.Find(part => part.Kind == TileKind.Checkpoint);
            var pose = new RunnerPose { Position = new Vector3(tile.X, tile.Height, tile.Z), Grounded = true };
            var options = MatchOptions.Default;
            options.Elimination = true;
            Assert.That(host.SetOptions(options), Is.True);
            Begin();
            Race();
            host.SetResult(0, pose, false, false, false);
            Assert.That(host.Players[0].CheckpointIndex, Is.EqualTo(-1));
            host.SetResult(0, pose, true, false, false);
            Assert.That(host.Players[0].Eliminated, Is.True);
            host.ReturnToLobby();
            Until(() => guest.State == RoomState.Lobby);
            guest.ToggleReady();
            Until(() => host.CanStart);
            host.StartLocalPractice();
            Until(() => guest.State == RoomState.Racing);
            host.SetResult(0, pose, false, false, false);
            Assert.That(host.Players[0].CheckpointIndex, Is.EqualTo(layout.Tiles.IndexOf(tile)));
            host.SetResult(0, default, false, true, false);
            host.Publish(1);
            Until(() => guest.SnapshotTick == 1);
            Assert.That(guest.Players[0].CheckpointIndex, Is.EqualTo(-1));
        }

        [TestCase(0, 90, 30, 8)]
        [TestCase(6, 90, 30, 8)]
        [TestCase(3, 59, 30, 8)]
        [TestCase(3, 1801, 30, 8)]
        [TestCase(3, 90, 14, 8)]
        [TestCase(3, 90, 181, 8)]
        [TestCase(3, 90, 30, 1)]
        [TestCase(3, 90, 30, 11)]
        public void InvalidOptionsAreAtomic(int rounds, int race, int build, int credits)
        {
            guest.ToggleReady();
            Until(() => host.CanStart);
            var options = MatchOptions.Default;
            options.Rounds = rounds;
            options.RaceSeconds = race;
            options.BuildSeconds = build;
            options.Credits = credits;
            Assert.That(host.SetOptions(options), Is.False);
            Assert.That(host.CanStart, Is.True);
            Assert.That(host.Options, Is.EqualTo(MatchOptions.Default));
        }

        // 160개 중립 장치와 16명이 5라운드 동안 산 400개를 한 판에서 검증한다.
        [Test]
        public void FullCreditMatchPreservesDeviceIndicesOver255AndFitsAllTriggersInOneSnapshot()
        {
            var options = MatchOptions.Default;
            options.Rounds = RoomSession.MaxRounds;
            options.Credits = MatchOptions.MaxCredits;
            options.Elimination = true;
            Assert.That(host.SetOptions(options), Is.True);
            var course = new CourseLayout();
            Vector3 Cell(int cell) => new Vector3(-20 + 2 * (cell % 16), 0, 10 + 2 * (cell / 16));
            for (int i = 0; i < RoomSession.MaxPresetDevices; ++i)
                course.Devices.Add(new PlacedDevice { Kind = DeviceKind.IceFloor, Position = Cell(i) });
            Assert.That(host.SelectCourse(course, out var reason), Is.True, reason);
            while (rooms.Count < RoomSession.Capacity) Join();
            Begin();
            int count = course.Devices.Count;
            int orders = options.Credits / RoomSession.DeviceCost(DeviceKind.IceFloor);
            for (int round = 1; round <= options.Rounds; ++round)
            {
                WaitForStore(round);
                for (int order = 0; order < orders; ++order)
                {
                    foreach (var room in rooms)
                    {
                        var p = Cell(count++);
                        room.Place(DeviceKind.IceFloor, p.X, p.Z, 0, 0, 0);
                    }
                    Until(() => rooms.TrueForAll(room => !room.BuildPending && room.Devices.Count == count));
                }
                Race();
                for (int i = 0; i < count; i++) host.TriggerTicks[i] = 1;
                var effects = new DeviceSimulation(host);
                var pose = new RunnerPose
                {
                    Position = host.Devices[count - 1].Position, Grounded = true, Velocity = Vector3.One,
                    Planar = Vector3.One, Vertical = 1, Coyote = 1, Buffer = 1, Stun = 1, Dive = 1, Recovery = 1
                };
                for (int slot = 0; slot < rooms.Count; ++slot)
                {
                    effects.Resolve(1, slot, ref pose, out _);
                    host.SetResult(slot, pose, true, false, false, 2);
                }
                host.Publish(2);
                Until(() => rooms.TrueForAll(room => room.SnapshotTick == 2));
                Until(() => rooms.TrueForAll(room => room.State == RoomState.RoundResult));
                foreach (var room in rooms)
                {
                    Assert.That(room.Devices, Is.EqualTo(host.Devices));
                    Assert.That(room.Players[1].LastDevice, Is.EqualTo(count - 1));
                    Assert.That(room.Players[1].EliminatedBy, Is.EqualTo(count - 1));
                    Assert.That(room.TriggerTicks[count - 1], Is.EqualTo(1));
                }
                Advance(7);
            }
            Until(() => guest.State == RoomState.FinalResult);
            Assert.That(guest.Devices.Count, Is.EqualTo(RoomSession.MaxDevices));
        }

        [TestCase(DeviceKind.Banana, false)]
        [TestCase(DeviceKind.Banana, true)]
        [TestCase(DeviceKind.ElectricFloor, false)]
        [TestCase(DeviceKind.ElectricFloor, true)]
        public void BeamAndFloorHitRegardlessOfPurchaseOrder(DeviceKind floor, bool beamFirst)
        {
            Begin();
            if (beamFirst) host.Place(DeviceKind.Laser, 0, 20, 0, 0, 0);
            host.Place(floor, 0, 23, 0, 0, 0);
            if (!beamFirst) host.Place(DeviceKind.Laser, 0, 20, 0, 0, 0);
            Assert.That(host.Devices.Count, Is.EqualTo(2), host.BuildMessage);
            Race();
            var pose = new RunnerPose { Position = new Vector3(0, 0, 23), Grounded = true };
            var simulation = new DeviceSimulation(host);
            Assert.That(simulation.Resolve(1, 1, ref pose, out _), Is.True);
            Assert.That(host.Players[0].HitPoints, Is.EqualTo(15));
            Assert.That(pose.Stun, Is.EqualTo(host.Spec(floor).Stun));
            Assert.That(pose.Planar.X, Is.EqualTo(host.Spec(DeviceKind.Laser).Force));
            Assert.That(pose.Grounded, Is.False);
            Assert.That(host.Devices[host.Players[1].LastDevice].Kind, Is.EqualTo(DeviceKind.Laser));
        }

        [TestCase(true, 15, 90)]
        [TestCase(false, 10, 600)]
        public void ComboProtectionAndFirstFinishReplicate(bool enabled, int expected, int remaining)
        {
            var options = MatchOptions.Default;
            // 이전 점수 설정과의 호환성. 종류 제한을 끈 방은 같은 종류 4개도 원래대로 계산한다.
            host.Scores.HitKindCap = 0;
            options.Combos = options.ShortFinish = enabled;
            Assert.That(host.SetOptions(options), Is.True);
            Begin();
            for (int i = 0; i < 4; ++i) host.Place(DeviceKind.IceFloor, i * 3, 20, 0, 0, 0);
            Race();
            Assert.That(guest.Options.Combos, Is.EqualTo(enabled));
            Assert.That(guest.Options.ShortFinish, Is.EqualTo(enabled));
            var effects = new DeviceSimulation(host);
            void Slide(int index, int tick)
            {
                var pose = new RunnerPose
                {
                    Grounded = true, Position = host.Devices[index].Position, Velocity = Vector3.UnitX
                };
                effects.Resolve(tick, 1, ref pose, out _);
            }

            Slide(0, 1);
            Slide(0, 2);
            Slide(1, 3);
            Assert.That(host.Players[0].HitPoints, Is.EqualTo(expected));
            host.SetResult(1, default, true, false, false, 30);
            Slide(2, 90);
            host.Publish(90);
            Until(() => guest.SnapshotTick == 90);
            Assert.That(guest.Players[1].ProtectedUntil, Is.EqualTo(90));
            Assert.That(guest.Players[0].HitPoints, Is.EqualTo(expected));
            Slide(2, 91);
            Slide(3, 182);
            host.SetResult(0, default, false, false, true, 183);
            host.Publish(183);
            Until(() => guest.SnapshotTick == 183);
            Assert.That(guest.Players[0].HitPoints, Is.EqualTo(expected + 10), "복귀 또는 3초가 지나면 연쇄 종료");
            Assert.That(guest.Remaining, Is.EqualTo(remaining).Within(.01));
        }

        [TestCase(0, 30, 0)]
        [TestCase(7, 7, 3)]
        [TestCase(15, 15, 2)]
        [TestCase(30, 30, 0)]
        public void RepeatLimitReplicatesRealPointsAndPreservesContactCounts(int cap, int expected, int limited)
        {
            host.Scores.HitKindCap = cap;
            Begin();
            for (int i = 0; i < 4; ++i) host.Place(DeviceKind.IceFloor, i * 3, 20, 0, 0, 0);
            Race();
            var effects = new DeviceSimulation(host);
            for (int i = 0; i < 4; ++i)
            {
                var pose = new RunnerPose { Grounded = true, Position = host.Devices[i].Position, Velocity = Vector3.UnitX };
                effects.Resolve(1 + i, 1, ref pose, out _);
                effects.Resolve(1 + i, 1, ref pose, out _);
            }
            host.Publish(5);
            Until(() => guest.SnapshotTick == 5);
            Assert.That(guest.Players[0].HitPoints, Is.EqualTo(expected));
            host.SetResult(1, default, false, false, true);
            host.SetResult(0, default, false, false, true);
            Until(() => guest.State == RoomState.RoundResult);
            Assert.That(guest.Players[0].Breakdown.Hit, Is.EqualTo(expected));
            Assert.That(guest.Players[0].Score, Is.EqualTo(80 + expected));
            var report = host.Report;
            var ice = report.Device(DeviceKind.IceFloor);
            Assert.That(ice.Hits, Is.EqualTo(4));
            Assert.That(ice.Chains, Is.EqualTo(3));
            Assert.That(ice.LimitedHits, Is.EqualTo(limited));
            Assert.That(ice.Points, Is.EqualTo(expected));
            Assert.That(report.Rounds[0].LimitedHits, Is.EqualTo(limited));
            Assert.That(report.ToTsv(), Does.Contain("IceFloor\t4\t8\t4\t3\t" + expected + "\t" + limited));
        }

        [Test]
        public void SameKindBudgetIsPerInstallerAndSurvivesRespawnButResetsOnRematch()
        {
            var other = Join();
            var options = MatchOptions.Default;
            options.Rounds = 1;
            host.SetOptions(options);
            Begin();
            for (int i = 0; i < 3; ++i) host.Place(DeviceKind.IceFloor, i * 3, 20, 0, 0, 0);
            guest.Place(DeviceKind.IceFloor, 0, 30, 0, 0, 0);
            Until(() => !guest.BuildPending);
            Race();
            host.RecordHit(0, 2, 1);
            host.RecordHit(1, 2, 2);
            host.SetResult(2, default, true, false, false, 3);
            host.RecordHit(2, 2, 80);
            Assert.That(host.Players[0].HitPoints, Is.EqualTo(15));
            Assert.That(host.Report.Rounds[0].LimitedHits, Is.EqualTo(1));
            host.RecordHit(3, 2, 81);
            Assert.That(host.Players[1].HitPoints, Is.EqualTo(5));
            host.RecordHit(0, 1, 82);
            Assert.That(host.Players[0].HitPoints, Is.EqualTo(20));
            for (int i = 0; i < 3; ++i) host.SetResult(i, default, false, false, true);
            Until(() => other.State == RoomState.RoundResult);
            Advance(7);
            Until(() => rooms.TrueForAll(r => r.State == RoomState.FinalResult));
            host.Rematch();
            WaitForStore(1);
            host.Place(DeviceKind.IceFloor, 0, 20, 0, 0, 0);
            Race();
            host.RecordHit(0, 2, 1);
            Assert.That(host.Players[0].HitPoints, Is.EqualTo(5));
            Assert.That(host.Report.Rounds[0].LimitedHits, Is.Zero);
        }

        [TestCase(false, 95)]
        [TestCase(true, 110)]
        public void FinishPriorityRewardsVarietyOnAccumulatedDevicesAndAllowsCustomRules(bool mixed, int secondRound)
        {
            var options = MatchOptions.FinishPriority;
            Assert.That(options.Credits, Is.EqualTo(6));
            Assert.That(options.Combos, Is.False);
            Assert.That(host.SetOptions(options), Is.True);
            Begin();
            Assert.That(guest.Options, Is.EqualTo(options));
            for (int round = 1; round <= 2; ++round)
            {
                WaitForStore(round);
                var kind = round == 2 && mixed ? DeviceKind.StickyFloor : DeviceKind.IceFloor;
                for (int i = 0; i < 3; ++i) host.Place(kind, i * 3, round * 20, 0, 0, 0);
                Race();
                Assert.That(guest.Devices.Count, Is.EqualTo(round * 3));
                var sim = new DeviceSimulation(host);
                for (int i = 0; i < host.Devices.Count; ++i)
                {
                    var pose = new RunnerPose { Grounded = true, Position = host.Devices[i].Position, Velocity = Vector3.UnitX };
                    sim.Resolve(1 + i, 1, ref pose, out _);
                }
                host.SetResult(1, default, false, false, true);
                host.SetResult(0, default, false, false, true);
                Until(() => guest.State == RoomState.RoundResult);
                Assert.That(guest.Players[0].RoundScore, Is.EqualTo(round == 1 ? 95 : secondRound));
                Assert.That(guest.Players[1].RoundScore, Is.EqualTo(100));
                if (round == 2)
                {
                    Assert.That(guest.Players[0].Score, Is.EqualTo(95 + secondRound));
                    Assert.That(guest.Standings[0], Is.EqualTo(mixed ? 0 : 1));
                    Assert.That(host.Report.Rounds[1].LimitedHits, Is.EqualTo(mixed ? 0 : 3));
                }
                if (round == 1) Advance(7);
            }
            host.ReturnToLobby();
            options.Credits = 7;
            options.Combos = true;
            Assert.That(host.SetOptions(options), Is.True);
            Until(() => guest.Options.Equals(options));
            Assert.That(MatchOptions.FinishPriority.Credits, Is.EqualTo(6));
            Assert.That(MatchOptions.Default.Credits, Is.EqualTo(8));
        }

        [Test]
        public void AutomaticChaseDependsOnGatesAndIgnoresTowerDecorationsAndTileOrder()
        {
            var options = MatchOptions.Default;
            Assert.That(options.FinishLimit(null), Is.EqualTo(90));
            Assert.That(options.FinishLimit(CourseRoutes.Straight()), Is.EqualTo(90));
            Assert.That(options.FinishLimit(CourseRoutes.Climb()), Is.EqualTo(90));
            Assert.That(options.FinishLimit(CourseRoutes.Descent()), Is.EqualTo(90));
            var map = CourseLayout.Empty();
            map.Tiles.Add(CourseTile.At(TileKind.Deck, -100, 0, 200));
            Assert.That(options.FinishLimit(map), Is.EqualTo(90), "별개의 높은 층은 추격 시간을 바꾸지 않음");
            map.Tiles[0] = CourseTile.At(TileKind.Start, -240, 0);
            map.Tiles[1] = CourseTile.At(TileKind.Finish, 240, 0);
            Assert.That(options.FinishLimit(map), Is.EqualTo(120));
            map.Tiles[0] = CourseTile.At(TileKind.Start, -240, -240);
            map.Tiles[1] = CourseTile.At(TileKind.Finish, 240, 240);
            Assert.That(options.FinishLimit(map), Is.EqualTo(150));
            map.Tiles[0] = CourseTile.At(TileKind.Start, 240, 240, 200);
            map.Tiles.Reverse();
            Assert.That(options.FinishLimit(map), Is.EqualTo(180), "수직 내리막도 높이 차로 판정");
            Assert.That(MatchOptions.Classic.FinishLimit(map), Is.Zero);
        }

        [TestCase(0, 600, 0, 180)]
        [TestCase(30, 600, 0, 30)]
        [TestCase(90, 600, 0, 90)]
        [TestCase(0, 60, 7, 53)]
        [TestCase(180, 120, 30, 90)]
        public void TowerChaseSyncsAndNeverExtendsTheClock(int chase, int race, int elapsed, int expected)
        {
            Assert.That(host.SelectCourse(CourseRoutes.Tower(), out var reason), Is.True, reason);
            var options = MatchOptions.Default;
            options.FinishSeconds = chase;
            options.RaceSeconds = race;
            Assert.That(host.SetOptions(options), Is.True);
            var late = Join();
            Begin();
            Race();
            Advance(elapsed);
            host.SetResult(1, default, false, false, true);
            host.Publish(1000);
            Until(() => rooms.TrueForAll(r => r.SnapshotTick == 1000));
            foreach (var room in rooms)
            {
                Assert.That(room.Options, Is.EqualTo(options));
                Assert.That(room.Options.FinishLimit(room.Layout), Is.EqualTo(Math.Min(race, chase == 0 ? 180 : chase)));
                Assert.That(room.Remaining, Is.EqualTo(expected));
                Assert.That(room.BoostActive, Is.EqualTo(expected <= RoomSession.BoostSeconds));
            }
            Advance(1);
            host.SetResult(2, default, false, false, true);
            host.Publish(1030);
            Until(() => late.SnapshotTick == 1030);
            Assert.That(late.Remaining, Is.EqualTo(expected - 1), "두 번째 완주가 추격 시간을 연장하지 않음");
        }

        [TestCase(0, 5)]
        [TestCase(1, 1)]
        [TestCase(2, 3)]
        [TestCase(5, 5)]
        public void HostSetsProtectionAndComboWindowsWithInclusiveFinalTicks(int recovery, int combo)
        {
            var options = MatchOptions.Default;
            options.RecoverySeconds = recovery;
            options.ComboSeconds = combo;
            Assert.That(guest.SetOptions(options), Is.False);
            Assert.That(host.SetOptions(options), Is.True);
            Begin();
            for (int i = 0; i < 4; ++i)
                host.Place(i < 2 ? DeviceKind.IceFloor : DeviceKind.StickyFloor, i * 3, 20, 0, 0, 0);
            Race();
            var effects = new DeviceSimulation(host);
            void Hit(int index, int tick)
            {
                var pose = new RunnerPose { Grounded = true, Position = host.Devices[index].Position, Velocity = Vector3.UnitX };
                effects.Resolve(tick, 1, ref pose, out _);
            }

            Hit(0, 9);
            host.SetResult(1, default, true, false, false, 10);
            int until = 10 + recovery * RoomSession.TickRate;
            if (recovery > 0) Hit(1, until);
            host.Publish(until);
            Until(() => guest.SnapshotTick == until);
            Assert.That(guest.Options, Is.EqualTo(options));
            Assert.That(guest.Players[1].ProtectedUntil, Is.EqualTo(recovery > 0 ? until : 0));
            Assert.That(guest.Players[0].HitPoints, Is.EqualTo(5));
            int first = until + 1;
            Hit(1, first);
            Assert.That(host.Players[0].HitPoints, Is.EqualTo(10), "보호를 꺼도 복귀 시 연쇄 종료");
            int second = first + combo * RoomSession.TickRate;
            Hit(2, second);
            Assert.That(host.Players[0].HitPoints, Is.EqualTo(20));
            int third = second + combo * RoomSession.TickRate + 1;
            Hit(3, third);
            host.Publish(third);
            Until(() => guest.SnapshotTick == third);
            Assert.That(guest.Players[0].HitPoints, Is.EqualTo(25));
        }

        [TestCase(-30, 0, 1)]
        [TestCase(29, 1, 2)]
        [TestCase(210, 2, 3)]
        [TestCase(30, -1, 4)]
        [TestCase(60, 6, 5)]
        [TestCase(90, 3, 0)]
        [TestCase(180, 5, 6)]
        public void InvalidBalanceSettingsLeaveTheLobbyReady(int chase, int recovery, int combo)
        {
            guest.ToggleReady();
            Until(() => host.CanStart);
            int before = host.RaceId;
            var options = MatchOptions.Default;
            options.FinishSeconds = chase;
            options.RecoverySeconds = recovery;
            options.ComboSeconds = combo;
            Assert.That(host.SetOptions(options), Is.False);
            Assert.That(host.CanStart, Is.True);
            Assert.That(host.RaceId, Is.EqualTo(before));
            Assert.That(host.Options, Is.EqualTo(MatchOptions.Default));
        }

        [Test]
        public void SharedCoordinatesOnDifferentFloorsRequireRealHeightsAndChargeOnce()
        {
            var map = CourseLayout.Empty();
            map.Tiles.Add(CourseTile.At(TileKind.Deck, 0, 35, 0, 0, 2));
            map.Tiles.Add(CourseTile.At(TileKind.Deck, 0, 35, 200, 0, 6));
            Assert.That(host.SelectCourse(map, out var reason), Is.True, reason);
            Begin();
            Assert.That(guest.Layout.Tiles, Is.EqualTo(map.Tiles));
            guest.Place(DeviceKind.IceFloor, 0, 35, 0, 0, 0, 125, 0);
            Until(() => !guest.BuildPending);
            Assert.That(host.Devices, Is.Empty);
            Assert.That(guest.Players[1].Credits, Is.EqualTo(8));
            host.Place(DeviceKind.IceFloor, 0, 35, 0, 0, 0, 0, 0);
            guest.Place(DeviceKind.IceFloor, 0, 35, 0, 0, 0, 200, 0);
            Until(() => !guest.BuildPending && guest.Devices.Count == 2);
            Assert.That(guest.Devices, Is.EqualTo(host.Devices));
            Assert.That(guest.Devices[1].Position.Y, Is.EqualTo(200));
            Assert.That(guest.Players[1].Credits, Is.EqualTo(6));
        }
    }
}
