using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace WhoPutThatThere.Tests
{
    public sealed class CoursePlinthTests
    {
        [Test]
        public void OfficialSupportsAreClosedAndPreserveEveryLandingVertex()
        {
            int count = OfficialCourses.Count + ChallengeCourses.Count + KineticCourses.Count;
            var silhouettes = new HashSet<(float, float, float, float)>();
            for (int i = 0; i < count; ++i)
            {
                int j = i - OfficialCourses.Count;
                var layout = j < 0 ? OfficialCourses.Create((CourseTheme)(i + 1)) :
                    j < ChallengeCourses.Count ? ChallengeCourses.Create(j) : KineticCourses.Create(j - ChallengeCourses.Count);
                var profile = CourseTerrain.ProfileFor(layout);
                var tile = CourseTile.At(TileKind.Deck, 0, 0).Sized(8, 8);
                var plain = new CourseTileMesh().Make(tile, layout.Theme, profile);
                var deck = new CourseTileMesh().Make(tile, layout.Theme, profile, CourseSeams.Plinth);
                try
                {
                    var v = deck.vertices;
                    int start = plain.vertexCount;
                    CollectionAssert.AreEqual(plain.vertices, v.Take(start).ToArray());
                    Assert.That(v.Length - start, Is.InRange(1, 600));
                    Assert.AreEqual(4, deck.subMeshCount);
                    var body = v.Skip(start).ToArray();
                    Assert.IsTrue(body.All(p => p.y < 0 && p.y >= -6 && Mathf.Abs(p.x) < 4 && Mathf.Abs(p.z) < 4));
                    Assert.Less(deck.bounds.min.y, -5);
                    // 위에서 본 폭이 비슷해도 상부, 허리와 추 끝의 가로·세로 폭은 달라야 한다.
                    float Span(float a, float b, bool z = false) => body.Where(p => p.y <= -a && p.y > -b)
                        .Max(p => Mathf.Abs(z ? p.z : p.x));
                    Assert.IsTrue(silhouettes.Add((Span(1, 2.5f), Span(2.5f, 4), Span(2.5f, 4, true),
                        Span(4, 6))), layout.Name);

                    // 받침의 모든 모서리는 방향이 반대인 두 면이 공유한다.
                    var edges = new HashSet<(int, int)>();
                    var indices = deck.triangles;
                    for (int k = 0; k < indices.Length; k += 3)
                    {
                        int a = indices[k], b = indices[k + 1], c = indices[k + 2];
                        if (a < start && b < start && c < start) continue;
                        if (a < start || b < start || c < start ||
                            Vector3.Cross(v[b] - v[a], v[c] - v[a]).sqrMagnitude < 1e-12f ||
                            !edges.Add((a, b)) || !edges.Add((b, c)) || !edges.Add((c, a)))
                            Assert.Fail($"{layout.Name} 받침 삼각형 {k / 3}");
                    }
                    Assert.True(edges.All(edge => edges.Contains((edge.Item2, edge.Item1))));
                }
                finally
                {
                    Object.Destroy(plain);
                    Object.Destroy(deck);
                }
            }
        }
    }
}
