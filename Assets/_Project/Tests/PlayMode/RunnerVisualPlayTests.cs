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

        [TestCase(false)]
        [TestCase(true)]
        public void IndependentBootsFollowStepAndRisingCrossSlopeWithoutChangingPose(bool remote)
        {
            var platform = new GameObject("Boot test").AddComponent<BoxCollider>();
            var step = new GameObject("Step test").AddComponent<BoxCollider>();
            var rig = visual.GetComponent<WindupRig>();
            var controller = runner.GetComponent<CharacterController>();
            controller.enabled = !remote;
            var position = PlayerMotor.ToUnity(Origin);
            platform.size = new Vector3(3, .2f, 3);
            step.size = new Vector3(1, .1f, 2);
            void Draw()
            {
                Physics.SyncTransforms();
                var pose = new RunnerPose { Position = PlayerMotor.ToNumerics(position), Grounded = true };
                if (remote) runner.DisplayPose(pose);
                else runner.RestorePose(pose);
                var before = runner.CapturePose();
                for (int i = 0; i < 9; i++) visual.Animate(Frame);
                Assert.AreEqual(before, runner.CapturePose());
                Assert.AreEqual(!remote, controller.enabled);
            }
            try
            {
                platform.transform.position = position - Vector3.up * .1f;
                step.transform.position = position + new Vector3(-.5f, .05f, 0);
                Draw();
                Assert.IsTrue(visual.SupportedLeft && visual.SupportedRight);
                float gap = rig.LeftSole.position.y - rig.RightSole.position.y;
                Assert.That(gap, Is.EqualTo(.1f).Within(.015f));
                Assert.That(Quaternion.Angle(rig.LeftSole.parent.parent.localRotation, Quaternion.identity),
                    Is.GreaterThan(25f));

                step.isTrigger = true;
                platform.transform.rotation = Quaternion.Euler(0, 0, 17);
                var normal = platform.transform.up;
                platform.transform.position = position - normal * .1f;
                Draw();
                Assert.That(Vector3.Dot(normal, rig.LeftSole.up), Is.GreaterThan(.98f));
                Assert.That(Vector3.Dot(normal, rig.RightSole.up), Is.GreaterThan(.98f));
                var left = rig.LeftSole.position;
                var right = rig.RightSole.position;
                Assert.That(right.y - left.y, Is.GreaterThan(.045f));
                Assert.That(Mathf.Abs(Vector3.Dot(normal, left - right)), Is.LessThan(.025f));

                position += Vector3.up * .17f;
                platform.transform.position = position - normal * .1f;
                Draw();
                Assert.That(rig.LeftSole.position.y - left.y, Is.EqualTo(.17f).Within(.015f));
                visual.SetDistance(60 * 60);
                visual.Animate(Frame);
                Assert.IsFalse(visual.SupportedLeft || visual.SupportedRight);
                visual.SetDistance(0);
                platform.enabled = false;
                Draw();
                Assert.IsFalse(visual.SupportedLeft || visual.SupportedRight);
            }
            finally
            {
                step.enabled = platform.enabled = false;
                Object.Destroy(step.gameObject);
                Object.Destroy(platform.gameObject);
            }
        }

        [TestCase(false, 1)]
        [TestCase(true, -1)]
        public void BraceCrossesToOtherBootOnlyAfterReboundWithoutMovingCapsule(bool remote, int side)
        {
            var controller = runner.GetComponent<CharacterController>();
            controller.enabled = !remote;
            void Draw(RunnerPose pose, int frames)
            {
                if (remote) runner.DisplayPose(pose);
                else runner.RestorePose(pose);
                var before = runner.CapturePose();
                for (int i = 0; i < frames; i++) visual.Animate(Frame);
                Assert.AreEqual(before, runner.CapturePose());
                Assert.AreEqual(!remote, controller.enabled);
                Assert.AreEqual(Vector3.up, runner.transform.up);
            }

            var ground = new RunnerPose { Grounded = true, Position = Origin };
            Draw(ground, 1);
            Draw(new RunnerPose { Position = Origin + Vec.UnitY, Stun = .2f,
                Velocity = new Vec(9 * side, 8, 0), Vertical = 8 }, 3);
            Draw(new RunnerPose { Position = Origin + Vec.UnitY, Velocity = -Vec.UnitY * 10, Vertical = -10 }, 20);
            Assert.IsFalse(visual.RagdollActive);
            Draw(ground, 8);
            Assert.That(visual.transform.localPosition.x, Is.Zero.Within(.001f));
            Draw(ground, 13);
            Assert.That(visual.transform.localPosition.x * side, Is.LessThan(-.02f));
            Draw(ground, 8);
            Assert.That(visual.transform.localPosition.x * side, Is.GreaterThan(.02f));
            Draw(ground, 20);
            Assert.That(visual.transform.localPosition.x, Is.Zero.Within(.001f));
        }

        [Test]
        public void GloveUsesOnlySolidGroundAndReleasesTheShoulder()
        {
            var floor = new GameObject("Palm support").AddComponent<BoxCollider>();
            var contact = new GloveContact();
            try
            {
                runner.RestorePose(new RunnerPose { Position = Origin, Grounded = true });
                visual.Animate(Frame);
                var wrist = visual.GetComponent<WindupRig>().Hand(true);
                var shoulder = wrist.parent.parent;
                var rotation = shoulder.localRotation;
                var scale = shoulder.localScale;
                float level = shoulder.position.y - .47f;
                floor.transform.position = new Vector3(shoulder.position.x, level - .05f, shoulder.position.z);
                floor.size = new Vector3(2, .1f, 2);
                floor.isTrigger = true;
                Physics.SyncTransforms();
                var reach = new Vector3(-.08f, 0, .1f);
                contact.Brace(wrist, reach, level, runner.GroundMask, 1);
                Assert.AreEqual(scale, shoulder.localScale);
                floor.isTrigger = false;
                Physics.SyncTransforms();
                contact.Brace(wrist, reach, level, runner.GroundMask, 1);
                var palm = wrist.TransformPoint(Vector3.down * .095f);
                Assert.That(palm.y, Is.EqualTo(level + .14f).Within(.02f));
                Assert.That(Quaternion.Angle(rotation, shoulder.localRotation), Is.GreaterThan(1));
                contact.Restore();
                Assert.That(Quaternion.Angle(rotation, shoulder.localRotation), Is.LessThan(.1f));
                Assert.AreEqual(scale, shoulder.localScale);
            }
            finally
            {
                contact.Restore();
                floor.enabled = false;
                Object.Destroy(floor.gameObject);
            }
        }

        [TestCase(4f, false)]
        [TestCase(10f, true)]
        public void AirborneWristCoastsOnlyWhenFasterThanItsParent(float speed, bool coasts)
        {
            var rig = visual.GetComponent<WindupRig>();
            var bones = rig.ImpactBones();
            var proxy = new ImpactRig(bones[0], bones[1], bones[2], bones[3], bones[4], rig);
            try
            {
                proxy.Begin(Vector3.right * 9);
                var wrist = bones[7];
                var joint = proxy.Root.Find(wrist.name).GetComponent<CharacterJoint>();
                joint.connectedBody.angularVelocity = Vector3.forward * 4;
                joint.GetComponent<Rigidbody>().angularVelocity = Vector3.forward * speed;
                var before = wrist.localRotation;
                proxy.Recover(true);
                Assert.IsFalse(proxy.Active);
                proxy.Settle(.06f);
                float travel = Quaternion.Angle(before, wrist.localRotation);
                if (coasts) Assert.That(travel, Is.InRange(3f, 4f));
                else Assert.That(travel, Is.LessThan(.1f));
                proxy.RestorePose();
                proxy.Settle(.15f);
                Assert.That(Quaternion.Angle(before, wrist.localRotation), Is.LessThan(.1f));
            }
            finally { proxy.Dispose(); }
        }

        [Test]
        public void InterruptedStunKeepsVisibleWristThenRestoresLivePoseWithoutFeedback()
        {
            var rig = visual.GetComponent<WindupRig>();
            var bones = rig.ImpactBones();
            var proxy = new ImpactRig(bones[0], bones[1], bones[2], bones[3], bones[4], rig);
            try
            {
                proxy.Begin(Vector3.right * 9);
                var wrist = bones[7];
                wrist.localRotation = Quaternion.Euler(-12, 0, 56);
                var fallen = wrist.localRotation;
                proxy.Recover();
                Assert.IsFalse(proxy.Active);
                var live = Quaternion.Euler(0, 10, -15);
                wrist.localRotation = live;
                proxy.Settle(Frame);
                Assert.That(Quaternion.Angle(fallen, wrist.localRotation), Is.LessThan(3));
                proxy.RestorePose();
                Assert.That(Quaternion.Angle(live, wrist.localRotation), Is.LessThan(.1f));
                proxy.Settle(.2f);
                Assert.That(Quaternion.Angle(live, wrist.localRotation), Is.LessThan(.1f));
            }
            finally { proxy.Dispose(); }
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
