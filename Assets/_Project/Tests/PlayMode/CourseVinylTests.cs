using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace WhoPutThatThere.Tests
{
    public sealed class CourseVinylTests
    {
        [TestCase(CourseTheme.Candy)]
        [TestCase(CourseTheme.Clockwork)]
        [TestCase(CourseTheme.Midnight)]
        [TestCase(CourseTheme.Express)]
        [TestCase(CourseTheme.Scrap)]
        public void NarrowStepHasOneClosedShellAndAnUprightLandingLine(CourseTheme theme)
        {
            // 폭 2m 발판에는 꺾쇠나 연결선이 없어 몰딩 자체의 모서리를 전부 검사할 수 있다.
            var tile = CourseTile.At(TileKind.Step, 0, 0).Sized(2, 16);
            var mesh = new CourseTileMesh().Make(tile, theme);
            try
            {
                var points = mesh.vertices;
                var edges = new Dictionary<(int, int), int>();
                void Edge(int a, int b)
                {
                    var key = a < b ? (a, b) : (b, a);
                    edges.TryGetValue(key, out int uses);
                    edges[key] = uses + 1;
                }
                var indices = mesh.triangles;
                for (int i = 0; i < indices.Length; i += 3)
                {
                    int a = indices[i], b = indices[i + 1], c = indices[i + 2];
                    Edge(a, b);
                    Edge(b, c);
                    Edge(c, a);
                    if (points[a].y < 0 || points[b].y < 0 || points[c].y < 0) continue;
                    Assert.Positive(Vector3.Cross(points[b] - points[a], points[c] - points[a]).y);
                }
                Assert.IsTrue(edges.Values.All(n => n == 2));
                Assert.AreEqual(2, points.Length - edges.Count + indices.Length / 3);
                Assert.That(mesh.bounds.size.z, Is.EqualTo(tile.Length).Within(.001f));
                Assert.That(mesh.bounds.size.x, Is.EqualTo(tile.Breadth).Within(.001f));
                Assert.IsTrue(mesh.GetTriangles(3).Any(i => points[i].y > 0));
            }
            finally { Object.Destroy(mesh); }
        }

        [Test]
        public void PaintToolOffersSevenDifferentColorsInEachDistrict()
        {
            for (int i = 0; i <= OfficialCourses.Count; ++i)
            {
                var colors = Enumerable.Range(1, 7).Select(t => CourseTerrain.TintColor((CourseTheme)i, t));
                Assert.AreEqual(7, colors.Distinct().Count());
            }
        }
    }
}
