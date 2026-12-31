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
            var rig = visual.GetComponent<WindupRig>();
            var knee = rig.LeftSole.parent.parent;
            Assert.That(Quaternion.Angle(knee.localRotation, Quaternion.identity), Is.GreaterThan(20f));
            Assert.That(Vector3.Dot(rig.LeftSole.up, Vector3.up), Is.GreaterThan(.85f));
            Assert.That(Vector3.Dot(rig.RightSole.up, Vector3.up), Is.GreaterThan(.85f));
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
            var arm = visual.transform.Find("LeftArm");
            Assert.That(arm.localScale.y, Is.GreaterThan(1.2f));
            Assert.That(runner.transform.up, Is.EqualTo(Vector3.up));
            runner.RestorePose(new RunnerPose { Position = Origin + 5 * Vec.UnitX, Yaw = 90 });
            visual.Animate(Frame);
            Assert.That(visual.transform.up.y, Is.GreaterThan(.99f));
            Assert.That(arm.localScale.y, Is.EqualTo(1f).Within(.001f));
            Assert.That(visual.transform.localScale.y, Is.EqualTo(1f).Within(.01f));
        }

        [TestCase(-1)]
        [TestCase(1)]
        public void SideStrikeTiltsAgainstImpulseAndDoesNotSurviveRespawn(int side)
        {
            runner.RestorePose(new RunnerPose { Position = Origin, Grounded = true });
            visual.Animate(Frame);
            runner.ApplyKnockback(new Vector3(side * 10, 5, 0), .3f);
            var before = runner.CapturePose();
            for (int i = 0; i < 4; ++i) visual.Animate(Frame);
            Assert.That(visual.RagdollActive, Is.True);
            Assert.That(visual.transform.up.x * side, Is.LessThan(-.05f));
            var sparks = visual.transform.Find("StunSparks");
            var mast = visual.transform.Find("Head/SignalBeacon/Mast");
            var bulb = mast.Find("Bulb").GetComponent<Renderer>();
            var tint = new MaterialPropertyBlock();
            bulb.GetPropertyBlock(tint);
            Assert.That(tint.GetColor("_BaseColor").r, Is.GreaterThan(.9f));
            Assert.That(sparks.gameObject.activeSelf, Is.True);
            Assert.That((mast.localRotation * Vector3.up).x * side, Is.LessThan(-.1f));
            Assert.That(runner.CapturePose(), Is.EqualTo(before));
            runner.Respawn(PlayerMotor.ToUnity(Origin), Quaternion.identity);
            visual.Animate(Frame);
            Assert.That(visual.RagdollActive, Is.False);
            Assert.That(visual.transform.up.x, Is.EqualTo(0f).Within(.001f));
            Assert.That(sparks.gameObject.activeSelf, Is.False);
            Assert.That(Quaternion.Angle(mast.localRotation, Quaternion.identity), Is.LessThan(.01f));
            bulb.GetPropertyBlock(tint);
            Assert.That(tint.GetColor("_BaseColor").g, Is.GreaterThan(.9f));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ReplicaBindsSignalsOnceWithOrWithoutExistingDecoration(bool legacy)
        {
            var staging = new GameObject("ReplicaStaging");
            staging.SetActive(false);
            try
            {
                var copy = Object.Instantiate(runner, staging.transform, false);
                copy.GetComponent<CharacterController>().enabled = false;
                var model = copy.GetComponentInChildren<RunnerVisual>(true);
                var head = model.transform.Find("Head");
                if (legacy)
                {
                    head.Find("SignalBeacon").SetParent(staging.transform, false);
                    model.transform.Find("StunSparks").SetParent(staging.transform, false);
                }
                staging.SetActive(true);
                model.PrepareSignal();
                model.PrepareSignal();
                Assert.That(head.childCount, Is.EqualTo(visual.transform.Find("Head").childCount));
                Assert.That(model.transform.childCount, Is.EqualTo(visual.transform.childCount));
                var beacon = head.Find("SignalBeacon");
                Assert.That(beacon.GetComponentsInChildren<Collider>(true), Is.Empty);
                Assert.That(model.transform.Find("StunSparks").GetComponentsInChildren<Collider>(true), Is.Empty);
                var bulb = beacon.Find("Mast/Bulb");
                var shared = visual.transform.Find("Head/SignalBeacon/Mast/Bulb");
                Assert.That(bulb.GetComponent<Renderer>().sharedMaterial,
                    Is.SameAs(shared.GetComponent<Renderer>().sharedMaterial));
                copy.DisplayPose(new RunnerPose { Position = Origin, Grounded = true });
                model.Animate(Frame);
                float baseline = bulb.localScale.y;
                copy.DisplayPose(new RunnerPose { Position = Origin, Velocity = Vec.UnitY * 7, Vertical = 7 });
                for (int i = 0; i < 6; ++i) model.Animate(Frame);
                Assert.That(bulb.localScale.y, Is.GreaterThan(1.2f * baseline));
                Assert.That(shared.localScale.y, Is.EqualTo(baseline).Within(.001f));
                Assert.That(copy.GetComponent<CharacterController>().enabled, Is.False);
            }
            finally
            {
                staging.SetActive(false);
                Object.Destroy(staging);
            }
        }

        [Test]
        public void ReplacementMeshesSkipOptionalDecorationsWithoutDisablingMovement()
        {
            var staging = new GameObject("ReplacementModel");
            staging.SetActive(false);
            try
            {
                var copy = Object.Instantiate(runner, staging.transform, false);
                var model = copy.GetComponentInChildren<RunnerVisual>(true);
                var head = model.transform.Find("Head");
                head.Find("SignalBeacon").SetParent(staging.transform, false);
                model.transform.Find("StunSparks").SetParent(staging.transform, false);
                var replacement = head.Find("Mark").GetComponent<MeshFilter>().sharedMesh;
                var visor = head.Find("Visor").GetComponent<MeshFilter>();
                visor.sharedMesh = replacement;
                staging.SetActive(true);
                copy.RestorePose(new RunnerPose { Position = Origin, Velocity = Vec.UnitZ * 12, Dive = .2f });
                model.Animate(Frame);
                Assert.That(model.transform.up.z, Is.GreaterThan(.85f));
                Assert.That(visor.sharedMesh, Is.SameAs(replacement));
                Assert.That(head.Find("SignalBeacon"), Is.Null);
                Assert.That(model.transform.Find("StunSparks"), Is.Null);
            }
            finally
            {
                staging.SetActive(false);
                Object.Destroy(staging);
            }
        }
    }
}
#endif
