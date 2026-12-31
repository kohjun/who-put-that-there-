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
    // 두 세션을 연결하고 실제 Sky Factory의 상판과 로봇 캡슐을 사용한다.
    // 같은 물리 월드에 이동 발판이 두 개 생기지 않도록 지지면이 있는 시험은 호스트만 생성한다.
    public sealed class NetworkDeviceTests
    {
        private GameObject stage;
        private RaceCourse map;
        private RoomSession host, guest;
        private NetworkRace authority, replica;

        private T Spawn<T>(string path) where T : Component
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/" + path + ".prefab");
            Assert.That(prefab, Is.Not.Null, "Setup Project를 먼저 실행하세요.");
            return Object.Instantiate(prefab, stage.transform, false).GetComponent<T>();
        }

        private void Until(Func<bool> ready, LocalPair server = null, LocalPair client = null)
        {
            var timer = Stopwatch.StartNew();
            while (!ready())
            {
                host.Poll(.001);
                guest.Poll(.001);
                server?.Advance(.001);
                client?.Advance(.001);
                if (timer.ElapsedMilliseconds > 4000)
                    Assert.Fail($"장치 대기 시간 초과 {host.State}  {host.BuildMessage}  {guest.BuildMessage}");
                Thread.Sleep(1);
            }
        }

        private void Deal(int seed)
        {
            stage = new GameObject("NetworkDeviceFixture");
            stage.transform.position = Vector3.up * 50;
            map = Spawn<RaceCourse>("Environment/SkyFactory");
            Physics.SyncTransforms();
            var field = SkyBuildField.Read(map);
            var specs = new DeviceSpec[DeviceSpec.Count];
            for (int i = 0; i < specs.Length; ++i) specs[i] = DeviceSpec.Default((DeviceKind)i);
            host = new RoomSession(seed);
            guest = new RoomSession();
            host.ConfigureBuild(field, specs);
            guest.ConfigureBuild(field, specs);
            var server = new LocalPair(host, 0, true);
            var client = new LocalPair(guest, host.Port);
            Until(() => guest.State == RoomState.Building && guest.Players[1].Cards.Length == 3, server, client);
        }

        private void StartRace(bool secondWorld = false)
        {
            Until(() => guest.State == RoomState.Racing);
            Assert.That(host.Devices.Count, Is.EqualTo(2));
            Assert.That(guest.Devices, Is.EqualTo(host.Devices));
            authority = new NetworkRace(host, map, Spawn<PlayerMotor>("Characters/WhoPutThatThereRunner"));
            if (secondWorld)
                replica = new NetworkRace(guest, map, Spawn<PlayerMotor>("Characters/WhoPutThatThereRunner"));
            Physics.SyncTransforms();
        }

        private void StandOn(int slot, int index, float speed = 0)
        {
            authority.Runner(slot).RestorePose(new RunnerPose
            {
                Position = host.Devices[index].Position + System.Numerics.Vector3.UnitY * .035f,
                Grounded = true, Planar = System.Numerics.Vector3.UnitZ * speed
            });
        }

        // 같은 접촉 틱과 촬영 위치에서는 관전자와 호스트가 같은 파편을 얻는다.
        private void CompareFragments(int tick, int expected)
        {
            var eye = new GameObject("FragmentCamera");
            var mesh = new SignalMesh(eye.transform);
            try
            {
                eye.transform.position = PlayerMotor.ToUnity(host.Devices[0].Position) + new Vector3(2, 3, -4);
                var fragments = new DeviceFragments();
                var strokes = new DeviceStrokes(mesh);
                Vector3[] Render(RoomSession room)
                {
                    mesh.Begin(eye.transform);
                    fragments.Begin(eye.transform.position, eye.transform.forward, false);
                    for (int i = 0; i < room.Devices.Count; i++)
                    {
                        var d = room.Devices[i];
                        fragments.Collect(i, d, room.Spec(d.Kind), tick, .25f, room.TriggerTicks[i]);
                    }
                    Assert.That(fragments.Count, Is.EqualTo(expected));
                    fragments.Draw(room, strokes, mesh, false);
                    mesh.Submit();
                    Assert.That(mesh.Count, Is.Positive);
                    return eye.GetComponentInChildren<MeshFilter>().sharedMesh.vertices;
                }
                Assert.That(Render(guest), Is.EqualTo(Render(host)));
            }
            finally
            {
                mesh.Dispose();
                Object.Destroy(eye);
            }
        }

        [Test]
        public void MineWarningThenBlastReachesBothRunnersAndTheGuest()
        {
            Deal(58);
            host.Place(DeviceKind.Mine, 0, 30, 0, 0, 0);
            guest.Place(DeviceKind.Conveyor, -6, 30, 1, 0, 0);
            StartRace();
            StandOn(0, 0);
            StandOn(1, 0);
            authority.Simulate(default, false);
            Until(() => guest.SnapshotTick == 1);
            var replicaEffects = new DeviceSimulation(guest);
            Assert.That(guest.TriggerTicks[0], Is.EqualTo(1));
            Assert.That(replicaEffects.Motion(0, 1).Shaking, Is.True);
            for (int tick = 2; tick <= 7; ++tick) authority.Simulate(default, false);
            Until(() => guest.SnapshotTick == 7);
            Assert.That(replicaEffects.Motion(0, 7).Solid, Is.False);
            CompareFragments(7, 1);
            Assert.That(guest.TriggerTicks[0], Is.EqualTo(1), "지뢰 폭발은 최초 발동 틱을 유지한다.");
            for (int slot = 0; slot < 2; ++slot)
            {
                Assert.That(guest.Players[slot].Pose.Vertical, Is.EqualTo(11).Within(.001f));
                Assert.That(guest.Players[slot].LastDevice, Is.Zero);
                Assert.That(guest.Players[slot].Pose, Is.EqualTo(host.Players[slot].Pose));
            }
        }

        [Test]
        public void FanAndBeltCarryBothOwnersInTheSamePhysicsStep()
        {
            Deal(3);
            host.Place(DeviceKind.Conveyor, 0, 30, 1, 0, 0);
            guest.Place(DeviceKind.Fan, 0, 27, 0, 0, 0);
            StartRace();
            StandOn(0, 0);
            StandOn(1, 0);
            authority.Simulate(default, false);
            authority.Simulate(default, false);
            Until(() => guest.SnapshotTick == 2);
            for (int slot = 0; slot < 2; ++slot)
            {
                var travel = guest.Players[slot].Pose.Position - host.Devices[0].Position;
                Assert.That(travel.X, Is.EqualTo(10 * NetworkRace.Step).Within(.03f));
                Assert.That(travel.Z, Is.EqualTo(14 * NetworkRace.Step).Within(.03f));
                Assert.That(guest.Players[slot].Pose, Is.EqualTo(host.Players[slot].Pose));
            }
        }

        [Test]
        public void BothOwnersReceiveLaunchAndStrikeOnFirstTick()
        {
            Deal(57100);
            host.Place(DeviceKind.RotatingHammer, -5, 30, 0, 0, 0);
            guest.Place(DeviceKind.JumpPad, -5, 32, 0, 0, 0);
            StartRace(true);
            StandOn(0, 1);
            StandOn(1, 1);
            authority.Simulate(default, false);
            Assert.That(host.SnapshotTick, Is.EqualTo(1), "정규 전송 직전의 타격");
            Until(() => guest.SnapshotTick == 1);
            replica.Synchronize();
            authority.Interpolate(NetworkRace.Step * RoomSession.SnapshotInterval);
            replica.Interpolate(NetworkRace.Step * RoomSession.SnapshotInterval);
            CompareFragments(1, 2);
            Assert.That(guest.TriggerTicks[0], Is.EqualTo(1), "망치");
            Assert.That(guest.TriggerTicks[1], Is.EqualTo(1), "같은 틱에 먼저 밟은 점프 발판");
            for (int i = 0; i < 2; i++)
            {
                Assert.That(guest.Players[i].LastDevice, Is.Zero);
                Assert.That(replica.Runner(i).IsStunned, Is.True);
                Assert.That(replica.Runner(i).CapturePose().Vertical, Is.EqualTo(19).Within(.001f));
                Assert.That(guest.Players[i].Pose, Is.EqualTo(host.Players[i].Pose));
            }
        }

        [Test]
        public void IcePreservesMomentumAndTheOtherOwnerFallsThroughTheGap()
        {
            Deal(57100);
            host.Place(DeviceKind.IceFloor, 11, 52, 0, 0, 0);
            guest.Place(DeviceKind.FakeFloor, 0, 52, 0, 0, 0);
            StartRace();
            StandOn(0, 0, 5);
            StandOn(1, 1);
            authority.Simulate(default, false);
            Until(() => guest.SnapshotTick == 1);
            Assert.That(guest.Players[0].Pose.Planar.Z, Is.GreaterThan(4.8f));
            Assert.That(guest.TriggerTicks[1], Is.EqualTo(1));
            var simulation = new DeviceSimulation(guest);
            Assert.That(simulation.Motion(1, 1).Shaking, Is.True);
            for (int tick = 2; tick <= 34; tick++) authority.Simulate(default, false);
            Until(() => guest.SnapshotTick == 34);
            Assert.That(simulation.Motion(1, 34).Solid, Is.False);
            Assert.That(guest.Players[1].Pose.Grounded, Is.False);
            Assert.That(guest.Players[1].Pose.Position.Y, Is.LessThan(host.Devices[1].Position.Y - .5f));
        }

        [Test]
        public void WarpSnapsOnceWhileTheOtherOwnerRidesTheMovingDeck()
        {
            Deal(49);
            host.Place(DeviceKind.TeleportPortal, 3, 30, 0, -11, 63);
            guest.Place(DeviceKind.MovingPlatform, -1.5f, 37, 1, 0, 0);
            StartRace();
            StandOn(0, 0);
            StandOn(1, 1);
            int snaps = 0;
            authority.LocalRespawned += () => snaps++;
            authority.Simulate(default, false);
            Until(() => guest.SnapshotTick == 1);
            Assert.That(guest.Players[0].Pose.Position, Is.EqualTo(host.Devices[0].Exit +
                System.Numerics.Vector3.UnitY * .1f));
            for (int tick = 2; tick <= 12; tick++) authority.Simulate(default, false);
            Until(() => guest.SnapshotTick == 12);
            Assert.That(snaps, Is.EqualTo(1));
            Assert.That(guest.Players[0].Warps, Is.EqualTo(1));
            Assert.That(guest.Players[1].LastDevice, Is.EqualTo(1));
            Assert.That(guest.Players[1].Pose.Grounded, Is.True);
            Assert.That(guest.Players[1].Pose.Position.X, Is.EqualTo(-.5f).Within(.08f));
        }

        [Test]
        public void FirstJumpAfterPlatformReversalReachesGuestWithoutExtraCarry()
        {
            Deal(49);
            host.Place(DeviceKind.TeleportPortal, 3, 30, 0, -11, 63);
            guest.Place(DeviceKind.MovingPlatform, -1.5f, 37, 1, 0, 0);
            StartRace();
            StandOn(0, 1);
            for (int tick = 1; tick <= 36; ++tick) authority.Simulate(default, false);
            Until(() => guest.SnapshotTick == 36);
            var deck = guest.Players[0].Pose;
            Assert.That(deck.Grounded, Is.True);
            Assert.That(deck.Position.X, Is.EqualTo(1.5f).Within(.08f));

            authority.Simulate(new PlayerCommand(Vector3.zero, false, true, false), false);
            authority.Simulate(default, false);
            Until(() => guest.SnapshotTick == 38);
            var airborne = guest.Players[0].Pose;
            Assert.That(airborne, Is.EqualTo(host.Players[0].Pose));
            Assert.That(airborne.Grounded, Is.False);
            Assert.That(airborne.Planar.X, Is.InRange(-2.49f, -2.2f));
            Assert.That(airborne.Position.X - deck.Position.X, Is.EqualTo(-.16f).Within(.03f));
        }

        [TearDown]
        public void Cleanup()
        {
            authority?.Dispose();
            replica?.Dispose();
            authority = replica = null;
            guest?.Dispose();
            host?.Dispose();
            if (!stage) return;
            stage.SetActive(false);
            Object.Destroy(stage);
        }
    }
}
#endif
