#if UNITY_EDITOR
using System;
using System.Diagnostics;
using System.Threading;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace WhoPutThatThere.Tests
{
    public sealed class KineticRaceTests
    {
        private GameObject stage;
        private RaceCourse course;
        private CourseTerrain terrain;
        private const int Offset = -128;
        private T Spawn<T>(string path) where T : Component
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/" + path + ".prefab");
            return Object.Instantiate(prefab, stage.transform, false).GetComponent<T>();
        }
        private PlayerMotor Runner() => Spawn<PlayerMotor>("Characters/WhoPutThatThereRunner");

        [SetUp]
        public void Begin()
        {
            stage = new GameObject("KineticRaceTests");
            course = Spawn<RaceCourse>("Environment/SkyFactory");
            terrain = new CourseTerrain(course);
        }

        [TearDown]
        public void End()
        {
            terrain.Dispose();
            stage.SetActive(false);
            Object.Destroy(stage);
        }

        // 기존 테스트 씬의 프리팹과 겹치지 않게 코스와 사전 장치를 함께 옮긴다.
        private CourseLayout Layout(int index)
        {
            var map = KineticCourses.Create(index);
            for (int i = 0; i < map.Tiles.Count; i++)
            {
                var t = map.Tiles[i];
                t.X += Offset;
                map.Tiles[i] = t;
            }
            for (int i = 0; i < map.Devices.Count; i++)
            {
                var d = map.Devices[i];
                d.Position.X += Offset;
                map.Devices[i] = d;
            }
            terrain.Apply(map);
            Physics.SyncTransforms();
            return map;
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void FromSpawnToFinishWithLivePlatforms(int index)
        {
            using var lab = new RoomSession();
            Assert.That(lab.StartLab(Layout(index), out var reason), Is.True, reason);
            lab.SetLabPlaying(true);
            var motor = Runner();
            using var race = new NetworkRace(lab, course, motor);
            var bot = new KineticPilot(race, Offset * Vector3.right);
            int steps = 0;
            foreach (var command in bot.Route(index))
            {
                race.Simulate(command, false);
                if (lab.Players[0].Done) break;
                if (++steps > 4200 || motor.transform.position.y < -1 || lab.Players[0].Respawns > 0)
                    Assert.Fail($"{lab.Layout.Name} tick {bot.Tick} at {motor.transform.position - Offset * Vector3.right}");
            }
            Assert.That(lab.Players[0].FinishPlace, Is.EqualTo(1), $"{index} at {motor.transform.position}, tick {bot.Tick}");
        }

        [TestCase(0, 0, 12, 120, 12, 24)]
        [TestCase(1, 0, 17, 150, 0, 45)]
        public void StandingRiderFollowsLocalContactAndCanJump(int index, int x, int z, int end, int toX, int toZ)
        {
            Layout(index);
            var runner = Runner();
            runner.Respawn(new Vector3(Offset + x, .05f, z), Quaternion.identity);
            for (int j = 0; j < 8; ++j) runner.Simulate(default, NetworkRace.Step);
            for (int i = 1; i <= end; i++)
            {
                terrain.MoveSurfaces(i);
                Physics.SyncTransforms();
                runner.Simulate(default, NetworkRace.Step);
            }
            Assert.That(runner.IsGrounded, Is.True);
            Assert.That(Vector3.Distance(runner.transform.position, new Vector3(Offset + toX, 0, toZ)), Is.LessThan(.28f));
            runner.Simulate(new PlayerCommand(Vector3.zero, false, true, false), NetworkRace.Step);
            Assert.That(runner.IsGrounded, Is.False);
            Assert.That(runner.Velocity.y, Is.GreaterThan(0));
        }

        [Test]
        public void CollapseDropsRiderAndRewindRestoresTheSameRoof()
        {
            Layout(2);
            var runner = Runner();
            runner.Respawn(new Vector3(Offset, .05f, 15), Quaternion.identity);
            for (int i = 120; i <= 174; i++)
            {
                terrain.MoveSurfaces(i);
                Physics.SyncTransforms();
                runner.Simulate(default, NetworkRace.Step);
                if (i == 158) Assert.That(runner.IsGrounded, Is.True);
            }
            Assert.That(runner.transform.position.y, Is.LessThan(-1));
            bool RoofAt(int tick)
            {
                terrain.MoveSurfaces(tick);
                Physics.SyncTransforms();
                return Physics.Raycast(new Vector3(Offset, 1, 15), Vector3.down, 2, 1, QueryTriggerInteraction.Ignore);
            }
            Assert.That(RoofAt(159), Is.False);
            Assert.That(RoofAt(240), Is.True);
            Assert.That(RoofAt(158), Is.True);
            Assert.That(RoofAt(159), Is.False);
            Layout(0);
            Assert.That(RoofAt(120), Is.False, "이전 코스의 판정이 풀에 남아서는 안 됩니다.");
        }

        [TestCase(0, 12, 120, false)]
        [TestCase(1, 17, 150, false)]
        [TestCase(2, 15, 174, false)]
        [TestCase(0, 12, 74, true)]
        [TestCase(1, 17, 74, true)]
        [TestCase(2, 15, 158, true)]
        public void SocketClientReconcilesRiderAcrossMotionAndCollapse(int index, int start, int end, bool pending)
        {
            using var host = new RoomSession();
            using var guest = new RoomSession();
            host.Host("기관사", 0, 0);
            guest.Join("탑승객", 1, host.Port);
            void Wait(Func<bool> ready)
            {
                var timer = Stopwatch.StartNew();
                while (!ready())
                {
                    host.Poll(0);
                    guest.Poll(0);
                    if (timer.ElapsedMilliseconds > 5000) Assert.Fail($"TCP timeout {host.State} / {guest.State}");
                    Thread.Sleep(1);
                }
            }
            Wait(() => guest.State == RoomState.Lobby);
            Assert.That(host.SelectCourse(Layout(index), out var reason), Is.True, reason);
            Wait(() => guest.RaceId == host.RaceId);
            guest.ToggleReady();
            Wait(() => host.CanStart);
            host.StartRace();
            Wait(() => guest.State == RoomState.Building);
            guest.SkipBuild();
            host.SkipBuild();
            Wait(() => guest.State == RoomState.Racing);
            using var server = new NetworkRace(host, course, Runner());
            using var client = new NetworkRace(guest, course, Runner());
            var slot = guest.LocalSlot;
            server.Runner(slot).Respawn(new Vector3(Offset, .04f, start), Quaternion.identity);
            if (pending)
                server.Runner(host.LocalSlot).Respawn(new Vector3(Offset, .04f, index == 1 ? 8.45f : start), Quaternion.identity);
            for (int tick = 1; tick <= end; ++tick)
            {
                server.Simulate(default, false);
                if (tick % RoomSession.SnapshotInterval != 0) continue;
                Wait(() => guest.SnapshotTick == tick);
                // 4개 입력은 방금 수신한 스냅샷에 포함될 수 없다. 순서대로 재예측한 뒤 두 로봇을 확인한다.
                if (pending && tick == end)
                {
                    for (int i = 0; i < 4; i++) client.Simulate(default, false);
                    client.Synchronize();
                    Assert.That(client.DeviceTick, Is.EqualTo(tick + 4));
                    client.Interpolate(NetworkRace.Step * .5f, .5f);
                    if (index == 2)
                    {
                        Assert.That(client.Runner(slot).IsGrounded, Is.False, "붕괴 틱을 넘어 재예측해야 합니다.");
                        return;
                    }
                    Vector3 Expected(float frame, float distance)
                    {
                        if (index == 0)
                            return new Vector3(Offset, 0, 24) +
                                Quaternion.Euler(0, -360 * frame / KineticMotion.RotorPeriod, 0) * (Vector3.back * distance);
                        float center = 31 - 14 * Mathf.Cos(2 * Mathf.PI * frame / KineticMotion.TrainPeriod);
                        return new Vector3(Offset, 0, center - distance);
                    }
                    var me = client.Runner(slot).transform.position;
                    var other = client.Runner(host.LocalSlot).transform.position;
                    var myTarget = Expected(tick + 4, index == 0 ? 12 : 0);
                    var theirTarget = Expected(tick + 3.5f, index == 0 ? 12 : 8.55f);
                    Assert.That(Vector3.Distance(me, myTarget), Is.LessThan(.25f), $"local {me} expected {myTarget}");
                    Assert.That(Vector3.Distance(other, theirTarget), Is.LessThan(.25f), $"remote {other} expected {theirTarget}");
                    return;
                }
                client.Synchronize();
                client.Interpolate(NetworkRace.Step * 2);
                Assert.That(client.DeviceTick, Is.EqualTo(tick));
                Assert.That(Vector3.Distance(client.Runner(slot).transform.position, server.Runner(slot).transform.position),
                    Is.LessThan(.04f));
            }
            var point = client.Runner(slot).transform.position;
            if (index == 2) Assert.That(point.y, Is.LessThan(-1));
            else Assert.That((point - new Vector3(Offset, 0, start)).magnitude, Is.GreaterThan(12));
        }
    }
}
#endif
