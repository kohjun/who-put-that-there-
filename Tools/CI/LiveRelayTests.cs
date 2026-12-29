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
                    Debug.Log($"WPTT Relay 주행 | {round}라운드 | 완주 {r.First:F2}초 {r.Last:F2}초 | 복귀 {r.Respawns}회 | " +
                        $"확인 {t.Samples}건 평균 {t.AverageMs}ms | 최대 수신 간격 {t.MaxGapMs}ms | 최대 보정 {t.MaxCorrectionCm}cm | 즉시 표시 {t.MaxVisualStepCm}cm");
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
