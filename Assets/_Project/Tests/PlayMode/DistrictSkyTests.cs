#if UNITY_EDITOR
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace WhoPutThatThere.Tests
{
    public sealed class DistrictSkyTests
    {
        [Test]
        public void EachCourseHasDistinctLightAndTheSameThemeCanChangeWeather()
        {
            var skies = new HashSet<uint>();
            for (int i = 0; i < 13; ++i)
            {
                int extra = i - OfficialCourses.Count - 1;
                var map = extra < 0 ? OfficialCourses.Create((CourseTheme)i) :
                    extra < ChallengeCourses.Count ? ChallengeCourses.Create(extra) :
                    KineticCourses.Create(extra - ChallengeCourses.Count);
                var palette = FactoryDaylight.Palette(map.Theme, CourseTerrain.ProfileFor(map));
                Assert.IsTrue(skies.Add(palette.mid), map.Name);
                Assert.AreNotEqual(palette.top, palette.horizon, map.Name);
                Assert.AreNotEqual(palette.mid, palette.horizon, map.Name);
            }
        }

        [Test]
        public void MoreRoundedShellKeepsOriginalBoundsAndTopology()
        {
            var center = new Vector3(4, 2, -1);
            var size = new Vector3(8, 4, 3);
            var m = new ToyMould();
            m.Box(0, center, size, rounded: true);
            var before = m.Finish("Before");
            m = new ToyMould();
            m.Bolster(0, center, size);
            var after = m.Finish("After");
            try
            {
                Assert.Less(Vector3.Distance(before.bounds.center, after.bounds.center), .001f);
                Assert.Less(Vector3.Distance(before.bounds.size, after.bounds.size), .001f);
                CollectionAssert.AreEqual(before.triangles, after.triangles);
                CollectionAssert.AreEqual(before.uv, after.uv);
                Assert.Less((after.vertices[0] - center).magnitude, (before.vertices[0] - center).magnitude);
            }
            finally
            {
                Object.Destroy(before);
                Object.Destroy(after);
            }
        }
    }
}
#endif
