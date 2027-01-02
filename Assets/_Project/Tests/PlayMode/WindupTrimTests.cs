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

        [TestCase(false)]
        [TestCase(true)]
        public void TrimPreservesSourceAndRigidPartsButBlendsTheFourSleeves(bool far)
        {
            var stock = Resources.Load<WindupSkin>(WindupSkin.Resource);
            var source = far ? stock.frameFar : stock.frame;
            var before = source.vertices;
            var mesh = WindupTrim.Make(stock, far);
            Assert.IsTrue(mesh);
            try
            {
                Assert.AreSame(source, far ? stock.frameFar : stock.frame);
                CollectionAssert.AreEqual(before, source.vertices);
                Assert.AreEqual(1, mesh.subMeshCount);
                CollectionAssert.AreEqual(source.bindposes, mesh.bindposes);
                Assert.That(mesh.vertexCount - source.vertexCount, Is.InRange(1, far ? 360 : 700));
                var weights = mesh.boneWeights;
                var uv = mesh.uv;
                var pts = mesh.vertices;
                var normals = mesh.normals;
                var faces = mesh.triangles;
                var rigid = new bool[15];
                var joins = new int[15];
                float key = 0;
                for (int i = 0; i < pts.Length; i++)
                {
                    var w = weights[i];
                    int joint = w.boneIndex0;
                    Assert.That(w.weight0 + w.weight1, Is.EqualTo(1).Within(.0001f));
                    Assert.GreaterOrEqual(w.weight0, w.weight1);
                    Assert.AreEqual(0, w.weight2 + w.weight3);
                    int color = Mathf.FloorToInt(uv[i].x * 16);
                    Assert.That(color, Is.InRange(0, 4));
                    if (w.weight1 > 0)
                    {
                        int upper = Mathf.Min(joint, w.boneIndex1);
                        int lower = Mathf.Max(joint, w.boneIndex1);
                        Assert.That(upper, Is.InRange(3, 6));
                        Assert.AreEqual(upper + (upper < 5 ? 4 : 6), lower);
                        Assert.AreEqual(0, color);
                        ++joins[upper];
                    }
                    else
                    {
                        Assert.AreEqual(1, w.weight0);
                        rigid[joint] = true;
                    }
                    if (joint == 2) key = Mathf.Max(key, Mathf.Abs(pts[i].x));
                    if (joint == 13 || joint == 14) Assert.GreaterOrEqual(pts[i].y, -.84f);
                    Assert.That(normals[i].sqrMagnitude, Is.EqualTo(1).Within(.001f));
                }
                Assert.IsTrue(key > .36f && key < .39f, $"태엽 너비 {2 * key}m");
                Assert.That(rigid, Is.All.True);
                for (int i = 3; i <= 6; ++i) Assert.GreaterOrEqual(joins[i], 15);

                // 팔레트 인덱스가 한 면에서 섞이거나 팔·발끼리 피부가 붙으면 안 된다.
                foreach (int angle in new[] { 0, 41, 82 })
                {
                    for (int i = 0; i < pts.Length; ++i)
                    {
                        var w = weights[i];
                        int bone = w.boneIndex0;
                        if (bone < 3 || bone == 9 || bone == 10 || bone > 12) continue;
                        int hinge = bone < 5 ? bone + 4 : bone < 7 ? bone + 6 : bone;
                        float t = bone == hinge ? w.weight0 : w.weight1;
                        var rotation = Quaternion.Euler(hinge < 9 ? -angle : angle, 0, 0);
                        var pivot = stock.pivots[hinge];
                        pts[i] = Vector3.Lerp(pts[i], pivot + rotation * (pts[i] - pivot), t);
                        normals[i] = Vector3.Lerp(normals[i], rotation * normals[i], t);
                    }
                    for (int i = 0; i < faces.Length; i += 3)
                    {
                        int a = faces[i], b = faces[i + 1], c = faces[i + 2];
                        var face = Vector3.Cross(pts[b] - pts[a], pts[c] - pts[a]);
                        if (Vector3.Dot(face, normals[a] + normals[b] + normals[c]) <= 0 ||
                            uv[a] != uv[b] || uv[a] != uv[c] ||
                            Group(weights[a]) != Group(weights[b]) || Group(weights[a]) != Group(weights[c]))
                            Assert.Fail($"거리 {far} 각도 {angle} 면 {i / 3}");
                    }
                    pts = mesh.vertices;
                    normals = mesh.normals;
                }
            }
            finally { Object.Destroy(mesh); }
        }

        private static int Group(BoneWeight weight) => weight.boneIndex0 switch
        {
            7 => 3, 8 => 4, 11 => 5, 12 => 6, _ => weight.boneIndex0
        };

        [TestCase(false)]
        [TestCase(true)]
        public void CustomMeshIsNeverRebuiltAsStock(bool far)
        {
            var copy = Object.Instantiate(Resources.Load<WindupSkin>(WindupSkin.Resource));
            var handmade = Object.Instantiate(far ? copy.frameFar : copy.frame);
            handmade.name = "Handmade";
            if (far) copy.frameFar = handmade;
            else copy.frame = handmade;
            try { Assert.IsNull(WindupTrim.Make(copy, far)); }
            finally
            {
                Object.Destroy(handmade);
                Object.Destroy(copy);
            }
        }

        [Test]
        public void DisplayAndRunnerShareBothTrimsAndReleaseIndependently()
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
                var distant = (SkinnedMeshRenderer)a[1].renderers[0];
                var copy = (SkinnedMeshRenderer)b[1].renderers[0];
                var expected = original.sharedMesh;
                var expectedFar = distant.sharedMesh;
                if (!VisualBudget.Economy && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
                {
                    Assert.AreNotSame(rig.Skin.frame, expected);
                    Assert.AreNotSame(rig.Skin.frameFar, expectedFar);
                    Assert.AreEqual(SkinQuality.Bone2, original.quality);
                    Assert.AreEqual(SkinQuality.Bone2, distant.quality);
                }
                Assert.AreSame(expected, clone.sharedMesh);
                Assert.AreSame(expectedFar, copy.sharedMesh);
                root.SetActive(false);
                Assert.AreSame(rig.Skin.frame, original.sharedMesh);
                Assert.AreSame(rig.Skin.frameFar, distant.sharedMesh);
                Assert.AreEqual(SkinQuality.Bone1, original.quality);
                Assert.AreEqual(SkinQuality.Bone1, distant.quality);
                Assert.AreSame(expected, clone.sharedMesh);
                Assert.AreSame(expectedFar, copy.sharedMesh);
                preview.gameObject.SetActive(false);
                Assert.AreSame(rig.Skin.frame, clone.sharedMesh);
                Assert.AreSame(rig.Skin.frameFar, copy.sharedMesh);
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
