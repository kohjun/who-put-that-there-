#if UNITY_EDITOR
using NUnit.Framework;
using UnityEngine;
using NVector3 = System.Numerics.Vector3;

namespace WhoPutThatThere.Tests
{
    public sealed class MotionCameraTests
    {
        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void SameSprintHasSameLensAtDifferentFrameRates(int hz)
        {
            var state = new CameraReaction();
            var pose = new RunnerPose { Grounded = true, Velocity = 15 * NVector3.UnitX };
            state.Step(pose, 0);
            state.Step(pose, .1f);
            Assert.AreEqual(0, state.SpeedBlend, "발판 이동은 질주가 아니다");
            pose.Planar = 8.6f * NVector3.UnitX;
            for (int i = 0; i < hz / 2; i++) state.Step(pose, 1f / hz);
            Assert.That(state.SpeedBlend, Is.EqualTo(.64f * (1 - Mathf.Exp(-.5f / .15f))).Within(.001f));
            pose.Position += NVector3.UnitZ * 16;
            state.Step(pose, 1f / hz);
            Assert.AreEqual(0, state.SpeedBlend);
            Assert.AreEqual(0, state.ImpactBlend);
        }

        [Test]
        public void LandingLoadsThenReleasesAndDoesNotReplayOnGround()
        {
            var state = new CameraReaction();
            state.Step(new RunnerPose { Vertical = -24 }, 0);
            var pose = new RunnerPose { Grounded = true };
            state.Step(pose, .042f);
            Assert.That(state.ImpactBlend, Is.EqualTo(.72f).Within(.001f));
            for (int i = 0; i < 15; ++i) state.Step(pose, .02f);
            Assert.AreEqual(0, state.ImpactBlend);
        }

        [Test]
        public void SpeedAndStrikeNeverAccumulateAndReleaseTheSharedLens()
        {
            var rig = new GameObject("SpeedLens");
            var player = new GameObject("Runner");
            try
            {
                var runner = player.AddComponent<PlayerMotor>();
                runner.GetComponent<CharacterController>().enabled = false;
                var pose = new RunnerPose { Position = new NVector3(650, 60, 650), Grounded = true,
                    Planar = NVector3.UnitZ * 12, Velocity = NVector3.UnitZ * 12 };
                runner.DisplayPose(pose);
                var lens = rig.AddComponent<Camera>();
                lens.enabled = false;
                lens.fieldOfView = 63;
                var camera = rig.AddComponent<RaceCamera>();
                camera.Reaction = 1;
                camera.Configure(player.transform);
                camera.Snap();
                var facing = rig.transform.rotation;
                for (int n = 0; n < 100; n++) camera.Place(.02f);
                Assert.That(lens.fieldOfView, Is.EqualTo(69f).Within(.01f));
                camera.Snap();
                Assert.That(lens.fieldOfView, Is.EqualTo(63f).Within(.001f));
                pose.Stun = .2f;
                pose.Velocity = NVector3.UnitX * 15;
                runner.DisplayPose(pose);
                camera.Place(.042f);
                Assert.That(lens.fieldOfView, Is.InRange(60.5f, 61f));
                Assert.That(Quaternion.Angle(facing, rig.transform.rotation), Is.LessThan(.01f));
                camera.Reaction = 0;
                Assert.That(lens.fieldOfView, Is.EqualTo(63f).Within(.001f));
                camera.Reaction = 1;
                camera.Place(.02f);
                camera.enabled = false;
                Assert.That(lens.fieldOfView, Is.EqualTo(63f).Within(.001f));
                camera.enabled = true;
                pose.Stun = 0;
                runner.DisplayPose(pose);
                camera.Place(.02f);
                lens.fieldOfView = 51;
                camera.enabled = false;
                Assert.That(lens.fieldOfView, Is.EqualTo(51f).Within(.001f), "설치 시점 보존");
            }
            finally
            {
                Object.Destroy(rig);
                Object.Destroy(player);
            }
        }
    }
}
#endif
