using NUnit.Framework;

namespace WhoPutThatThere.Tests
{
    public sealed class CurvedPathTests
    {
        [TestCase(0, 0, 52)]
        [TestCase(1, 12, 45)]
        [TestCase(2, 5, 28)]
        [TestCase(3, -12, 35)]
        public void ExitSnapsToTheUpperLane(int turn, int x, int z)
        {
            var map = CourseLayout.Empty();
            var stair = CourseTile.At(TileKind.Spiral, turn == 0 ? 5 : 0, 40, 2, turn);
            map.Tiles.Add(stair);
            var cursor = CourseTile.At(TileKind.Deck, x, z, 0, turn);
            Assert.IsTrue(CourseConnection.TrySnap(map, cursor, out var snapped));
            cursor.Height = 8;
            Assert.AreEqual(cursor, snapped);
            Assert.IsTrue(map.Put(snapped, out var reason), reason);
            Assert.IsTrue(stair.CanResize);
            Assert.AreEqual(-1, map.IndexAt(stair.X, stair.Z));
        }

        [TestCase(TileKind.RoundIsland, 0, 0, 0, 3, 3)]
        [TestCase(TileKind.Curve, 0, 2, -4, -2, -4)]
        [TestCase(TileKind.Curve, 1, -4, -2, -4, 2)]
        [TestCase(TileKind.Curve, 2, -2, 4, 2, 4)]
        [TestCase(TileKind.Curve, 3, 4, 2, 4, -2)]
        public void PlacementRequiresActualSupport(TileKind kind, int turn, int x, int z, int emptyX, int emptyZ)
        {
            var map = CourseLayout.Empty();
            map.Tiles.Add(CourseTile.At(kind, 0, 40, 0, turn));
            using var room = new RoomSession();
            Assert.IsTrue(room.StartLab(map, out var reason), reason);
            Assert.IsTrue(room.CanPlace(DeviceKind.JumpPad, x, 40 + z, 0, 0, 0, out _, out _));
            Assert.IsFalse(room.CanPlace(DeviceKind.JumpPad, emptyX, 40 + emptyZ, 0, 0, 0, out _, out _));
            Assert.IsFalse(map.CanPut(CourseTile.At(TileKind.Bubble, emptyX, 40 + emptyZ), out _));
            Assert.AreEqual(-1, map.IndexAt(emptyX, 40 + emptyZ));
        }

        [TestCase(0, -7, 57)]
        [TestCase(1, 17, 47)]
        [TestCase(2, 7, 23)]
        [TestCase(3, -17, 33)]
        public void MatchingTheActualPortWorksInEitherPlacementOrder(int turn, int x, int z)
        {
            var a = CourseTile.At(TileKind.Spiral, 0, 40, 2, turn).Shaped(20, 22, 7, 9);
            var b = CourseTile.At(TileKind.RoundIsland, x, z, 11, turn).Shaped(8, 12, 3, 0);
            var map = CourseLayout.Empty();
            map.Tiles.Add(a);
            var cursor = b;
            cursor.Height = 0;
            cursor.X++;
            cursor.Z++;
            Assert.IsTrue(CourseConnection.TrySnap(map, cursor, out var island));
            Assert.AreEqual(b, island);
            map.Tiles[2] = b;
            cursor = a;
            cursor.Height = 0;
            Assert.IsTrue(CourseConnection.TrySnap(map, cursor, out var spiral));
            Assert.AreEqual(a, spiral);
            Assert.IsTrue(map.CanPut(spiral, out var reason), reason);
        }

        [Test]
        public void AlteredCurveReservesTheWholeSpanAndRejectsUnsupportedDevices()
        {
            var map = CourseLayout.Empty();
            var bend = CourseTile.At(TileKind.Curve, 0, 40).Shaped(30, 24, -7, 4);
            map.Tiles.Add(bend);
            Assert.IsFalse(map.CanPut(CourseTile.At(TileKind.RoundIsland, 23, 40).Shaped(20, 10, -2, 0), out _));
            Assert.IsFalse(map.CanPut(CourseTile.At(TileKind.Bubble, 0, 40, 2), out _));
            var start = CourseTile.At(TileKind.Spiral, 6, 63).Shaped(22, 22, 6, 9);
            Assert.IsTrue(CourseConnection.TrySnap(map, start, out var next));
            Assert.AreEqual(4, next.Height);
            Assert.AreEqual(63, next.Z);
            Assert.AreEqual(6, next.X);
            Assert.AreEqual(4, bend.SurfaceHeight(0, 52), .001f);
            Assert.IsTrue(map.CanPut(next, out _));
            Assert.IsFalse(CourseConnection.TrySnap(map, CourseTile.At(TileKind.Step, 17, 40), out _));
        }

        [TestCase(-7)]
        [TestCase(0)]
        [TestCase(7)]
        public void IslandOutlineAndSupportAgreeAtEachQuarterTurn(int bend)
        {
            var tile = CourseTile.At(TileKind.RoundIsland, 0, 40).Shaped(22, 8, bend, 0);
            for (int i = 0; i < CurvedPath.Sections; ++i)
            {
                var p = CurvedPath.Row(tile, i, 1);
                Assert.IsTrue(CurvedPath.Covers(tile, p.x * .999f, p.z * .999f));
                Assert.IsFalse(CurvedPath.Covers(tile, p.x * 1.001f, p.z * 1.001f));
            }
        }

        [Test]
        public void CurveCannotSupportARailSpanningBothVoids()
        {
            var map = CourseLayout.Empty();
            map.Tiles.Add(CourseTile.At(TileKind.Curve, 0, 40));
            Assert.IsFalse(map.CanPut(CourseTile.At(TileKind.Wall, 0, 40).Sized(0, 16), out _));
        }
    }
}
