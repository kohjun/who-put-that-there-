#if UNITY_EDITOR
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Vec = System.Numerics.Vector3;

namespace WhoPutThatThere.Tests
{
    public sealed class WindupRigTests
    {
        private RunnerVisual model;
        private WindupRig rig;
        private PlayerMotor runner;
        private const float Step = 1f / 60;

        [SetUp]
        public void Create()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Project/Prefabs/Characters/WhoPutThatThereRunner.prefab");
            Assert.That(prefab, Is.Not.Null, "Setup Project를 실행하세요.");
            runner = Object.Instantiate(prefab).GetComponent<PlayerMotor>();
            model = runner.GetComponentInChildren<RunnerVisual>();
            rig = model.GetComponent<WindupRig>();
            Assert.That(rig, Is.Not.Null);
        }

        [TearDown]
        public void Remove()
        {
            if (!runner) return;
            runner.gameObject.SetActive(false);
            Object.Destroy(runner.gameObject);
        }

        [Test]
        public void BothLevelsShareFifteenJointsButNotTheCapsule()
        {
            Assert.That(rig.Valid(), Is.True);
            Assert.That(rig.GetComponentsInChildren<Collider>(true), Is.Empty);
            var lod = rig.GetComponent<LODGroup>().GetLODs();
            Assert.That(lod.Length, Is.EqualTo(2));
            Assert.That(rig.Skin, Is.SameAs(Resources.Load<WindupSkin>(WindupSkin.Resource)));
            var seen = new bool[15];
            for (int i = 0; i < 2; i++)
            {
                System.Array.Clear(seen, 0, seen.Length);
                Assert.That(lod[i].renderers.Length, Is.EqualTo(2));
                foreach (SkinnedMeshRenderer part in lod[i].renderers)
                {
                    Assert.That(part.sharedMesh.bindposes.Length, Is.EqualTo(15));
                    Assert.That(part.bones[0], Is.SameAs(model.transform));
                    foreach (var weight in part.sharedMesh.boneWeights)
                        if (weight.weight0 == 1) seen[weight.boneIndex0] = true;
                }
                Assert.That(seen, Is.All.True);
            }
            Assert.That(rig.Skin.frameFar.vertexCount, Is.LessThan(rig.Skin.frame.vertexCount));
        }

        [UnityEngine.TestTools.UnityTest]
        public System.Collections.IEnumerator ImpactSolvesElbowsWristsKneesAndBootsWithoutMovingMotor()
        {
            var bones = rig.ImpactBones();
            model.enabled = false;
            var impact = new ImpactRig(bones[0], bones[1], bones[2], bones[3], bones[4], rig);
            try
            {
                var pose = runner.CapturePose();
                impact.Begin(new Vector3(9, 5, -6));
                var links = impact.Root.GetComponentsInChildren<CharacterJoint>();
                Assert.That(links.Length, Is.EqualTo(13));
                Assert.That(impact.Root.GetComponentsInChildren<Collider>(), Is.Empty);
                var hand = impact.Root.Find(bones[7].name).GetComponent<CharacterJoint>();
                Assert.That(hand.connectedBody.name, Is.EqualTo(bones[5].name));
                Assert.That(hand.connectedBody.GetComponent<CharacterJoint>().highTwistLimit.limit, Is.Zero.Within(.01f));
                var boot = impact.Root.Find(bones[11].name).GetComponent<CharacterJoint>();
                Assert.That(boot.connectedBody.name, Is.EqualTo(bones[9].name));
                Assert.That(boot.connectedBody.GetComponent<CharacterJoint>().lowTwistLimit.limit, Is.Zero.Within(.01f));
                var first = hand.GetComponent<Rigidbody>().rotation;
                yield return new WaitForFixedUpdate();
                impact.Touchdown(.7f);
                yield return new WaitForFixedUpdate();
                yield return new WaitForFixedUpdate();
                Assert.That(Quaternion.Angle(first, hand.GetComponent<Rigidbody>().rotation), Is.GreaterThan(.1f));
                impact.Blend(1);
                var expected = Quaternion.Inverse(hand.connectedBody.transform.rotation) * hand.transform.rotation;
                Assert.That(Quaternion.Angle(expected, bones[7].localRotation), Is.LessThan(.1f));
                Assert.That(runner.CapturePose(), Is.EqualTo(pose));
                impact.Release();
                Assert.That(impact.Active, Is.False);
            }
            finally { impact.Dispose(); }
        }

