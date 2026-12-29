#if UNITY_EDITOR
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace WhoPutThatThere.Tests
{
    public sealed class ToyDeviceTests
    {
        private GameObject fixture;

        [SetUp]
        public void Setup() => fixture = new GameObject("ToyDeviceFixture");

        [TearDown]
        public void Cleanup()
        {
            fixture.SetActive(false);
            Object.Destroy(fixture);
        }

        private DeviceView Spawn(DeviceKind kind, bool preview = false)
        {
            var view = DeviceView.Spawn(kind, DeviceSpec.Default(kind), 0, false, preview);
            Assert.That(view, Is.Not.Null, kind + " 프리팹이 없습니다. Setup Project를 실행하세요.");
            view.transform.SetParent(fixture.transform, false);
            view.Show(Vector3.up * 200, 0, true, false, true);
            return view;
        }

        private static MeshFilter Trim(DeviceView view)
        {
            var parts = System.Array.FindAll(view.GetComponentsInChildren<MeshFilter>(true),
                p => p.name == ToyDeviceShell.Part);
            Assert.That(parts.Length, Is.EqualTo(1), view.name);
            return parts[0];
        }

        [Test]
        public void EveryMachineHasItsOwnGeometryAndSharesItWithPreview()
        {
            var meshes = new HashSet<Mesh>();
            Material palette = null;
            for (int i = 0; i < DeviceSpec.Count; i++)
            {
                var kind = (DeviceKind)i;
                var placed = Spawn(kind);
                var preview = Spawn(kind, true);
                var trim = Trim(placed);
                var ghost = Trim(preview);
                var mesh = trim.sharedMesh;
                Assert.That(ghost.sharedMesh, Is.SameAs(mesh), kind.ToString());
                Assert.That(meshes.Add(mesh), Is.True, kind.ToString());
                Assert.That(mesh.vertexCount, Is.InRange(24, 1600));
                Assert.That(mesh.uv.Length, Is.EqualTo(mesh.vertexCount));
                Assert.That(mesh.subMeshCount, Is.EqualTo(1));
                CheckGeometry(mesh);
                Assert.That(trim.GetComponent<Collider>(), Is.Null);
                if (!palette) palette = trim.GetComponent<MeshRenderer>().sharedMaterial;
                Assert.That(trim.GetComponent<MeshRenderer>().sharedMaterial, Is.SameAs(palette));
                var ghostRenderer = ghost.GetComponent<MeshRenderer>();
                Assert.That(ghostRenderer.sharedMaterial, Is.SameAs(preview.PreviewMaterial(true)));
                preview.Show(Vector3.zero, 0, true, false, false);
                Assert.That(ghostRenderer.sharedMaterial, Is.SameAs(preview.PreviewMaterial(false)));
                Assert.That(trim.GetComponent<MeshRenderer>().sharedMaterial, Is.SameAs(palette));
            }
        }

        private static void CheckGeometry(Mesh mesh)
        {
            var vertices = mesh.vertices;
            var normals = mesh.normals;
            var triangles = mesh.triangles;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                int a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
                var cross = Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]);
                if (!(Vector3.Dot(cross, normals[a]) > 0 && Vector3.Dot(cross, normals[b]) > 0 &&
                      Vector3.Dot(cross, normals[c]) > 0))
                    Assert.Fail(mesh.name + "의 삼각형 방향 또는 넓이가 잘못되었습니다. " + (i / 3));
            }
        }

        [TestCase(DeviceKind.Mine, "Cross")]
        [TestCase(DeviceKind.ElectricFloor, "Spark")]
        public void CrossingMarksHaveTwoDistinctHeights(DeviceKind kind, string shape)
        {
            var view = Spawn(kind);
            var heights = new HashSet<float>();
            foreach (var part in view.GetComponentsInChildren<MeshFilter>(true))
                if (part.name == shape) heights.Add(part.transform.localPosition.y);
            Assert.That(heights.Count, Is.EqualTo(2));
        }

        [TestCase(DeviceKind.MovingPlatform)]
        [TestCase(DeviceKind.MovingWall)]
        public void PlacementMarkChangesShapeAndIncludesTravel(DeviceKind kind)
        {
            var spec = DeviceSpec.Default(kind);
            var view = Spawn(kind, true);
            var outline = view.transform.Find("Footprint").GetComponent<MeshFilter>();
            var sign = view.transform.Find("BuildMark").GetComponent<MeshFilter>();
            Assert.That(outline.transform.localScale.z, Is.EqualTo(spec.Depth + spec.Travel));
            Assert.That(outline.transform.localPosition.z, Is.EqualTo(spec.Travel / 2));
            var allowed = sign.sharedMesh;
            var solid = outline.sharedMesh;
            view.Show(Vector3.zero, 90, true, false, false);
            Assert.That(outline.sharedMesh, Is.Not.SameAs(solid));
            Assert.That(sign.sharedMesh, Is.Not.SameAs(allowed));
            view.Show(Vector3.zero, 180, true, false, true);
            Assert.That(outline.sharedMesh, Is.SameAs(solid));
            Assert.That(sign.sharedMesh, Is.SameAs(allowed));
        }

        [TestCase(DeviceKind.Mine, "Body/PressurePlate")]
        [TestCase(DeviceKind.BlinkPlatform, "Body")]
        [TestCase(DeviceKind.FakeFloor, "Body")]
        [TestCase(DeviceKind.ElectricFloor, "Body/Charge")]
        public void InactivePartAlsoHidesItsTrim(DeviceKind kind, string parent)
        {
            var view = Spawn(kind);
            var trim = Trim(view);
            Assert.That(trim.transform.parent, Is.SameAs(view.transform.Find(parent)));
            view.Show(Vector3.zero, 0, false, false, true);
            Assert.That(trim.gameObject.activeInHierarchy, Is.False);
            view.Show(Vector3.zero, 0, true, false, true);
            Assert.That(trim.gameObject.activeInHierarchy, Is.True);
        }

        [Test]
        public void AttachingTwiceDoesNotDuplicateOrEditSourceAndSkipsReplacedModel()
        {
            const DeviceKind kind = DeviceKind.MovingPlatform;
            var source = DeviceDefinition.Load(kind).Prefab;
            var plate = source.transform.Find("Body/Plate").GetComponent<MeshFilter>();
            var primitive = plate.sharedMesh;
            var view = Spawn(kind);
            var body = view.transform.Find("Body");
            var trim = Trim(view);
            ToyDeviceShell.Fit(kind, view.transform, body);
            Assert.That(Trim(view), Is.SameAs(trim));
            Assert.That(body.Find("Plate").GetComponent<MeshFilter>().sharedMesh, Is.Not.SameAs(primitive));
            Assert.That(plate.sharedMesh, Is.SameAs(primitive));

            var replacement = Object.Instantiate(source, fixture.transform);
            var customBody = replacement.transform.Find("Body");
            var customPlate = customBody.Find("Plate").GetComponent<MeshFilter>();
            customPlate.sharedMesh = trim.sharedMesh;
            ToyDeviceShell.Fit(kind, replacement.transform, customBody);
            Assert.That(customPlate.sharedMesh, Is.SameAs(trim.sharedMesh));
            Assert.That(customBody.Find(ToyDeviceShell.Part), Is.Null);
        }
    }
}
#endif
