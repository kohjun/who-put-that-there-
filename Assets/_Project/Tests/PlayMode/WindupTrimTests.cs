#if UNITY_EDITOR
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEditor;

namespace WhoPutThatThere.Tests
{
    public sealed class WindupTrimTests
    {
        private const string Prefab = "Assets/_Project/Prefabs/Characters/WhoPutThatThereRunner.prefab";

        [Test]
        public void TrimPreservesSourceAndAddsClosedSingleBoneParts()
        {
            var stock = Resources.Load<WindupSkin>(WindupSkin.Resource);
            var source = stock.frame;
            var mesh = WindupTrim.Make(stock);
            Assert.IsTrue(mesh);
            try
            {
                Assert.AreSame(source, stock.frame);
                Assert.AreEqual(1, mesh.subMeshCount);
                CollectionAssert.AreEqual(source.bindposes, mesh.bindposes);
                Assert.That(mesh.vertexCount - source.vertexCount, Is.InRange(1, 700));
                var weights = mesh.boneWeights;
                var uv = mesh.uv;
                var pts = mesh.vertices;
                var normals = mesh.normals;
                var faces = mesh.triangles;
                var seen = new bool[15];
                for (int i = source.vertexCount; i < pts.Length; i++)
                {
                    Assert.AreEqual(1, weights[i].weight0);
                    int joint = weights[i].boneIndex0;
                    seen[joint] = true;
                    Assert.That(Mathf.FloorToInt(uv[i].x * 16), Is.EqualTo(0).Or.EqualTo(3).Or.EqualTo(4));
                    if (joint == 13 || joint == 14) Assert.GreaterOrEqual(pts[i].y, -.84f);
                }
                foreach (int i in new[] { 0, 2, 9, 10, 13, 14 }) Assert.IsTrue(seen[i]);
                for (int i = (int)source.GetIndexCount(0); i < faces.Length; i += 3)
                {
                    int a = faces[i], b = faces[i + 1], c = faces[i + 2];
                    var face = Vector3.Cross(pts[b] - pts[a], pts[c] - pts[a]);
                    Assert.Greater(Vector3.Dot(face, normals[a] + normals[b] + normals[c]), 0);
                    Assert.AreEqual(weights[a].boneIndex0, weights[b].boneIndex0);
                    Assert.AreEqual(weights[a].boneIndex0, weights[c].boneIndex0);
                }
            }
            finally { Object.Destroy(mesh); }
        }

        [Test]
        public void CustomMeshIsNeverRebuiltAsStock()
        {
            var copy = Object.Instantiate(Resources.Load<WindupSkin>(WindupSkin.Resource));
            copy.frame = Object.Instantiate(copy.frame);
            copy.frame.name = "Handmade";
            try { Assert.IsNull(WindupTrim.Make(copy)); }
            finally
            {
                Object.Destroy(copy.frame);
                Object.Destroy(copy);
            }
        }

        [Test]
        public void DisplayAndRunnerShareOnlyTheNearTrimAndReleaseIndependently()
        {
            var root = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Prefab));
            var rig = root.GetComponentInChildren<WindupRig>();
            var preview = Object.Instantiate(rig);
            var a = rig.GetComponent<LODGroup>().GetLODs();
            var b = preview.GetComponent<LODGroup>().GetLODs();
            var original = (SkinnedMeshRenderer)a[0].renderers[0];
            var clone = (SkinnedMeshRenderer)b[0].renderers[0];
            try
            {
                var expected = original.sharedMesh;
                if (!VisualBudget.Economy && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
                    Assert.AreNotSame(rig.Skin.frame, expected);
                Assert.AreSame(expected, clone.sharedMesh);
                Assert.AreSame(rig.Skin.frameFar, ((SkinnedMeshRenderer)a[1].renderers[0]).sharedMesh);
                root.SetActive(false);
                Assert.AreSame(rig.Skin.frame, original.sharedMesh);
                Assert.AreSame(expected, clone.sharedMesh);
                preview.gameObject.SetActive(false);
                Assert.AreSame(rig.Skin.frame, clone.sharedMesh);
            }
            finally
            {
                Object.Destroy(root);
                Object.Destroy(preview.gameObject);
            }
        }

        [TestCase((int)RobotGesture.Bow, .7f)]
        [TestCase((int)RobotGesture.Idle, 1.07f)]
        [TestCase((int)RobotGesture.Victory, .52f)]
        [TestCase((int)RobotGesture.Cheer, .42f)]
        public void FeetAndShadowsUseTheStandEvenAfterSeeking(int gestureId, float time)
        {
            var root = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(Prefab));
            try
            {
                var model = root.GetComponentInChildren<RunnerVisual>();
                var rig = model.GetComponent<WindupRig>();
                var gesture = (RobotGesture)gestureId;
                var pose = RobotAct.Sample(gesture, time);
                model.PreparePreview();
                model.PreviewPose(gesture, time);
                var stage = model.transform.parent.worldToLocalMatrix;
                var support = pose.Step > 0 ? rig.RightSole : rig.LeftSole;
                var first = StandShadow.Contact(stage, support);
                model.PreviewPose(RobotGesture.Defeat, .86f);
                model.PreviewPose(gesture, time);
                var contact = StandShadow.Contact(stage, support);
                Assert.That(Vector4.Distance(first, contact), Is.LessThan(.001f));
                var floor = (stage * support.localToWorldMatrix).GetRow(1);
                float low = floor.w - .5f * ((Vector3)floor).magnitude;
                Assert.That(low, Is.EqualTo(pose.Lift).Within(.003f));
                if (pose.Lift > .15f) Assert.That(contact.z, Is.LessThan(.05f));
                if (pose.Lift == 0) Assert.That(contact.z, Is.GreaterThan(.99f));
            }
            finally { Object.Destroy(root); }
        }
    }
}
#endif
