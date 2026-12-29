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
