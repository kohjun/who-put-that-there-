using System;
using System.Numerics;
using NUnit.Framework;

namespace WhoPutThatThere.Tests
{
    public sealed class DeviceEffectsTests
    {
        private static DeviceEffects Device(DeviceKind kind, int rotation = 0, Vector3 position = default,
            Vector3 exit = default, DeviceSpec? spec = null)
        {
            var placement = new PlacedDevice
            {
                Kind = kind, Rotation = rotation, Position = position, Exit = exit, Owner = 0, Round = 1
            };
            return new DeviceEffects(placement, spec ?? DeviceSpec.Default(kind));
        }

        private static RunnerPose Standing(float x = 0, float z = 0) =>
            new RunnerPose { Position = new Vector3(x, 0f, z), Grounded = true };

        [Test]
        public void MovingPlatformReconstructsBothLegsFromAnyTick()
        {
            var start = new Vector3(2f, 0.7f, 32f);
            var deck = Device(DeviceKind.MovingPlatform, 3, start);
            Assert.That(deck.At(36).Position, Is.EqualTo(start - 3f * Vector3.UnitX));
            Assert.That(deck.At(0).Position, Is.EqualTo(start));
            Assert.That(deck.At(18).Position, Is.EqualTo(start - 1.5f * Vector3.UnitX));
            Assert.That(deck.At(54).Position, Is.EqualTo(deck.At(18).Position));
            Assert.That(deck.At(72).Position, Is.EqualTo(start));
            Assert.That(deck.At(72).Solid, Is.True);
        }

        [TestCase(145f, 145f, 1)]
        [TestCase(-145f, 215f, -1)]
        public void HammerHitsOwnerAlongTangentAndStuns(float speed, float yaw, int sign)
        {
            var spec = DeviceSpec.Default(DeviceKind.RotatingHammer);
            spec.AngularSpeed = speed;
            var hammer = Device(DeviceKind.RotatingHammer, spec: spec);
            Assert.That(hammer.At(30).Yaw, Is.EqualTo(yaw).Within(0.001f));
            var runner = Standing(z: 1.5f);
            int until = 0;
            Assert.That(hammer.Apply(0, 0, ref runner, ref until, true), Is.True);
            Assert.That(runner.Planar.X, Is.EqualTo(spec.Force * sign).Within(0.001f));
            Assert.That(runner.Vertical, Is.EqualTo(spec.Lift));
            Assert.That(runner.Stun, Is.EqualTo(spec.Stun));
            Assert.That(runner.Grounded, Is.False);
        }

        [Test]
        public void HammerDetectsHeadBetweenTwoNonOverlappingEndsOfSweep()
        {
            var spec = DeviceSpec.Default(DeviceKind.RotatingHammer);
            spec.ArmLength = 6f;
            spec.AngularSpeed = 720f;
            var hammer = Device(DeviceKind.RotatingHammer, spec: spec);
            // 30Hz 한 틱에 24도 회전한다. 12도 지점의 로봇은 양 끝에서는 닿지 않는다.
            var runner = Standing(6f * (float)Math.Sin(Math.PI / 15), 6f * (float)Math.Cos(Math.PI / 15));
            int until = 0;
            Assert.That(hammer.Apply(0, 0, ref runner, ref until, true), Is.False);
            Assert.That(hammer.Apply(1, 0, ref runner, ref until, true), Is.True);
        }

        [Test]
        public void HorizontalHammerPreservesSupportWithoutGrantingAirbornePlayersGround()
        {
            var spec = DeviceSpec.Default(DeviceKind.RotatingHammer);
            spec.Lift = 0;
            var hammer = Device(DeviceKind.RotatingHammer, spec: spec);
            var rider = Standing(z: 1.5f);
            var airborne = rider;
            airborne.Grounded = false;
            int until = 0;
            Assert.That(hammer.Apply(0, 0, ref rider, ref until, true), Is.True);
            Assert.That(rider.Grounded, Is.True);
            Assert.That(rider.Planar.X, Is.EqualTo(spec.Force));
            Assert.That(hammer.Apply(0, 1, ref airborne, ref until, true), Is.True);
            Assert.That(airborne.Grounded, Is.False);
        }

