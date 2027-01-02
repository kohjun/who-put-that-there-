#if UNITY_EDITOR
using NUnit.Framework;
using UnityEngine;

namespace WhoPutThatThere.Tests
{
    public sealed class PresentationReadabilityTests
    {
        [Test]
        public void GraphicsCountersExportMiBAndPreserveUnknownValues()
        {
            var memory = new GraphicsFootprint(1572864, 4UL << 30);
            Assert.AreEqual("role\tdriver_mib\ttextures_mib\nHost\t1.50\t4096.00", memory.Append("role\nHost"));
            var missing = new GraphicsFootprint(-1, 0);
            Assert.AreEqual("NA", missing.Driver);
            Assert.AreEqual("NA", missing.Textures);
            Assert.IsEmpty(missing.Append(""));
        }

        [Test]
        public void RemoteCourseAndHostShareHallGeometryAndMotionWithoutASecondClock()
        {
            var runners = new RoomPlayer[RoomSession.Capacity];
            runners[0] = new RoomPlayer { Pose = new RunnerPose { Grounded = true } };
            runners[^1] = new RoomPlayer { Pose = new RunnerPose { Vertical = 2, Stun = .17f } };
            for (int i = 0; i <= OfficialCourses.Count + ChallengeCourses.Count + KineticCourses.Count; i++)
            {
                int extra = i - OfficialCourses.Count - 1;
                var map = extra < 0 ? OfficialCourses.Create((CourseTheme)i) :
                    extra < ChallengeCourses.Count ? ChallengeCourses.Create(extra) :
                    KineticCourses.Create(extra - ChallengeCourses.Count);
                var remote = CourseCodec.Decode(CourseCodec.Encode(map));
                Assert.True(PassageSite.TryFind(map, out var from));
                Assert.True(PassageSite.TryFind(remote, out var to));
                Assert.AreEqual(from.Power, to.Power);
                Assert.AreEqual(from.Center, to.Center);
                foreach (int tick in new[] { 0, 30, 1800, 36000 })
                {
                    PassageCrest.Pose(from, LandmarkSignal.Race(tick, runners, map), out var p, out var angle);
                    PassageCrest.Pose(to, LandmarkSignal.Race(tick, runners, remote), out var q, out var heading);
                    Assert.AreEqual(p, q);
                    Assert.AreEqual(angle, heading);
                }
            }
        }

        [Test]
        public void HallLightFollowsSlopesAndClearsOnExit()
        {
            var course = new GameObject("Tilted course");
            try
            {
                var root = course.transform;
                root.SetPositionAndRotation(new Vector3(80, -40, 5), Quaternion.Euler(0, 83, 0));
                root.localScale = new Vector3(1.5f, 2, 1);
                Assert.True(PassageSite.TryFind(OfficialCourses.Create(CourseTheme.Scrap), out var site));
                HallLighting.Bind(root, site);
                var frame = Shader.GetGlobalMatrix("_WpttHallFromWorld");
                Vector3 Local(Vector3 p) => frame.MultiplyPoint3x4(root.TransformPoint(p));
                Assert.That(Vector3.Distance(Local(site.Entrance), Vector3.back), Is.LessThan(.001f));
                Assert.That(Vector3.Distance(Local(site.Exit), Vector3.forward), Is.LessThan(.001f));
                Assert.That(Local(site.Center + Vector3.up * site.Ceiling).y, Is.EqualTo(1).Within(.001f));
                Assert.That(Local(site.Center + Vector3.right * (site.Width * .5f)).x, Is.EqualTo(1).Within(.001f));
                Assert.AreEqual(1f, Shader.GetGlobalVector("_WpttHallFill").w);
                Assert.True(PassageSite.TryFind(ChallengeCourses.Create(0), out var tower));
                var ramp = HallLighting.Frame(root, tower);
                for (int i = 0; i <= 12; ++i)
                {
                    var point = root.TransformPoint(tower.Point(i / 12f));
                    Vector4 p = ramp * new Vector4(point.x, point.y, point.z, 1);
                    Assert.That(Mathf.Max(p.y, p.w), Is.EqualTo(0).Within(.0001f));
                }
            }
            finally
            {
                HallLighting.Clear();
                Object.Destroy(course);
            }
            Assert.AreEqual(Vector4.zero, Shader.GetGlobalVector("_WpttHallFill"));
        }

        [Test]
        public void OnlyDecorationBetweenLensAndRunnerIsTemporarilyHidden()
        {
            var stage = new GameObject("Sight");
            var course = stage.AddComponent<RaceCourse>();
            var stock = new GameObject("Stock");
            stock.transform.SetParent(stage.transform, false);
            course.Configure(stock.transform, stock.AddComponent<BoxCollider>());
            var sight = new CourseSight();
            using var terrain = new CourseTerrain(course);
            try
            {
                var map = CourseLayout.Empty();
                map.Tiles.Add(CourseTile.At(TileKind.Balloon, 0, 0));
                map.Tiles.Add(CourseTile.At(TileKind.Flag, 0, 12));
                map.Tiles.Add(CourseTile.At(TileKind.Sign, 0, -12));
                map.Tiles.Add(CourseTile.At(TileKind.Railing, 5, 8));
                map.Tiles.Add(CourseTile.At(TileKind.Bubble, 5, 18));
                map.Tiles.Add(CourseTile.At(TileKind.Checkpoint, 5, 32));
                terrain.Apply(map);
                terrain.Apply(map);
                var props = terrain.Decorations;
                Assert.AreEqual(3, props.Count);
                var eye = new Vector3(0, 3, -5);
                var feet = Vector3.forward * 5;
                props[2].forceRenderingOff = true;
                sight.Cover(props, eye, feet);
                Assert.True(props[0].forceRenderingOff);
                Assert.False(props[1].forceRenderingOff);
                sight.Restore();
                Assert.False(props[0].forceRenderingOff);
                Assert.True(props[2].forceRenderingOff);
                props[2].forceRenderingOff = false;
                sight.Cover(props, eye + 6 * Vector3.right, feet);
                Assert.False(props[0].forceRenderingOff);
                terrain.Restore();
                Assert.IsEmpty(props);
            }
            finally
            {
                sight.Restore();
                Object.Destroy(stage);
            }
        }
    }
}
#endif
