using System;
using System.Diagnostics;
using System.Numerics;
using System.Threading;
using NUnit.Framework;

namespace WhoPutThatThere.Tests
{
    // 두 세션이 실제 승인한 설치 목록에 모의 이동을 입력해 합성 및 귀속을 확인한다.
    public sealed class DeviceSimulationTests
    {
        private RoomSession host, guest;

        [TearDown]
        public void TearDown()
        {
            guest?.Dispose();
            host?.Dispose();
        }

        private void Until(Func<bool> done)
        {
            var timer = Stopwatch.StartNew();
            while (!done())
            {
                host.Poll(0);
                guest.Poll(0);
                if (timer.ElapsedMilliseconds > 5000)
                    Assert.Fail($"장치 시험 준비 실패 {host.State} {host.BuildMessage} {guest.BuildMessage}");
                Thread.Sleep(1);
            }
        }

        private DeviceSimulation Start(int seed, Action place)
        {
            host = new RoomSession(seed);
            guest = new RoomSession();
            var field = new BuildField();
            field.AddDeck(-10, 10, 10, 30, 0);
            var specs = new DeviceSpec[DeviceSpec.Count];
            for (int i = 0; i < specs.Length; ++i) specs[i] = DeviceSpec.Default((DeviceKind)i);
            foreach (var kind in new[] { DeviceKind.JumpPad, DeviceKind.TeleportPortal })
                specs[(int)kind].Width = specs[(int)kind].Depth = .5f;
            specs[(int)DeviceKind.MovingPlatform].Speed = 15;
            host.ConfigureBuild(field, specs);
            host.Host("방장", 0, 0);
            guest.Join("참가", 1, host.Port);
            Until(() => guest.State == RoomState.Lobby);
            guest.ToggleReady();
            Until(() => host.CanStart);
            host.StartRace();
            Until(() => guest.State == RoomState.Building);
            place();
            Until(() => guest.State == RoomState.Racing);
            Assert.That(guest.Devices, Is.EqualTo(host.Devices));
            return new DeviceSimulation(host);
        }

        private static RunnerPose Standing(float x, float z = 20) =>
            new RunnerPose { Position = new Vector3(x, 0, z), Grounded = true };

        [Test]
        public void LavaOnlyMarksTheExactHostTickAndGroundedRunner()
        {
            using var room = new RoomSession();
            Assert.That(room.StartLab(CourseLayout.Template(), out var reason), Is.True, reason);
            room.Place(DeviceKind.Lava, 0, 13, 0, 0, 0);
            Assert.That(room.Devices.Count, Is.EqualTo(1), room.BuildMessage);
            room.SetLabPlaying(true);
            var effects = new DeviceSimulation(room);
            var start = Standing(-2, 13);
            var end = Standing(2, 13);
            start.Grounded = end.Grounded = false;
            Assert.That(effects.Resolve(1, 0, start, ref end, out _), Is.False);
            Assert.That(effects.LethalHit(1, 0), Is.False);
            start.Grounded = end.Grounded = true;
            Assert.That(effects.Resolve(2, 0, start, ref end, out _), Is.True);
            Assert.That(effects.LethalHit(2, 0), Is.True);
            Assert.That(effects.LethalHit(3, 0), Is.False);
            Assert.That(effects.LethalHit(2, 1), Is.False);
            Assert.That(room.Players[0].LastDevice, Is.Zero);
        }

        [Test]
        public void AirAndConveyorCombineInHostMovementAndClientPrediction()
        {
            var effects = Start(3, () =>
            {
                host.Place(DeviceKind.Conveyor, 0, 20, 1, 0, 0);
                guest.Place(DeviceKind.Fan, 0, 17, 0, 0, 0);
            });
            var replica = new DeviceSimulation(guest);
            var runner = Standing(0);
            var velocity = effects.EnvironmentVelocity(runner, out _, out _);
            Assert.That(velocity, Is.EqualTo(new Vector3(5, 0, 7)));
            Assert.That(replica.EnvironmentVelocity(runner, out _, out _), Is.EqualTo(velocity));
            var end = runner;
            end.Position += velocity / RoomSession.TickRate;
            Assert.That(effects.Resolve(1, 0, runner, ref end, out _), Is.False);
            Assert.That(host.Players[0].LastDevice, Is.EqualTo(1));
            Assert.That(effects.LastActivationTick, Is.EqualTo(-1));
        }

        [Test]
        public void ContinuousFieldsCompressOnlyOnEntryAndRearmWhenClear()
        {
            var effects = Start(3, () =>
            {
                host.Place(DeviceKind.Conveyor, 0, 20, 1, 0, 0);
                guest.Place(DeviceKind.Fan, 0, 17, 0, 0, 0);
            });
            void Through(int tick, int slot)
            {
                var end = Standing(.1f);
                effects.Resolve(tick, slot, Standing(0), ref end, out _);
            }
            Through(1, 0);
            Through(1, 1);
            Through(2, 0);
            host.Publish(2);
            Until(() => guest.SnapshotTick == 2);
            Assert.That(guest.TriggerTicks[0], Is.EqualTo(1));
            Assert.That(guest.TriggerTicks[1], Is.EqualTo(1));
            Through(4, 1);
            host.Publish(4);
            Until(() => guest.SnapshotTick == 4);
            Assert.That(guest.TriggerTicks[0], Is.EqualTo(4));
            Assert.That(guest.TriggerTicks[1], Is.EqualTo(4));
            Assert.That(effects.LastActivationTick, Is.EqualTo(-1), "연속 장치는 정규 전송에 포함한다.");
        }

