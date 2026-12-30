using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace WhoPutThatThere.Tests
{
    public sealed class CourseIslandTests
    {
        [Test]
        public void OnlyTouchableMatchingEndsAreLinkedInLocalCoordinates()
        {
            var map = CourseLayout.Empty();
            map.Tiles.Clear();
            var lower = CourseTile.At(TileKind.Deck, 0, 0, 8);
            var slope = CourseTile.At(TileKind.Ramp, 7, 0, 8, 1);
            var upper = CourseTile.At(TileKind.Deck, 11, 4, 10, 3);
            // 경사로 오른쪽에 다른 층이 있어도 경사면의 측면과 연결하면 안 된다.
            var flank = CourseTile.At(TileKind.Step, 7, -4, 8);
            var seams = new CourseSeams();
            map.Tiles.AddRange(new[] { lower, slope, upper, flank });
            seams.Index(map);
            Assert.AreEqual(2, seams.Pattern(lower));
            Assert.AreEqual(4, seams.Pattern(slope));
            Assert.AreEqual(0, seams.Pattern(flank) & 15);

            upper.X = 15;
            upper.Z = 0;
            map.Tiles[2] = upper;
            map.Tiles.Reverse();
            seams.Index(map);
            Assert.AreEqual(5, seams.Pattern(slope));
            Assert.AreEqual(1, seams.Pattern(upper));
            map.Tiles[2] = CourseTile.At(TileKind.Stairs, 7, 0, 8, 1).Sized(4, 8);
            seams.Index(map);
            Assert.AreEqual(5, seams.Pattern(map.Tiles[2]));
            Assert.AreEqual(2, seams.Pattern(lower));
            Assert.AreEqual(1, seams.Pattern(upper));
            upper.Height--;
            map.Tiles[1] = upper;
            seams.Index(map);
            Assert.AreEqual(4, seams.Pattern(slope));
            Assert.AreEqual(0, seams.Pattern(upper) & 15);

            map.Tiles.Clear();
            map.Tiles.AddRange(new[] { lower, CourseTile.At(TileKind.Tower, 8, 0, 8),
                CourseTile.At(TileKind.Flag, 0, 5, 8) });
            seams.Index(map);
            Assert.AreEqual(0, seams.Pattern(lower) & 15);
        }

        [Test]
        public void MainColourGetsOneClockFacePerSquareIsland()
        {
            var tile = CourseTile.At(TileKind.Plaza, 0, 0).Sized(12, 12);
            var a = new CourseTileMesh().Make(tile, CourseTheme.Clockwork);
            var b = new CourseTileMesh().Make(tile, CourseTheme.Clockwork, CourseProfile.Standard, CourseSeams.Alternate);
            try
            {
                var vertices = a.vertices;
                var uv = a.uv;
                float density = DeckCoating.PrintScale(CourseTheme.Clockwork);
                var face = a.GetTriangles(0).Where(i => vertices[i].y == 0).Distinct().ToArray();
                Assert.That(face.Length, Is.GreaterThan(32));
                Assert.AreEqual(.5f, uv[face.First(i => vertices[i] == Vector3.zero)].x * density, .0001f);
                Assert.That(face.All(i => uv[i].x * density > 0 && uv[i].x * density < 1 &&
                    uv[i].y * density > 0 && uv[i].y * density < 1), Is.True);
                Assert.IsFalse(vertices.SequenceEqual(b.vertices));
                Assert.IsFalse(uv.SequenceEqual(b.uv));
                Assert.AreEqual(a.bounds.size.x, b.bounds.size.x, .001f);
                Assert.AreEqual(a.bounds.size.z, b.bounds.size.z, .001f);
            }
            finally { Object.Destroy(a); Object.Destroy(b); }
        }

        [Test]
        public void AddingAndRemovingALinkRefreshesBothEndsWithoutMovingTheCollider()
        {
            var root = new GameObject("SeamFixture");
            var course = root.AddComponent<RaceCourse>();
            var stock = new GameObject("Stock");
            stock.transform.SetParent(root.transform, false);
            course.Configure(stock.transform, stock.AddComponent<BoxCollider>());
            using var terrain = new CourseTerrain(course);
            try
            {
                var layout = CourseLayout.Empty();
                layout.Theme = CourseTheme.Bubble;
                var island = CourseTile.At(TileKind.Plaza, 0, 24).Sized(12, 12);
                layout.Tiles.Add(island);
                terrain.Apply(layout);
                var part = root.transform.Find("CourseWorkshop").Cast<Transform>()
                    .Single(t => t.name == "Tile" && t.localPosition.z == 24);
                var mesh = part.GetComponent<MeshFilter>();
                var floor = part.GetComponentInChildren<BoxCollider>();
                var size = floor.size;
                var center = floor.center;
                var isolated = mesh.sharedMesh;
                layout.Tiles.Add(CourseTile.At(TileKind.Bridge, 0, 35));
                terrain.Apply(layout);
                Assert.AreNotSame(isolated, mesh.sharedMesh);
                terrain.Preview(island, true);
                Assert.AreSame(mesh.sharedMesh, root.transform.Find("CourseWorkshop/Preview").GetComponent<MeshFilter>().sharedMesh);
                layout.Tiles.RemoveAt(3);
                terrain.Apply(layout);
                Assert.AreSame(isolated, mesh.sharedMesh);
                Assert.AreSame(floor, part.GetComponentInChildren<BoxCollider>());
                Assert.AreEqual(size, floor.size);
                Assert.AreEqual(center, floor.center);
            }
            finally
            {
                terrain.Restore();
                root.SetActive(false);
                Object.Destroy(root);
            }
        }
    }
}
