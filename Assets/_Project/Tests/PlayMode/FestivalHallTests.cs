#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace WhoPutThatThere.Tests
{
    public sealed class FestivalHallTests
    {
        [Test]
        public void EveryCourseKeepsItsMovingHallOutsideTheTrackAndReplaysTheSameTick()
        {
            var parent = new GameObject("HallFixture");
            var fronts = new List<Vector3[]>();
            try
            {
                var lit = Shader.Find("Universal Render Pipeline/Lit");
                for (int i = 0; i <= OfficialCourses.Count + ChallengeCourses.Count + KineticCourses.Count; i++)
                {
                    int extra = i - OfficialCourses.Count - 1;
                    var map = extra < 0 ? OfficialCourses.Create((CourseTheme)i) :
                        extra < ChallengeCourses.Count ? ChallengeCourses.Create(extra) :
                        KineticCourses.Create(extra - ChallengeCourses.Count);
                    using var sky = new CourseSkyline(parent.transform, lit, map.Theme);
                    var tick = LandmarkSignal.Race(12, System.Array.Empty<RoomPlayer>(), map);
                    sky.Tick(map, 0, true, tick);
                    var hall = sky.Root.Find("FestivalHall");
                    Assert.IsTrue(hall && hall.gameObject.activeInHierarchy, map.Name);
                    var drive = hall.Find("HallDrive");
                    var shell = hall.GetComponent<MeshFilter>().sharedMesh;
                    var rotor = drive.GetComponent<MeshFilter>().sharedMesh;
                    Assert.That(shell.vertexCount + rotor.vertexCount, Is.InRange(1600, 5200), map.Name);
                    Assert.IsEmpty(hall.GetComponentsInChildren<Collider>(true));
                    Assert.IsTrue(hall.GetComponentsInChildren<MeshRenderer>().All(r => r.sharedMaterial == sky.Paint));
                    var facade = shell.vertices;
                    Assert.IsFalse(fronts.Any(other => other.SequenceEqual(facade)), map.Name);
                    fronts.Add(facade);
                    Assert.IsTrue(facade.All(Inside), map.Name);
                    var p = drive.localPosition;
                    var q = drive.localRotation;
                    var ornament = rotor.vertices;
                    sky.Tick(map, 0, true, LandmarkSignal.Race(35, System.Array.Empty<RoomPlayer>(), map).Encourage(1));
                    Assert.IsTrue(drive.localPosition != p || drive.localRotation != q, map.Name);
                    Assert.IsTrue(ornament.All(v => Inside(drive.localPosition + drive.localRotation * v)), map.Name);
                    sky.Tick(map, 123.5f, true, tick);
                    Assert.AreEqual(p, drive.localPosition);
                    Assert.AreEqual(q, drive.localRotation);
                    Assert.AreSame(shell, hall.GetComponent<MeshFilter>().sharedMesh);

                    var home = hall.localPosition;
                    float reserve = FestivalHall.Radius * hall.localScale.x + FestivalHall.Clearance;
                    if (map.Theme == CourseTheme.Sky)
                    {
                        Assert.GreaterOrEqual(home.x - 18, reserve);
                        continue;
                    }
                    foreach (var tile in map.Tiles)
                    {
                        float x = Mathf.Abs(tile.X - home.x) - tile.Width * .5f;
                        float z = Mathf.Abs(tile.Z - home.z) - tile.Depth * .5f;
                        Assert.GreaterOrEqual(Mathf.Max(x, z), reserve, map.Name);
                    }
                    // 편집 중 안 보이는 건물을 새 발판이 차지하면 그다음 시험 주행에서 가려져야 한다.
                    sky.Tick(map, 0, false);
                    map.Tiles.Add(CourseTile.At(TileKind.Deck, (int)home.x, (int)home.z));
                    sky.Tick(map, 0, true);
                    Assert.IsFalse(hall.gameObject.activeSelf);
                    sky.Tick(map, 0, false);
                    map.Tiles.RemoveAt(map.Tiles.Count - 1);
                    sky.Tick(map, 0, true);
                    Assert.IsTrue(hall.gameObject.activeSelf);
                    Assert.AreSame(rotor, drive.GetComponent<MeshFilter>().sharedMesh);
                }
                Assert.AreEqual(13, fronts.Count);
            }
            finally { Object.Destroy(parent); }
        }

        private static bool Inside(Vector3 point) =>
            point.x * point.x + point.z * point.z <= FestivalHall.Radius * FestivalHall.Radius;

        [Test]
        public void EconomyTemporarilyHidesBothRenderers()
        {
            var root = new GameObject("HallQuality");
            try
            {
                using var sky = new CourseSkyline(root.transform, Shader.Find("Universal Render Pipeline/Lit"), CourseTheme.Sky);
                using var budget = new VisualBudget();
                var hall = sky.Root.Find("FestivalHall");
                var drive = hall.Find("HallDrive");
                budget.Apply(true);
                sky.Tick(null, 10, true);
                Assert.IsFalse(drive.gameObject.activeInHierarchy);
                budget.Apply(false);
                sky.Tick(null, 11, true);
                Assert.IsTrue(drive.gameObject.activeInHierarchy);
            }
            finally { Object.Destroy(root); }
        }
    }
}
#endif
