#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace WhoPutThatThere.Tests
{
    public sealed class ThroughHallTests
    {
        private static IEnumerable<CourseLayout> Courses()
        {
            for (int i = 0; i <= OfficialCourses.Count; ++i) yield return OfficialCourses.Create((CourseTheme)i);
            for (int i = 0; i < ChallengeCourses.Count; ++i) yield return ChallengeCourses.Create(i);
            for (int i = 0; i < KineticCourses.Count; ++i) yield return KineticCourses.Create(i);
        }

        [Test]
        public void SitesFollowSharedRoadGeometryAndRespectLocalEdits()
        {
            var shapes = new HashSet<LandmarkPower>();
            foreach (var map in Courses())
            {
                Assert.IsTrue(PassageSite.TryFind(map, out var site), map.Name);
                Assert.IsTrue(shapes.Add(site.Power), map.Name);
                Assert.AreEqual(site.Entrance, site.Point(0));
                Assert.AreEqual(site.Exit, site.Point(1));
                if (!map.IsCustom) continue;

                var edited = map.Clone();
                edited.Name = "test";
                edited.Tiles.Reverse();
                edited.Tiles.Add(CourseTile.At(TileKind.Step, -200, 0));
                Assert.IsTrue(PassageSite.TryFind(edited, out var same), map.Name);
                Assert.AreEqual(site.Center, same.Center);
                edited.Tiles.Add(CourseTile.At(TileKind.Deck, 0, Mathf.RoundToInt(site.Center.z),
                    Mathf.RoundToInt(site.Center.y + 8)));
                Assert.IsFalse(PassageSite.TryFind(edited, out _), map.Name);
                edited = map.Clone();
                edited.Tiles.RemoveAll(t => !t.IsGate && !t.IsProp && t.X == 0 && t.Z >= 0 && t.Z < 31);
                Assert.IsFalse(PassageSite.TryFind(edited, out _), map.Name);
            }
            Assert.AreEqual(13, shapes.Count);
            Assert.IsFalse(PassageSite.TryFind(CourseLayout.Empty(), out _));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void VaultAndWingsKeepAContinuousClearLane(bool economy)
        {
            foreach (var map in Courses())
            {
                Assert.IsTrue(PassageSite.TryFind(map, out var site), map.Name);
                var roof = PassageModel.Roof(site, economy);
                var left = PassageModel.Wing(site, map, -1, economy);
                var right = PassageModel.Wing(site, map, 1, economy);
                var sign = PassageCrest.MovingPart(site);
                try
                {
                    Assert.Less(roof.vertexCount + left.vertexCount + right.vertexCount + sign.vertexCount,
                        economy ? 8000 : 12000, map.Name);
                    Assert.Greater(roof.bounds.min.y, 4.4f, map.Name);
                    // 상부 기계와 주행판 아래의 연결보는 제외하고 통로 안쪽의 유효 폭을 잰다.
                    bool Inside(Vector3 v) => v.y <= site.Ceiling &&
                        v.y >= site.Point(.5f + v.z / site.Length).y - site.Center.y;
                    Assert.Less(left.vertices.Where(Inside).Max(v => v.x), -site.Width * .5f + 2, map.Name);
                    Assert.Greater(right.vertices.Where(Inside).Min(v => v.x), site.Width * .5f - 2, map.Name);
                    foreach (var mesh in new[] { roof, left, right, sign })
                    {
                        var vertices = mesh.vertices;
                        var triangles = mesh.triangles;
                        var normals = mesh.normals;
                        Assert.AreEqual(vertices.Length, normals.Length);
                        Assert.IsTrue(normals.All(n => Mathf.Abs(n.sqrMagnitude - 1) < .002f), mesh.name);
                        Assert.IsTrue(mesh.uv.All(v => v.x > 0 && v.x < 1 && v.y > 0 && v.y < 1));
                        for (int i = 0; i < triangles.Length; i += 3)
                        {
                            int a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
                            var n = Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]);
                            if (n.sqrMagnitude < 1e-12f || Vector3.Dot(n, normals[a] + normals[b] + normals[c]) <= 0)
                                Assert.Fail($"{map.Name} {mesh.name} {i / 3}");
                        }
                    }
                }
                finally
                {
                    Object.Destroy(roof);
                    Object.Destroy(left);
                    Object.Destroy(right);
                    Object.Destroy(sign);
                }
            }
        }

        [Test]
        public void OnlyTheNearSideObstructingTheRunnerIsRemoved()
        {
            foreach (var map in Courses())
            {
                Assert.IsTrue(PassageSite.TryFind(map, out var s));
                Assert.AreEqual(0, ThroughHall.Obstruction(s, Vector3.up * 4.9f, Vector3.forward));
                Assert.AreEqual(1, ThroughHall.Obstruction(s, Vector3.up * s.Ceiling, Vector3.down));
                var wall = new Vector3(s.Width * .5f, 2, 0);
                Assert.AreEqual(2, ThroughHall.Obstruction(s, -wall, Vector3.right));
                Assert.AreEqual(4, ThroughHall.Obstruction(s, wall, Vector3.left));
            }
        }

        [Test]
        public void HighSideViewsCutAwayOnlyTheNearWingAndRoof()
        {
            foreach (var map in Courses())
            {
                Assert.IsTrue(PassageSite.TryFind(map, out var s));
                foreach (int side in new[] { -1, 1 })
                {
                    var eye = new Vector3(side * (s.Width * .5f + 6), s.Ceiling + 3, -s.Length * .5f);
                    var look = new Vector3(-side * .5f, -.3f, 1).normalized;
                    Assert.AreEqual(side < 0 ? 3 : 5, ThroughHall.Obstruction(s, eye, look), map.Name);
                    Assert.AreEqual(0, ThroughHall.Obstruction(s, eye + Vector3.back * 12, look), map.Name);
                    Assert.AreEqual(0, ThroughHall.Obstruction(s, eye, -look), map.Name);
                }
            }
        }

        [Test]
        public void RunnerCrossesEveryInteriorUsingRealCourseColliders()
        {
            var stage = new GameObject("PassageFixture");
            stage.transform.position = Vector3.right * 600;
            T Load<T>(string path) where T : Component
            {
                var source = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/" + path + ".prefab");
                Assert.IsNotNull(source, "Setup Project가 필요합니다.");
                return Object.Instantiate(source, stage.transform, false).GetComponent<T>();
            }
            try
            {
                var course = Load<RaceCourse>("Environment/SkyFactory");
                var runner = Load<PlayerMotor>("Characters/WhoPutThatThereRunner");
                using var terrain = new CourseTerrain(course);
                using var motion = new SkyFactoryMotion(course.transform);
                foreach (var map in Courses())
                {
                    Assert.IsTrue(PassageSite.TryFind(map, out var s));
                    terrain.Apply(map);
                    motion.Tick(0, false, map);
                    var hall = course.transform.Find("ThroughHall");
                    Assert.IsTrue(hall && hall.gameObject.activeInHierarchy, map.Name);
                    Assert.AreEqual(s.Center, hall.localPosition);
                    Assert.IsEmpty(hall.GetComponentsInChildren<Collider>(true));
                    var parts = hall.GetComponentsInChildren<MeshRenderer>();
                    Assert.AreEqual(4, parts.Length);
                    Assert.IsTrue(parts.All(r => r.sharedMaterial == motion.District.Paint));

                    // 이전 코스의 캐릭터 캡슐을 바닥으로 잘못 검출하지 않는다.
                    runner.gameObject.SetActive(false);
                    Physics.SyncTransforms();
                    for (int i = 0; i < 32; ++i)
                    {
                        var feet = stage.transform.position + s.Point((i + .45f) / 32);
                        Assert.IsTrue(Physics.Raycast(feet + Vector3.up * .6f, Vector3.down, out var hit,
                            1, 1, QueryTriggerInteraction.Ignore), map.Name);
                        Assert.That(hit.point.y, Is.EqualTo(feet.y).Within(.03f), map.Name);
                    }

                    runner.gameObject.SetActive(true);
                    runner.Respawn(stage.transform.position + s.Entrance + Vector3.up * .12f, Quaternion.identity);
                    Physics.SyncTransforms();
                    var track = s.Power == LandmarkPower.Comet ?
                        new TrackDriver(CourseTile.At(TileKind.Curve, 0, 8), stage.transform.position) : null;
                    for (int tick = 0; tick < 480 && runner.transform.position.z < s.Exit.z; ++tick)
                    {
                        var command = track != null && !track.Finished ? track.Next(runner.transform.position)
                            : new PlayerCommand(Vector3.forward, false, false, false);
                        runner.Simulate(command, 1f / 60);
                    }
                    Assert.That(runner.transform.position.z, Is.GreaterThanOrEqualTo(s.Exit.z), map.Name);
                    Assert.That(runner.transform.position.y, Is.EqualTo(s.Exit.y).Within(.35f), map.Name);
                    var sign = hall.Find("Sign");
                    motion.Tick(1.6f, false, map);
                    var rest = sign.localPosition;
                    var angle = sign.localRotation;
                    motion.Tick(2, true, map);
                    Assert.IsFalse(hall.gameObject.activeSelf);
                    motion.Tick(1.6f, false, map);
                    Assert.That(sign.localPosition, Is.EqualTo(rest));
                    Assert.That(sign.localRotation, Is.EqualTo(angle));
                    Assert.AreEqual(1, course.transform.Cast<Transform>().Count(t => t.name == "ThroughHall"));
                    if (s.Power == LandmarkPower.Bubble)
                    {
                        int index = map.Tiles.FindIndex(t => t.Kind == TileKind.Plaza && t.X == 0 && t.Z == 10);
                        var original = map.Tiles[index];
                        var moved = original;
                        moved.X += 20;
                        map.Tiles[index] = moved;
                        motion.Tick(2, false, map);
                        Assert.False(hall.gameObject.activeSelf);
                        Assert.AreEqual(Vector4.zero, Shader.GetGlobalVector("_WpttHallFill"));
                        map.Tiles[index] = original;
                        motion.Tick(2, false, map);
                        Assert.True(hall.gameObject.activeSelf);
                    }
                }
            }
            finally
            {
                stage.SetActive(false);
                Object.Destroy(stage);
            }
        }
    }
}
#endif
