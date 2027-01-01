#if UNITY_EDITOR
using System;
using System.Collections;
using Stopwatch = System.Diagnostics.Stopwatch;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using NUnit.Framework;
using UnityEngine.TestTools;

namespace WhoPutThatThere.Tests
{
    // 수동으로 요청한 일회성 CI 에디터에만 추가한다. XML, 로그에 초대 코드나 계정 정보를 쓰지 않는다.
    public sealed class LiveRelayTests
    {
        private static RoomSession Room()
        {
            var room = new RoomSession();
            var map = new BuildField();
            map.AddDeck(-20, 14, 9, 99, 0);
            var specs = new DeviceSpec[DeviceSpec.Count];
            for (int i = 0; i < specs.Length; ++i) specs[i] = DeviceSpec.Default((DeviceKind)i);
            room.ConfigureBuild(map, specs);
            return room;
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator TwoProfilesCompleteRelayMatch() => Play(false);

        [UnityTest, Timeout(260000)]
        public IEnumerator DriveRelayWithDelayAndLoss() => Play(true);

        private const int Offset = -128;
        private GameObject stage;
        private CourseTerrain terrain;
        private bool previousLag;

        [SetUp]
        public void SaveSettings() => previousLag = LocalPair.SimulateRelayLag;

        [TearDown]
        public void Cleanup()
        {
            LocalPair.SimulateRelayLag = previousLag;
            terrain?.Dispose();
            terrain = null;
            if (stage) Object.Destroy(stage);
        }

        private T Spawn<T>(string path) where T : Component
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/" + path + ".prefab");
            var runner = Object.Instantiate(prefab, stage.transform, false);
            if (runner.TryGetComponent<LocalPlayerInput>(out var keys)) keys.enabled = false;
            return runner.GetComponent<T>();
        }

        private static PlayerCommand Forward(PlayerMotor motor)
        {
            float z = motor.transform.position.z;
            return new PlayerCommand(Vector3.forward, true, motor.IsGrounded && z >= 46.8f && z < 50, false);
        }