        [TestCase(720f, .55f)]
        [TestCase(-720f, -.55f)]
        public void LongHammerCannotMissShaftCloseToPivot(float speed, float x)
        {
            var spec = DeviceSpec.Default(DeviceKind.RotatingHammer);
            spec.ArmLength = 6f;
            spec.AngularSpeed = speed;
            var hammer = Device(DeviceKind.RotatingHammer, spec: spec);
            var runner = Standing(x, .4f);
            int until = 0;
            // 자루와 캡슐 사이의 간격은 2cm에서 한 틱 뒤 약 -19cm가 된다.
            Assert.That(hammer.Apply(0, 0, ref runner, ref until, true), Is.False);
            Assert.That(hammer.Apply(1, 0, ref runner, ref until, true), Is.True);
        }

        [Test]
        public void HammerRespectsHeightAndSeparateCooldowns()
        {
            var hammer = Device(DeviceKind.RotatingHammer);
            int until = 0;
            var high = new RunnerPose { Position = new Vector3(0, 1.6f, 2.5f) };
            Assert.That(hammer.Apply(0, 0, ref high, ref until, true), Is.False);
            var runner = Standing(z: 2.5f);
            Assert.That(hammer.Apply(0, 0, ref runner, ref until, true), Is.True);
            runner = Standing(z: 2.5f);
            Assert.That(hammer.Apply(1, 0, ref runner, ref until, true), Is.False);
            Assert.That(hammer.Apply(1, 1, ref runner, ref until, true), Is.True);
        }

        [Test]
        public void PortalClearsMomentumAndPreventsChainedTransitAcrossPairs()
        {
            var destination = new Vector3(4f, 0.35f, 8f);
            var entry = Device(DeviceKind.TeleportPortal, exit: destination);
            var other = Device(DeviceKind.TeleportPortal, position: destination);
            var runner = Standing();
            runner.Planar = runner.Velocity = Vector3.UnitZ * 12;
            runner.Dive = 0.1f;
            int until = 0;
            Assert.That(entry.Apply(7, 0, ref runner, ref until, true), Is.True);
            Assert.That(runner.Position, Is.EqualTo(destination + Vector3.UnitY * 0.1f));
            Assert.That(runner.Planar, Is.EqualTo(Vector3.Zero));
            Assert.That(runner.Velocity, Is.EqualTo(Vector3.Zero));
            Assert.That(runner.Dive, Is.Zero);
            Assert.That(until, Is.EqualTo(37));
            Assert.That(other.Apply(36, 0, ref runner, ref until, true), Is.False);
            Assert.That(other.Apply(37, 0, ref runner, ref until, true), Is.True);
        }

        [TestCase(DeviceKind.TeleportPortal)]
        [TestCase(DeviceKind.JumpPad)]
        [TestCase(DeviceKind.FakeFloor)]
        public void FastRunnerTriggersRotatedNarrowDeviceBetweenTicks(DeviceKind kind)
        {
            var spec = DeviceSpec.Default(kind);
            spec.Width = .5f;
            var device = Device(kind, 1, exit: Vector3.UnitZ * 8, spec: spec);
            int until = 0;
            // 폭 0.5m인 판을 한 틱에 1m 통과한다. 양 끝점은 모두 바깥에 있다.
            var runner = Standing(.6f, .5f);
            runner.Velocity = Vector3.UnitZ * RoomSession.TickRate;
            Assert.That(device.Apply(1, 0, ref runner, ref until, true), Is.True);
            if (kind == DeviceKind.TeleportPortal) Assert.That(runner.Position.Z, Is.EqualTo(8));
            if (kind == DeviceKind.JumpPad) Assert.That(runner.Planar.X, Is.EqualTo(spec.Force));
            if (kind == DeviceKind.FakeFloor) Assert.That(device.TriggerTick, Is.EqualTo(1));
        }

