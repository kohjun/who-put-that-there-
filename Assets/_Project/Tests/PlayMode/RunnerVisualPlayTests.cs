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

        [Test]
        public void ToeFindsNextStepAndHeelFindsLastEdgeWithoutLeavingAResidualPose()
        {
            runner.RestorePose(new RunnerPose { Position = Origin, Grounded = true });
            visual.Animate(Frame);
            var sole = visual.GetComponent<WindupRig>().LeftSole;
            var start = sole.position;
            float level = runner.transform.position.y;
            var floor = new GameObject("Deck").AddComponent<BoxCollider>();
            var step = new GameObject("Toe").AddComponent<BoxCollider>();
            var foot = new BootContact();
            try
            {
                floor.size = new Vector3(2, .2f, 2);
                floor.transform.position = new Vector3(start.x, level - .1f, start.z);
                step.size = new Vector3(.3f, .1f, .1f);
                step.transform.position = new Vector3(start.x, level + .05f, start.z + .135f);
                Physics.SyncTransforms();
                foot.Probe(sole, level, runner.GroundMask, 1, 1, true);
                foot.Plant(0);
                Assert.Less(sole.up.z, -.18f);
                Assert.Greater(sole.position.y, start.y + .01f);
                foot.Restore();
                Assert.Less(Vector3.Distance(sole.position, start), .0001f);
                floor.enabled = false;
                step.transform.position = new Vector3(start.x, level - .05f, start.z - .105f);
                Physics.SyncTransforms();
                foot.Probe(sole, level, runner.GroundMask, 1, 1, true);
                Assert.AreEqual(1, foot.Support);
                foot.Restore();
                step.isTrigger = true;
                Physics.SyncTransforms();
                foot.Probe(sole, level, runner.GroundMask, 1, 1, true);
                Assert.Zero(foot.Support);
            }
            finally
            {
                foot.Restore();
                floor.enabled = step.enabled = false;
                Object.Destroy(floor.gameObject);
                Object.Destroy(step.gameObject);
            }
        }

        [Test]
        public void PlatformContactTracksSmallLateralMotionAndLetsGoAtDiscontinuities()
        {
            runner.RestorePose(new RunnerPose { Position = Origin, Grounded = true });
            visual.Animate(Frame);
            var sole = visual.GetComponent<WindupRig>().RightSole;
            var floor = new GameObject("Shuttle").AddComponent<BoxCollider>();
            float level = runner.transform.position.y;
            var contact = new BootContact();
            float Slide(float metres)
            {
                contact.Restore();
                floor.transform.position += Vector3.right * metres;
                Physics.SyncTransforms();
                contact.Probe(sole, level, runner.GroundMask, 1, 1);
                contact.Plant(0);
                return sole.position.x;
            }
            try
            {
                floor.size = new Vector3(3, .2f, 2);
                floor.transform.position = runner.transform.position - Vector3.up * .1f;
                float x = Slide(0);
                Assert.That(Slide(.02f) - x, Is.EqualTo(.02f).Within(.002f));
                Assert.That(Slide(.06f) - x, Is.InRange(.023f, .03f));
                Assert.That(Slide(.5f) - x, Is.Zero.Within(.002f));
            }
            finally
            {
                contact.Restore();
                floor.enabled = false;
                Object.Destroy(floor.gameObject);
            }
        }

        [TestCase(false, false)]
        [TestCase(true, false)]
        [TestCase(false, true)]
        [TestCase(true, true)]
        public void BothHandsMeetActualWallOrLedgeWithoutAffectingMotor(bool remote, bool hanging)
        {
            var rig = visual.GetComponent<WindupRig>();
            var controller = runner.GetComponent<CharacterController>();
            var wall = new GameObject("Hand rail").AddComponent<BoxCollider>();
            Vector3 origin = PlayerMotor.ToUnity(Origin);
            try
            {
                wall.size = new Vector3(2, 1, .4f);
                wall.transform.position = origin + new Vector3(0, .46f, .625f);
                Physics.SyncTransforms();
                controller.enabled = !remote;
                var pose = new RunnerPose { Position = Origin, Grounded = !hanging, Ledge = hanging ? 1 : 0 };
                if (remote) runner.DisplayPose(pose);
                else runner.RestorePose(pose);
                var original = runner.CapturePose();
                for (int i = 0; i < 20; ++i) visual.Animate(Frame);
                foreach (bool left in new[] { true, false })
                {
                    var hand = rig.Hand(left);
                    var arm = hand.parent.parent;
                    var palm = hand.TransformPoint(GloveContact.Centre(rig.HeroGloves, left));
                    float z = hanging ? .305f : .425f - (rig.HeroGloves ? .15f : .14f);
                    float y = hanging ? origin.y + 1.04f : arm.position.y - .07f;
                    Assert.That(palm.z - origin.z, Is.EqualTo(z).Within(.02f));
                    Assert.That(palm.y, Is.EqualTo(y).Within(.02f));
                    Assert.That(arm.localScale.y, Is.LessThanOrEqualTo(LimbIK.ReachLimit));
                    Assert.That(Mathf.DeltaAngle(0, hand.parent.localEulerAngles.x), Is.InRange(-82.1f, .1f));
                }
                Assert.AreEqual(original, runner.CapturePose());
                Assert.AreEqual(!remote, controller.enabled);
                visual.SetDistance(60 * 60);
                visual.Animate(Frame);
                Assert.That(rig.Hand(true).parent.parent.localScale.y,
                    Is.EqualTo(hanging ? 1.23f : 1f).Within(.01f));
            }
            finally
            {
                wall.enabled = false;
                Object.Destroy(wall.gameObject);
            }
        }

        [TestCase(true, true)]
        [TestCase(false, true)]
        [TestCase(false, false)]
        public void CompressedBodyStillReachesPalmButCannotStretchBeyondLimit(bool left, bool hero)
        {
            var rig = visual.GetComponent<WindupRig>();
            var hand = rig.Hand(left);
            var shoulder = hand.parent.parent;
            var centre = GloveContact.Centre(hero, left);
            visual.transform.localScale = new Vector3(1.12f, .77f, 1.08f);
            visual.transform.localRotation = Quaternion.Euler(24, 36, -11);
            Vector3 axis = visual.transform.TransformVector(new Vector3(left ? -.2f : .2f, -.7f, .6f).normalized);
            Vector3 goal = shoulder.position + axis * .38f;
            LimbIK.Solve(hand, goal, 1, centre);
            Assert.That(Vector3.Distance(hand.TransformPoint(centre), goal), Is.LessThan(.001f));
            Assert.That(Mathf.DeltaAngle(0, hand.parent.localEulerAngles.x), Is.LessThan(-5));
            LimbIK.Solve(hand, shoulder.position + axis * 2, 1, centre);
            Assert.That(shoulder.localScale.y, Is.EqualTo(LimbIK.ReachLimit).Within(.001f));
            Assert.That(Quaternion.Angle(Quaternion.identity, hand.parent.localRotation), Is.LessThan(.1f));
            Assert.That(Vector3.Distance(hand.TransformPoint(centre), shoulder.position), Is.LessThan(.8f));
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
                var elbow = wrist.parent.localRotation;
                var glove = wrist.localRotation;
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
                Assert.That(Quaternion.Angle(elbow, wrist.parent.localRotation), Is.LessThan(.1f));
                Assert.That(Quaternion.Angle(glove, wrist.localRotation), Is.LessThan(.1f));
                Assert.AreEqual(scale, shoulder.localScale);
            }
            finally
            {
                contact.Restore();
                floor.enabled = false;
                Object.Destroy(floor.gameObject);
            }
        }

        [TestCase(5, 25, 0)]
        [TestCase(6, -127, -85)]
        [TestCase(9, -28, 0)]
        [TestCase(10, 123, 82)]
        public void HingeLimitsPreventReverseBendEvenWhenTwisted(int bone, float given, float limit)
        {
            var pose = Quaternion.AngleAxis(32, Vector3.forward) * Quaternion.AngleAxis(given, Vector3.right);
            var solved = ImpactRig.LimitHinge(bone, pose);
            var expected = Quaternion.AngleAxis(9, Vector3.forward) * Quaternion.AngleAxis(limit, Vector3.right);
            Assert.That(Quaternion.Angle(solved, expected), Is.LessThan(.1f));
        }

        [Test]
        public void RecoveryGivesLegsBackToSupportBeforeHandsAndNeverRewindsAtAnEdge()
        {
            var bones = visual.GetComponent<WindupRig>().ImpactBones();
            var proxy = new ImpactRig(bones[0], bones[1], bones[2], bones[3], bones[4],
                visual.GetComponent<WindupRig>());
            try
            {
                proxy.Begin(Vector3.back * 8);
                bones[9].localRotation = Quaternion.Euler(60, 0, 0);
                bones[5].localRotation = Quaternion.Euler(-60, 0, 0);
                proxy.Recover();
                bones[5].localRotation = bones[9].localRotation = Quaternion.identity;
                proxy.Settle(.07f, true);
                Assert.That(Quaternion.Angle(Quaternion.identity, bones[9].localRotation), Is.LessThan(.1f));
                Assert.That(Quaternion.Angle(Quaternion.identity, bones[5].localRotation), Is.GreaterThan(20));
                proxy.RestorePose();
                proxy.Settle(Frame);
                Assert.That(Quaternion.Angle(Quaternion.identity, bones[9].localRotation), Is.LessThan(.1f));
            }
            finally { proxy.Dispose(); }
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
