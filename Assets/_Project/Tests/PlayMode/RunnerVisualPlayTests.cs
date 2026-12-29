#if UNITY_EDITOR
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Vec = System.Numerics.Vector3;

namespace WhoPutThatThere.Tests
{
    public sealed class RunnerVisualPlayTests
    {
        private const float Frame = 1f / 60;
        private static readonly Vec Origin = new Vec(500, 50, 500);
        private PlayerMotor runner;
        private RunnerVisual visual;

        [SetUp]
        public void SetUp()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Project/Prefabs/Characters/WhoPutThatThereRunner.prefab");
            Assert.That(prefab, Is.Not.Null, "Setup Project를 실행하세요.");
            runner = Object.Instantiate(prefab).GetComponent<PlayerMotor>();
            visual = runner.GetComponentInChildren<RunnerVisual>();
        }

        [TearDown]
        public void TearDown()
        {
            if (!runner) return;
            runner.gameObject.SetActive(false);
            Object.Destroy(runner.gameObject);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void LocalAndRemoteLandingCompressesOnlyModelThenRecovers(bool remote)
        {
            var controller = runner.GetComponent<CharacterController>();
            controller.enabled = !remote;
            void Set(in RunnerPose pose)
            {
                if (remote) runner.DisplayPose(pose);
                else runner.RestorePose(pose);
            }

            Set(new RunnerPose { Position = Origin + Vec.UnitY, Velocity = -Vec.UnitY * 13, Vertical = -13 });
            visual.Animate(Frame);
            Set(new RunnerPose { Position = Origin, Grounded = true });
            var before = runner.CapturePose();
            for (int i = 0; i < 3; ++i) visual.Animate(Frame);
            Assert.That(visual.transform.localScale.y, Is.InRange(.84f, .89f));
            Assert.That(visual.transform.localScale.x, Is.GreaterThan(1.04f));
            for (int i = 0; i < 40; ++i) visual.Animate(Frame);
            Assert.That(visual.transform.localScale.y, Is.EqualTo(1f).Within(.01f));
            Assert.That(runner.CapturePose(), Is.EqualTo(before));
            Assert.That(controller.enabled, Is.EqualTo(!remote));
        }

        [Test]
        public void DiveLeavesCapsuleUprightAndPortalResetsToStanding()
        {
            runner.RestorePose(new RunnerPose { Position = Origin, Grounded = true });
            visual.Animate(Frame);
            runner.RestorePose(new RunnerPose
            {
                Position = Origin, Velocity = Vec.UnitZ * 12, Dive = .28f, Recovery = .23f, UsedDive = true
            });
            for (int i = 0; i < 10; ++i) visual.Animate(Frame);
            Assert.That(visual.transform.up.z, Is.GreaterThan(.85f));
            Assert.That(runner.transform.up, Is.EqualTo(Vector3.up));
            runner.RestorePose(new RunnerPose { Position = Origin + 5 * Vec.UnitX, Yaw = 90 });
            visual.Animate(Frame);
            Assert.That(visual.transform.up.y, Is.GreaterThan(.99f));
            Assert.That(visual.transform.localScale.y, Is.EqualTo(1f).Within(.01f));
        }

        [TestCase(-1)]
        [TestCase(1)]
        public void SideStrikeTiltsAgainstImpulseAndDoesNotSurviveRespawn(int side)
        {
            runner.RestorePose(new RunnerPose { Position = Origin, Grounded = true });
            visual.Animate(Frame);
            runner.ApplyKnockback(new Vector3(side * 10, 5, 0), .3f);
            for (int i = 0; i < 4; ++i) visual.Animate(Frame);
            Assert.That(visual.RagdollActive, Is.True);
            Assert.That(visual.transform.up.x * side, Is.LessThan(-.05f));
            runner.Respawn(PlayerMotor.ToUnity(Origin), Quaternion.identity);
            visual.Animate(Frame);
            Assert.That(visual.RagdollActive, Is.False);
            Assert.That(visual.transform.up.x, Is.EqualTo(0f).Within(.001f));
        }
    }
}
#endif
