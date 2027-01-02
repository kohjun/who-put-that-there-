using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace WhoPutThatThere.Tests
{
    public sealed class CourseShoulderTests
    {
        [Test]
        public void CushionTiesDoNotFoldTheLandingStrip()
        {
            var bridge = CourseTile.At(TileKind.Bridge, 0, 0).Sized(6, 10);
            for (byte pattern = 0; pattern < 16; ++pattern)
            {
                var mesh = new CourseTileMesh().Make(bridge, CourseTheme.Bubble, pattern: pattern);
                try
                {
                    var v = mesh.vertices;
                    var indices = mesh.triangles;
                    for (int i = 0; i < indices.Length; i += 3)
                    {
                        var a = v[indices[i]];
                        var b = v[indices[i + 1]];
                        var c = v[indices[i + 2]];
                        if (a.y >= 0 && b.y >= 0 && c.y >= 0 && Vector3.Cross(b - a, c - a).y <= 0)
                            Assert.Fail($"이음 {pattern} 착지선이 접혔습니다. 삼각형 {i / 3}");
                    }
                }
                finally { Object.Destroy(mesh); }
            }
        }

        [TestCase(TileKind.Spiral)]
        [TestCase(TileKind.RoundIsland)]
        [TestCase(TileKind.Curve)]
        public void ThemedShellRetainsCollisionAndPreviewThroughReskin(TileKind kind)
        {
            var root = new GameObject("ShoulderCourse");
            var course = root.AddComponent<RaceCourse>();
            var stock = new GameObject("Stock");
            stock.transform.SetParent(root.transform, false);
            course.Configure(stock.transform, stock.AddComponent<BoxCollider>());
            var tile = CourseTile.At(kind, 0, 32).Shaped(12, 16, 5, 5);
            var reference = new CourseTileMesh().Make(tile, CourseTheme.Bubble);
            using var terrain = new CourseTerrain(course);
            try
            {
                var map = CourseLayout.Empty();
                map.Theme = CourseTheme.Bubble;
                map.Tiles.Add(tile);
                terrain.Apply(map);
                var workshop = root.transform.Find("CourseWorkshop");
                var part = workshop.Cast<Transform>().Single(t => t.name == "Tile" && t.localPosition.z == 32);
                var filter = part.GetComponent<MeshFilter>();
                var display = filter.sharedMesh;
                var surface = part.GetComponent<MeshCollider>().sharedMesh;
                Assert.AreNotSame(display, surface);
                CollectionAssert.AreEqual(reference.vertices, surface.vertices);
                CollectionAssert.AreEqual(reference.triangles, surface.triangles);
                terrain.Preview(tile, true);
                var preview = workshop.Find("Preview");
                Assert.AreSame(display, preview.GetComponent<MeshFilter>().sharedMesh);
                Assert.IsNull(preview.GetComponent<Collider>());

                map.Theme = CourseTheme.Clockwork;
                terrain.Apply(map);
                Assert.IsFalse(display.vertices.SequenceEqual(filter.sharedMesh.vertices));
                CollectionAssert.AreEqual(surface.vertices, part.GetComponent<MeshCollider>().sharedMesh.vertices);
                map.Theme = CourseTheme.Bubble;
                terrain.Apply(map);
                Assert.AreSame(display, filter.sharedMesh);
                Assert.AreSame(surface, part.GetComponent<MeshCollider>().sharedMesh);
            }
            finally
            {
                terrain.Restore();
                root.SetActive(false);
                Object.Destroy(reference);
                Object.Destroy(root);
            }
        }

        [TestCase(TileKind.Curve, 6, 8, -7, 4)]
        [TestCase(TileKind.RoundIsland, 30, 4, -7, 0)]
        [TestCase(TileKind.Spiral, 12, 12, 3, 5)]
        [TestCase(TileKind.Spiral, 30, 30, 13, 15)]
        public void MouldingIsClosedAndStaysInsideItsRow(TileKind kind, int w, int d, int bend, int rise)
        {
            var tile = CourseTile.At(kind, 0, 0).Shaped(w, d, bend, rise);
            var mesh = new CourseTileMesh().MakeShell(tile, CourseTheme.Clockwork, CourseProfile.Standard);
            try
            {
                var v = mesh.vertices;
                Assert.Less(v.Length, 2000);
                Assert.AreEqual(v.Length, mesh.uv.Length);
                Assert.AreEqual(4, mesh.subMeshCount);
                Assert.IsTrue(v.All(p => Mathf.Abs(p.x) <= w * .5f + .001f && Mathf.Abs(p.z) <= d * .5f + .001f));
                int rows = CurvedPath.Count(kind);
                for (int i = 0; i <= rows; ++i)
                {
                    var p = CurvedPath.Row(tile, i, kind == TileKind.RoundIsland ? .52f : -.86f);
                    Assert.IsTrue(v.Any(q => (q - new Vector3(p.x, p.y, p.z)).sqrMagnitude < 1e-9f), $"{kind} {i}");
                }
                var edges = new HashSet<(int, int)>();
                var indices = mesh.triangles;
                for (int i = 0; i < indices.Length; i += 3)
                {
                    int a = indices[i], b = indices[i + 1], c = indices[i + 2];
                    if (Vector3.Cross(v[b] - v[a], v[c] - v[a]).sqrMagnitude < 1e-12f ||
                        !edges.Add((a, b)) || !edges.Add((b, c)) || !edges.Add((c, a)))
                        Assert.Fail($"{kind} 삼각형 {i / 3}");
                }
                Assert.IsTrue(edges.All(e => edges.Contains((e.Item2, e.Item1))));
            }
            finally { Object.Destroy(mesh); }
        }
    }
}
