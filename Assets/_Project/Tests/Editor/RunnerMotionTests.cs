using System;
using System.Numerics;
using NUnit.Framework;

namespace WhoPutThatThere.Tests
{
    public sealed class RunnerMotionTests
    {
        private const float Dt = 1f / 60f, Stride = 2.65f;

        private static RunnerPose Ground(float speed = 0, float yaw = 0) => new RunnerPose
        {
            Grounded = true, Yaw = yaw, Velocity = Vector3.UnitZ * speed
        };

        private static RunnerPose Air(float vertical) => new RunnerPose
        {
            Velocity = Vector3.UnitY * vertical, Vertical = vertical
        };

        [TestCase(0f)]
        [TestCase(22f)]
        [TestCase(53f)]
        public void StepContactUsesExistingKneeAndPreservesSegmentLengths(float before)
        {
            const float upper = .08316f, lower = .07854f;
            const float radians = (float)Math.PI / 180;
            double Length(float angle) => Math.Sqrt(upper * upper + lower * lower +
                2 * upper * lower * Math.Cos(angle * radians));
            var adjustment = RunnerMotion.TerrainFold(upper, lower, before, .008f);
            Assert.That(adjustment.Thigh, Is.Positive);
            Assert.That(Length(before) - Length(before + adjustment.Knee), Is.EqualTo(.008).Within(.00001));
            var limit = RunnerMotion.TerrainFold(upper, lower, before, .25f);
            Assert.That(before + limit.Knee, Is.InRange(77f, 78.01f));
            Assert.That(RunnerMotion.TerrainFold(0, lower, before, .03f).Knee, Is.Zero);
            Assert.That(RunnerMotion.TerrainFold(upper, lower, before, -.03f).Knee, Is.Zero);
        }

        [TestCase(false, 1f)]
        [TestCase(true, 1f)]
        [TestCase(true, 1.27f)]
        [TestCase(true, 1.52f)]
        public void TwoBoneContactReachesWithoutFoldingBackwards(bool arm, float stretch)
        {
            float upper = arm ? .1334f : .08316f;
            float lower = arm ? .2476f : .07854f;
            const double rad = Math.PI / 180;
            for (int angle = 1; angle <= (arm ? 81 : 77); angle += 2)
            {
                double down = stretch * (upper + lower * Math.Cos(angle * rad));
                double ahead = lower * Math.Sin(angle * rad);
                float reach = (float)Math.Sqrt(down * down + ahead * ahead);
                var solved = RunnerMotion.BendTo(upper, lower, reach, stretch, arm);
                Assert.That(solved.Hinge, Is.EqualTo(arm ? -angle : angle).Within(.01f));
                Assert.That(Math.Tan(solved.Root * rad), Is.EqualTo((arm ? -ahead : ahead) / down).Within(.0001));
            }
            var close = RunnerMotion.BendTo(upper, lower, 0, stretch, arm);
            Assert.That(close.Hinge, Is.EqualTo(arm ? -82 : 78).Within(.01f));
            Assert.Zero(RunnerMotion.BendTo(upper, lower, 10, stretch, arm).Hinge);
            Assert.Zero(RunnerMotion.BendTo(upper, 0, .1f, stretch, arm).Root);
        }

        [TestCase(-1)]
        [TestCase(1)]
        public void HandsShareLandingWeightThenReleaseAfterFeet(int sign)
        {
            var motion = new RunnerMotion();
            motion.Step(Ground(), Dt, Stride);
            var hit = Ground();
            hit.Stun = .22f;
            hit.Velocity = Vector3.UnitX * (sign * 9);
            motion.Step(hit, Dt, Stride);
            Assert.That(motion.PalmLoad(true) + motion.PalmLoad(false), Is.Zero);
            for (int i = 0; i < 7; i++) motion.Step(Ground(), Dt, Stride);
            Assert.That(motion.PalmLoad(sign > 0), Is.GreaterThan(.65f));
            Assert.That(motion.PalmLoad(sign < 0), Is.LessThan(.13f));
            Assert.That(RunnerMotion.ResidualPose(0, 0), Is.EqualTo(1));
            Assert.That(RunnerMotion.ResidualPose(12, .12f), Is.Zero);
            Assert.That(RunnerMotion.ResidualPose(7, .12f), Is.Positive);
            Assert.That(RunnerMotion.ResidualPose(7, .19f), Is.Zero);
            for (int i = 0; i < 16; i++) motion.Step(Ground(), Dt, Stride);
            Assert.That(motion.PalmLoad(true) + motion.PalmLoad(false), Is.Zero);
        }

