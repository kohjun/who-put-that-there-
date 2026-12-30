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
            Assert.IsFalse(stair.CanResize);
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

        [Test]
        public void CurveCannotSupportARailSpanningBothVoids()
        {
            var map = CourseLayout.Empty();
            map.Tiles.Add(CourseTile.At(TileKind.Curve, 0, 40));
            Assert.IsFalse(map.CanPut(CourseTile.At(TileKind.Wall, 0, 40).Sized(0, 16), out _));
        }
    }
}
