#if UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace WhoPutThatThere.Tests
{
    public sealed class ScenicWorksTests
    {
        [Test]
        public void EachProfileHasItsOwnWorkingShopWithSharedPartsAndTheSamePoseAtTheSameHostTick()
        {
            var designs = new List<Vector3[]>();
            var villages = new List<Vector3[]>();
            var parent = new GameObject("WorksFixture");
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            try
            {
                for (int i = 0; i <= OfficialCourses.Count + ChallengeCourses.Count + KineticCourses.Count; i++)
                {
                    int extra = i - OfficialCourses.Count - 1;
                    var map = extra < 0 ? OfficialCourses.Create((CourseTheme)i) :
                        extra < ChallengeCourses.Count ? ChallengeCourses.Create(extra) :
                        KineticCourses.Create(extra - ChallengeCourses.Count);
                    using var sky = new CourseSkyline(parent.transform, shader, map.Theme);
                    var moment = LandmarkSignal.Race(23, System.Array.Empty<RoomPlayer>(), map);
                    sky.Tick(map, 0, true, moment);
                    var parts = sky.Root.GetComponentsInChildren<MeshFilter>(true);
                    var shops = parts.Where(p => p.name == "WorkshopStand").ToArray();
                    var movers = parts.Where(p => p.name == "WorkshopMobile").ToArray();
                    var terraces = parts.Where(p => p.name == "WorkshopTerrace").ToArray();
                    Assert.AreEqual(2, terraces.Length);
                    Assert.AreSame(terraces[0].sharedMesh, terraces[1].sharedMesh);
                    var village = terraces[0].sharedMesh;
                    Assert.That(village.vertexCount, Is.InRange(1000, 3000), map.Name);
                    var coast = village.vertices;
                    Assert.IsFalse(villages.Any(other => other.SequenceEqual(coast)), map.Name);
                    villages.Add(coast);
                    CheckFaces(village);
                    Assert.Less(parts.Where(p => p.name != "DistrictSea").Sum(p => p.sharedMesh.vertexCount),
                        100000, map.Name);
                    Assert.AreEqual(2, shops.Length);
                    Assert.AreEqual(2, movers.Length);
                    Assert.AreSame(shops[0].sharedMesh, shops[1].sharedMesh);
                    Assert.AreSame(movers[0].sharedMesh, movers[1].sharedMesh);
                    var vertices = shops[0].sharedMesh.vertices.Concat(movers[0].sharedMesh.vertices).ToArray();
                    Assert.IsFalse(designs.Any(other => other.SequenceEqual(vertices)), map.Name);
                    Assert.That(vertices.Length, Is.InRange(1000, 5000), map.Name);
                    designs.Add(vertices);
                    var origin = i == 0 ? Vector3.zero : new Vector3(map.Tiles[0].X, map.Tiles[0].Height, map.Tiles[0].Z);
                    foreach (var shop in shops)
                    {
                        var v = Quaternion.Euler(-18, 0, 0) * (shop.transform.position - origin - new Vector3(0, 3, -5));
                        float side = Mathf.Abs(v.x) / (v.z * Mathf.Tan(31.5f * Mathf.Deg2Rad) * 16 / 9);
                        Assert.That(side, Is.InRange(.72f, .92f), map.Name);
                        Assert.IsEmpty(shop.GetComponentsInChildren<Collider>(true));
                    }
                    foreach (var terrace in terraces)
                    {
                        var site = shops.Single(o => o.transform.position == terrace.transform.position);
                        Assert.AreEqual(site.transform.rotation, terrace.transform.rotation);
                        Assert.AreEqual(site.transform.lossyScale, terrace.transform.lossyScale);
                        Assert.IsEmpty(terrace.GetComponentsInChildren<Collider>(true));
                        Assert.AreEqual(LayerMask.NameToLayer("Ignore Raycast"), terrace.gameObject.layer);
                    }
                    // 출발선에서 볼 때 기념물 앞에 같은 방향의 공방이 놓이면 안 된다.
                    var icon = sky.Root.Find("CourseLandmark");
                    var behind = terraces.Single(t => (t.transform.position.x - origin.x) *
                        (icon.position.x - origin.x) > 0);
                    Assert.That(behind.GetComponent<Renderer>().bounds.min.z, Is.GreaterThan(icon.position.z + 8), map.Name);
                    foreach (var item in shops.Concat(movers).Concat(terraces))
                    {
                        Assert.IsTrue(item.sharedMesh.uv.All(p => p.x > 0 && p.x < 1), map.Name);
                        Assert.IsTrue(item.sharedMesh.normals.All(n => n.sqrMagnitude > .99f && n.sqrMagnitude < 1.01f), map.Name);
                        Assert.AreSame(sky.Paint, item.GetComponent<Renderer>().sharedMaterial);
                    }
                    var arm = movers[0].transform;
                    var rest = arm.localRotation;
                    var home = arm.localPosition;
                    sky.Tick(map, 1, true, moment.Encourage(1));
                    Assert.IsTrue(home != arm.localPosition || rest != arm.localRotation, map.Name);
                    sky.Tick(map, 342, true, moment);
                    Assert.AreEqual(rest, arm.localRotation, map.Name);
                    Assert.AreEqual(home, arm.localPosition, map.Name);
                    if (i == 0) continue;
                    foreach (var part in shops.Concat(movers).Concat(terraces)) CheckMargin(map, part);
                }
                Assert.AreEqual(13, designs.Count);
            }
            finally { Object.Destroy(parent); }
        }

        [Test]
        public void RepositionAndReplaceOnlyWhenChangingProfile()
        {
            var parent = new GameObject("EditWorksFixture");
            try
            {
                using var sky = new CourseSkyline(parent.transform, Shader.Find("Universal Render Pipeline/Lit"), CourseTheme.Candy);
                var map = OfficialCourses.Create(CourseTheme.Candy);
                sky.Tick(map, 0, true);
                var shop = sky.Root.Find("WorkshopStand");
                var part = shop.GetComponent<MeshFilter>();
                var terrace = sky.Root.Find("WorkshopTerrace").GetComponent<MeshFilter>();
                var firstVillage = terrace.sharedMesh;
                var first = part.sharedMesh;
                sky.Tick(map, 1, false);
                Assert.IsFalse(shop.gameObject.activeInHierarchy);
                Assert.IsFalse(terrace.gameObject.activeInHierarchy);
                map.Tiles.Add(CourseTile.At(TileKind.Step, -160, 100));
                sky.Tick(map, 2, true);
                Assert.AreSame(first, part.sharedMesh);
                CheckMargin(map, part);
                CheckMargin(map, terrace);
                Assert.AreSame(firstVillage, terrace.sharedMesh);
                sky.Tick(ChallengeCourses.Create(2), 3, true);
                Assert.AreNotSame(first, part.sharedMesh);
                Assert.AreNotSame(firstVillage, terrace.sharedMesh);
                using (var quality = new VisualBudget())
                {
                    quality.Apply(true);
                    Assert.AreEqual(!VisualBudget.Economy, shop.gameObject.activeInHierarchy);
                    Assert.AreEqual(!VisualBudget.Economy, terrace.gameObject.activeInHierarchy);
                }
                Assert.IsTrue(shop.gameObject.activeInHierarchy);
                Assert.IsTrue(terrace.gameObject.activeInHierarchy);
            }
            finally { Object.Destroy(parent); }
        }

        private static void CheckMargin(CourseLayout map, MeshFilter part)
        {
            var box = part.GetComponent<Renderer>().bounds;
            float left = map.Tiles.Min(tile => tile.X - .5f * tile.Width);
            float right = map.Tiles.Max(tile => tile.X + .5f * tile.Width);
            float end = map.Tiles.Max(tile => tile.Z + .5f * tile.Depth);
            Assert.IsTrue(box.max.x < left - 8 || box.min.x > right + 8 || box.min.z > end + 8, map.Name);
        }

        [Test]
        public void PipeBendsHaveContinuousNormalsAndOutwardFaces()
        {
            var mould = new ToyMould();
            mould.Pipe(1, .3f, Vector3.zero, Vector3.up * 6, new Vector3(0, 6, 6), new Vector3(5, 6, 6));
            mould.Helix(4, Vector3.zero, 4, 5, 2.2f, .5f, 48);
            var mesh = mould.Finish("Pipe");
            try
            {
                Assert.AreEqual((12 + 48) * 8 * 6, mesh.triangles.Length);
                CheckFaces(mesh);
            }
            finally { Object.Destroy(mesh); }
        }

        private static void CheckFaces(Mesh mesh)
        {
            var v = mesh.vertices;
            var n = mesh.normals;
            var idx = mesh.triangles;
            for (int i = 0; i < idx.Length; i += 3)
            {
                int a = idx[i], b = idx[i + 1], c = idx[i + 2];
                var normal = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
                Assert.Greater(Vector3.Dot(normal, n[a] + n[b] + n[c]), 0);
            }
        }
    }
}
#endif