        // 같은 에디터의 세 계정이 각각 별도 Relay 연결을 연다. 각 주자의 출발 위치만 지붕 위로 맞춘다.
        [UnityTest, Timeout(240000)]
        public IEnumerator ThreeProfilesRideSkyrail()
        {
            LocalPair.SimulateRelayLag = false;
            using var host = Room();
            using var blue = Room();
            using var rose = Room();
            var sessions = new[] { host, blue, rose };
            var watch = Stopwatch.StartNew();
            double last = 0;
            IEnumerator Until(string label, Func<bool> done, Action<float> step = null)
            {
                double end = watch.Elapsed.TotalSeconds + 50;
                while (!done())
                {
                    double now = watch.Elapsed.TotalSeconds;
                    if (now > end) Assert.Fail($"{label} 초과 {host.State}/{blue.State}/{rose.State}");
                    float delta = (float)(now - last);
                    last = now;
                    foreach (var room in sessions) room.Poll(delta);
                    step?.Invoke(delta);
                    yield return null;
                }
            }

            IEnumerator Login(int index)
            {
                var room = sessions[index];
                bool create = index == 0;
                var login = room.ConnectOnlineAsync(create, "Rail" + index, index, async (token, report) =>
                {
                    var link = await RelayRoomTransport.OpenAsync(create, create ? null : host.JoinCode,
                        token, report, create ? null : "wptt-rail-" + index);
                    return (link, link.JoinCode);
                });
                yield return Until("인증", () => login.IsCompleted);
                Assert.That(room.IsOnline, Is.True, room.Message);
                yield return Until("입장", () => room.State == RoomState.Lobby && host.Count == index + 1);
            }

            yield return Login(0);
            yield return Login(1);
            var map = KineticCourses.Create(1);
            // 이전 활성 씬에 남은 지형과 겹치지 않게 타일, 장치와 출구를 같은 만큼 옮긴다.
            for (int i = 0; i < map.Tiles.Count; i++)
            {
                var tile = map.Tiles[i];
                tile.X += Offset;
                map.Tiles[i] = tile;
            }
            for (int i = 0; i < map.Devices.Count; i++)
            {
                var device = map.Devices[i];
                device.Position.X += Offset;
                if (device.Kind == DeviceKind.TeleportPortal) device.Exit.X += Offset;
                map.Devices[i] = device;
            }
            Assert.That(host.SelectCourse(map, out var reason), Is.True, reason);
            yield return Login(2);
            yield return Until("늦은 참가", () => blue.Count == 3 && rose.Count == 3 &&
                blue.RaceId == host.RaceId && rose.RaceId == host.RaceId);
            foreach (var room in sessions)
                CollectionAssert.AreEqual(CourseCodec.Encode(map), CourseCodec.Encode(room.Layout));
            blue.ToggleReady();
            rose.ToggleReady();
            yield return Until("준비", () => host.CanStart);
            host.StartMatch();
            yield return Until("설치", () => blue.State == RoomState.Building && rose.State == RoomState.Building &&
                blue.Players[blue.LocalSlot].Cards.Length == DeviceSpec.Count &&
                rose.Players[rose.LocalSlot].Cards.Length == DeviceSpec.Count);
            blue.Place(DeviceKind.IceFloor, Offset - 2, 4, 0, 0, 0);
            rose.Place(DeviceKind.IceFloor, Offset + 4, 4, 0, 0, 0);
            int total = map.Devices.Count + 2;
            yield return Until("동시 승인", () => host.Devices.Count == total && blue.Devices.Count == total &&
                rose.Devices.Count == total && !blue.BuildPending && !rose.BuildPending);
            foreach (var room in sessions)
            {
                CollectionAssert.AreEqual(host.Devices, room.Devices);
                room.SkipBuild();
            }
            yield return Until("열차 출발", () => host.State == RoomState.Racing &&
                blue.State == RoomState.Racing && rose.State == RoomState.Racing);

            stage = new GameObject("RelaySkyrail");
            var course = Spawn<RaceCourse>("Environment/SkyFactory");
            terrain = new CourseTerrain(course);
            terrain.Apply(host.Layout);
            using var server = new NetworkRace(host, course, Spawn<PlayerMotor>("Characters/WhoPutThatThereRunner"));
            using var a = new NetworkRace(blue, course, Spawn<PlayerMotor>("Characters/WhoPutThatThereRunner"));
            using var b = new NetworkRace(rose, course, Spawn<PlayerMotor>("Characters/WhoPutThatThereRunner"));
            foreach (var room in sessions)
                server.Runner(room.LocalSlot).Respawn(new Vector3(Offset + 2 * (room.LocalSlot - 1), .04f, 17), Quaternion.identity);
            Physics.SyncTransforms();
            const int endTick = KineticMotion.TrainPeriod / 2;
            float elapsed = 0;
            int tick = 0, target = endTick;
            void Frame(float delta)
            {
                Assert.That(host.Count, Is.EqualTo(3));
                a.Synchronize();
                b.Synchronize();
                elapsed += Mathf.Min(delta, .2f);
                while (elapsed >= NetworkRace.Step && tick < target)
                {
                    a.Simulate(default, false);
                    b.Simulate(default, false);
                    server.Simulate(default, false);
                    tick++;
                    elapsed -= NetworkRace.Step;
                }
                a.Interpolate(delta);
                b.Interpolate(delta);
            }
            yield return Until("열차 도착", () => tick == endTick &&
                blue.SnapshotTick == endTick && rose.SnapshotTick == endTick, Frame);
            foreach (var peer in new[] { blue, rose })
            {
                Assert.That(peer.Timing.Samples, Is.Positive);
                Assert.That(peer.Players[peer.LocalSlot].Acknowledged, Is.GreaterThan(30));
                for (int i = 0; i < 3; i++)
                {
                    var pose = peer.Players[i].Pose;
                    Assert.That(pose.Grounded, Is.True);
                    Assert.That(pose.Position.Z, Is.EqualTo(45).Within(.3f));
                    Assert.That(pose.Position.Z, Is.EqualTo(server.Runner(i).transform.position.z).Within(.04f));
                }
            }
            Debug.Log($"WPTT Relay 열차 | 3명 28m | 확인 {blue.Timing.Samples}/{rose.Timing.Samples}건 | 평균 {blue.Timing.AverageMs}/{rose.Timing.AverageMs}ms");
            // 열차 시험 후 한 명이 출발대의 마스코트 발판을 밟는다.
            // 두 클라이언트가 같은 발동 틱을 받는지 실제 Relay를 거쳐 확인한다.
            var pad = CheerPad.Center(course.Spawn);
            server.Runner(blue.LocalSlot).Respawn(pad + Vector3.up * .05f, course.Spawn.rotation);
            for (int i = 0; i < 10; ++i) server.Simulate(default, false);
            Assert.Greater(host.CheerTick, endTick);
            yield return Until("응원 발판", () => blue.SnapshotTick == endTick + 10 && rose.SnapshotTick == endTick + 10);
            Assert.AreEqual(host.CheerTick, blue.CheerTick);
            Assert.AreEqual(host.CheerTick, rose.CheerTick);
            Assert.AreEqual(LandmarkPower.Depart, host.Power);
            int peak = host.CheerTick + CheerClock.Duration / 2;
            float position = new KineticMotion(KineticKind.Train, 0, peak, host.MachineClock).Travel;
            Assert.That(Mathf.Abs(position - new KineticMotion(KineticKind.Train, 0, peak).Travel), Is.GreaterThan(1));
            foreach (var peer in new[] { blue, rose })
            {
                Assert.AreEqual(host.Power, peer.Power);
                Assert.AreEqual(position, new KineticMotion(KineticKind.Train, 0, peak, peer.MachineClock).Travel);
            }
            // 앞에서 계산한 시각까지 실제로 두 주자를 더 태운다. 호스트 위치와 두 참가자의
            // 수신 자세, 남은 입력을 재예측한 탑승자 자신의 캡슐을 각자의 틱에서 대조한다.
            tick = endTick + 10;
            elapsed = 0;
            target = peak + (RoomSession.SnapshotInterval - peak % RoomSession.SnapshotInterval) % RoomSession.SnapshotInterval;
            yield return Until("응원 중 열차 탑승", () => tick == target &&
                blue.SnapshotTick == target && rose.SnapshotTick == target, Frame);
            float expected = 31 + new KineticMotion(KineticKind.Train, 0, target, host.MachineClock).Travel;
            foreach (int slot in new[] { host.LocalSlot, rose.LocalSlot })
            {
                Assert.That(server.Runner(slot).transform.position.z, Is.EqualTo(expected).Within(.3f));
                foreach (var peer in new[] { blue, rose })
                {
                    Assert.IsTrue(peer.Players[slot].Pose.Grounded);
                    Assert.That(peer.Players[slot].Pose.Position.Z, Is.EqualTo(expected).Within(.3f));
                }
            }
            float predicted = 31 + new KineticMotion(KineticKind.Train, 0, b.DeviceTick, rose.MachineClock).Travel;
            Assert.That(b.Runner(rose.LocalSlot).transform.position.z, Is.EqualTo(predicted).Within(.3f));
            rose.Leave();
            yield return Until("중도 퇴장", () => host.Count == 2 && blue.Count == 2);
            Assert.That(host.State, Is.EqualTo(RoomState.Racing));
            host.ReturnToLobby();
            yield return Until("복귀", () => blue.State == RoomState.Lobby);
        }