        [Test]
        public void SupportAlternatesAndBothBootsPlantOnLanding()
        {
            var motion = new RunnerMotion();
            motion.Step(Ground(Stride * 2), 0, Stride);
            Assert.That(motion.Support(true), Is.Zero);
            Assert.That(motion.Support(false), Is.EqualTo(1f));
            for (int i = 0; i < 15; i++) motion.Step(Ground(Stride * 2), Dt, Stride);
            Assert.That(motion.Support(true), Is.EqualTo(1f));
            Assert.That(motion.Support(false), Is.Zero);
            motion.Step(Air(-17), Dt, Stride);
            motion.Step(Ground(Stride * 2), .045f, Stride);
            Assert.That(Math.Min(motion.Support(true), motion.Support(false)), Is.GreaterThan(.96f));
        }

        [Test]
        public void GaitFollowsDistanceAndFreezesOnCarriedOrAirborneRunner()
        {
            var motion = new RunnerMotion();
            for (int i = 0; i < 15; ++i) motion.Step(Ground(Stride * 2), Dt, Stride);
            Assert.That(motion.Phase, Is.EqualTo(.5f).Within(.0001f));
            for (int i = 0; i < 60; ++i)
                motion.Step(new RunnerPose { Grounded = true, Position = Vector3.UnitX * i * .05f }, Dt, Stride);
            var airborne = Air(-4);
            airborne.Velocity.Z = 8;
            motion.Step(airborne, Dt, Stride);
            Assert.That(motion.Phase, Is.EqualTo(.5f).Within(.0001f));
            motion.Step(Ground(8), 0, Stride);
            Assert.That(motion.Phase, Is.EqualTo(.5f).Within(.0001f));
        }

        [Test]
        public void SpeedAndHeadingChangesLeanThenSettleAcrossYawWrap()
        {
            var motion = new RunnerMotion();
            motion.Step(Ground(0, 359), Dt, Stride);
            motion.Step(Ground(5, 1), Dt, Stride);
            Assert.That(motion.Drive, Is.Positive);
            Assert.That(motion.Turn, Is.InRange(.01f, .2f));
            motion.Step(Ground(5, 358), Dt, Stride);
            Assert.That(motion.Turn, Is.Negative);
            for (int i = 0; i < 40; ++i) motion.Step(Ground(5, 358), Dt, Stride);
            motion.Step(Ground(), Dt, Stride);
            Assert.That(motion.Drive, Is.Negative);
            for (int i = 0; i < 40; ++i) motion.Step(Ground(), Dt, Stride);
            Assert.That(Math.Abs(motion.Drive) + Math.Abs(motion.Turn), Is.LessThan(.001f));
        }