        [TestCase(DeviceKind.TeleportPortal)]
        [TestCase(DeviceKind.JumpPad)]
        [TestCase(DeviceKind.FakeFloor)]
        public void SweepsDoNotTriggerOnDiagonalMissOrAirbornePass(DeviceKind kind)
        {
            var spec = DeviceSpec.Default(kind);
            spec.Width = spec.Depth = .5f;
            var device = Device(kind, spec: spec);
            int until = 0;
            // X와 Z가 각각 범위에 들어가지만 같은 시각에는 들어가지 않는다.
            var runner = Standing(.2f, .8f);
            runner.Velocity = new Vector3(1, 0, 1) * RoomSession.TickRate;
            Assert.That(device.Apply(1, 0, ref runner, ref until, true), Is.False);
            runner = Standing(z: .5f);
            runner.Velocity = Vector3.UnitZ * RoomSession.TickRate;
            runner.Grounded = false;
            runner.Position.Y = kind == DeviceKind.TeleportPortal ? 1.51f : .01f;
            Assert.That(device.Apply(2, 0, ref runner, ref until, true), Is.False);
            Assert.That(until, Is.Zero);
            Assert.That(device.TriggerTick, Is.EqualTo(-1));
        }

        [Test]
        public void FakeFloorDelayRoundsUpOnlyBeyondTheStoredTickBoundary()
        {
            // 한 틱부터 설정 가능한 최대 30초까지 경계의 바로 전·정각·바로 다음 float를 검사한다.
            for (int tick = 1; tick <= 30 * RoomSession.TickRate; ++tick)
            {
                int bits = BitConverter.SingleToInt32Bits((float)((double)tick / RoomSession.TickRate));
                for (int offset = -1; offset <= 1; ++offset)
                {
                    var spec = DeviceSpec.Default(DeviceKind.FakeFloor);
                    spec.Delay = BitConverter.Int32BitsToSingle(bits + offset);
                    var floor = Device(DeviceKind.FakeFloor, spec: spec);
                    floor.TriggerTick = 0;
                    int collapse = tick + (offset > 0 ? 1 : 0);
                    Assert.That(floor.At(collapse - 1).Shaking, Is.True);
                    Assert.That(floor.At(collapse).Solid, Is.False);
                }
            }
        }

        [Test]
        public void FakeFloorHasOneSharedWarningThenCollapsesAndRecovers()
        {
            var floor = Device(DeviceKind.FakeFloor);
            int until = 0;
            var runner = Standing();
            Assert.That(floor.Apply(10, 0, ref runner, ref until, true), Is.True);
            Assert.That(floor.Apply(15, 1, ref runner, ref until, true), Is.False);
            Assert.That(floor.TriggerTick, Is.EqualTo(10));
            var replica = Device(DeviceKind.FakeFloor);
            replica.TriggerTick = floor.TriggerTick;
            Assert.That(replica.At(9).Shaking, Is.False);
            Assert.That(replica.At(27).Shaking && replica.At(27).Solid, Is.True);
            Assert.That(replica.At(28).Solid, Is.False);
            Assert.That(replica.At(117).Solid, Is.False);
            Assert.That(replica.At(118).Solid, Is.True);
            Assert.That(floor.Apply(118, 1, ref runner, ref until, true), Is.True);
        }

        [Test]
        public void JumpPadUsesPlacementDirectionAndRejectsAirborneAndRepeatHits()
        {
            var pad = Device(DeviceKind.JumpPad, 1);
            var runner = Standing();
            runner.Grounded = false;
            int until = 0;
            Assert.That(pad.Apply(0, 0, ref runner, ref until, true), Is.False);
            runner = Standing();
            Assert.That(pad.Apply(0, 0, ref runner, ref until, true), Is.True);
            Assert.That(runner.Velocity, Is.EqualTo(new Vector3(7, 14, 0)));
            Assert.That(runner.Grounded, Is.False);
            runner = Standing();
            Assert.That(pad.Apply(22, 0, ref runner, ref until, true), Is.False);
            Assert.That(pad.Apply(23, 0, ref runner, ref until, true), Is.True);
        }

