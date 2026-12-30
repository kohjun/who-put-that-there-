#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace WhoPutThatThere.Tests
{
    public sealed class LandmarkTests
    {
        [Test]
        public void EachCourseHasItsOwnSkylineOutsideTheRouteInTheSpawnView()
        {
            var shapes = new List<Vector3[]>();
            var parent = new GameObject("LandmarkFixture");
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            try
            {
                for (int i = 0; i <= OfficialCourses.Count + ChallengeCourses.Count + KineticCourses.Count; ++i)
                {
                    int extra = i - OfficialCourses.Count - 1;
                    var map = extra < 0 ? OfficialCourses.Create((CourseTheme)i) :
                        extra < ChallengeCourses.Count ? ChallengeCourses.Create(extra) :
                        KineticCourses.Create(extra - ChallengeCourses.Count);
                    using var sky = new CourseSkyline(parent.transform, shader, map.Theme);
                    sky.Tick(map, 0, true);
                    var icon = sky.Root.Find("CourseLandmark");
                    var mesh = icon.GetComponent<MeshFilter>().sharedMesh;
                    Assert.That(mesh.vertexCount, Is.InRange(1000, 8000), map.Name);
                    var vertices = mesh.vertices;
                    Assert.IsFalse(shapes.Any(other => other.SequenceEqual(vertices)), map.Name);
                    shapes.Add(vertices);
                    Assert.IsTrue(mesh.uv.All(uv => uv.x > 0 && uv.x < 1));
                    Assert.IsEmpty(icon.GetComponentsInChildren<Collider>(true));
                    Assert.That(icon.gameObject.layer, Is.EqualTo(LayerMask.NameToLayer("Ignore Raycast")));
                    var box = icon.GetComponent<MeshRenderer>().bounds;
                    var start = i == 0 ? Vector3.zero :
                        new Vector3(map.Tiles[0].X, map.Tiles[0].Height, map.Tiles[0].Z);
                    if (i == 0)
                        Assert.Less(box.max.x, -26);
                    else CheckMargin(map, box);

                    // 기본 레이스 카메라(63도, 내려보기 18도)에서 도상의 중심은 상단 양옆에 보여야 한다.
                    var delta = icon.position - (start + new Vector3(0, 3, -5));
                    var eye = Quaternion.Euler(-18, 0, 0) * delta;
                    float halfHeight = eye.z * Mathf.Tan(31.5f * Mathf.Deg2Rad);
                    float side = Mathf.Abs(eye.x) / (halfHeight * 16 / 9);
                    Assert.That(side, Is.InRange(.27f, .86f), map.Name);
                    Assert.That(eye.y / halfHeight, Is.InRange(.38f, .77f), map.Name);
                    Assert.That(box.size.x / (halfHeight * 2), Is.GreaterThan(.18f), map.Name);
                    sky.Tick(map, 1, false);
                    Assert.IsFalse(icon.gameObject.activeInHierarchy);
                    sky.Tick(map, 2, true);
                    Assert.AreSame(mesh, icon.GetComponent<MeshFilter>().sharedMesh);
                }
                Assert.AreEqual(13, shapes.Count);
            }
            finally { Object.Destroy(parent); }
        }

        [Test]
        public void EditorChangesMoveTheMonumentAndCanChangeItsDesign()
        {
            var parent = new GameObject("EditedDistrict");
            try
            {
                using var sky = new CourseSkyline(parent.transform, Shader.Find("Universal Render Pipeline/Lit"), CourseTheme.Candy);
                var map = OfficialCourses.Create(CourseTheme.Candy);
                sky.Tick(map, 0, true);
                var icon = sky.Root.Find("CourseLandmark").GetComponent<MeshFilter>();
                var cake = icon.sharedMesh;
                sky.Tick(map, 1, false);
                map.Tiles.Add(CourseTile.At(TileKind.Step, 160, 100));
                sky.Tick(map, 2, true);
                CheckMargin(map, icon.GetComponent<MeshRenderer>().bounds);
                Assert.AreSame(cake, icon.sharedMesh);
                sky.Tick(ChallengeCourses.Create(2), 3, true);
                Assert.AreNotSame(cake, icon.sharedMesh);
                Assert.AreEqual(1, sky.Root.GetComponentsInChildren<MeshFilter>().Count(m => m.name == "CourseLandmark"));
            }
            finally { Object.Destroy(parent); }
        }

        private static void CheckMargin(CourseLayout layout, Bounds bounds)
        {
            float left = layout.Tiles.Min(t => t.X - .5f * t.Width);
            float right = layout.Tiles.Max(t => t.X + .5f * t.Width);
            float end = layout.Tiles.Max(t => t.Z + .5f * t.Depth);
            Assert.IsTrue(bounds.max.x < left - 8 || bounds.min.x > right + 8 || bounds.min.z > end + 8, layout.Name);
        }
    }
}
#endif