        [Test]
        public void InclineFollowsTravelButIgnoresSideSlipAndFirstLandingFrame()
        {
            var motion = new RunnerMotion();
            var climb = Ground(6);
            climb.Velocity.Y = 2;
            motion.Step(Air(-8), Dt, Stride);
            motion.Step(climb, Dt, Stride);
            Assert.That(motion.Grade, Is.Zero);
            for (int i = 0; i < 45; ++i) motion.Step(climb, Dt, Stride);
            Assert.That(motion.Grade, Is.EqualTo(1f / 3f).Within(.001f));
            climb.Velocity.Y = -2;
            for (int i = 0; i < 45; ++i) motion.Step(climb, Dt, Stride);
            Assert.That(motion.Grade, Is.EqualTo(-1f / 3f).Within(.001f));
            climb.Yaw = 90;
            for (int i = 0; i < 45; ++i) motion.Step(climb, Dt, Stride);
            Assert.That(Math.Abs(motion.Grade), Is.LessThan(.001f));
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void LandingsScaleWithDescentReboundOnceAndStop(int fps)
        {
            float dt = 1f / fps;
            var hard = new RunnerMotion();
            var soft = new RunnerMotion();
            var jitter = new RunnerMotion();
            hard.Step(Air(-32), dt, Stride);
            soft.Step(Air(-6), dt, Stride);
            jitter.Step(Air(-1), dt, Stride);
            float peak = 0, low = 0;
            for (int i = 0; i < fps; ++i)
            {
                hard.Step(Ground(), dt, Stride);
                soft.Step(Ground(), dt, Stride);
                jitter.Step(Ground(), dt, Stride);
                peak = Math.Max(peak, hard.Landing);
                low = Math.Min(low, hard.Landing);
                Assert.That(soft.Landing, Is.EqualTo(hard.Landing * .5f).Within(.0001f));
                Assert.That(jitter.Landing, Is.Zero);
            }
            Assert.That(peak, Is.InRange(.9f, 1f));
            Assert.That(low, Is.InRange(-.17f, -.1f));
            Assert.That(hard.Landing, Is.Zero);
        }

        [Test]
        public void SideSlipUsesLocalHeadingAndSettlesWhenControlReturns()
        {
            var motion = new RunnerMotion();
            for (int i = 0; i < 45; ++i) motion.Step(Ground(11, 90), Dt, Stride);
            Assert.That(motion.Slip, Is.InRange(-1f, -.99f));
            for (int i = 0; i < 45; ++i) motion.Step(Ground(11, 270), Dt, Stride);
            Assert.That(motion.Slip, Is.InRange(.99f, 1f));
            for (int i = 0; i < 45; ++i) motion.Step(Ground(11), Dt, Stride);
            Assert.That(Math.Abs(motion.Slip), Is.LessThan(.001f));
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void EachJumpAndStunRecoveryPlaysOnceEvenWhenSnapshotsRepeat(int fps)
        {
            float dt = 1f / fps;
            var motion = new RunnerMotion();
            motion.Step(Ground(), dt, Stride);
            var rising = Air(7);
            for (int jump = 0; jump < 2; ++jump)
            {
                rising.AirJumpUsed = jump == 1;
                float peak = 0;
                for (int i = 0; i < fps / 3; ++i)
                {
                    motion.Step(rising, dt, Stride);
                    peak = Math.Max(peak, motion.Launch);
                }
                Assert.That(peak, Is.InRange(.96f, 1f));
                Assert.That(motion.Launch, Is.Zero);
            }
            var hit = Ground();
            hit.Stun = .5f;
            for (int i = 0; i < fps; ++i) motion.Step(hit, dt, Stride);
            Assert.That(motion.GetUp, Is.Zero);
            float bend = 0;
            for (int i = 0; i < fps; ++i)
            {
                motion.Step(Ground(), dt, Stride);
                bend = Math.Max(bend, motion.GetUp);
            }
            Assert.That(bend, Is.InRange(.96f, 1f));
            Assert.That(motion.GetUp, Is.Zero);
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void AerialHitWaitsForLandingAndRollsOffOnlyTheOldTilt(int fps)
        {
            float dt = 1f / fps;
            var motion = new RunnerMotion();
            motion.Step(Ground(), dt, Stride);
            var hit = Air(4);
            hit.Stun = .3f;
            hit.Velocity.X = 12;
            for (int i = 0; i < fps / 5; i++) motion.Step(hit, dt, Stride);
            Assert.That(motion.StrikeAge, Is.EqualTo(.2f).Within(.0001f));
            Assert.That(motion.StrikeForce, Is.EqualTo(1));
            float tilt = motion.KnockTilt.X;
            for (int i = 0; i < fps / 10; i++) motion.Step(Air(-5), dt, Stride);
            Assert.That(motion.KnockTilt.X / tilt, Is.EqualTo(.29774f).Within(.001f));
            Assert.That(motion.GetUp, Is.Zero);
            for (int i = 0; i < fps / 5; i++) motion.Step(Ground(6), dt, Stride);
            Assert.That(motion.RiseProgress, Is.EqualTo(.2f / .34f).Within(.001f));
            Assert.That(motion.GetUp, Is.GreaterThan(.9f));
            Assert.That(motion.Phase, Is.GreaterThan(.4f));
            for (int i = 0; i < fps; i++) motion.Step(Ground(6), dt, Stride);
            Assert.That(motion.GetUp + motion.RiseProgress, Is.Zero);
            Assert.AreEqual(Vector3.Zero, motion.KnockTilt);
        }

        [Test]
        public void LandingAfterTurningUsesTheWorldImpactAndReleasesForNewInput()
        {
            var motion = new RunnerMotion();
            motion.Step(Ground(), Dt, Stride);
            var hit = Air(8);
            hit.Velocity.Z = 9;
            hit.Stun = .13f;
            motion.Step(hit, Dt, Stride);
            var fall = Air(-10);
            fall.Yaw = 90;
            motion.Step(fall, Dt, Stride);
            Assert.That(motion.AirBrace, Is.GreaterThan(.95f));
            Assert.That(motion.SupportAxis.X, Is.EqualTo(-.9f).Within(.001f));
            Assert.That(motion.SupportAxis.Z, Is.EqualTo(0).Within(.001f));
            var floor = Ground(0, 90);
            for (int i = 0; i < 6; ++i) motion.Step(floor, Dt, Stride);
            Assert.That(motion.Bounce, Is.Positive);
            foreach (var action in new[] { Air(7), new RunnerPose { Dive = .2f },
                         new RunnerPose { TrapTicks = 4 }, default })
            {
                var copy = motion;
                copy.Step(action, Dt, Stride);
                Assert.That(copy.AirBrace + copy.Bounce + copy.GetUp, Is.Zero);
                Assert.AreEqual(Vector3.Zero, copy.SupportAxis);
                for (int i = 0; i < 40; ++i)
                {
                    copy.Step(floor, Dt, Stride);
                    Assert.That(copy.GetUp, Is.Zero);
                }
            }
            for (int i = 0; i < 16; ++i) motion.Step(floor, Dt, Stride);
            Assert.That(motion.PalmLoad(false), Is.GreaterThan(.85f));
            Assert.That(motion.PalmLoad(true), Is.LessThan(.13f));
        }

        [TestCase(30, -1)]
        [TestCase(60, 1)]
        [TestCase(120, -1)]
        public void WeightTransfersFromGloveToOppositeBootAfterSpinAndBounce(int fps, int sign)
        {
            var motion = new RunnerMotion();
            float dt = 1f / fps;
            motion.Step(Ground(), dt, Stride);
            var hit = Air(3);
            hit.Velocity.X = 12 * sign;
            hit.Stun = .11f;
            // 0.51초 회전 중 0.1초 뒤 착지한다. 반동 0.25초는 회전과 겹친다.
            for (int i = 0; i < fps / 10 - 1; ++i) motion.Step(hit, dt, Stride);
            motion.Step(Air(-14), dt, Stride);
            float palm = 0, lean = 0, push = 0;
            for (int i = 1; i <= fps; ++i)
            {
                motion.Step(Ground(), dt, Stride);
                if (motion.Bounce > 0 || motion.TumbleAngle > 0)
                {
                    Assert.That(motion.GetUp, Is.Zero);
                    Assert.AreEqual(Vector3.Zero, motion.WeightShift);
                }
                if (i == fps / 2)
                    Assert.That(motion.RiseProgress, Is.EqualTo(.09f / .34f).Within(.001f));
                palm = Math.Max(palm, motion.PalmLoad(sign > 0));
                lean = Math.Min(lean, sign * motion.WeightShift.X);
                push = Math.Max(push, sign * motion.WeightShift.X);
            }
            Assert.That(palm, Is.GreaterThan(.95f));
            Assert.That(lean, Is.LessThan(-.7f));
            Assert.That(push, Is.GreaterThan(.7f));
            Assert.That(motion.GetUp + motion.AirBrace, Is.Zero);
            Assert.AreEqual(Vector3.Zero, motion.WeightShift);
        }

        [Test]
        public void HangingJumpingOrDivingCancelsThePendingRise()
        {
            foreach (var action in new[] { new RunnerPose { Ledge = 1 },
                new RunnerPose { Dive = .1f }, new RunnerPose { AirJumpUsed = true, Vertical = 6 } })
            {
                var motion = new RunnerMotion();
                motion.Step(new RunnerPose { Stun = .3f, Velocity = Vector3.UnitX * 9 }, Dt, Stride);
                motion.Step(action, Dt, Stride);
                motion.Step(Ground(), Dt, Stride);
                Assert.That(motion.GetUp + motion.RiseProgress, Is.Zero);
            }
        }

        [Test]
        public void LateJumpTuckStopsOnDiveAndHitCancelsGetUpUntilReset()
        {
            var motion = new RunnerMotion();
            motion.Step(Ground(), Dt, Stride);
            motion.Step(Air(-1), Dt, Stride);
            motion.Step(Air(7), Dt, Stride);
            Assert.That(motion.Launch, Is.Positive);
            var diving = Air(6);
            diving.Dive = .2f;
            motion.Step(diving, Dt, Stride);
            Assert.That(motion.Launch, Is.Zero);
            var hit = Ground();
            hit.Stun = .3f;
            motion.Step(hit, Dt, Stride);
            motion.Step(Ground(), Dt, Stride);
            Assert.That(motion.GetUp, Is.Positive);
            motion.Step(hit, Dt, Stride);
            Assert.That(motion.GetUp, Is.Zero);
            motion.Step(default, Dt, Stride);
            Assert.That(motion.GetUp, Is.Zero);
            Assert.That(motion.Launch, Is.Zero);
        }

        [Test]
        public void StunConsumesVelocityChangeOnceInLocalCoordinates()
        {
            var motion = new RunnerMotion();
            var pose = Ground(6, 90);
            motion.Step(pose, Dt, Stride);
            pose.Stun = .35f;
            pose.Velocity += new Vector3(4, 3, -8);
            motion.Step(pose, Dt, Stride);
            Assert.That(motion.Hit && motion.Stunned, Is.True);
            Assert.That(Vector3.Distance(motion.Impact, new Vector3(8, 3, 4)), Is.LessThan(.001f));
            motion.Step(pose, Dt, Stride);
            Assert.That(motion.Hit, Is.False);
            Assert.That(motion.Impact, Is.EqualTo(Vector3.Zero));
            pose.Stun = .1f;
            motion.Step(pose, Dt, Stride);
            pose.Stun = .35f;
            pose.Velocity.X += 9;
            motion.Step(pose, Dt, Stride);
            Assert.That(motion.Hit, Is.True);
            Assert.That(motion.Impact.Z, Is.EqualTo(9f).Within(.001f));
            motion.Step(Ground(), Dt, Stride);
            pose.Velocity = Vector3.UnitY * 5;
            motion.Step(pose, Dt, Stride);
            Assert.That(motion.Hit, Is.True);
            Assert.That(motion.Impact, Is.EqualTo(Vector3.UnitY * 5));
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void SideCompressionAndDiveDoNotRetriggerOnRepeatedSnapshots(int fps)
        {
            float dt = 1f / fps;
            var motion = new RunnerMotion();
            motion.Step(Ground(), dt, Stride);
            var hit = Air(3);
            hit.Velocity.X = 12;
            hit.Stun = .2f;
            for (int n = 0; n < fps / 10; ++n) motion.Step(hit, dt, Stride);
            Assert.That(motion.Crush, Is.EqualTo(.34222f).Within(.0001f));
            Assert.That(motion.CrushBias, Is.EqualTo(1));
            Assert.That(motion.Inertia.X, Is.EqualTo(-motion.Crush));
            for (int n = 0; n < fps / 10; ++n) motion.Step(hit, dt, Stride);
            Assert.That(motion.Inertia.X, Is.Positive);
            for (int n = 0; n < fps / 5; ++n) motion.Step(hit, dt, Stride);
            Assert.AreEqual(Vector3.Zero, motion.Inertia);
            hit.Stun = .5f;
            hit.Velocity.Z = 16;
            motion.Step(hit, dt, Stride);
            Assert.That(motion.CrushBias, Is.EqualTo(-1));
            Assert.That(motion.Inertia.Z, Is.Negative);
            var dive = Air(-3);
            dive.Dive = .24f;
            dive.Recovery = .4f;
            for (int n = 0; n < fps / 10; ++n) motion.Step(dive, dt, Stride);
            Assert.That(motion.Crush, Is.Zero);
            Assert.That(motion.DiveReach, Is.InRange(.94f, .95f));
            for (int n = 0; n < fps / 4; ++n) motion.Step(dive, dt, Stride);
            Assert.That(motion.DiveReach, Is.Zero);
            motion.Step(new RunnerPose { Grounded = true, Recovery = .2f }, dt, Stride);
            Assert.That(motion.PushUp, Is.EqualTo(1f));
            motion.Step(default, dt, Stride);
            Assert.That(motion.Crush + motion.DiveReach + motion.PushUp, Is.Zero);
        }

        [TestCase(.08316f, .07854f)]
        [TestCase(.1f, .1f)]
        [TestCase(.08f, .13f)]
        public void FoldingLegUsesBothSegmentLengthsAndKeepsFootUnderHip(float upper, float lower)
        {
            var bend = RunnerMotion.Fold(upper, lower, 1);
            Assert.That(bend.Knee, Is.InRange(77f, 78f));
            float radians = (float)Math.PI / 180f;
            double thigh = radians * bend.Thigh, shin = radians * (bend.Knee - bend.Thigh);
            Assert.That(upper * Math.Sin(thigh) - lower * Math.Sin(shin), Is.Zero.Within(.00001));
            Assert.That(upper * Math.Cos(thigh) + lower * Math.Cos(shin),
                Is.EqualTo(.78f * (upper + lower)).Within(.004f));
            Assert.That(RunnerMotion.Fold(upper, lower, 2).Knee, Is.EqualTo(bend.Knee));
            Assert.That(RunnerMotion.Fold(upper, lower, -.1f).Knee, Is.Zero);
            Assert.That(RunnerMotion.Fold(0, lower, 1).Knee, Is.Zero);
        }

        [TestCase(184f)]
        [TestCase(330f)]
        [TestCase(16f)]
        public void HingeMotionIsIndependentOfFrameSubdivision(float stiffness)
        {
            float At(int steps)
            {
                var hinge = new RunnerMotion.Hinge();
                hinge.Hit(170);
                for (int i = 0; i < steps; ++i) hinge.Step(.1f / steps, stiffness, 28);
                return hinge.Step(0, stiffness, 28);
            }
            float expected = At(1);
            Assert.That(expected, Is.InRange(5f, 12f));
            Assert.That(At(3), Is.EqualTo(expected).Within(.0001f));
            Assert.That(At(6), Is.EqualTo(expected).Within(.0001f));
            Assert.That(At(12), Is.EqualTo(expected).Within(.0001f));
            var limited = new RunnerMotion.Hinge();
            limited.Hit(-9000);
            Assert.That(limited.Step(.035f, stiffness, 28), Is.EqualTo(-28));
            Assert.That(limited.Step(.01f, stiffness, 28), Is.GreaterThan(-28));
        }

        [Test]
        public void DivePausesStrideAndFollowsActualRecoveryDuration()
        {
            var motion = new RunnerMotion();
            var pose = Ground(12);
            pose.Dive = .2f;
            pose.Recovery = .4f;
            motion.Step(pose, Dt, Stride);
            Assert.That(motion.Diving, Is.True);
            Assert.That(motion.Phase, Is.Zero);
            Assert.That(motion.Recovery, Is.Zero);
            pose.Dive = 0;
            pose.Recovery = .2f;
            motion.Step(pose, Dt, Stride);
            Assert.That(motion.Diving, Is.False);
            Assert.That(motion.Recovery, Is.EqualTo(.5f).Within(.001f));
            motion.Step(Ground(), Dt, Stride);
            Assert.That(motion.Recovery, Is.Zero);
        }

        [Test]
        public void HangingIsNotIdleOrLandingAndSpawnResetsThePose()
        {
            var motion = new RunnerMotion();
            motion.Step(Air(-14), Dt, Stride);
            Assert.That(motion.FallSpeed, Is.EqualTo(14));
            var pose = new RunnerPose { Ledge = 1.4f };
            Assert.That(motion.Step(pose, Dt, Stride), Is.False);
            Assert.That(motion.Hanging, Is.True);
            Assert.That(motion.Grounded, Is.False);
            Assert.That(motion.FallSpeed, Is.Zero);
            motion.Step(Ground(), Dt, Stride);
            Assert.That(motion.Landing, Is.Zero);
            motion.Step(pose, Dt, Stride);
            Assert.That(motion.Step(default, Dt, Stride), Is.True);
            Assert.That(motion.Hanging, Is.False);
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void KnockdownRecoversAndLargeFallsBendMoreThanShortJumps(int fps)
        {
            float dt = 1f / fps;
            var motion = new RunnerMotion();
            motion.Step(Ground(), dt, Stride);
            var hit = Ground();
            hit.Stun = .3f;
            hit.Velocity = Vector3.UnitX * 11;
            for (int n = 0; n < fps / 4; ++n) motion.Step(hit, dt, Stride);
            Assert.That(motion.KnockTilt.X, Is.GreaterThan(.9f));
            motion.Step(Ground(), dt, Stride);
            Assert.That(motion.KnockTilt.X, Is.InRange(.6f, .94f));
            for (int n = 0; n < fps; ++n) motion.Step(Ground(), dt, Stride);
            Assert.That(motion.KnockTilt, Is.EqualTo(Vector3.Zero));
            motion.Step(Air(-10), dt, Stride);
            motion.Step(Ground(), dt, Stride);
            Assert.That(motion.HardLanding, Is.Zero);
            motion.Step(Air(-32), dt, Stride);
            motion.Step(Ground(), dt, Stride);
            Assert.That(motion.HardLanding, Is.GreaterThan(.6f));
            for (int n = 0; n < fps; ++n) motion.Step(Ground(), dt, Stride);
            Assert.That(motion.HardLanding, Is.Zero);
        }

        [Test]
        public void StepRiseDampsAbruptGroundHeightChangesButDoesNotCarryIntoAir()
        {
            var motion = new RunnerMotion();
            motion.Step(Ground(5), Dt, Stride);
            var step = Ground(5);
            step.Velocity.Y = 20;
            motion.Step(step, Dt, Stride);
            Assert.That(motion.StepRise, Is.EqualTo(.24f));
            motion.Step(Ground(5), Dt, Stride);
            Assert.That(motion.StepRise, Is.InRange(.15f, .23f));
            motion.Step(Air(6), Dt, Stride);
            Assert.That(motion.StepRise, Is.Zero);
        }

        [Test]
        public void StrongHitRollsInLocalSpaceAtTheSameRateAcrossRenderFrequencies()
        {
            float At(int fps, float force, float yaw, Vector3 expectedAxis)
            {
                var motion = new RunnerMotion();
                float dt = 1f / fps;
                motion.Step(Ground(), dt, Stride);
                var hit = Air(4);
                hit.Yaw = yaw;
                hit.Stun = .17f;
                hit.Velocity.Z = force;
                for (int i = 0; i < fps / 5; i++)
                {
                    motion.Step(hit, dt, Stride);
                    Assert.AreEqual(i == 0, motion.Hit);
                    Assert.That(Vector3.Distance(expectedAxis, motion.TumbleAxis), Is.LessThan(.001f));
                }
                float angle = motion.TumbleAngle;
                for (int i = 0; i < fps; i++) motion.Step(hit, dt, Stride);
                Assert.That(motion.TumbleAngle + motion.Tuck, Is.Zero);
                return angle;
            }
            float normal = At(30, 11, 0, -Vector3.UnitX);
            Assert.That(normal, Is.InRange(150, 260));
            Assert.That(At(60, -11, 0, Vector3.UnitX), Is.EqualTo(normal).Within(.01));
            Assert.That(At(120, 11, 90, -Vector3.UnitZ), Is.EqualTo(normal).Within(.01));
            Assert.Greater(At(60, 19, 0, -Vector3.UnitX), normal);
            Assert.AreEqual(0, At(30, 7, 0, Vector3.Zero));
            Assert.AreEqual(0, At(60, 0, 0, Vector3.Zero));
        }

        [Test]
        public void NewHitRedirectsTheRollAndMovementSkillsCancelIt()
        {
            var motion = new RunnerMotion();
            var hit = Air(3);
            hit.Velocity.X = 12;
            hit.Stun = .17f;
            motion.Step(hit, Dt, Stride);
            Assert.AreEqual(Vector3.UnitZ, motion.TumbleAxis);
            hit.Stun = .4f;
            hit.Velocity.X = -12;
            motion.Step(hit, Dt, Stride);
            Assert.That(motion.Hit, Is.True);
            Assert.AreEqual(-Vector3.UnitZ, motion.TumbleAxis);
            foreach (var next in new[] {new RunnerPose { Dive = .1f }, new RunnerPose { Ledge = .1f },
                new RunnerPose { AirJumpUsed = true }, new RunnerPose { TrapTicks = 3 }, default })
            {
                var copy = motion;
                copy.Step(next, Dt, Stride);
                Assert.AreEqual(0, copy.Tuck + copy.TumbleAngle + copy.Bounce);
            }
        }

        [Test]
        public void FirstContactAfterKnockbackCompressesBeforeOneRebound()
        {
            var motion = new RunnerMotion();
            var hit = Air(3);
            hit.Velocity.Z = -18;
            hit.Stun = .12f;
            motion.Step(hit, Dt, Stride);
            motion.Step(Air(-11), Dt, Stride);
            motion.Step(Ground(), Dt, Stride);
            Assert.AreEqual(0, motion.Bounce);
            Assert.That(motion.Landing, Is.Positive);
            for (int n = 0; n < 8; ++n) motion.Step(Ground(), Dt, Stride);
            Assert.That(motion.Bounce, Is.InRange(.9f, 1f));
            for (int n = 0; n < 30; ++n) motion.Step(Ground(), Dt, Stride);
            Assert.That(motion.Bounce + motion.TumbleAngle, Is.Zero);
            motion.Step(Air(-11), Dt, Stride);
            for (int n = 0; n < 15; ++n)
            {
                motion.Step(Ground(), Dt, Stride);
                Assert.That(motion.Bounce, Is.Zero);
            }
        }

        [Test]
        public void SpawnPortalAndCountdownDiscardPriorStunAndFall()
        {
            var motion = new RunnerMotion();
            motion.Step(Ground(6), Dt, Stride);
            var fall = Air(-15);
            fall.Stun = .2f;
            motion.Step(fall, Dt, Stride);
            var spawn = new RunnerPose { Position = new Vector3(3, .1f, 15), Yaw = 270 };
            Assert.That(motion.Step(spawn, Dt, Stride), Is.True);
            Assert.That(motion.Stunned || motion.Hit, Is.False);
            Assert.That(motion.Phase, Is.Zero);
            Assert.That(motion.Grounded, Is.True);
            Assert.That(motion.Step(spawn, Dt, Stride), Is.False);
            motion.Step(Ground(0, 270), Dt, Stride);
            Assert.That(motion.Landing, Is.Zero);
        }
    }
}