        [Test]
        public void IceGripOnlyAppliesWhileStandingWithinRotatedFootprint()
        {
            var spec = DeviceSpec.Default(DeviceKind.IceFloor);
            spec.Width = 3f;
            var ice = Device(DeviceKind.IceFloor, 1, spec: spec);
            var runner = Standing(z: 1.25f);
            Assert.That(ice.OnIce(runner), Is.True);
            Assert.That(ice.OnIce(Standing(x: 1.25f)), Is.False);
            runner.Grounded = false;
            Assert.That(ice.OnIce(runner), Is.False);
            runner = Standing();
            runner.Position.Y = 0.35f;
            Assert.That(ice.OnIce(runner), Is.False);
            Assert.That(IceFloorLogic.Rate(10, true, spec.Steering, spec.Braking), Is.EqualTo(1.5f).Within(0.001f));
            Assert.That(IceFloorLogic.Rate(10, false, spec.Steering, spec.Braking), Is.EqualTo(0.6f).Within(0.001f));
            Assert.That(IceFloorLogic.Rate(10, false, 1, 1), Is.EqualTo(10));
        }

        [Test]
        public void NewDevicesHaveNonzeroCostsAndInvalidTimingIsRejected()
        {
            Assert.That(DeviceSpec.Count, Is.EqualTo(25));
            foreach (DeviceKind kind in Enum.GetValues(typeof(DeviceKind)))
            {
                Assert.That(DeviceSpec.Default(kind).Valid(kind), Is.True, kind.ToString());
                Assert.That(RoomSession.DeviceCost(kind), Is.InRange(MatchOptions.MinCredits, MatchOptions.MaxCredits));
            }
            foreach (var kind in new[] { DeviceKind.BlinkPlatform, DeviceKind.Laser,
                DeviceKind.Crusher, DeviceKind.ElectricFloor })
            {
                var spec = DeviceSpec.Default(kind);
                spec.Restore = 0;
                Assert.That(spec.Valid(kind), Is.False);
            }
        }

        [Test]
        public void PunchOnlyStrikesOnOutwardTravelWhileWallPushesBackOnReturn()
        {
            var glove = Device(DeviceKind.Punch);
            var wall = Device(DeviceKind.MovingWall);
            int until = 0;
            var runner = Standing(z: 2);
            Assert.That(glove.Apply(20, 0, ref runner, ref until, true), Is.False);
            Assert.That(glove.Apply(40, 0, ref runner, ref until, true), Is.True);
            Assert.That(runner.Planar.Z, Is.EqualTo(13));
            runner = Standing(z: 2);
            Assert.That(wall.Apply(60, 0, ref runner, ref until, true), Is.True);
            Assert.That(runner.Planar.Z, Is.EqualTo(-8));
        }

        [TestCase(DeviceKind.Crusher)]
        [TestCase(DeviceKind.ElectricFloor)]
        [TestCase(DeviceKind.Laser)]
        public void TimedTrapsOnlyStrikeDuringTheirActivePhase(DeviceKind kind)
        {
            var trap = Device(kind);
            var runner = Standing(z: kind == DeviceKind.Laser ? 3 : 0);
            int until = 0;
            Assert.That(trap.At(45).Solid, Is.False);
            Assert.That(trap.Apply(45, 0, ref runner, ref until, true), Is.False);
            Assert.That(trap.At(60).Solid, Is.True);
            Assert.That(trap.Apply(60, 0, ref runner, ref until, false), Is.False);
            Assert.That(trap.Apply(60, 0, ref runner, ref until, true), Is.True);
            Assert.That(runner.Stun, Is.GreaterThan(0));
            Assert.That(trap.Apply(61, 0, ref runner, ref until, true), Is.False);
        }

        [TestCase(DeviceKind.SpeedPad)]
        [TestCase(DeviceKind.Banana)]
        [TestCase(DeviceKind.ElectricFloor)]
        [TestCase(DeviceKind.Laser)]
        [TestCase(DeviceKind.Saw)]
        public void JumpingClearsLowHazardsAndFloorSwitches(DeviceKind kind)
        {
            var trap = Device(kind);
            var runner = new RunnerPose { Position = Vector3.UnitY * 1.2f };
            int until = 0;
            Assert.That(trap.Apply(1, 0, ref runner, ref until, true), Is.False);
        }

