using System.Numerics;
using NUnit.Framework;

namespace WhoPutThatThere.Tests
{
    public sealed class ContactMotionTests
    {
        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void TouchdownImpulseIsSharedAtDifferentFrameRatesAndFiresOnce(int fps)
        {
            float dt = 1f / fps;
            var fall = new RunnerPose { Vertical = -23, Velocity = -Vector3.UnitY * 21 };
            var floor = new RunnerPose { Grounded = true };
            var motion = new RunnerMotion();
            motion.Step(fall, dt, 2.65f);
            Assert.That(motion.ContactForce, Is.Zero);
            motion.Step(floor, dt, 2.65f);
            Assert.That(motion.ContactForce, Is.EqualTo(RunnerMotion.Touchdown(fall)));
            Assert.That(motion.ContactForce, Is.EqualTo(1f));
            for (int i = 0; i < fps; i++)
            {
                motion.Step(floor, dt, 2.65f);
                Assert.That(motion.ContactForce, Is.Zero);
            }
            motion.Step(fall, dt, 2.65f);
            motion.Step(default, dt, 2.65f);
            Assert.That(motion.ContactForce, Is.Zero);
        }

        [Test]
        public void SurfaceJitterAndLedgeGrabsAreQuietWhileHardFallsReachTheirLimit()
        {
            Assert.That(RunnerMotion.Touchdown(new RunnerPose { Vertical = -2 }), Is.Zero);
            Assert.That(RunnerMotion.Touchdown(new RunnerPose { Vertical = -8, Ledge = .4f }), Is.Zero);
            Assert.That(RunnerMotion.Touchdown(new RunnerPose { Vertical = -8, Grounded = true }), Is.Zero);
            Assert.That(RunnerMotion.Touchdown(new RunnerPose { Vertical = -8 }), Is.InRange(.25f, .35f));
            Assert.That(RunnerMotion.Touchdown(new RunnerPose { Vertical = -12.5f }), Is.EqualTo(.5f));
            Assert.That(RunnerMotion.Touchdown(new RunnerPose { Velocity = -Vector3.UnitY * 40 }), Is.EqualTo(1));
        }
    }
}
