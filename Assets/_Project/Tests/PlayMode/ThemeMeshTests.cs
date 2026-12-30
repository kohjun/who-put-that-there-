using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace WhoPutThatThere.Tests
{
    public sealed class ThemeMeshTests
    {
        [Test]
        public void DistrictDecksHaveDistinctRoofsAndBodiesAndFitTheCollisionEnvelope()
        {
            var surfaces = new List<Vector3[]>();
            var sides = new List<Vector3[]>();
            var tile = CourseTile.At(TileKind.Deck, 0, 0).Sized(6, 8);
            for (int i = 1; i <= OfficialCourses.Count; i++)
            {
                var shape = new CourseTileMesh().Make(tile, (CourseTheme)i);
                try
                {
                    var roof = shape.vertices.Where(v => v.y > 0).ToArray();
                    var body = shape.vertices.Where(v => v.y < -.2f).ToArray();
                    Assert.That(roof.Length, Is.Positive);
                    Assert.That(body.Length, Is.Positive);
                    Assert.That(surfaces.Any(previous => previous.SequenceEqual(roof)), Is.False);
                    Assert.That(sides.Any(previous => previous.SequenceEqual(body)), Is.False);
                    surfaces.Add(roof);
                    sides.Add(body);
                    Assert.That(shape.bounds.size.x, Is.EqualTo(6).Within(.001f));
                    Assert.That(shape.bounds.size.z, Is.EqualTo(8).Within(.001f));
                    Assert.That(shape.bounds.min.y, Is.GreaterThanOrEqualTo(-tile.Underhang));
                    Assert.That(shape.bounds.max.y, Is.LessThan(.05f));
                }
                finally { Object.Destroy(shape); }
            }
        }

        [TestCase(CourseTheme.Candy)]
        [TestCase(CourseTheme.Clockwork)]
        [TestCase(CourseTheme.Bubble)]
        [TestCase(CourseTheme.Midnight)]
        [TestCase(CourseTheme.Express)]
        [TestCase(CourseTheme.Scrap)]
        public void ResizedSlopesAndNarrowTilesStayInsideTheirLayer(CourseTheme theme)
        {
            foreach (var kind in new[] { TileKind.Ramp, TileKind.Stairs, TileKind.Truss, TileKind.Step })
            foreach (int width in new[] { 2, 16 })
            {
                var tile = CourseTile.At(kind, 0, 0).Sized(width, width == 2 ? 16 : 6);
                var shape = new CourseTileMesh().Make(tile, theme);
                try
                {
                    Assert.That(shape.subMeshCount, Is.EqualTo(4));
                    Assert.That(shape.vertexCount, Is.LessThan(8000));
                    var points = shape.vertices;
                    foreach (var p in points)
                    {
                        float y = p.y - tile.SurfaceHeight(p.x, p.z);
                        if (!(Mathf.Abs(p.x) < width / 2f + .001f && Mathf.Abs(p.z) < tile.Length / 2f + .001f &&
                            y <= (kind == TileKind.Stairs ? .115f : .05f) && y >= -tile.Underhang - .001f))
                            Assert.Fail($"{theme} {kind} {width}m at {p} exceeds the tile");
                    }
                    var indices = shape.triangles;
                    for (int i = 0; i < indices.Length; i += 3)
                    {
                        var a = points[indices[i]];
                        var b = points[indices[i + 1]];
                        var c = points[indices[i + 2]];
                        if (Vector3.Cross(b - a, c - a).sqrMagnitude < 1e-12f)
                            Assert.Fail($"{theme} {kind} degenerate triangle {i / 3}");
                    }
                }
                finally { Object.Destroy(shape); }
            }
        }

        [Test]
        public void SwitchingOnlyThemeReplacesPreviewAndPaintButPreservesTheSurface()
        {
            var root = new GameObject("DistrictFixture");
            root.transform.position = Vector3.right * 520;
            var course = root.AddComponent<RaceCourse>();
            var original = new GameObject("Original");
            original.transform.SetParent(root.transform, false);
            course.Configure(original.transform, original.AddComponent<BoxCollider>());
            using var terrain = new CourseTerrain(course);
            try
            {
                var data = CourseLayout.Empty();
                var deck = CourseTile.At(TileKind.Deck, 0, 20, 2, 1).Sized(4, 8);
                data.Tiles.Add(deck);
                var ray = new Ray(root.transform.TransformPoint(0, 7, 20), Vector3.down);
                var seen = new HashSet<Mesh>();
                var colors = new HashSet<Material>();
                for (int i = 0; i <= OfficialCourses.Count; i++)
                {
                    data.Theme = (CourseTheme)i;
                    terrain.Apply(data);
                    terrain.Preview(deck, true);
                    var preview = root.transform.Find("CourseWorkshop/Preview");
                    Assert.That(preview.GetComponentsInChildren<Collider>(), Is.Empty);
                    Assert.That(terrain.Pick(ray, true), Is.EqualTo(2));
                    Assert.That(Physics.Raycast(ray, out var hit, 9, 1, QueryTriggerInteraction.Ignore), Is.True);
                    Assert.That(hit.point.y, Is.EqualTo(2).Within(.001f));
                    var filter = hit.collider.GetComponentInParent<MeshFilter>();
                    var mesh = filter.sharedMesh;
                    Assert.That(seen.Add(mesh), Is.True);
                    Assert.That(colors.Add(filter.GetComponent<MeshRenderer>().sharedMaterial), Is.True);
                    Assert.That(preview.GetComponent<MeshFilter>().sharedMesh, Is.SameAs(mesh));
                    terrain.Apply(data);
                    Assert.That(filter.sharedMesh, Is.SameAs(mesh));
                    Assert.That(preview.gameObject.activeSelf, Is.False);
                }
            }
            finally
            {
                terrain.Restore();
                root.SetActive(false);
                Object.Destroy(root);
            }
        }
    }
}