        [Test]
        public void BumperPreservesTangentAndReflectsBothSides()
        {
            var wall = Device(DeviceKind.Bumper);
            int until = 0;
            for (int slot = 0; slot <= 1; ++slot)
            {
                int side = slot == 0 ? -1 : 1;
                var runner = Standing(z: side * .25f);
                runner.Planar = new Vector3(4, 0, -18 * side);
                Assert.That(wall.Apply(0, slot, ref runner, ref until, true), Is.True);
                Assert.That(runner.Planar, Is.EqualTo(new Vector3(4, 0, 18 * side)));
            }
        }

        [TestCase(DeviceKind.Bumper, .57f)]
        [TestCase(DeviceKind.Punch, .73f)]
        [TestCase(DeviceKind.MovingWall, .55f)]
        public void CornerGapIsSafeButAnActualGlanceHits(DeviceKind kind, float depth)
        {
            var hazard = Device(kind);
            int until = 0;
            var runner = Standing(1.12f, depth);
            Assert.That(hazard.Apply(0, 0, ref runner, ref until, true), Is.False);
            runner = Standing(1f, depth);
            Assert.That(hazard.Apply(0, 0, ref runner, ref until, true), Is.True);
        }

        [Test]
        public void BumperCornerReflectsAtContactEvenWhenBothEndpointsMiss()
        {
            var device = new PlacedDevice { Kind = DeviceKind.Bumper };
            var start = Standing(2, .5f);
            var end = Standing(-2, .5f);
            Assert.That(FactoryHazards.TryStrike(device, DeviceSpec.Default(device.Kind), 1, start, ref end,
                out float time), Is.True);
            // 0.25m 원호의 접점 (1.1, .5), 바깥쪽 법선 (.8, .6).
            Assert.That(time, Is.EqualTo(.225f).Within(.00001f));
            Assert.That(end.Planar.X, Is.EqualTo(9.6f).Within(.0001f));
            Assert.That(end.Planar.Z, Is.EqualTo(7.2f).Within(.0001f));
        }

        [TestCase(0, 1f, 0f)]
        [TestCase(1, 0f, -1f)]
        [TestCase(2, -1f, 0f)]
        [TestCase(3, 0f, 1f)]
        public void BumperEndReflectsSidewaysAndPreservesFasterOutwardLaunch(int rotation, float x, float z)
        {
            var hazard = Device(DeviceKind.Bumper, rotation);
            var outward = new Vector3(x, 0, z);
            int until = 0;
            for (int slot = 0; slot < 2; slot++)
            {
                var runner = Standing(x, z);
                runner.Planar = outward * (slot == 0 ? -16 : 20);
                Assert.That(hazard.Apply(0, slot, ref runner, ref until, true), Is.True);
                Assert.That(runner.Planar, Is.EqualTo(outward * (slot == 0 ? 16 : 20)));
                Assert.That(runner.Velocity, Is.EqualTo(runner.Planar + Vector3.UnitY * runner.Vertical));
            }
        }

        [Test]
        public void HeldBumperNeedsSeparationButOtherBumpersAndPlayersCanStillHit()
        {
            var first = Device(DeviceKind.Bumper);
            var second = Device(DeviceKind.Bumper);
            int until = 0;
            for (int tick = 0; tick <= 24; ++tick)
            {
                var runner = Standing();
                Assert.That(first.Apply(tick, 0, ref runner, ref until, true), Is.EqualTo(tick == 0));
            }
            var other = Standing();
            Assert.That(first.Apply(24, 1, ref other, ref until, true), Is.True);
            var combo = Standing();
            Assert.That(second.Apply(24, 0, ref combo, ref until, true), Is.True);
            var leaving = Standing(z: .7f);
            leaving.Velocity = Vector3.UnitZ * 9;
            Assert.That(first.Apply(25, 0, ref leaving, ref until, true), Is.False);
            var returning = Standing(z: .5f);
            returning.Velocity = -Vector3.UnitZ * 9;
            Assert.That(first.Apply(26, 0, ref returning, ref until, true), Is.True);
        }