        private IEnumerator Play(bool lag)
        {
            // 지연 주행도 실제 DTLS 할당을 사용한다. 시뮬레이터는 두 드라이버의 송신 쪽에만 설정한다.
            LocalPair.SimulateRelayLag = lag;
            using var host = Room();
            using var guest = Room();
            var timer = Stopwatch.StartNew();
            double last = 0;
            IEnumerator Until(string label, Func<bool> done, double seconds = 15, Action<float> frame = null)
            {
                double end = timer.Elapsed.TotalSeconds + seconds;
                while (!done())
                {
                    double now = timer.Elapsed.TotalSeconds;
                    if (now > end)
                        Assert.Fail($"{label} 시간 초과, 방장 {host.State}, 참가자 {guest.State}");
                    host.Poll(now - last);
                    guest.Poll(now - last);
                    frame?.Invoke((float)(now - last));
                    last = now;
                    yield return null;
                }
            }

            var create = host.ConnectOnlineAsync(true, "Host", 0, async (token, progress) =>
            {
                var link = await RelayRoomTransport.OpenAsync(true, null, token, progress);
                return (link, link.JoinCode);
            });
            yield return Until("방 개설", () => create.IsCompleted, 50);
            Assert.That(host.IsOnline && host.IsHost, Is.True, "방 개설 " + host.Message);
            var join = guest.ConnectOnlineAsync(false, "Guest", 1, async (token, progress) =>
            {
                var link = await RelayRoomTransport.OpenAsync(false, host.JoinCode, token, progress, lag ? "wptt-lag-guest" : "wptt-ci-guest");
                return (link, link.JoinCode);
            });
            yield return Until("참가자 인증", () => join.IsCompleted, 50);
            Assert.That(guest.IsOnline, Is.True, "참가 " + guest.Message);
            yield return Until("대기실", () => host.Count == 2 && guest.State == RoomState.Lobby);
            LocalPair.SimulateRelayLag = previousLag;
            RaceCourse course = null;
            PlayerMotor owner = null, visitor = null;
            if (lag)
            {
                var layout = CourseRoutes.Straight();
                for (int i = 0; i < layout.Tiles.Count; i++)
                {
                    var tile = layout.Tiles[i];
                    tile.X += Offset;
                    layout.Tiles[i] = tile;
                }
                Assert.That(host.SelectCourse(layout, out var reason), Is.True, reason);
                yield return Until("맵 전송", () => guest.RaceId == host.RaceId);
                Assert.That(guest.Layout.Tiles, Is.EqualTo(layout.Tiles));
                stage = new GameObject("RelayCourse");
                course = Spawn<RaceCourse>("Environment/SkyFactory");
                terrain = new CourseTerrain(course);
                terrain.Apply(guest.Layout);
                owner = Spawn<PlayerMotor>("Characters/WhoPutThatThereRunner");
                visitor = Spawn<PlayerMotor>("Characters/WhoPutThatThereRunner");
            }
            guest.ToggleReady();
            yield return Until("준비", () => host.CanStart);
            host.StartMatch();
            for (int round = 1; round <= 3; ++round)
            {
                yield return Until("설치", () => guest.Round == round && guest.State == RoomState.Building &&
                    guest.Players[1].Cards.Length == DeviceSpec.Count);
                if (lag)
                {
                    if (round == 1)
                    {
                        host.Place(DeviceKind.Lava, Offset + 1.5f, 46, 0, 0, 0);
                        guest.Place(DeviceKind.StickyFloor, Offset - 1.5f, 18, 0, 0, 0);
                        yield return Until("함정 승인", () => !guest.BuildPending && guest.Devices.Count == 2);
                    }
                    Assert.That(guest.Devices, Is.EqualTo(host.Devices));
                    host.SkipBuild();
                    guest.SkipBuild();
                    yield return Until("카운트다운", () => guest.State == RoomState.Countdown);
                    using var server = new NetworkRace(host, course, owner);
                    using var client = new NetworkRace(guest, course, visitor);
                    Physics.SyncTransforms();
                    float accumulated = 0;
                    void Frame(float delta)
                    {
                        Assert.That(host.Count, Is.EqualTo(2));
                        Assert.That(guest.IsOnline, Is.True);
                        if (host.State != RoomState.Racing && guest.State != RoomState.Racing) return;
                        if (guest.State == RoomState.Racing) client.Synchronize();
                        accumulated += Mathf.Min(.2f, delta);
                        while (accumulated >= NetworkRace.Step)
                        {
                            server.Simulate(Forward(owner), false);
                            client.Simulate(Forward(visitor), false);
                            accumulated -= NetworkRace.Step;
                        }
                        client.Interpolate(delta);
                    }
                    // 대기 시간을 압축하지 않고 입력 응답을 기다리지도 않는다. 양쪽 모두 30Hz로 계속 진행한다.
                    yield return Until("지연 주행", () => guest.State == RoomState.RoundResult, 45, Frame);
                    var r = host.Report.Rounds[round - 1];
                    Assert.That(r.Finishes, Is.EqualTo(2));
                    Assert.That(r.Respawns, Is.GreaterThanOrEqualTo(1));
                    Assert.That(r.Hits, Is.EqualTo(2));
                    Assert.That(guest.Players[1].Acknowledged, Is.GreaterThan(200));
                    Assert.That(guest.Timing.Samples, Is.GreaterThan(30));
                    for (int slot = 0; slot < 2; ++slot)
                    {
                        Assert.That(guest.Players[slot].Score, Is.EqualTo(host.Players[slot].Score).And.Positive);
                        Assert.That(guest.Players[slot].FinishPlace, Is.EqualTo(host.Players[slot].FinishPlace).And.Positive);
                    }
                    var t = guest.Timing;
                    Assert.Greater(t.Corrections, 0);
                    Assert.Greater(t.PeakTicks, 0);
                    Assert.GreaterOrEqual(t.PeakAdvance, 0);
                    Assert.That(t.PeakPending, Is.InRange(0, RoomSession.TickRate));
                    Assert.LessOrEqual(t.MedianCorrectionCm, t.P95CorrectionCm);
                    Assert.LessOrEqual(t.P95CorrectionCm, t.MaxCorrectionCm);
                    string Bin(int cm) => cm >= RoomTiming.CorrectionOverflowCm ? cm + "+" : cm.ToString();
                    Debug.Log($"WPTT Relay 주행 | {round}라운드 | 완주 {r.First:F2}초 {r.Last:F2}초 | 복귀 {r.Respawns}회 | " +
                        $"확인 {t.Samples}건 평균 {t.AverageMs}ms | 최대 수신 간격 {t.MaxGapMs}ms | 최대 보정 {t.MaxCorrectionCm}cm | 즉시 표시 {t.MaxVisualStepCm}cm | " +
                        $"보정 {t.Corrections}건 P50 {Bin(t.MedianCorrectionCm)}cm P95 {Bin(t.P95CorrectionCm)}cm 중복 조정 {t.AdjustedSnapshots}회 | " +
                        $"최대 시점 간격 {t.PeakTicks}틱 확인 증가 {t.PeakAdvance}건 대기 {t.PeakPending}건 높이 {t.PeakVerticalCm}cm | " +
                        $"화면 최대 시점 보정 {t.VisualPeakDistanceCm}cm 수직 이동 {t.VisualPeakHeightCm}cm");
                    continue;
                }
                guest.Place(DeviceKind.JumpPad, 0, 10 + 10 * round, 0, 0, 0);
                yield return Until("설치 동기화", () => guest.Devices.Count == round && !guest.BuildPending);
                Assert.That(host.Devices[round - 1].Owner, Is.EqualTo(guest.LocalSlot));
                host.SkipBuild();
                guest.SkipBuild();
                yield return Until("카운트다운", () => guest.State == RoomState.Countdown);
                yield return Until("출발", () => guest.State == RoomState.Racing);
                // 실제 Relay로 입력과 권위 스냅샷을 왕복한다. 캐릭터 주행은 별도 물리 테스트가 담당한다.
                var remote = host.Players[guest.LocalSlot];
                for (int seq = 1; seq <= 8; ++seq)
                {
                    guest.Submit(new MoveInput(seq, 0, 1, MoveButtons.Jump));
                    yield return Until("점프 수신", () => remote.Consume().Buttons == MoveButtons.Jump);
                    var pose = new RunnerPose { Position = new System.Numerics.Vector3(1, 2, seq) };
                    host.SetResult(guest.LocalSlot, pose, false, false, false, seq * 2);
                    host.Publish(seq * 2);
                    yield return Until("자세 응답", () => guest.Players[guest.LocalSlot].Acknowledged == seq);
                    Assert.That(guest.Players[guest.LocalSlot].Pose.Position.Z, Is.EqualTo(seq));
                }
                Assert.That(guest.Timing.Samples, Is.EqualTo(8));
                UnityEngine.Debug.Log($"WPTT Relay | {round}라운드 | 입력 확인 평균 {guest.Timing.AverageMs}ms | 최대 수신 간격 {guest.Timing.MaxGapMs}ms");
                host.SetResult(1, remote.Pose, false, false, true);
                host.SetResult(0, default, false, false, true);
                host.Publish(18);
                yield return Until("정산", () => guest.State == RoomState.RoundResult);
                Assert.That(guest.Players[1].Score, Is.EqualTo(host.Players[1].Score).And.Positive);
            }
            yield return Until("결과", () => guest.State == RoomState.FinalResult);
            host.Rematch();
            yield return Until("재경기", () => guest.State == RoomState.Building && guest.Round == 1);
            Assert.That(guest.Devices, Is.Empty);
            Assert.That(guest.Players[1].Score, Is.Zero);
            guest.Leave();
            yield return Until("퇴장", () => host.Count == 1 && host.State == RoomState.Lobby);
        }
    }
}
#endif
