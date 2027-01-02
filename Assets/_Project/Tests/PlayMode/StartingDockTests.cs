using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace WhoPutThatThere.Tests
{
    public sealed class StartingDockTests
    {
        [Test]
        public void DocksStayOffTheRunningSurfaceAndMatchEveryOfficialCourse()
        {
            var shapes = new List<Vector3[]>();
            for (int i = 0; i <= OfficialCourses.Count + ChallengeCourses.Count + KineticCourses.Count; i++)
            {
                int n = i - OfficialCourses.Count - 1;
                var map = n < 0 ? OfficialCourses.Create((CourseTheme)i) :
                    n < ChallengeCourses.Count ? ChallengeCourses.Create(n) : KineticCourses.Create(n - ChallengeCourses.Count);
                int open = StartingDock.Sides(map, out _);
                int shifted = StartingDock.Sides(map, out _, -2);
                if (i != 0) Assert.Greater(open | shifted, 0, map.Name);
                var mesh = DockWings.Make(map.Theme, LandmarkRule.ProfileFor(map));
                try
                {
                    var points = mesh.vertices;
                    Assert.That(mesh.vertexCount, Is.InRange(1000, 4600));
                    Assert.IsFalse(shapes.Any(old => old.SequenceEqual(points)), map.Name);
                    shapes.Add(points);
                    Assert.IsTrue(points.All(v => v.z >= 2.85f && v.z <= 7.35f && v.y > -3 && v.y < 5));
                    Assert.IsTrue(points.All(v => v.y < -.2f || Mathf.Abs(v.x) > (i == 0 ? 10 : 8)), map.Name);
                    var triangles = mesh.triangles;
                    for (int j = 0; j < triangles.Length; j += 3)
                    {
                        var a = points[triangles[j]];
                        var b = points[triangles[j + 1]];
                        var c = points[triangles[j + 2]];
                        if (Vector3.Cross(b - a, c - a).sqrMagnitude < 1e-12f)
                            Assert.Fail($"{map.Name} {j / 3}");
                    }
                }
                finally { Object.Destroy(mesh); }
            }
        }

        [Test]
        public void AnUpperIslandCanOccupyBothWingsEvenAtTheRecessedPosition()
        {
            var map = CourseLayout.Empty();
            map.Tiles.Clear();
            map.Tiles.Add(CourseTile.At(TileKind.Start, 0, -8));
            map.Tiles.Add(CourseTile.At(TileKind.RoundIsland, 0, -3, 5).Shaped(24, 12, 0, 0));
            Assert.Zero(StartingDock.Sides(map, out _));
            Assert.Zero(StartingDock.Sides(map, out _, -2));
        }

        [Test]
        public void ACustomRoadCanReplaceEitherWingAtEveryGateHeading()
        {
            var map = CourseLayout.Empty();
            for (int turn = 0; turn < 4; turn++)
            {
                map.Tiles.Clear();
                map.Tiles.Add(CourseTile.At(TileKind.Start, 8, -16, 6, turn));
                var facing = Quaternion.Euler(0, 90 * turn, 0);
                CourseTile Neighbor(int sign)
                {
                    var p = facing * new Vector3(sign * 10, 0, 5);
                    return CourseTile.At(TileKind.Deck, 8 + Mathf.RoundToInt(p.x), -16 + Mathf.RoundToInt(p.z), 6).Sized(4, 4);
                }
                Assert.AreEqual(3, StartingDock.Sides(map, out _));
                map.Tiles.Add(Neighbor(1));
                Assert.AreEqual(1, StartingDock.Sides(map, out _));
                map.Tiles.Add(Neighbor(-1));
                Assert.AreEqual(0, StartingDock.Sides(map, out _));
                map.Tiles.RemoveAt(1);
                Assert.AreEqual(2, StartingDock.Sides(map, out _));
            }
        }
    }
}
