#if UNITY_EDITOR
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace WhoPutThatThere.Tests
{
    public sealed class WindupShellTests
    {
        [TestCase(false)]
        [TestCase(true)]
        public void ShellRoundsBothLodsWithoutMovingSocketsOrChangingSkinning(bool far)
        {
            var stock = Resources.Load<WindupSkin>(WindupSkin.Resource);
            var source = far ? stock.suitFar : stock.suit;
            var before = source.vertices;
            var mesh = WindupShell.Make(stock, far);
            Assert.IsTrue(mesh);
            try
            {
                CollectionAssert.AreEqual(before, source.vertices);
                CollectionAssert.AreEqual(source.boneWeights, mesh.boneWeights);
                CollectionAssert.AreEqual(source.bindposes, mesh.bindposes);
                CollectionAssert.AreEqual(source.uv, mesh.uv);
                CollectionAssert.AreEqual(source.triangles, mesh.triangles);
                var points = mesh.vertices;
                var pattern = mesh.uv3;
                Assert.IsEmpty(source.uv3);
                Assert.AreEqual(points.Length, pattern.Length);
                var normals = mesh.normals;
                var joints = mesh.boneWeights;
                var faces = mesh.triangles;
                int rounded = 0, fixedFront = 0;
                for (int i = 0; i < points.Length; ++i)
                {
                    Assert.AreEqual(new Vector2(points[i].x, points[i].y), pattern[i]);
                    bool head = joints[i].boneIndex0 == 1;
                    if (before[i].z >= (head ? .338f : .244f))
                    {
                        Assert.AreEqual(before[i], points[i]);
                        ++fixedFront;
                    }
                    if (before[i].z < -.2f && Vector3.Distance(before[i], points[i]) > .01f) ++rounded;
                    Assert.That(normals[i].sqrMagnitude, Is.EqualTo(1).Within(.001f));
                }
                Assert.Greater(rounded, 0);
                Assert.Greater(fixedFront, 0);
                for (int i = 0; i < faces.Length; i += 3)
                {
                    int a = faces[i], b = faces[i + 1], c = faces[i + 2];
                    var face = Vector3.Cross(points[b] - points[a], points[c] - points[a]);
                    Assert.Greater(Vector3.Dot(face, normals[a] + normals[b] + normals[c]), 0);
                }
            }
            finally { Object.Destroy(mesh); }
        }

        [Test]
        public void CustomAndSharedShellsKeepTheirOwnLifetime()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Project/Prefabs/Characters/WhoPutThatThereRunner.prefab");
            var root = Object.Instantiate(prefab);
            var rig = root.GetComponentInChildren<WindupRig>();
            var preview = Object.Instantiate(rig);
            var a = rig.GetComponent<LODGroup>().GetLODs();
            var b = preview.GetComponent<LODGroup>().GetLODs();
            var custom = Object.Instantiate(rig.Skin.suit);
            try
            {
                var near = (SkinnedMeshRenderer)a[0].renderers[1];
                var far = (SkinnedMeshRenderer)a[1].renderers[1];
                var clone = (SkinnedMeshRenderer)b[0].renderers[1];
                Assert.AreSame(near.sharedMesh, clone.sharedMesh);
                if (!VisualBudget.Economy && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null &&
                    near.sharedMaterial.shader.name == "WhoPutThatThere/WindupFinish")
                {
                    Assert.AreNotSame(rig.Skin.suit, near.sharedMesh);
                    Assert.AreNotSame(rig.Skin.suitFar, far.sharedMesh);
                }
                near.sharedMesh = custom;
                root.SetActive(false);
                Assert.AreSame(rig.Skin.suitFar, far.sharedMesh);
                Assert.AreSame(custom, near.sharedMesh);
                preview.gameObject.SetActive(false);
                Assert.AreSame(rig.Skin.suit, clone.sharedMesh);
            }
            finally
            {
                Object.Destroy(root);
                Object.Destroy(preview.gameObject);
                Object.Destroy(custom);
            }
        }

        [TestCase(0f)]
        [TestCase(.7f)]
        [TestCase(1.57f)]
        public void StrideReversesArmsAndRollButKeepsTheSameCompression(float phase)
        {
            float swing = Mathf.Sin(phase), crossing = Mathf.Cos(phase);
            var a = RobotAct.Stride(swing, crossing, 1);
            var b = RobotAct.Stride(-swing, -crossing, 1);
            Assert.AreEqual(a.LeftReach, b.RightReach);
            Assert.AreEqual(a.Left, b.Right);
            Assert.AreEqual(a.LeftPitch, b.RightPitch);
            Assert.AreEqual(a.Crouch, b.Crouch);
            Assert.AreEqual(a.Tilt, -b.Tilt);
            Assert.AreEqual(a.Twist, -b.Twist);
            Assert.That(a.LeftReach + a.RightReach, Is.InRange(0, .161f));
            Assert.AreEqual(default(RobotAct), RobotAct.Stride(swing, crossing, 0));
        }
    }
}
#endif
