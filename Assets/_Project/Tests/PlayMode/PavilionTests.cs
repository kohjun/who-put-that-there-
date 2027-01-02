#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace WhoPutThatThere.Tests
{
    public sealed class PavilionTests
    {
        [Test]
        public void MovingRoofKeepsTheCameraAndMovingTrackClearOnAllThirteenCourses()
        {
            var parent = new GameObject("PavilionFixture");
            var shapes = new List<Vector3[]>();
            try
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                for (int i = 0; i <= OfficialCourses.Count + ChallengeCourses.Count + KineticCourses.Count; i++)
                {
                    int extra = i - OfficialCourses.Count - 1;
                    var map = extra < 0 ? OfficialCourses.Create((CourseTheme)i) :
                        extra < ChallengeCourses.Count ? ChallengeCourses.Create(extra) :
                        KineticCourses.Create(extra - ChallengeCourses.Count);
                    using var sky = new CourseSkyline(parent.transform, shader, map.Theme);
                    var signal = LandmarkSignal.Race(117, System.Array.Empty<RoomPlayer>(), map);
                    sky.Tick(map, 0, true, signal);
                    var tower = sky.Root.Find("LaunchPavilion");
                    Assert.IsTrue(tower && tower.gameObject.activeInHierarchy, map.Name);
                    Assert.IsEmpty(tower.GetComponentsInChildren<Collider>(true));
                    Assert.AreSame(sky.Paint, tower.GetComponent<MeshRenderer>().sharedMaterial);
                    var mesh = tower.GetComponent<MeshFilter>().sharedMesh;
                    Assert.That(mesh.vertexCount, Is.InRange(400, 1800));
                    var points = mesh.vertices;
                    Assert.IsFalse(shapes.Any(old => old.SequenceEqual(points)), map.Name);
                    shapes.Add(points);
                    Assert.IsTrue(points.All(Inside));
                    sky.Tick(map, 1, true, LandmarkSignal.Race(145, System.Array.Empty<RoomPlayer>(), map).Encourage(1));
                    Assert.IsTrue(mesh.vertices.All(Inside));
                    Assert.IsFalse(points.SequenceEqual(mesh.vertices), map.Name);
                    sky.Tick(map, 888, true, signal);
                    CollectionAssert.AreEqual(points, mesh.vertices);

                    if (map.Theme == CourseTheme.Sky) continue;
                    var site = tower.localPosition;
                    foreach (var tile in map.Tiles)
                    {
                        var dx = Mathf.Abs(tile.X - site.x) - tile.Width * .5f;
                        var dz = Mathf.Abs(tile.Z - site.z) - tile.Depth * .5f;
                        Assert.GreaterOrEqual(Mathf.Max(dx, dz), tower.localScale.x * LaunchPavilion.Radius + 5, map.Name);
                    }
                    // 같은 맵에서 다른 층을 확장할 때와 되돌릴 때도 판정은 건물보다 먼저다.
                    sky.Tick(map, 0, false);
                    map.Tiles.Add(CourseTile.At(TileKind.Deck, (int)site.x, (int)site.z, 6));
                    sky.Tick(map, 0, true);
                    Assert.IsFalse(tower.gameObject.activeSelf);
                    sky.Tick(map, 0, false);
                    map.Tiles.RemoveAt(map.Tiles.Count - 1);
                    sky.Tick(map, 0, true);
                    Assert.IsTrue(tower.gameObject.activeSelf);
                    Assert.AreSame(mesh, tower.GetComponent<MeshFilter>().sharedMesh);
                }
                Assert.AreEqual(13, shapes.Count);
            }
            finally { Object.Destroy(parent); }
        }

        private static bool Inside(Vector3 point) =>
            point.x * point.x + point.z * point.z <= LaunchPavilion.Radius * LaunchPavilion.Radius;
    }
}
#endif
