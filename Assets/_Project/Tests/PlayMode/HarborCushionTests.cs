using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace WhoPutThatThere.Tests
{
    public sealed class HarborCushionTests
    {
        [TestCase(TileKind.Deck, 16, 8, 0)]
        [TestCase(TileKind.Step, 4, 8, 2)]
        [TestCase(TileKind.Bridge, 2, 16, 5)]
        [TestCase(TileKind.Ramp, 2, 6, 5)]
        public void AirCushionIsOneClosedSkinWithinTheExistingFloor(TileKind kind, int w, int d, int seams)
        {
            var tile = CourseTile.At(kind, 0, 0).Sized(w, d);
            var mesh = new CourseTileMesh().Make(tile, CourseTheme.Bubble, pattern: (byte)seams);
            try
            {
                var points = mesh.vertices;
                var indices = mesh.triangles;
                var edges = new Dictionary<(int, int), int>();
                void Count(int a, int b)
                {
                    var key = a < b ? (a, b) : (b, a);
                    edges.TryGetValue(key, out int count);
                    edges[key] = count + 1;
                }

                for (int i = 0; i < indices.Length; i += 3)
                {
                    int a = indices[i], b = indices[i + 1], c = indices[i + 2];
                    Count(a, b); Count(b, c); Count(c, a);
                }
                // 정점이 분리된 장식판이나 열린 모서리가 섞이지 않는 닫힌 외피다.
                Assert.True(edges.Values.All(n => n == 2));
                Assert.AreEqual(2, points.Length - edges.Count + indices.Length / 3);
                Assert.AreEqual(w, mesh.bounds.size.x, .001f);
                Assert.AreEqual(d, mesh.bounds.size.z, .001f);
                Assert.True(points.All(p =>
                {
                    float y = p.y - tile.SurfaceHeight(p.x, p.z);
                    return y <= .01f && y >= -tile.Underhang;
                }));
            }
            finally { Object.Destroy(mesh); }
        }

        [Test]
        public void BridgeMarksFollowTheOpenEndsEvenWithBothSidesConnected()
        {
            foreach (int width in new[] { 2, 6, 16 })
            for (byte pattern = 0; pattern < 16; ++pattern)
            {
                var tile = CourseTile.At(TileKind.Bridge, 0, 0).Sized(width, 10);
                var mesh = new CourseTileMesh().Make(tile, CourseTheme.Bubble, pattern: pattern);
                try
                {
                    var vertices = mesh.vertices;
                    var marks = mesh.GetTriangles(3);
                    foreach (int sign in new[] { 1, -1 })
                    {
                        bool open = (pattern & (sign > 0 ? 1 : 4)) == 0;
                        bool marked = marks.Any(k => vertices[k].z * sign > 4.6f && vertices[k].y > 0);
                        Assert.AreEqual(open, marked, $"width={width}, pattern={pattern}, sign={sign}");
                    }
                }
                finally { Object.Destroy(mesh); }
            }
        }

        [TestCase(TileKind.RoundIsland)]
        [TestCase(TileKind.Curve)]
        [TestCase(TileKind.Spiral)]
        public void SoftShouldersKeepEverySharedCollisionTriangle(TileKind kind)
        {
            var tile = CourseTile.At(kind, 0, 0);
            var original = new CourseTileMesh().Make(tile);
            var bubble = new CourseTileMesh().Make(tile, CourseTheme.Bubble);
            try
            {
                CollectionAssert.AreEqual(original.vertices, bubble.vertices);
                CollectionAssert.AreEqual(original.triangles, bubble.triangles);
                Assert.False(original.normals.SequenceEqual(bubble.normals));
                Assert.True(bubble.normals.All(n => Mathf.Abs(n.sqrMagnitude - 1) < .001f));
            }
            finally
            {
                Object.Destroy(original);
                Object.Destroy(bubble);
            }
        }
    }
}
