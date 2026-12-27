#if UNITY_EDITOR
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace WhoPutThatThere.Tests
{
    public sealed class CourseTerrainTests
    {
        private const float Dt = 1f / 60;
        private GameObject stage;
        private RaceCourse course;
        private CourseTerrain terrain;

        [SetUp]
        public void LoadMap()
        {
            stage = new GameObject("CourseTerrainFixture");
            stage.transform.position = Vector3.right * 600;
            course = Add<RaceCourse>("Environment/SkyFactory");
            terrain = new CourseTerrain(course);
        }

        private T Add<T>(string path) where T : Component
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/" + path + ".prefab");
            Assert.That(prefab, Is.Not.Null, "Setup Project가 필요합니다.");
            return Object.Instantiate(prefab, stage.transform, false).GetComponent<T>();
        }

        [TearDown]
        public void Cleanup()
        {
            terrain.Dispose();
            stage.SetActive(false);
            Object.Destroy(stage);
        }

        private Ray Down(float x, float z) =>
            new Ray(stage.transform.TransformPoint(x, 10, z), Vector3.down);

        private static bool Hit(Ray ray) =>
            Physics.Raycast(ray, 12, 1, QueryTriggerInteraction.Ignore);

        [Test]
        public void EditingTwiceAndRestoringDoesNotLeaveFloorOrPreviewCollision()
        {
            var start = course.Spawn;
            var finish = course.Goal;
            var hidden = new GameObject("Hidden");
            hidden.transform.SetParent(course.transform, false);
            hidden.SetActive(false);
            var ray = Down(0, 12);
            var map = CourseLayout.Empty();
            terrain.Apply(map);
            Assert.That(Hit(ray), Is.False);
            var deck = CourseTile.At(TileKind.Deck, 0, 12, 2);
            terrain.Preview(deck, true);
            Assert.That(Hit(ray), Is.False);
            Assert.That(map.Put(deck, out _), Is.True);
            terrain.Apply(map);
            terrain.Apply(map);
            Assert.That(terrain.Pick(ray), Is.EqualTo(2));
            Assert.That(Physics.Raycast(ray, out var hit, 12), Is.True);
            Assert.That(hit.point.y, Is.EqualTo(2).Within(.001f));
            Assert.That(map.RemoveAt(2), Is.True);
            terrain.Apply(map);
            Assert.That(terrain.Pick(ray), Is.EqualTo(-1));
            Assert.That(Hit(ray), Is.False);
            terrain.Restore();
            Assert.That(Hit(ray), Is.True);
            Assert.That(course.Spawn, Is.SameAs(start));
            Assert.That(course.Goal, Is.SameAs(finish));
            Assert.That(hidden.activeSelf, Is.False);
        }

        [Test]
        public void MovedPlazasSupportAllSixteenPositionsAndRetargetGoal()
        {
            var map = CourseLayout.Empty();
            map.Put(CourseTile.At(TileKind.Start, -14, 0), out _);
            map.Put(CourseTile.At(TileKind.Finish, 7, 111), out _);
            terrain.Apply(map);
            Assert.That(course.Spawn.localPosition.x, Is.EqualTo(-14));
            for (int i = 0; i < 16; ++i)
                Assert.That(Hit(Down(-14 - 3 + (i % 4) * 2, -(i / 4) * 1.55f)), Is.True);
            Assert.That(course.ContainsGoal(stage.transform.TransformPoint(7, 1, 111)), Is.True);
            Assert.That(course.ContainsGoal(stage.transform.TransformPoint(-5, 1, 111)), Is.False);
            terrain.Apply(null);
            Assert.That(course.ContainsGoal(stage.transform.TransformPoint(-5, 1, 112)), Is.True);
        }

        [Test]
        public void RunnerWalksAndJumpsThroughTheTemplate()
        {
            terrain.Apply(CourseLayout.Template());
            var runner = Add<PlayerMotor>("Characters/WhoPutThatThereRunner");
            runner.Respawn(course.Spawn.position, course.Spawn.rotation);
            Physics.SyncTransforms();
            float[] takeoffs = { 17.2f, 27.2f, 67.2f, 73.2f, 93.2f };
            int next = 0;
            for (int tick = 0; tick < 1600; ++tick)
            {
                bool jump = next < takeoffs.Length && runner.transform.position.z >= takeoffs[next];
                if (jump)
                {
                    Assert.That(runner.IsGrounded, Is.True, "점프 지점 " + takeoffs[next]);
                    next++;
                }
                runner.Simulate(new PlayerCommand(Vector3.forward, false, jump, false), Dt);
                if (course.ContainsGoal(runner.Center)) break;
                if (runner.transform.position.y < course.FallY)
                    Assert.Fail("템플릿 추락 " + runner.transform.position);
            }
            Assert.That(next, Is.EqualTo(takeoffs.Length));
            Assert.That(course.ContainsGoal(runner.Center), Is.True);
        }
    }
}
#endif