        [TestCase(DeviceKind.JumpPad)]
        [TestCase(DeviceKind.TeleportPortal)]
        public void FirstCrossingWinsEvenIfItWasInstalledSecond(DeviceKind kind)
        {
            var effects = Start(4476, () =>
            {
                host.Place(kind, .5f, 20, 0, 6, 20);
                guest.Place(kind, -.5f, 20, 1, -6, 20);
            });
            var start = Standing(-1);
            var end = Standing(1);
            if (kind == DeviceKind.JumpPad)
            {
                // 발판 위를 건너뛰고 맞은편에 착지했다.
                var airborne = start;
                airborne.Grounded = false;
                Assert.That(effects.Resolve(4, 0, airborne, ref end, out _), Is.False);
            }
            var replica = new DeviceSimulation(guest);
            Assert.That(replica.Resolve(5, 0, start, ref end, out _), Is.False);
            Assert.That(replica.LastActivationTick, Is.EqualTo(-1));
            Assert.That(effects.Resolve(5, 0, start, ref end, out var warped), Is.True);
            Assert.That(warped, Is.EqualTo(kind == DeviceKind.TeleportPortal));
            if (warped) Assert.That(end.Position.X, Is.EqualTo(-6));
            else Assert.That(end.Planar.X, Is.EqualTo(host.Spec(kind).Force));
            Assert.That(host.Players[0].LastDevice, Is.EqualTo(1));
            Assert.That(effects.LastActivationTick, Is.EqualTo(5));

            // 입구끼리는 쿨다운을 공유하고, 서로 다른 점프 발판은 독립적이다.
            var next = Standing(.5f);
            Assert.That(effects.Resolve(6, 0, ref next, out _), Is.EqualTo(!warped));
            Assert.That(effects.LastActivationTick, Is.EqualTo(warped ? 5 : 6));
            next = Standing(.5f);
            Assert.That(effects.Resolve(7, 1, ref next, out _), Is.True);
            Assert.That(effects.LastActivationTick, Is.EqualTo(7));
        }

        [Test]
        public void DoubleStrikeCreditsLastContactAndCooldownDoesNotSignal()
        {
            const DeviceKind hammer = DeviceKind.RotatingHammer;
            var effects = Start(37, () =>
            {
                host.Place(hammer, 1, 18, 0, 0, 0);
                guest.Place(hammer, -1, 18, 0, 0, 0);
            });
            var pose = Standing(1, 20.5f);
            Assert.That(effects.Resolve(1, 0, Standing(-1, 20.5f), ref pose, out _), Is.True);
            Assert.That(pose.Vertical, Is.EqualTo(2 * host.Spec(hammer).Lift));
            Assert.That(host.Players[0].LastDevice, Is.Zero);
            pose = Standing(1, 20.5f);
            Assert.That(effects.Resolve(2, 0, ref pose, out _), Is.False);
            Assert.That(effects.LastActivationTick, Is.EqualTo(1));
            Assert.That(host.Players[0].LastDeviceTick, Is.EqualTo(1));
        }

        [Test]
        public void BothHitsSurviveOnePacketAndExpireWithoutLosingAttribution()
        {
            const DeviceKind hammer = DeviceKind.RotatingHammer;
            var effects = Start(37, () =>
            {
                host.Place(hammer, 1, 18, 0, 0, 0);
                guest.Place(hammer, -1, 18, 0, 0, 0);
            });
            var pose = Standing(1, 20.5f);
            Assert.That(effects.Resolve(1, 0, Standing(-1, 20.5f), ref pose, out _), Is.True);
            effects.Resolve(2, 0, ref pose, out _); // 재사용 제한 중인 타격은 처음부터 다시 재생하지 않는다.
            host.Publish(RoomSession.ReboundTicks);
            Until(() => guest.SnapshotTick == RoomSession.ReboundTicks);
            Assert.That(guest.TriggerTicks[0], Is.EqualTo(1));
            Assert.That(guest.TriggerTicks[1], Is.EqualTo(1));
            host.Publish(RoomSession.ReboundTicks + 1);
            Until(() => guest.SnapshotTick == RoomSession.ReboundTicks + 1);
            Assert.That(guest.TriggerTicks[0], Is.EqualTo(-1));
            Assert.That(guest.TriggerTicks[1], Is.EqualTo(-1));
            Assert.That(guest.Players[0].LastDevice, Is.Zero);
            Assert.That(guest.Players[0].LastDeviceTick, Is.EqualTo(1));
        }