        [Test]
        public void BlinkAndGravityAreIndependentOfPersonalContacts()
        {
            var deck = Device(DeviceKind.BlinkPlatform);
            Assert.That(deck.At(71).Shaking && deck.At(71).Solid, Is.True);
            Assert.That(deck.At(72).Solid, Is.False);
            Assert.That(deck.At(102).Solid, Is.True);
            var hole = Device(DeviceKind.BlackHole);
            Assert.That(hole.FieldVelocity(Standing()), Is.EqualTo(Vector3.Zero));
            Assert.That(hole.FieldVelocity(Standing(4)), Is.EqualTo(Vector3.Zero));
            Assert.That(hole.FieldVelocity(Standing(1)).X, Is.LessThan(0));
            Assert.That(hole.FieldVelocity(new RunnerPose { Position = new Vector3(1, 5, 0) }),
                Is.EqualTo(Vector3.Zero));
        }

        [Test]
        public void AirborneRunnerIsPushedByTheFanButNotByTheBelt()
        {
            var fan = Device(DeviceKind.Fan, 1);
            var belt = Device(DeviceKind.Conveyor, 1);
            var runner = Standing(1.5f);
            Assert.That(fan.FieldVelocity(runner), Is.EqualTo(Vector3.UnitX * 7));
            Assert.That(belt.FieldVelocity(runner), Is.EqualTo(Vector3.UnitX * 5));
            runner.Grounded = false;
            runner.Position.Y = 1.2f;
            Assert.That(fan.FieldVelocity(runner), Is.EqualTo(Vector3.UnitX * 7));
            Assert.That(belt.FieldVelocity(runner), Is.EqualTo(Vector3.Zero));
            runner.Position.Y = 2;
            Assert.That(fan.FieldVelocity(runner), Is.EqualTo(Vector3.Zero));
            Assert.That(fan.FieldVelocity(Standing(-.2f)), Is.EqualTo(Vector3.Zero));
            Assert.That(fan.FieldVelocity(Standing(5.1f)), Is.EqualTo(Vector3.Zero));
            Assert.That(fan.FieldVelocity(Standing(2, 1.1f)), Is.EqualTo(Vector3.Zero));
        }

        [TestCase(180f)]
        [TestCase(-180f)]
        public void TurntableKeepsItsPassengerOnTheSameRadius(float speed)
        {
            var spec = DeviceSpec.Default(DeviceKind.Turntable);
            spec.AngularSpeed = speed;
            var disc = Device(DeviceKind.Turntable, spec: spec);
            Assert.That(disc.FieldVelocity(Standing(1.5f, 1.5f)), Is.EqualTo(Vector3.Zero));
            var runner = Standing(z: 1.5f);
            for (int tick = 0; tick < RoomSession.TickRate / 2; ++tick)
                runner.Position += disc.FieldVelocity(runner) / RoomSession.TickRate;
            Assert.That(runner.Position.X, Is.EqualTo(1.5f * Math.Sign(speed)).Within(.0001f));
            Assert.That(runner.Position.Z, Is.EqualTo(0f).Within(.0001f));
            runner.Grounded = false;
            Assert.That(disc.FieldVelocity(runner), Is.EqualTo(Vector3.Zero));
        }

