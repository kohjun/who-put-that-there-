#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace WhoPutThatThere.Tests
{
    public sealed class SkyParadeTests
    {
        [Test]
        public void EveryRouteKeepsItsAnimatedParadeOutsideTheTrackOnTheOtherSideOfTheView()
        {
            var parent = new GameObject("ParadeFixture");
            var shapes = new List<Vector3[]>();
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
                    var players = new RoomPlayer[RoomSession.Capacity];
                    players[players.Length - 1] = new RoomPlayer { Pose = new RunnerPose { Stun = .5f } };
                    var contact = LandmarkSignal.Race(31, players, map);
                    sky.Tick(map, 5, true, contact);
                    var model = sky.Root.Find("SkyParade");
                    var landmark = sky.Root.Find("CourseLandmark");
                    var filter = model.GetComponent<MeshFilter>();
                    var mesh = filter.sharedMesh;
                    var pose = mesh.vertices;
                    var initial = model.localPosition;
                    Assert.That(mesh.vertexCount, Is.InRange(500, 2000), map.Name);
                    Assert.IsFalse(shapes.Any(other => other.SequenceEqual(pose)), map.Name);
                    shapes.Add(pose);
                    Assert.IsTrue(mesh.uv.All(uv => uv.x > 0 && uv.x < 1));
                    Assert.IsTrue(mesh.normals.All(n => Mathf.Abs(n.magnitude - 1) < .005f));
                    Assert.That(model.GetComponentsInChildren<Collider>(true), Is.Empty);
                    Assert.That(model.GetComponent<MeshRenderer>().sharedMaterial,
                        Is.SameAs(landmark.GetComponent<MeshRenderer>().sharedMaterial));
                    var origin = i == 0 ? Vector3.zero :
                        new Vector3(map.Tiles[0].X, map.Tiles[0].Height, map.Tiles[0].Z);
                    var eye = origin + new Vector3(0, 3, -5);
                    Assert.Less((initial.x - eye.x) * (landmark.position.x - eye.x), 0);
                    float left = i == 0 ? -18 : map.Tiles.Min(t => t.X - .5f * t.Width);
                    float right = i == 0 ? 18 : map.Tiles.Max(t => t.X + .5f * t.Width);
                    float end = i == 0 ? 133 : map.Tiles.Max(t => t.Z + .5f * t.Depth);
                    var renderer = model.GetComponent<MeshRenderer>();
                    for (int tick = 0; tick < 480; tick += 23)
                    {
                        sky.Tick(map, 10, true, LandmarkSignal.Race(tick, players, map));
                        var bounds = renderer.bounds;
                        Assert.IsTrue(bounds.max.x < left - 8 || bounds.min.x > right + 8 || bounds.min.z > end + 8, map.Name);
                        Assert.IsTrue(mesh.vertices.All(mesh.bounds.Contains), map.Name);
                        var view = Quaternion.Euler(-18, 0, 0) * (model.position - eye);
                        float half = view.z * Mathf.Tan(31.5f * Mathf.Deg2Rad);
                        Assert.That(Mathf.Abs(view.x) / (half * 16 / 9), Is.InRange(.27f, .86f), map.Name);
                        Assert.That(view.y / half, Is.InRange(.32f, .80f), map.Name);
                    }
                    Assert.AreNotEqual(initial, model.localPosition);
                    Assert.IsFalse(pose.SequenceEqual(mesh.vertices), map.Name);
                    // 대기실·다른 기기의 로컬 시간이 달라도 같은 호스트 틱에 같은 자세로 복원한다.
                    sky.Tick(map, 89, false);
                    Assert.IsFalse(model.gameObject.activeInHierarchy);
                    sky.Tick(map, 90, true, contact);
                    Assert.AreSame(mesh, filter.sharedMesh);
                    Assert.AreEqual(initial, model.localPosition);
                    Assert.IsTrue(pose.SequenceEqual(mesh.vertices), map.Name);
                }
                Assert.AreEqual(13, shapes.Count);
            }
            finally { Object.Destroy(parent); }
        }

        [Test]
        public void SameThemeChangesTheFlyingToyWhenAnEditedCourseChangesProfile()
        {
            var parent = new GameObject("ProfileFixture");
            try
            {
                using var sky = new CourseSkyline(parent.transform, Shader.Find("Universal Render Pipeline/Lit"), CourseTheme.Candy);
                var map = OfficialCourses.Create(CourseTheme.Candy);
                sky.Tick(map, 0, true);
                var filter = sky.Root.Find("SkyParade").GetComponent<MeshFilter>();
                var first = filter.sharedMesh;
                sky.Tick(map, 1, false);
                map.Tiles.Add(CourseTile.At(TileKind.Step, 160, 100));
                sky.Tick(map, 2, true);
                Assert.AreSame(first, filter.sharedMesh);
                var bounds = filter.GetComponent<Renderer>().bounds;
                Assert.IsTrue(bounds.min.x > 168 || bounds.min.z > map.Tiles.Max(t => t.Z + .5f * t.Depth) + 8);
                sky.Tick(ChallengeCourses.Create(2), 3, true);
                Assert.AreNotSame(first, filter.sharedMesh);
                Assert.AreEqual(1, sky.Root.GetComponentsInChildren<MeshFilter>().Count(m => m.name == "SkyParade"));
            }
            finally { Object.Destroy(parent); }
        }
    }
}
#endif