        [UnityEngine.TestTools.UnityTest]
        public System.Collections.IEnumerator TurningAnchorPullsTheJointsAndCanBeStruckAgain()
        {
            var bones = rig.ImpactBones();
            model.enabled = false;
            var impact = new ImpactRig(bones[0], bones[1], bones[2], bones[3], bones[4], rig);
            try
            {
                var before = runner.CapturePose();
                impact.Begin(Vector3.right * 12);
                var anchor = impact.Root.Find("Anchor").GetComponent<Rigidbody>();
                var hand = impact.Root.Find(bones[7].name).GetComponent<Rigidbody>();
                for (int n = 1; n <= 6; ++n)
                {
                    impact.Drive(Quaternion.AngleAxis(n * 18, Vector3.forward));
                    yield return new WaitForFixedUpdate();
                }
                Assert.That(Quaternion.Angle(anchor.rotation, Quaternion.identity), Is.GreaterThan(70));
                Assert.That(hand.angularVelocity.sqrMagnitude, Is.Positive);
                impact.Begin(Vector3.left * 12, anchor.rotation);
                yield return new WaitForFixedUpdate();
                impact.Touchdown(.8f);
                impact.Blend(1);
                Assert.That(hand.angularVelocity.magnitude, Is.InRange(.001f, hand.maxAngularVelocity + .01f));
                var elbow = hand.GetComponent<CharacterJoint>().connectedBody;
                var relative = Quaternion.Inverse(elbow.transform.rotation) * hand.transform.rotation;
                Assert.That(Quaternion.Angle(relative, bones[7].localRotation), Is.LessThan(.1f));
                Assert.AreEqual(before, runner.CapturePose());
                Assert.IsEmpty(impact.Root.GetComponentsInChildren<Collider>());
            }
            finally { impact.Dispose(); }
        }

        [Test]
        public void SimpleImpactUsesOnlyFiveJointsAndCanRestartAfterRecovery()
        {
            var bones = rig.ImpactBones();
            var impact = new ImpactRig(bones[0], bones[1], bones[2], bones[3], bones[4], null);
            try
            {
                impact.Begin(Vector3.right * 9);
                Assert.That(impact.Root.GetComponentsInChildren<CharacterJoint>().Length, Is.EqualTo(5));
                impact.Release();
                impact.Begin(-Vector3.forward * 7);
                Assert.That(impact.Active, Is.True);
                Assert.That(runner.GetComponentsInChildren<Rigidbody>(), Is.Empty);
            }
            finally { impact.Dispose(); }
        }

        [Test]
        public void BakedHandTracksTheWristAtBothDistances()
        {
            // Transform 수치가 변해도 잘못 연결된 바인드 포즈라면 실제 메시가 따라오지 않는다.
            var baked = new Mesh();
            try
            {
                var wrist = model.transform.Find("LeftArm/LeftElbow/LeftHand");
                foreach (var level in rig.GetComponent<LODGroup>().GetLODs())
                {
                    var part = (SkinnedMeshRenderer)level.renderers[0];
                    wrist.localRotation = Quaternion.identity;
                    part.BakeMesh(baked);
                    var start = baked.vertices;
                    var weights = part.sharedMesh.boneWeights;
                    Assert.That(start.Length, Is.EqualTo(weights.Length));
                    wrist.localRotation = Quaternion.Euler(-27, 0, 18);
                    part.BakeMesh(baked);
                    var end = baked.vertices;
                    int moving = 0;
                    for (int i = 0; i < start.Length; i++)
                    {
                        if ((start[i] - end[i]).sqrMagnitude < 1e-8f) continue;
                        if (weights[i].boneIndex0 != 9) Assert.Fail("왼손 이외의 부품이 움직였습니다.");
                        moving++;
                    }
                    Assert.That(moving, Is.GreaterThan(10));
                }
            }
            finally { Object.Destroy(baked); }
        }

