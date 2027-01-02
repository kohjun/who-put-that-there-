using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace WhoPutThatThere.Tests
{
    public sealed class MapTrapVisualTests
    {
        [Test]
        public void EachTrapHasItsOwnSolidMeshAndSharesItAcrossCopies()
        {
            using var kit = new MapTrapModel.Kit();
            var shapes = new List<Vector3[]>();
            foreach (TileKind kind in System.Enum.GetValues(typeof(TileKind)))
            {
                if (!CourseTile.At(kind, 0, 0).IsTrap) continue;
                var mesh = kit.Head(kind);
                Assert.That(kit.Head(kind), Is.SameAs(mesh));
                Assert.That(mesh.subMeshCount, Is.EqualTo(1));
                Assert.That(mesh.vertexCount, Is.InRange(10, 4000), kind.ToString());
                Assert.That(mesh.uv.Length, Is.EqualTo(mesh.vertexCount));
                Assert.That(mesh.normals.Length, Is.EqualTo(mesh.vertexCount));
                var vertices = mesh.vertices;
                Assert.That(shapes.Any(copy => copy.SequenceEqual(vertices)), Is.False, kind.ToString());
                shapes.Add(vertices);
                var triangles = mesh.triangles;
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    var a = vertices[triangles[i]];
                    var b = vertices[triangles[i + 1]];
                    var c = vertices[triangles[i + 2]];
                    if (!(Vector3.Cross(b - a, c - a).sqrMagnitude > 1e-13f))
                        Assert.Fail($"{kind} 면 {i / 3}의 넓이를 확인하세요.");
                }
            }
            Assert.That(shapes.Count, Is.EqualTo(12));
        }

        [Test]
        public void SignalTracksTheSameTicksAsTheRulesAndCanRewind()
        {
            using var kit = new MapTrapModel.Kit();
            var obj = new GameObject("TrapStand");
            try
            {
                var model = new MapTrapModel(obj.transform);
                var head = obj.transform.Find("TrapHead");
                var ring = obj.transform.Find("TrapBoundary").GetComponent<MeshFilter>();
                foreach (TileKind kind in System.Enum.GetValues(typeof(TileKind)))
                {
                    if (!CourseTile.At(kind, 0, 0).IsTrap) continue;
                    model.Show(kit, kind, null);
                    int seen = 0;
                    for (int tick = 0; tick <= 240; ++tick)
                    {
                        model.Present(tick, .28f);
                        int light = MapTrapRules.Active(kind, tick) ? 2 : MapTrapRules.Warning(kind, tick) ? 1 : 0;
                        seen |= 1 << light;
                        if (ring.sharedMesh != kit.Border[light])
                            Assert.Fail($"{kind} 조명과 실제 판정이 다른 틱 {tick}");
                    }
                    Assert.That(seen, Is.EqualTo(7));
                    Assert.That(ring.transform.localScale.x, Is.EqualTo(MapTrapRules.Radius(kind)));
                    Assert.That(ring.transform.localScale.z, Is.EqualTo(MapTrapRules.Radius(kind)));
                    var position = head.localPosition;
                    var rotation = head.localRotation;
                    var scale = head.localScale;
                    Assert.That(scale.x * scale.y * scale.z, Is.EqualTo(1f).Within(.0001f));
                    model.Present(0, 1);
                    model.Present(240, .28f);
                    Assert.That(head.localPosition, Is.EqualTo(position));
                    Assert.That(head.localRotation, Is.EqualTo(rotation));
                    Assert.That(head.localScale, Is.EqualTo(scale));
                }
                Assert.That(obj.GetComponentsInChildren<Collider>(), Is.Empty);
                Assert.That(obj.transform.childCount, Is.EqualTo(2));
            }
            finally { Object.Destroy(obj); }
        }

        [UnityTest]
        public IEnumerator WorkshopPreviewUsesTheSameShapeAndLeavesTheGroundSelectable()
        {
            var scene = new GameObject("TrapWorkshop");
            var terrain = new CourseTerrain(scene.AddComponent<RaceCourse>());
            Mesh shell;
            Material enamel;
            Texture paint;
            try
            {
                var map = CourseLayout.Empty();
                map.Tiles.Add(CourseTile.At(TileKind.Deck, 0, 20, 4));
                var trap = CourseTile.At(TileKind.Bubble, 0, 20, 4, 1);
                map.Tiles.Add(trap);
                terrain.Apply(map);
                terrain.Apply(map);
                var filter = scene.GetComponentsInChildren<MeshFilter>().Single(f => f.name == "TrapHead");
                var contacts = scene.transform.Find("CourseWorkshop/TrapFootShade").GetComponent<MeshFilter>();
                Assert.AreEqual(60, contacts.sharedMesh.vertexCount);
                Assert.Less(contacts.sharedMesh.bounds.size.x, 2f);
                Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.On, filter.GetComponent<Renderer>().shadowCastingMode);
                shell = filter.sharedMesh;
                enamel = filter.GetComponent<MeshRenderer>().sharedMaterial;
                paint = enamel.GetTexture("_BaseMap");
                terrain.Preview(trap, true);
                var preview = scene.transform.Find("CourseWorkshop/Preview/TrapHead").GetComponent<MeshFilter>();
                Assert.That(preview.sharedMesh, Is.SameAs(shell));
                Assert.AreEqual(UnityEngine.Rendering.ShadowCastingMode.Off, preview.GetComponent<Renderer>().shadowCastingMode);
                Assert.AreEqual(60, contacts.sharedMesh.vertexCount);
                Assert.That(preview.GetComponent<MeshRenderer>().sharedMaterial, Is.Not.SameAs(enamel));
                Assert.That(Vector3.Distance(preview.transform.forward, Vector3.right), Is.LessThan(.001f));
                terrain.HidePreview();
                var ray = new Ray(new Vector3(0, 30, 20), Vector3.down);
                Assert.That(terrain.Pick(ray, true), Is.EqualTo(2));
                Assert.That(terrain.Pick(ray), Is.EqualTo(3));
                terrain.SetCeiling(3);
                Assert.AreEqual(0, contacts.sharedMesh.vertexCount);
                Assert.That(filter.gameObject.activeInHierarchy, Is.False);
                terrain.SetCeiling(4);
                Assert.AreEqual(60, contacts.sharedMesh.vertexCount);
                Assert.That(filter.gameObject.activeInHierarchy, Is.True);
                map.Tiles[3] = CourseTile.At(TileKind.Flag, 0, 20, 4);
                terrain.Apply(map);
                Assert.That(filter.gameObject.activeInHierarchy, Is.False);
                Assert.IsFalse(contacts.GetComponent<Renderer>().enabled);
                terrain.Restore();
            }
            finally
            {
                terrain.Dispose();
                Object.Destroy(scene);
            }
            yield return null;
            Assert.That(!shell && !enamel && !paint, Is.True);
        }
    }
}