        [Test]
        public void CannonSweepsFastShotOnlyOncePerSlotAndReloads()
        {
            var spec = DeviceSpec.Default(DeviceKind.Cannon);
            spec.Speed = 60;
            var cannon = Device(DeviceKind.Cannon, 3, spec: spec);
            int until = 0;
            var runner = Standing(-1.9f);
            Assert.That(cannon.Apply(1, 0, ref runner, ref until, false), Is.False);
            // 포탄 반경과 캡슐 반경의 합보다 양 끝까지의 거리가 크다.
            Assert.That(cannon.Apply(1, 0, ref runner, ref until, true), Is.True);
            Assert.That(runner.Planar.X, Is.EqualTo(-spec.Force));
            Assert.That(runner.Vertical, Is.EqualTo(spec.Lift));
            runner = Standing(-3);
            Assert.That(cannon.Apply(2, 0, ref runner, ref until, true), Is.False);
            Assert.That(cannon.Apply(2, 1, ref runner, ref until, true), Is.True);
            Assert.That(CannonLogic.Shot(spec, 10, out _, out int next), Is.False);
            runner = Standing(-9);
            Assert.That(cannon.Apply(10, 2, ref runner, ref until, true), Is.False);
            runner = Standing(-1.9f);
            Assert.That(cannon.Apply(next + 1, 0, ref runner, ref until, true), Is.True);
        }

        [Test]
        public void MineWarnsBeforeACommonBlastAndRearmsOnce()
        {
            var mine = Device(DeviceKind.Mine, 1);
            int until = 0;
            var owner = Standing();
            var near = Standing(-2);
            var far = Standing(2.61f);
            Assert.That(mine.Apply(1, 1, ref owner, ref until, false), Is.False);
            Assert.That(mine.TriggerTick, Is.EqualTo(-1));
            Assert.That(mine.Apply(1, 1, ref owner, ref until, true), Is.False);
            Assert.That(mine.TriggerTick, Is.EqualTo(1));
            Assert.That(mine.At(6).Shaking && mine.At(6).Solid, Is.True);
            Assert.That(mine.Apply(7, 0, ref near, ref until, true), Is.True);
            Assert.That(mine.Apply(7, 1, ref owner, ref until, true), Is.True);
            Assert.That(mine.Apply(7, 2, ref far, ref until, true), Is.False);
            Assert.That(owner.Planar.X, Is.EqualTo(8));
            Assert.That(near.Planar.X, Is.EqualTo(-8));
            Assert.That(mine.At(7).Shaking && !mine.At(7).Solid, Is.True);
            Assert.That(mine.At(126).Solid, Is.False);
            Assert.That(mine.At(127).Solid, Is.True);
            owner = Standing();
            Assert.That(mine.Apply(127, 1, ref owner, ref until, true), Is.False);
            Assert.That(mine.TriggerTick, Is.EqualTo(127));
        }

        [Test]
        public void PendulumReversesItsKnockbackOnReturnAndHonorsCooldown()
        {
            var spec = DeviceSpec.Default(DeviceKind.Pendulum);
            spec.AngularSpeed = 180;
            var pendulum = Device(DeviceKind.Pendulum, 1, spec: spec);
            var runner = Standing();
            int until = 0;
            Assert.That(pendulum.Apply(1, 0, ref runner, ref until, true), Is.True);
            Assert.That(runner.Planar.X, Is.EqualTo(spec.Force));
            runner = Standing();
            Assert.That(pendulum.Apply(2, 0, ref runner, ref until, true), Is.False);
            Assert.That(pendulum.Apply(15, 1, ref runner, ref until, true), Is.False);
            Assert.That(pendulum.Apply(30, 0, ref runner, ref until, true), Is.True);
            Assert.That(runner.Planar.X, Is.EqualTo(-spec.Force));
        }

        [TestCase(DeviceKind.RotatingHammer)]
        [TestCase(DeviceKind.Pendulum)]
        [TestCase(DeviceKind.TeleportPortal)]
        [TestCase(DeviceKind.FakeFloor)]
        [TestCase(DeviceKind.JumpPad)]
        public void ClientCannotCommitHits(DeviceKind kind)
        {
            var device = Device(kind, exit: Vector3.UnitZ * 10f);
            var runner = Standing();
            int until = 0;
            Assert.That(device.Apply(0, 0, ref runner, ref until, false), Is.False);
            Assert.That(device.TriggerTick, Is.EqualTo(-1));
            Assert.That(until, Is.Zero);
            Assert.That(device.Apply(0, 0, ref runner, ref until, true), Is.True);
        }
    }
}