        [Test]
        public void LegacyPartsStayBakedAndNineNewPartsUseTheRobotAtlas()
        {
            for (int i = 0; i < 4; i++)
                Assert.IsTrue(WindupWardrobe.Head(rig.Skin, i) == rig.Skin.hats[i]);
            for (int i = 0; i < 3; i++)
            {
                Assert.IsTrue(WindupWardrobe.Eyes(rig.Skin, i) == rig.Skin.eyes[i]);
                Assert.IsTrue(WindupWardrobe.Suit(rig.Skin, i) == rig.Skin.patches[i]);
            }

            var meshes = new System.Collections.Generic.HashSet<Mesh>();
            for (int i = 4; i < 8; i++) meshes.Add(WindupWardrobe.Head(rig.Skin, i));
            for (int i = 3; i < 5; i++) meshes.Add(WindupWardrobe.Eyes(rig.Skin, i));
            for (int i = 3; i < 6; i++) meshes.Add(WindupWardrobe.Suit(rig.Skin, i));
            Assert.That(meshes.Count, Is.EqualTo(9));
            foreach (var mesh in meshes)
            {
                Assert.That(mesh.bounds.size.sqrMagnitude, Is.Positive);
                Assert.That(mesh.uv.Length, Is.EqualTo(mesh.vertexCount));
                Assert.That(System.Array.TrueForAll(mesh.uv, p => p.x > 0 && p.x < .75f), Is.True);
            }
        }

        [Test]
        public void PreviewGesturesMoveTheRigWithoutChangingTheMotor()
        {
            var before = runner.CapturePose();
            model.PreparePreview();
            model.SetOutfit(239);
            var arm = model.transform.Find("RightArm");
            var eyes = model.transform.Find("Head/Eyes");
            model.PreviewPose(RobotGesture.Wave, .68f);
            Assert.That(Quaternion.Angle(arm.localRotation, Quaternion.identity), Is.GreaterThan(80));
            model.PreviewPose(RobotGesture.Bow, .7f);
            Assert.That(Quaternion.Angle(model.transform.localRotation, Quaternion.identity), Is.GreaterThan(20));
            model.PreviewPose(RobotGesture.Defeat, .7f);
            var sad = eyes.localScale.y;
            model.PreviewPose(RobotGesture.Victory, .7f);
            Assert.That(eyes.localScale.y, Is.GreaterThan(sad));
            Assert.That(runner.CapturePose(), Is.EqualTo(before));
        }

        [Test]
        public void ExpressionMeshesStayOnTheVisorAndAreSharedAcrossAllFiveEyeStyles()
        {
            var seen = new System.Collections.Generic.HashSet<Mesh>();
            foreach (RobotMood mood in System.Enum.GetValues(typeof(RobotMood)))
            {
                if (mood == RobotMood.Outfit) continue;
                var mesh = WindupFace.Get(mood);
                Assert.IsTrue(seen.Add(mesh));
                Assert.AreSame(mesh, WindupFace.Get(mood));
                Assert.That(mesh.triangles.Length / 3, Is.InRange(1, 440));
                Assert.That(mesh.bounds.min.x, Is.AtLeast(-.27f));
                Assert.That(mesh.bounds.max.x, Is.AtMost(.27f));
                Assert.That(mesh.bounds.min.y, Is.AtLeast(-.11f));
                Assert.That(mesh.bounds.max.y, Is.AtMost(.11f));
                Assert.That(System.Array.TrueForAll(mesh.uv, uv => uv.x > 0 && uv.x < .75f), Is.True);
            }
            Assert.AreEqual(8, seen.Count);
            var before = runner.CapturePose();
            model.PreparePreview();
            var eyes = model.transform.Find("Head/Eyes").GetComponent<MeshFilter>();
            var paint = eyes.GetComponent<MeshRenderer>().sharedMaterial;
            int rendererCount = rig.GetComponentsInChildren<Renderer>(true).Length;
            for (int i = 0; i < RoomOutfit.EyeCount; i++)
            {
                model.SetOutfit(RoomOutfit.Encode(7, i, 5));
                model.PreviewPose(RobotGesture.Victory, .52f);
                Assert.AreSame(WindupFace.Get(RobotMood.Star), eyes.sharedMesh);
                Assert.Greater(model.transform.localPosition.y, .97f);
                model.PreviewPose(RobotGesture.Idle, 0);
                Assert.AreSame(WindupWardrobe.Eyes(rig.Skin, i), eyes.sharedMesh);
                Assert.AreSame(paint, eyes.GetComponent<MeshRenderer>().sharedMaterial);
            }
            Assert.AreEqual(rendererCount, rig.GetComponentsInChildren<Renderer>(true).Length);
            Assert.AreEqual(before, runner.CapturePose());
        }

