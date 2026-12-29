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
                Assert.That(eyes.sharedMesh, Is.SameAs(rig.Skin.eyes[RoomOutfit.Eyes(i)]));
                Assert.That(hat.gameObject.activeSelf, Is.EqualTo(RoomOutfit.Head(i) != 0));
                Assert.That(hat.sharedMesh, Is.SameAs(rig.Skin.hats[RoomOutfit.Head(i)]));
                Assert.That(badge.gameObject.activeSelf, Is.EqualTo(RoomOutfit.Suit(i) != 0));
                Assert.That(badge.sharedMesh, Is.SameAs(rig.Skin.patches[RoomOutfit.Suit(i)]));
            }
            model.SetOutfit(255);
            Assert.That(model.Outfit, Is.EqualTo(35));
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
