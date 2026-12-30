#if UNITY_EDITOR
using System;
using System.Threading;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace WhoPutThatThere.Tests
{
    // 실제 루프백 TCP와 생성한 로봇 프리팹 두 벌이 같은 물리 지형을 사용한다.
    // 입력만 보낸다. 좌표, 추락, 순위와 점수는 모두 NetworkRace와 방장이 결정한다.
    public sealed class TcpCourseMatchTests
    {
        private const int TrackX = -128;
        private GameObject stage;
        private RaceCourse course;
        private CourseTerrain terrain;
        private RoomSession host, guest;
        private int receivedInputs;

        private T Spawn<T>(string path) where T : Component
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/" + path + ".prefab");
            Assert.That(prefab, Is.Not.Null, "Setup Project를 먼저 실행하세요.");
            return Object.Instantiate(prefab, stage.transform, false).GetComponent<T>();
        }

        // 소켓이 바쁜 시간은 대전 시간에서 제외한다. 수신 전에 호스트가 빈 입력을 소비하는 일도 없다.
        private void Await(Func<bool> ready)
        {
            long start = Stopwatch.GetTimestamp();
            while (!ready())
            {
                guest.Poll(0);
                host.Poll(0);
                if (guest.State == RoomState.Menu || host.State == RoomState.Menu ||
                    Stopwatch.GetTimestamp() - start > 4 * Stopwatch.Frequency)
                    Assert.Fail($"TCP 대기 실패. 방장 {host.State} {host.SnapshotTick} {host.Message} {host.BuildMessage}, " +
                        $"참가자 {guest.State} {guest.SnapshotTick} {guest.Message} {guest.BuildMessage}");
                Thread.Yield();
            }
        }

        private void Open(CourseLayout track, int rounds)
        {
            // 에디터에서 열어 둔 Sky Factory 원본과 겹치지 않게 코스를 통째로 옮긴다.
            for (int i = 0; i < track.Tiles.Count; ++i)
            {
                var tile = track.Tiles[i];
                tile.X += TrackX;
                track.Tiles[i] = tile;
            }
            host = new RoomSession();
            guest = new RoomSession();
            // 주입하는 전송 계층은 로컬 TCP다. 외부 서비스나 실제 초대 코드는 쓰지 않는다.
            var listener = LoopbackTransport.Listen(0);
            listener.Received += (_, packet) => { if (packet[0] == (byte)Packet.Input) ++receivedInputs; };
            host.OpenOnline(listener, true, "LOCAL", "가람", 0);
            guest.OpenOnline(LoopbackTransport.Connect(host.Port), false, "LOCAL", "하늘", 1);
            Await(() => guest.State == RoomState.Lobby);
            var options = MatchOptions.Default;
            options.Rounds = rounds;
            Assert.That(host.SetOptions(options), Is.True);
            Assert.That(host.SelectCourse(track, out var reason), Is.True, reason);
            Await(() => guest.RaceId == host.RaceId);
            Assert.That(guest.Layout.Tiles, Is.EqualTo(track.Tiles));
            Assert.That(guest.Options, Is.EqualTo(options));
            stage = new GameObject("TcpCourseMatch");
            course = Spawn<RaceCourse>("Environment/SkyFactory");
            terrain = new CourseTerrain(course);
            terrain.Apply(guest.Layout);
            guest.ToggleReady();
            Await(() => host.CanStart);
            host.StartMatch();
        }

        [TearDown]
        public void Close()
        {
            guest?.Dispose();
            host?.Dispose();
            terrain?.Dispose();
            if (!stage) return;
            stage.SetActive(false);
            Object.Destroy(stage);
        }

        [TestCase(CourseRoutes.StraightName)]
        [TestCase(CourseRoutes.ClimbName)]
        [TestCase(CourseRoutes.DescentName)]
        [TestCase(CourseRoutes.TowerName)]
        public void BothDriversFinishOverTcpAndRematchWithFreshCoins(string name)
        {
            var track = name switch
            {
                CourseRoutes.ClimbName => CourseRoutes.Climb(),
                CourseRoutes.DescentName => CourseRoutes.Descent(),
                CourseRoutes.TowerName => CourseRoutes.Tower(),
                _ => CourseRoutes.Straight()
            };
            bool tower = name == CourseRoutes.TowerName;
            Open(track, name == CourseRoutes.StraightName ? MatchOptions.Default.Rounds : 1);
            var owner = Spawn<PlayerMotor>("Characters/WhoPutThatThereRunner");
            var visitor = Spawn<PlayerMotor>("Characters/WhoPutThatThereRunner");
            for (int round = 1; round <= host.Options.Rounds; ++round)
            {
                WaitForShop(round);
                if (!tower) InstallTraps(round);
                host.SkipBuild();
                guest.SkipBuild();
                Await(() => guest.State == RoomState.Countdown);
                using (var server = new NetworkRace(host, course, owner))
                using (var client = new NetworkRace(guest, course, visitor))
                {
                    Physics.SyncTransforms();
                    host.Poll(RoomSession.CountdownDuration);
                    Await(() => guest.State == RoomState.Racing);
                    RunCourse(server, client, tower);
                }

                Await(() => guest.State == RoomState.RoundResult);
                int hit = tower ? 0 : host.Scores.Hit;
                foreach (var room in new[] { host, guest })
                {
                    Assert.That(room.Players[0].Breakdown.Hit, Is.EqualTo(hit));
                    Assert.That(room.Players[1].Breakdown.Hit, Is.EqualTo(hit));
                    Assert.That(room.Players[0].Score, Is.EqualTo((host.Scores.First + hit) * round));
                    Assert.That(room.Players[1].Score, Is.EqualTo((host.Scores.Second + hit) * round));
                    Assert.That(room.Standings, Is.EqualTo(new[] { 0, 1 }));
                }
                host.Poll(RoomSession.ResultsDuration + .001);
            }

            Await(() => guest.State == RoomState.FinalResult);
            host.Rematch();
            WaitForShop(1);
            foreach (var room in new[] { host, guest })
            {
                Assert.That(room.Devices, Is.Empty);
                Assert.That(room.SnapshotTick, Is.Zero);
                for (int slot = 0; slot < 2; ++slot)
                {
                    Assert.That(room.Players[slot].Score, Is.Zero);
                    Assert.That(room.Players[slot].CheckpointIndex, Is.EqualTo(-1));
                }
            }
        }

        private void WaitForShop(int round)
        {
            Await(() => guest.State == RoomState.Building && guest.Players[1].Cards.Length == DeviceSpec.Count);
            Assert.That(guest.Round, Is.EqualTo(round));
            Assert.That(guest.Players[1].Credits, Is.EqualTo(host.Options.Credits));
            Assert.That(host.Players[0].Credits, Is.EqualTo(host.Options.Credits));
        }

        private void InstallTraps(int round)
        {
            if (round == 1)
            {
                // 방장(-1)은 끈끈이를 밟고, 참가자(+1)는 첫 체크포인트 뒤 용암에 빠진 뒤 중앙에서 재출발한다.
                host.Place(DeviceKind.Lava, TrackX + 1.5f, 46, 0, 0, 0);
                guest.Place(DeviceKind.StickyFloor, TrackX - 1.5f, 18, 0, 0, 0);
                Await(() => !guest.BuildPending);
                Assert.That(host.BuildMessage, Is.Empty);
                Assert.That(guest.BuildMessage, Is.Empty);
                foreach (var room in new[] { host, guest })
                {
                    Assert.That(room.Players[0].Credits, Is.EqualTo(room.Options.Credits - RoomSession.DeviceCost(DeviceKind.Lava)));
                    Assert.That(room.Players[1].Credits, Is.EqualTo(room.Options.Credits - RoomSession.DeviceCost(DeviceKind.StickyFloor)));
                }
            }
            Assert.That(host.Devices.Count, Is.EqualTo(2));
            Assert.That(guest.Devices, Is.EqualTo(host.Devices));
            Assert.That(guest.Devices[0].Owner, Is.Zero);
            Assert.That(guest.Devices[1].Owner, Is.EqualTo(1));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void TwoDriversFinishACurveIslandAndSpiralOverTcpWithoutRespawning(bool tuned)
        {
            var map = CourseLayout.Empty();
            map.Tiles[1] = CourseTile.At(TileKind.Finish, 0, 56, 6);
            map.Tiles.Add(CourseTile.At(TileKind.Curve, 0, 16));
            map.Tiles.Add(CourseTile.At(TileKind.RoundIsland, 0, 28));
            map.Tiles.Add(CourseTile.At(TileKind.Spiral, 5, 40));
            if (tuned)
            {
                map.Tiles[1] = CourseTile.At(TileKind.Finish, 0, 72, 11);
                map.Tiles[2] = CourseTile.At(TileKind.Curve, 0, 20).Shaped(14, 24, -5, 3);
                map.Tiles[3] = CourseTile.At(TileKind.RoundIsland, 0, 38, 3).Shaped(14, 12, 4, 0);
                map.Tiles[4] = CourseTile.At(TileKind.Spiral, 7, 54, 3).Shaped(22, 20, 7, 8);
            }
            Open(map, 1);
            WaitForShop(1);
            host.SkipBuild();
            guest.SkipBuild();
            Await(() => guest.State == RoomState.Countdown);
            using var server = new NetworkRace(host, course, Spawn<PlayerMotor>("Characters/WhoPutThatThereRunner"));
            using var client = new NetworkRace(guest, course, Spawn<PlayerMotor>("Characters/WhoPutThatThereRunner"));
            Physics.SyncTransforms();
            host.Poll(RoomSession.CountdownDuration);
            Await(() => guest.State == RoomState.Racing);
            var turns = new[] { new TrackDriver(host.Layout.Tiles[2]), new TrackDriver(guest.Layout.Tiles[2]) };
            var climbs = new[] { new TrackDriver(host.Layout.Tiles[4]), new TrackDriver(guest.Layout.Tiles[4]) };
            PlayerCommand Move(int slot, Vector3 feet)
            {
                if (!turns[slot].Finished) return turns[slot].Next(feet);
                if (!climbs[slot].Finished) return climbs[slot].Next(feet);
                return new PlayerCommand(Vector3.forward, true, false, false);
            }
            receivedInputs = 0;
            for (int tick = 1; tick <= 30 * RoomSession.TickRate && host.FinishCount < 2; ++tick)
            {
                guest.Poll(NetworkRace.Step);
                host.Poll(NetworkRace.Step);
                bool driving = !guest.Players[1].Done;
                client.Simulate(Move(1, client.Runner(1).transform.position), false);
                // 먼저 완주한 게스트는 관전 상태라 추가 입력을 송신하지 않는다.
                if (driving) Await(() => receivedInputs == tick);
                server.Simulate(Move(0, server.Runner(0).transform.position), false);
                if (host.SnapshotTick != tick) continue;
                Await(() => guest.SnapshotTick == tick);
                client.Synchronize();
                client.Interpolate(NetworkRace.Step);
            }
            Assert.AreEqual(2, host.FinishCount, $"{server.Runner(0).transform.position}, {server.Runner(1).transform.position}");
            Await(() => guest.State == RoomState.RoundResult);
            for (int i = 0; i < 2; ++i)
            {
                Assert.IsTrue(turns[i].Finished && climbs[i].Finished);
                Assert.That(server.Runner(i).transform.position.y, Is.EqualTo(tuned ? 11 : 6).Within(.3f));
                Assert.AreEqual(0, guest.Players[i].Falls);
                Assert.AreEqual(host.Players[i].FinishPlace, guest.Players[i].FinishPlace);
                Assert.IsTrue(course.ContainsGoal(server.Runner(i).Center));
            }
        }

        private void RunCourse(NetworkRace server, NetworkRace client, bool tower)
        {
            receivedInputs = 0;
            var leader = new Driver(server.Runner(0), host.Layout, tower, true);
            var follower = new Driver(client.Runner(1), guest.Layout, tower, !tower);
            int first = 0, snaps = 0;
            client.LocalRespawned += () => ++snaps;
            for (int tick = 1; tick <= (tower ? 220 : 30) * RoomSession.TickRate; ++tick)
            {
                guest.Poll(NetworkRace.Step);
                host.Poll(NetworkRace.Step);
                client.Simulate(follower.Input(), false);
                Await(() => receivedInputs == tick);
                server.Simulate(leader.Input(), false);
                if (host.SnapshotTick != tick) continue;
                Await(() => guest.SnapshotTick == tick);
                var remote = client.Runner(0).transform;
                var previous = remote.position;
                int previousSnaps = snaps;
                client.Synchronize();
                client.Interpolate(NetworkRace.Step);
                var target = server.Runner(0).transform.position;
                Assert.That(Vector3.Distance(remote.position, (previous + target) * .5f), Is.LessThan(.002f));
                client.Interpolate(NetworkRace.Step);
                Assert.That(Vector3.Distance(remote.position, target), Is.LessThan(.002f));
                Assert.That(guest.Players[1].Acknowledged, Is.EqualTo(tick));
                if (snaps != previousSnaps)
                {
                    Assert.That(guest.Players[1].ProtectedUntil, Is.EqualTo(tick + RoomSession.RecoveryTicks));
                    Assert.That(guest.Players[1].CheckpointIndex, Is.GreaterThanOrEqualTo(0));
                    var gate = guest.Layout.Tiles[guest.Players[1].CheckpointIndex];
                    Assert.That(gate.Z, Is.EqualTo(32));
                    Assert.That(Vector3.Distance(client.Runner(1).transform.position,
                        new Vector3(gate.X, gate.Height + .12f, gate.Z)), Is.LessThan(.01f));
                }
                if (host.FinishCount == 1 && first == 0)
                {
                    first = tick;
                    Assert.That(host.SpectatorTarget(-1, 0), Is.EqualTo(1));
                    Assert.That(guest.Remaining, Is.EqualTo(tower ? 180 : 90).Within(.01));
                }
                if (host.FinishCount < 2) continue;

                Assert.That(first, Is.GreaterThan(0));
                Assert.That(guest.FinishCount, Is.EqualTo(2));
                Assert.That(guest.Players[0].Falls, Is.Zero);
                Assert.That(guest.Players[1].Falls, Is.EqualTo(tower ? 0 : 1));
                Assert.That(snaps, Is.EqualTo(guest.Players[1].Falls));
                int finalGate = guest.Layout.Tiles.FindLastIndex(t => t.Kind == TileKind.Checkpoint);
                for (int slot = 0; slot < 2; ++slot)
                {
                    Assert.That(guest.Players[slot].CheckpointIndex, Is.EqualTo(finalGate));
                    Assert.That(course.ContainsGoal(server.Runner(slot).Center), Is.True);
                }
                Assert.That(leader.CrossedGap && follower.CrossedGap, Is.EqualTo(!tower));
                Debug.Log($"WPTT TCP | {host.Layout.Name} {host.Round}라운드 | 30Hz 입력 주행 " +
                    $"방장 {first * NetworkRace.Step:F2}초, 참가자 {tick * NetworkRace.Step:F2}초, 복귀 {snaps}회");
                return;
            }
            Assert.Fail($"완주 시간 초과. 방장 {server.Runner(0).transform.position}, 참가자 {client.Runner(1).transform.position}");
        }

        private sealed class Driver
        {
            private readonly PlayerMotor motor;
            private readonly CourseTile[] corners;
            private readonly bool sprint;
            private int turn;
            private bool jumped;
            public bool CrossedGap { get; private set; }

            public Driver(PlayerMotor runner, CourseLayout map, bool tower, bool sprint)
            {
                motor = runner;
                this.sprint = sprint;
                if (tower)
                {
                    var turns = map.Tiles.FindAll(t => t.Kind == TileKind.Deck);
                    turns.Add(map.Tiles.Find(t => t.Kind == TileKind.Finish));
                    corners = turns.ToArray();
                }
            }

            public PlayerCommand Input()
            {
                var p = motor.transform.position;
                if (corners == null)
                {
                    bool jump = !jumped && p.z >= 47;
                    jumped |= jump;
                    if (jumped && p.z > 50 && p.z < 51 && !motor.IsGrounded) CrossedGap = true;
                    return new PlayerCommand(Vector3.forward, sprint, jump, false);
                }
                while (true)
                {
                    var tile = corners[turn];
                    var delta = new Vector3(tile.X - p.x, 0, tile.Z - p.z);
                    if (delta.sqrMagnitude >= .8f || turn == corners.Length - 1)
                        return new PlayerCommand(delta.normalized, sprint, false, false);
                    ++turn;
                }
            }
        }
    }
}
#endif
