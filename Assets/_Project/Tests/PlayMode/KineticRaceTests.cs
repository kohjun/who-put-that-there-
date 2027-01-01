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
        private CourseLayout Layout(int index) => Layout(KineticCourses.Create(index));

        private CourseLayout Layout(CourseLayout map)
        {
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
                if (d.Kind == DeviceKind.TeleportPortal) d.Exit.X += Offset;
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

        [TestCase(0, 0, 12, 120, 12, 24, 0)]
        [TestCase(1, 0, 17, 150, 0, 45, 0)]
        [TestCase(0, -4, 58, 150, -4, 86, 6)]
        [TestCase(1, 28, 12, 120, 40, 24, 6)]
        [TestCase(1, 60, 12, 120, 48, 24, 6)]
        public void StandingRiderFollowsLocalContactAndCanJump(int index, int x, int z, int end, int toX, int toZ, int y)
        {
            Layout(index);
            var runner = Runner();
            runner.Respawn(new Vector3(Offset + x, y + .05f, z), Quaternion.identity);
            for (int j = 0; j < 8; ++j) runner.Simulate(default, NetworkRace.Step);
            for (int i = 1; i <= end; i++)
            {
                terrain.MoveSurfaces(i);
                Physics.SyncTransforms();
                runner.Simulate(default, NetworkRace.Step);
            }
            Assert.That(runner.IsGrounded, Is.True);
            Assert.That(Vector3.Distance(runner.transform.position, new Vector3(Offset + toX, y, toZ)), Is.LessThan(.28f));
            runner.Simulate(new PlayerCommand(Vector3.zero, false, true, false), NetworkRace.Step);
            Assert.That(runner.IsGrounded, Is.False);
            Assert.That(runner.Velocity.y, Is.GreaterThan(0));
        }

        [TestCase(CourseTheme.Candy, -51, 122, 18, -48, 132, 18)]
        [TestCase(CourseTheme.Midnight, 16, 132, 4, 10, 142, 2)]
        [TestCase(CourseTheme.Express, 14, 172, 2, 10, 174, 2)]
        public void SideApproachesSupportLandingsAndJumpsAfterTransmission(CourseTheme theme,
            int x, int z, int height, int lastX, int lastZ, int lastHeight)
        {
            var source = OfficialCourses.Create(theme);
            Layout(CourseCodec.Decode(CourseCodec.Encode(source)));
            var runner = Runner();
            void Probe(int px, int pz, int y)
            {
                runner.Respawn(new Vector3(Offset + px, y + .8f, pz), Quaternion.identity);
                for (int i = 0; i < 25; i++) runner.Simulate(default, NetworkRace.Step);
                Assert.That(runner.IsGrounded, Is.True);
                Assert.That(runner.transform.position.y, Is.EqualTo(y).Within(.2f));
                runner.Simulate(new PlayerCommand(Vector3.zero, false, true, false), NetworkRace.Step);
                Assert.Greater(runner.Velocity.y, 0f);
            }
            Probe(x, z, height);
            Probe(lastX, lastZ, lastHeight);
        }

        [TestCase(CourseTheme.Candy, -62, 106, 18, -69)]
        [TestCase(CourseTheme.Midnight, 26, 126, 2, 34)]
        [TestCase(CourseTheme.Express, 29, 153, 0, 36)]
        public void GalleryUnderpassStairsAndRoofCarryTheRunner(CourseTheme theme,
            int x, int z, int y, int stair)
        {
            var map = Layout(CourseCodec.Decode(CourseCodec.Encode(OfficialCourses.Create(theme))));
            var seams = new CourseSeams();
            seams.Index(map);
            var roof = map.Tiles.Find(t => t.X == Offset + x && t.Z == z && t.Height == y + 6);
            Assert.That(seams.Mould(roof) & CourseSeams.Gallery, Is.Not.Zero);
            var center = new Vector3(Offset + x, y + 1.5f, z);
            Assert.That(Physics.Raycast(center, Vector3.up, out var ceiling, 6, 1, QueryTriggerInteraction.Ignore));
            Assert.That(ceiling.point.y, Is.EqualTo(y + 6 - .68f).Within(.01f));
            Assert.That(Physics.Raycast(center, Vector3.right, out var wall, 6, 1, QueryTriggerInteraction.Ignore));
            Assert.That(wall.distance, Is.EqualTo(roof.Breadth * .5f - 1.2f).Within(.01f));

            var motor = Runner();
            void Run(int lane, int fromZ, int toZ, int startY, int endY)
            {
                motor.Respawn(new Vector3(Offset + lane, startY + .08f, fromZ), Quaternion.identity);
                var move = new PlayerCommand(Vector3.forward, false, false, false);
                for (int i = 0; i < 260 && motor.transform.position.z < toZ; ++i)
                    motor.Simulate(move, NetworkRace.Step);
                Assert.That(motor.transform.position.z, Is.GreaterThanOrEqualTo(toZ));
                Assert.That(motor.transform.position.y, Is.EqualTo(endY).Within(.2f));
                Assert.That(motor.IsGrounded, Is.True);
            }
            Run(x, z - 9, z + 5, y, y);
            Run(stair, z - 9, z + 14, y, y + 6);
            Run(x, z - 5, z + 10, y + 6, y + 6);

            // 한쪽 벽만 옮겨도 이전 장식이 편집 화면에 남지 않는다.
            map.Tiles.RemoveAll(t => t.Kind == TileKind.Wall && t.Z == z && t.X > Offset + x);
            seams.Index(map);
            Assert.That(seams.Mould(roof) & CourseSeams.Gallery, Is.Zero);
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

        [Test]
        public void BubbleBayCatchBlocksSteeringUntilJumpEscapeAndResetsAtSpawn()
        {
            using var lab = new RoomSession();
            var bay = Layout(OfficialCourses.Create(CourseTheme.Bubble));
            Assert.That(lab.StartLab(bay, out var reason), Is.True, reason);
            lab.SetLabPlaying(true);
            var motor = Runner();
            using var race = new NetworkRace(lab, course, motor);
            var player = lab.Players[lab.LocalSlot];
            var spawn = motor.transform.position;

            // 첫 섬에서 예고를 지켜본 뒤 실제 캡슐을 발동 범위 안으로 달려 넣는다.
            motor.Respawn(new Vector3(Offset, 8.05f, 8), Quaternion.identity);
            for (int i = 0; i < 24; i++) race.Simulate(default, false);
            Assert.That(player.Pose.TrapTicks, Is.Zero);
            for (int i = 0; i < 20 && player.Pose.TrapTicks == 0; ++i)
                race.Simulate(new PlayerCommand(Vector3.forward, true, false, false), false);
            Assert.That(player.Pose.Trap, Is.EqualTo(TileKind.Bubble));
            Assert.That(player.Pose.TrapTicks, Is.EqualTo(MapTrapRules.Duration(TileKind.Bubble)));
            var entry = motor.transform.position;
            for (int i = 0; i < 6; ++i)
                race.Simulate(new PlayerCommand(Vector3.right, true, false, true), false);
            var floating = motor.transform.position;
            Assert.That(floating.y, Is.GreaterThan(entry.y + .15f));
            Assert.That(floating.x, Is.EqualTo(entry.x).Within(.03f));
            Assert.That(floating.z, Is.EqualTo(entry.z).Within(.03f));
            Assert.That(motor.IsGrounded, Is.False);

            for (int i = 0; i < 10 && player.Pose.TrapTicks > 0; ++i)
                race.Simulate(new PlayerCommand(Vector3.right, false, i % 2 == 0, false), false);
            Assert.That(player.Pose.TrapTicks, Is.Zero);
            Assert.That(player.Pose.TrapCooldown, Is.EqualTo(MapTrapRules.Immunity));
            for (int i = 0; i < 6; ++i)
                race.Simulate(new PlayerCommand(Vector3.right, true, false, false), false);
            Assert.That(motor.transform.position.x, Is.GreaterThan(entry.x + .05f));
            race.Simulate(default, true);
            Assert.That(player.Respawns, Is.EqualTo(1));
            Assert.That(player.Pose.TrapCooldown, Is.Zero);
            Assert.That(Vector3.Distance(motor.transform.position, spawn), Is.LessThan(.03f));
        }

        private static Action<Func<bool>> StartSocketRace(RoomSession host, RoomSession guest, CourseLayout map)
        {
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
            Assert.That(host.SelectCourse(map, out var reason), Is.True, reason);
            Wait(() => guest.RaceId == host.RaceId);
            guest.ToggleReady();
            Wait(() => host.CanStart);
            host.StartRace();
            Wait(() => guest.State == RoomState.Building);
            guest.SkipBuild();
            host.SkipBuild();
            Wait(() => guest.State == RoomState.Racing);
            return Wait;
        }

        [Test]
        public void ActionEdgesDoNotRepeatBetweenRenderedFrames()
        {
            var samples = new LocalPlayerInput.CommandBuffer();
            samples.Record(new PlayerCommand(Vector3.right, true, false, false, true, false));
            samples.Record(new PlayerCommand(Vector3.left, true, false, false, false, true));
            Assert.That(samples.Consume().RescuePressed, Is.True);
            Assert.That(samples.Consume().ShovePressed, Is.True);
            var held = samples.Consume();
            Assert.That(held.Sprint && !held.ShovePressed && !held.RescuePressed, Is.True);
            Assert.That(held.Direction, Is.EqualTo(Vector3.left));
        }

        [TestCase(false, false)]
        [TestCase(true, false)]
        [TestCase(true, true)]
        public void HostActionReachesClientMotorAndCannotCrossAWall(bool shove, bool wall)
        {
            using var host = new RoomSession();
            using var guest = new RoomSession();
            var map = CourseLayout.Empty();
            map.Tiles.Add(CourseTile.At(TileKind.Plaza, 0, 30));
            map.Tiles.Add(CourseTile.At(TileKind.Bubble, 0, 30));
            var wait = StartSocketRace(host, guest, Layout(map));
            using var server = new NetworkRace(host, course, Runner());
            using var client = new NetworkRace(guest, course, Runner());
            var center = new Vector3(Offset, .05f, 30);
            int helper = host.LocalSlot, target = guest.LocalSlot;
            server.Runner(target).Respawn(center, Quaternion.identity);
            server.Runner(helper).Respawn(center + Vector3.left * 2.5f, Quaternion.identity);
            if (wall)
            {
                var barrier = new GameObject("InteractionWall");
                barrier.transform.SetParent(stage.transform);
                barrier.transform.position = center + Vector3.left * 1.25f + Vector3.up;
                barrier.AddComponent<BoxCollider>().size = new Vector3(.25f, 3, 4);
            }
            Physics.SyncTransforms();
            for (int tick = 1; tick <= 24; ++tick) server.Simulate(default, false);
            wait(() => guest.SnapshotTick == 24);
            client.Synchronize();
            Assert.That(client.Runner(target).CapturePose().Trap, Is.EqualTo(TileKind.Bubble));
            server.Simulate(new PlayerCommand(Vector3.zero, false, false, false, !shove, shove), false);
            if (wall) server.Simulate(default, false);
            wait(() => guest.SnapshotTick == (wall ? 26 : 25));
            client.Synchronize();
            var member = guest.Players[target];
            Assert.That(member.Contact.Ticks, Is.EqualTo(wall ? 0 : TrapInteraction.SignalTicks));
            Assert.That(guest.Players[helper].ActionCooldown, Is.EqualTo(member.Contact.Ticks));
            var pose = client.Runner(target).CapturePose();
            Assert.That(pose.TrapPushed, Is.EqualTo(shove && !wall));
            Assert.That(pose.TrapTicks > 0, Is.EqualTo(shove || wall));
            Assert.That(guest.Players[helper].HitPoints, Is.Zero);
            if (!wall)
            {
                Assert.That(member.Contact.Actor, Is.EqualTo(helper));
                Assert.That(member.Contact.Shove, Is.EqualTo(shove));
            }
            // 승인된 결과를 복원한 소유자가 추가 패킷 없이 한 틱 앞서 움직여 본다.
            client.Simulate(default, false);
            float shift = client.Runner(target).transform.position.x - center.x;
            if (wall) Assert.That(shift, Is.EqualTo(0).Within(.02f));
            else Assert.That(shove ? shift : -shift, Is.GreaterThan(.05f));
        }

        [Test]
        public void GroundShoveOnCourseWithoutTrapsPredictsFromApprovedVelocity()
        {
            using var host = new RoomSession();
            using var guest = new RoomSession();
            var map = CourseLayout.Empty();
            map.Tiles.Add(CourseTile.At(TileKind.Plaza, 0, 30));
            var wait = StartSocketRace(host, guest, Layout(map));
            using var server = new NetworkRace(host, course, Runner());
            using var client = new NetworkRace(guest, course, Runner());
            int target = guest.LocalSlot;
            var start = new Vector3(Offset, .05f, 30);
            server.Runner(target).Respawn(start, Quaternion.identity);
            server.Runner(host.LocalSlot).Respawn(start + Vector3.back * 1.5f, Quaternion.identity);
            Physics.SyncTransforms();
            for (int tick = 1; tick <= 60; ++tick) server.Simulate(default, false);
            wait(() => guest.SnapshotTick == 60);
            client.Synchronize();
            server.Simulate(new PlayerCommand(Vector3.zero, false, false, false, false, true), false);
            wait(() => guest.SnapshotTick == 61);
            client.Synchronize();
            Assert.That(guest.Players[target].Contact.BodyShove, Is.True);
            var before = client.Runner(target).CapturePose();
            Assert.That(before.Stun, Is.Positive);
            Assert.That(before.Planar.Z, Is.GreaterThan(6));
            client.Simulate(default, false);
            server.Simulate(default, false);
            var predicted = client.Runner(target).transform.position;
            Assert.That(predicted.z, Is.GreaterThan(start.z + .08f));
            Assert.That(Vector3.Distance(predicted, server.Runner(target).transform.position), Is.LessThan(.02f));
        }

        [Test]
        public void SocketBubbleTracksBothRunnersAndReplaysUnconfirmedEscape()
        {
            using var host = new RoomSession();
            using var guest = new RoomSession();
            var wait = StartSocketRace(host, guest, Layout(OfficialCourses.Create(CourseTheme.Bubble)));
            using var server = new NetworkRace(host, course, Runner());
            using var client = new NetworkRace(guest, course, Runner());
            int me = guest.LocalSlot, other = host.LocalSlot;
            foreach (int slot in new[] { me, other })
                server.Runner(slot).Respawn(new Vector3(Offset, 8.05f, 11), Quaternion.identity);

            for (int tick = 1; tick <= 36; ++tick)
            {
                bool jump = tick > 24 && tick % 2 == 1;
                server.Simulate(new PlayerCommand(Vector3.zero, false, jump, false), false);
                if (tick % RoomSession.SnapshotInterval != 0) continue;
                wait(() => guest.SnapshotTick == tick);
                // 막 받은 24틱 스냅샷에는 이 점프가 없다. 보정 후에도 한 번만 차감해야 한다.
                if (tick == 24) client.Simulate(new PlayerCommand(Vector3.forward, true, true, false), false);
                client.Synchronize();
                client.Interpolate(NetworkRace.Step * RoomSession.SnapshotInterval);
                var remote = client.Runner(other).CapturePose();
                Assert.That(remote.TrapTicks, Is.EqualTo(host.Players[other].Pose.TrapTicks));
                Assert.That(remote.Position.Y, Is.EqualTo(host.Players[other].Pose.Position.Y).Within(.03f));
                if (tick == 24)
                {
                    Assert.That(remote.Trap, Is.EqualTo(TileKind.Bubble));
                    var predicted = client.Runner(me).CapturePose();
                    Assert.That(predicted.TrapTicks, Is.EqualTo(guest.Players[me].Pose.TrapTicks - MapTrapRules.BreakFree - 1));
                    Assert.That(predicted.Position.Y, Is.GreaterThan(guest.Players[me].Pose.Position.Y));
                }
            }
            Assert.That(client.Runner(other).CapturePose().TrapCooldown, Is.Positive);
            Assert.That(client.Runner(me).CapturePose().Trap, Is.EqualTo(TileKind.Bubble));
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
            var wait = StartSocketRace(host, guest, Layout(index));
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
                wait(() => guest.SnapshotTick == tick);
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
