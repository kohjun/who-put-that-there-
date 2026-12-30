#if UNITY_EDITOR
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace WhoPutThatThere.Tests
{
    public sealed class ClockworkHeartTests
    {
        [Test]
        public void OnlyAnUnobstructedSpireCanHaveTheCenterpiece()
        {
            var map = ChallengeCourses.Create(0);
            Assert.That(ClockworkHeart.Fits(map), Is.True);
            Assert.That(ClockworkHeart.Fits(OfficialCourses.Create(CourseTheme.Clockwork)), Is.False);
            map.Theme = CourseTheme.Candy;
            Assert.That(ClockworkHeart.Fits(map), Is.False);
            map.Theme = CourseTheme.Clockwork;
            map.Tiles[1] = CourseTile.At(TileKind.Finish, 0, -8, 94);
            Assert.That(ClockworkHeart.Fits(map), Is.False);
            map.Tiles[1] = CourseTile.At(TileKind.Finish, 0, -8, 96);
            // 중심에서 14m 떨어진 조각도 길이 12m인 면이 축을 향하면 보호 원을 침범한다.
            map.Tiles.Add(CourseTile.At(TileKind.Deck, 44, 22, 32).Sized(4, 12));
            Assert.That(ClockworkHeart.Fits(map), Is.True);
            map.Tiles[map.Tiles.Count - 1] = CourseTile.At(TileKind.Deck, 44, 22, 32, 1).Sized(4, 12);
            Assert.That(ClockworkHeart.Fits(map), Is.False);
        }

        [Test]
        public void GearTrainSharesTheSkylineAndHidesWhileEditing()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Environment/SkyFactory.prefab");
            var course = Object.Instantiate(prefab);
            try
            {
                using var scene = new SkyFactoryMotion(course.transform);
                var map = ChallengeCourses.Create(0);
                scene.Tick(0, false, map);
                var heart = course.transform.Find("CourseSkyline/ClockworkHeart");
                Assert.That(heart, Is.Not.Null);
                Assert.That(heart.localPosition, Is.EqualTo(new Vector3(30, 0, 22)));
                Assert.That(heart.GetComponentsInChildren<Collider>(true), Is.Empty);
                var wheel = heart.Find("DriveWheel");
                var pinion = heart.Find("FollowerWheel");
                var piston = heart.Find("SteamPiston");
                var before = piston.localPosition;
                var angle = pinion.localRotation;
                scene.Tick(1, false, map);
                Assert.That(Quaternion.Angle(Quaternion.identity, wheel.localRotation), Is.EqualTo(26).Within(.01));
                Assert.That(Quaternion.Angle(angle, pinion.localRotation), Is.EqualTo(39).Within(.01));
                Assert.That(piston.localPosition, Is.Not.EqualTo(before));
                float radiusSquared = 0;
                foreach (var part in heart.GetComponentsInChildren<MeshFilter>())
                {
                    Assert.That(part.gameObject.layer, Is.EqualTo(LayerMask.NameToLayer("Ignore Raycast")));
                    foreach (var vertex in part.sharedMesh.vertices)
                    {
                        var p = part.transform.localPosition + part.transform.localRotation * vertex;
                        radiusSquared = Mathf.Max(radiusSquared, p.x * p.x + p.z * p.z);
                    }
                }
                Assert.That(radiusSquared, Is.LessThan(81f));
                scene.Tick(2, true, map);
                Assert.That(heart.gameObject.activeInHierarchy, Is.False);
                map.Tiles.Add(CourseTile.At(TileKind.Deck, 30, 22, 48));
                scene.Tick(3, false, map);
                Assert.That(heart.gameObject.activeSelf, Is.False);
                map.Tiles.RemoveAt(map.Tiles.Count - 1);
                scene.Tick(4, false, map);
                Assert.That(heart.gameObject.activeInHierarchy, Is.True);
            }
            finally { Object.Destroy(course); }
        }
    }
}
#endif