        [Test]
        public void EveryVisorTriangleFacesTheCameraWithoutAnInvertedInnerCurve()
        {
            foreach (RobotMood mood in System.Enum.GetValues(typeof(RobotMood)))
            {
                if (mood == RobotMood.Outfit) continue;
                var mesh = WindupFace.Get(mood);
                var vertices = mesh.vertices;
                var triangles = mesh.triangles;
                Assert.That(triangles.Length / 3, Is.LessThanOrEqualTo(184), mood.ToString());
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    var a = vertices[triangles[i]];
                    var b = vertices[triangles[i + 1]];
                    var c = vertices[triangles[i + 2]];
                    if (!(Vector3.Cross(b - a, c - a).z > 0)) Assert.Fail($"{mood} 삼각형 {i / 3}");
                }
            }
        }

        [Test]
        public void PreviewCanSeekThroughTheJumpWithoutCarryingAPreviousReaction()
        {
            model.PreparePreview();
            var eyes = model.transform.Find("Head/Eyes");
            var hand = model.transform.Find("RightArm");
            model.PreviewPose(RobotGesture.Victory, .52f);
            var apex = eyes.localPosition;
            var scale = eyes.localScale;
            Assert.Greater(scale.y, 1.15f);
            Assert.Greater(hand.localScale.y, 1.2f);
            model.PreviewPose(RobotGesture.Defeat, .84f);
            Assert.Less(eyes.localPosition.x, -.02f);
            Assert.That(hand.localScale, Is.EqualTo(Vector3.one));
            model.PreviewPose(RobotGesture.Victory, .52f);
            Assert.AreEqual(apex, eyes.localPosition);
            Assert.AreEqual(scale, eyes.localScale);
            model.PreviewPose(RobotGesture.Idle, 0);
            Assert.AreEqual(Vector3.one, eyes.localScale);
            Assert.AreEqual(Vector3.one, hand.localScale);
            Assert.That(eyes.localPosition.y, Is.LessThan(apex.y - .02f));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void HeadReactionResetsOnBothPeersAfterASecondHit(bool remote)
        {
            var body = runner.GetComponent<CharacterController>();
            body.enabled = !remote;
            var eyes = model.transform.Find("Head/Eyes");
            var pose = new RunnerPose { Position = new Vec(500, 20, 500), Grounded = true };
            void Draw(int frames)
            {
                if (remote) runner.DisplayPose(pose);
                else runner.RestorePose(pose);
                var before = runner.CapturePose();
                for (int i = 0; i < frames; i++) model.Animate(Step);
                Assert.AreEqual(before, runner.CapturePose());
            }
            Draw(1);
            var origin = eyes.localPosition;
            pose.Stun = .2f;
            pose.Velocity = Vec.UnitX * 12;
            Draw(6);
            Assert.Less(eyes.localPosition.x, -.02f);
            Assert.Greater(Quaternion.Angle(Quaternion.identity, eyes.localRotation), 5);
            pose.Stun = .34f;
            pose.Velocity *= -1;
            Draw(6);
            Assert.Greater(eyes.localPosition.x, .02f);
            pose = new RunnerPose { Position = pose.Position };
            Draw(1);
            Assert.AreEqual(origin, eyes.localPosition);
            Assert.AreEqual(Quaternion.identity, eyes.localRotation);
            Assert.IsTrue(body.enabled == !remote);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void BubbleShoveAndReleaseRestoreTheSelectedEyesOnBothRunners(bool remote)
        {
            var body = runner.GetComponent<CharacterController>();
            body.enabled = !remote;
            model.SetOutfit(RoomOutfit.Encode(1, 4, 1));
            var eyes = model.transform.Find("Head/Eyes").GetComponent<MeshFilter>();
            var pose = new RunnerPose
            {
                Position = new Vec(500, 20, 500), Trap = TileKind.Bubble, TrapTicks = 19
            };
            void Check(RobotMood mood)
            {
                if (remote) runner.DisplayPose(pose);
                else runner.RestorePose(pose);
                var before = runner.CapturePose();
                model.Animate(Step);
                var expected = mood == RobotMood.Outfit ? WindupWardrobe.Eyes(rig.Skin, 4) : WindupFace.Get(mood);
                Assert.AreSame(expected, eyes.sharedMesh);
                Assert.AreEqual(before, runner.CapturePose());
                Assert.AreEqual(!remote, body.enabled);
            }
            Check(RobotMood.Wide);
            pose.TrapPushed = true;
            Check(RobotMood.Squeeze);
            pose = new RunnerPose { Position = pose.Position, Grounded = true };
            Check(RobotMood.Outfit);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void AirborneImpactBracesOnLandingAndRestoresOutfitEvenAfterStunEnds(bool remote)
        {
            var body = runner.GetComponent<CharacterController>();
            body.enabled = !remote;
            model.SetOutfit(RoomOutfit.Encode(1, 4, 1));
            var eyes = model.transform.Find("Head/Eyes").GetComponent<MeshFilter>();
            var pose = new RunnerPose { Position = new Vec(500, 20, 500), Grounded = true };
            void Draw(int frames, RobotMood mood)
            {
                if (remote) runner.DisplayPose(pose);
                else runner.RestorePose(pose);
                var before = runner.CapturePose();
                for (int i = 0; i < frames; i++) model.Animate(Step);
                var expected = mood == RobotMood.Outfit ? WindupWardrobe.Eyes(rig.Skin, 4) : WindupFace.Get(mood);
                Assert.AreSame(expected, eyes.sharedMesh);
                Assert.AreEqual(before, runner.CapturePose());
                Assert.AreEqual(!remote, body.enabled);
            }
            Draw(1, RobotMood.Outfit);
            pose.Grounded = false;
            pose.Stun = .23f;
            pose.Velocity = Vec.UnitX * 11;
            Draw(3, RobotMood.Squeeze);
            Draw(6, RobotMood.Dizzy);
            pose.Stun = 0;
            pose.Velocity = -Vec.UnitY * 6;
            Draw(4, RobotMood.Outfit);
            pose.Velocity = Vec.Zero;
            pose.Grounded = true;
            Draw(4, RobotMood.Squeeze);
            Draw(9, RobotMood.Wide);
            Draw(15, RobotMood.Outfit);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void ImpactTurnIsSharedByLocalAndRemoteBodiesWithoutRotatingTheirControllers(bool economy)
        {
            using var quality = new VisualBudget();
            quality.Apply(economy);
            Assert.That(VisualBudget.Economy, Is.EqualTo(economy));
            var other = Object.Instantiate(runner);
            try
            {
                var remote = other.GetComponentInChildren<RunnerVisual>();
                other.GetComponent<CharacterController>().enabled = false;
                var pose = new RunnerPose { Position = new Vec(500, 50, 500), Grounded = true };
                void Draw()
                {
                    runner.RestorePose(pose);
                    other.DisplayPose(pose);
                    model.Animate(Step);
                    remote.Animate(Step);
                    Assert.That(Quaternion.Angle(model.transform.localRotation, remote.transform.localRotation),
                        Is.LessThan(.12f));
                    var size = model.transform.localScale;
                    Assert.That(size.x * size.y * size.z, Is.EqualTo(1f).Within(.0001f));
                    Assert.That(Vector3.Distance(size, remote.transform.localScale), Is.LessThan(.0001f));
                    Assert.That(model.transform.localPosition.x,
                        Is.EqualTo(remote.transform.localPosition.x).Within(.0001f));
                    Assert.That(Quaternion.Angle(runner.transform.rotation, Quaternion.identity), Is.LessThan(.1f));
                    Assert.AreEqual(pose.Velocity, other.CapturePose().Velocity);
                    Assert.AreEqual(pose.Velocity, runner.CapturePose().Velocity);
                }
                Draw();
                pose.Grounded = false;
                pose.Velocity = new Vec(13, 4, 0);
                pose.Stun = .35f;
                float lowest = 1;
                var sparks = model.transform.Find("StunSparks");
                for (int i = 0; i < 16; ++i)
                {
                    Draw();
                    if (i == 2)
                    {
                        Assert.That(model.transform.localScale.x, Is.LessThan(.94f));
                        Assert.That(model.transform.localPosition.x, Is.LessThan(-.04f));
                    }
                    if (i == 10) Assert.That(model.transform.localPosition.x, Is.Positive);
                    lowest = Mathf.Min(lowest, model.transform.up.y);
                    Assert.That(sparks.position.y - model.transform.position.y, Is.GreaterThan(.55f));
                }
                Assert.That(lowest, Is.LessThan(-.75f));
                pose = new RunnerPose { Position = pose.Position };
                Draw();
                Assert.IsFalse(model.RagdollActive || remote.RagdollActive);
                Assert.That(model.transform.localPosition.x, Is.Zero.Within(.0001f));
                Assert.That(model.transform.up.y, Is.GreaterThan(.98f));
            }
            finally { Object.Destroy(other.gameObject); }
        }

        [Test]
        public void SprintWidensArmStanceWithoutTurningTheCapsule()
        {
            var shoulder = model.transform.Find("RightArm");
            float Spread(float speed)
            {
                runner.RestorePose(new RunnerPose { Grounded = true, Position = new Vec(500, 20, 500),
                    Velocity = Vec.UnitZ * speed });
                var before = runner.CapturePose();
                float total = 0;
                for (int i = 0; i < 45; i++)
                {
                    model.Animate(Step);
                    if (i >= 15) total += (shoulder.localRotation * Vector3.down).x;
                }
                Assert.AreEqual(before, runner.CapturePose());
                return total / 30;
            }
            float walk = Spread(5.8f);
            Assert.That(Spread(8.6f), Is.GreaterThan(walk + .18f));
        }

        [Test]
        public void UserReplacedEyesAreNotOverwrittenByTheNextEmote()
        {
            var eyes = model.transform.Find("Head/Eyes").GetComponent<MeshFilter>();
            eyes.sharedMesh = rig.Skin.mark;
            Assert.IsFalse(rig.ShowFace(RobotMood.Wink, 1));
            Assert.AreSame(rig.Skin.mark, eyes.sharedMesh);
        }

        [Test]
        public void AllOutfitsSwapOnlyTheIntendedPartsAndPreserveBothTints()
        {
            var eyes = model.transform.Find("Head/Eyes").GetComponent<MeshFilter>();
            var hat = model.transform.Find("Head/Headgear").GetComponent<MeshFilter>();
            var badge = model.transform.Find("Patch").GetComponent<MeshFilter>();
            model.SetTint(Color.cyan);
            for (byte i = 0; i < RoomOutfit.Count; i++)
            {
                model.SetOutfit(i);
                Assert.That(eyes.sharedMesh, Is.SameAs(WindupWardrobe.Eyes(rig.Skin, RoomOutfit.Eyes(i))));
                Assert.That(hat.gameObject.activeSelf, Is.EqualTo(RoomOutfit.Head(i) != 0));
                // 직렬화된 빈 메시 슬롯은 Unity의 null 비교를 사용한다.
                Assert.That(hat.sharedMesh == WindupWardrobe.Head(rig.Skin, RoomOutfit.Head(i)), Is.True, "머리 장식 " + i);
                Assert.That(badge.gameObject.activeSelf, Is.EqualTo(RoomOutfit.Suit(i) != 0));
                Assert.That(badge.sharedMesh == WindupWardrobe.Suit(rig.Skin, RoomOutfit.Suit(i)), Is.True, "작업복 " + i);
            }
            model.SetOutfit(255);
            Assert.That(model.Outfit, Is.EqualTo(RoomOutfit.Count - 1));
            var block = new MaterialPropertyBlock();
            foreach (var level in rig.GetComponent<LODGroup>().GetLODs())
            {
                level.renderers[1].GetPropertyBlock(block);
                Assert.That(block.GetColor("_BaseColor"), Is.EqualTo(Color.cyan));
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void KneeFlexesOnJumpAndTheWristReleasesAfterStrike(bool remote)
        {
            var origin = new Vec(500, 50, 500);
            runner.GetComponent<CharacterController>().enabled = !remote;
            void Set(RunnerPose pose)
            {
                if (remote) runner.DisplayPose(pose);
                else runner.RestorePose(pose);
            }
            Set(new RunnerPose { Position = origin, Grounded = true });
            model.Animate(Step);
            var knee = model.transform.Find("LeftLeg/LeftKnee");
            var wrist = model.transform.Find("RightArm/RightElbow/RightHand");
            Set(new RunnerPose { Position = origin, Velocity = Vec.UnitY * 9, Vertical = 9 });
            for (int i = 0; i < 6; i++) model.Animate(Step);
            Assert.That(Quaternion.Angle(knee.localRotation, Quaternion.identity), Is.GreaterThan(26));
            Set(new RunnerPose { Position = origin, Velocity = Vec.UnitX * 12, Stun = .35f });
            var before = runner.CapturePose();
            for (int i = 0; i < 6; i++) model.Animate(Step);
            Assert.That(Quaternion.Angle(wrist.localRotation, Quaternion.identity), Is.GreaterThan(4));
            Assert.That(runner.CapturePose(), Is.EqualTo(before));
            Set(new RunnerPose { Position = origin });
            model.Animate(Step);
            Assert.That(Quaternion.Angle(wrist.localRotation, Quaternion.identity), Is.LessThan(.05f));
            Assert.That(Quaternion.Angle(knee.localRotation, Quaternion.identity), Is.LessThan(.05f));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void StockModelCanUpgradeInMemoryWithoutReplacingCustomParts(bool custom)
        {
            // 재현용 최소 계층. 기존 프리팹과 생성된 머티리얼은 수정하지 않는다.
            var sample = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sample.transform.SetParent(runner.transform, false);
            sample.SetActive(false);
            var sphere = sample.GetComponent<MeshFilter>().sharedMesh;
            var paint = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Toy_23345A.mat");
            Assert.That(paint, Is.Not.Null);
            var body = new GameObject("WindupRunner");
            body.SetActive(false);
            body.transform.SetParent(runner.transform, false);
            var legacy = body.AddComponent<RunnerVisual>();
            Transform Add(Transform parent, string name, bool part = false)
            {
                var t = new GameObject(name).transform;
                t.SetParent(parent, false);
                if (part)
                {
                    t.gameObject.AddComponent<MeshFilter>().sharedMesh = sphere;
                    t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = paint;
                }
                return t;
            }
            var head = Add(body.transform, "Head");
            var visor = Add(head, "Visor", true);
            visor.localScale = new Vector3(.758f, .457f, .275f);
            Add(head, "Crest", true);
            var hat = Add(head, "HardHat", true);
            if (custom) hat.GetComponent<MeshFilter>().sharedMesh = rig.Skin.mark;
            Add(body.transform, "Indicator", true);
            Add(body.transform, "Overalls", true);
            var limbs = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                limbs[i] = Add(body.transform, rig.Skin.joints[i + 3]);
                Add(limbs[i], i < 2 ? "Mitten" : "Sole", true);
            }
            for (int i = 9; i < 34; i++) Add(body.transform, "Panel", true);
            legacy.Configure(runner, head, Add(head, "Eyes"), Add(body.transform, "WindupKey"),
                limbs[0], limbs[1], limbs[2], limbs[3], new Renderer[] { hat.GetComponent<Renderer>() });
            body.SetActive(true);
            if (custom)
            {
                Assert.That(body.GetComponent<WindupRig>(), Is.Null);
                Assert.That(hat.gameObject.activeInHierarchy, Is.True);
                Assert.That(hat.GetComponent<MeshFilter>().sharedMesh, Is.SameAs(rig.Skin.mark));
            }
            else
            {
                Assert.That(body.GetComponent<WindupRig>().Valid(), Is.True);
                Assert.That(head.gameObject.activeInHierarchy, Is.False);
                Assert.That(body.transform.Find("Head/SignalBeacon"), Is.Not.Null);
                Assert.That(body.transform.Find("LegacyModel/Head"), Is.SameAs(head));
            }
        }

        [Test]
        public void PreviewOfStunnedRunnerIsUprightWithoutPhysicsOrSparks()
        {
            runner.ApplyKnockback(new Vector3(10, 5, 0), .3f);
            model.Animate(Step);
            var preview = Object.Instantiate(model, runner.transform, false);
            preview.PreparePreview();
            Assert.That(preview.enabled, Is.False);
            Assert.That(preview.RagdollActive, Is.False);
            Assert.That(preview.transform.localRotation, Is.EqualTo(Quaternion.identity));
            Assert.That(preview.transform.Find("Head/Eyes").localScale, Is.EqualTo(Vector3.one));
            Assert.That(preview.transform.Find("StunSparks").gameObject.activeSelf, Is.False);
            Assert.That(model.RagdollActive, Is.True);
        }
    }
}
#endif