        [TestCase(true)]
        [TestCase(false)]
        public void DoubleStrikeInheritsPlatformMomentumOnlyOnceOnLift(bool grounded)
        {
            const DeviceKind hammer = DeviceKind.RotatingHammer;
            var effects = Start(37, () =>
            {
                host.Place(hammer, 1, 18, 0, 0, 0);
                guest.Place(hammer, -1, 18, 0, 0, 0);
            });
            var start = Standing(-1, 20.5f);
            var still = Standing(1, 20.5f);
            still.Grounded = grounded;
            var carried = still;
            Vector3 momentum = new Vector3(-2, 0, 1);
            Assert.That(effects.Resolve(1, 0, start, ref still, out _), Is.True);
            Assert.That(effects.Resolve(1, 1, start, ref carried, out _, momentum), Is.True);
            var expected = grounded ? momentum : Vector3.Zero;
            Assert.That(carried.Planar, Is.EqualTo(still.Planar + expected));
            Assert.That(carried.Velocity, Is.EqualTo(still.Velocity + expected));
            Assert.That(carried.Vertical, Is.EqualTo(2 * host.Spec(hammer).Lift));
            Assert.That(host.Players[1].LastDevice, Is.Zero);
        }

        [Test]
        public void SpringOverridesGroundMomentumBeforeHammerStrike()
        {
            var effects = Start(57100, () =>
            {
                host.Place(DeviceKind.RotatingHammer, 0, 18, 0, 0, 0);
                guest.Place(DeviceKind.JumpPad, 0, 20, 0, 0, 0);
            });
            var start = Standing(0);
            var still = start;
            var carried = start;
            Assert.That(effects.Resolve(1, 0, start, ref still, out _), Is.True);
            Assert.That(effects.Resolve(1, 1, start, ref carried, out _, Vector3.UnitX * 3), Is.True);
            Assert.That(carried.Vertical, Is.EqualTo(19f));
            Assert.That(carried.Planar, Is.EqualTo(still.Planar));
            Assert.That(carried.Velocity, Is.EqualTo(still.Velocity));
            Assert.That(host.Players[1].LastDevice, Is.Zero);
        }

        [Test]
        public void PlatformCarryCountsForSweepWhilePassiveContactIsSilent()
        {
            var effects = Start(14, () =>
            {
                host.Place(DeviceKind.RotatingHammer, -9, 18, 3, 0, 0);
                guest.Place(DeviceKind.MovingPlatform, -11, 18, 0, 0, 0);
            });
            var start = Standing(-11, 18.45f);
            var end = Standing(-11, 18.95f);
            Assert.That(effects.Resolve(1, 1, ref end, out _), Is.False);
            Assert.That(host.Players[1].LastDevice, Is.EqualTo(1));
            Assert.That(effects.LastActivationTick, Is.EqualTo(-1));
            // 발판에 가만히 서 있으면 모터의 자체 속도는 0이지만 운반된 경로는 망치에 닿는다.
            Assert.That(effects.Resolve(1, 0, start, ref end, out _), Is.True);
            Assert.That(host.Players[0].LastDevice, Is.Zero);
            Assert.That(effects.LastActivationTick, Is.EqualTo(1));
        }

        [Test]
        public void OnlyNewFloorWarningsSignalAndIceGripClearsOnDeparture()
        {
            var effects = Start(57100, () =>
            {
                host.Place(DeviceKind.IceFloor, -9, 18, 0, 0, 0);
                guest.Place(DeviceKind.FakeFloor, -11, 18, 0, 0, 0);
            });
            var pose = Standing(-9, 18);
            effects.Grip(pose, out float steering, out float braking);
            Assert.That(steering, Is.EqualTo(host.Spec(DeviceKind.IceFloor).Steering));
            Assert.That(braking, Is.EqualTo(host.Spec(DeviceKind.IceFloor).Braking));
            Assert.That(effects.Resolve(5, 0, ref pose, out _), Is.False);
            Assert.That(effects.LastActivationTick, Is.EqualTo(-1));
            pose = Standing(-11, 18);
            effects.Grip(pose, out steering, out braking);
            Assert.That(steering, Is.EqualTo(1));
            Assert.That(braking, Is.EqualTo(1));
            Assert.That(effects.Resolve(6, 0, ref pose, out _), Is.False);
            var crossed = Standing(-11, 19);
            Assert.That(effects.Resolve(8, 1, Standing(-11, 17), ref crossed, out _), Is.False);
            Assert.That(effects.LastActivationTick, Is.EqualTo(6));
            Assert.That(host.Players[1].LastDevice, Is.EqualTo(1));
            Assert.That(host.Players[1].LastDeviceTick, Is.EqualTo(8));

            // 판정기를 재구성해도 진행 중인 붕괴가 유지된다.
            effects = new DeviceSimulation(host);
            Assert.That(effects.Resolve(24, 0, ref pose, out _), Is.False);
            Assert.That(host.TriggerTicks[1], Is.EqualTo(6));
            Assert.That(host.Players[0].LastDeviceTick, Is.EqualTo(6));
            Assert.That(effects.Resolve(114, 0, ref pose, out _), Is.False);
            Assert.That(effects.LastActivationTick, Is.EqualTo(114));
        }
    }
}
