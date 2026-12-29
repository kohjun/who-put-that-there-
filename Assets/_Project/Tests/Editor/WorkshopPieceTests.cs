using System;
using System.IO;
using System.Numerics;
using NUnit.Framework;

namespace WhoPutThatThere.Tests
{
    public sealed class WorkshopPieceTests
    {
        [TestCase(TileKind.Ramp, 8)]
        [TestCase(TileKind.Stairs, 6)]
        public void SlopeRotatesFromLowToHighAndStaysWithinHeightLimit(TileKind kind, int length)
        {
            var map = CourseLayout.Empty();
            for (int i = 0; i < 4; ++i)
            {
                var tile = CourseTile.At(kind, 4, 40, 1, i);
                var axes = new[] { Vector3.UnitZ, Vector3.UnitX, -Vector3.UnitZ, -Vector3.UnitX };
                var end = axes[i] * (length * .5f);
                Assert.That(map.CanPut(tile, out var reason), Is.True, reason);
                Assert.That(tile.SurfaceHeight(tile.X - end.X, tile.Z - end.Z), Is.EqualTo(1));
                Assert.That(tile.SurfaceHeight(tile.X, tile.Z), Is.EqualTo(2));
                Assert.That(tile.SurfaceHeight(tile.X + end.X, tile.Z + end.Z), Is.EqualTo(3));
                Assert.That(tile.Width, Is.EqualTo(i % 2 == 0 ? 4 : length));
                tile.Height = CourseLayout.MaxHeight - tile.Rise + 1;
                Assert.That(map.CanPut(tile, out _), Is.False);
            }
        }

        [Test]
        public void FestivalUsesAllNewPiecesAndKeepsItsOldSlotsReadable()
        {
            var course = CourseLayout.Festival();
            Assert.That(course.Validate(out var error), Is.True, error);
            foreach (TileKind kind in Enum.GetValues(typeof(TileKind)))
                if (kind > TileKind.Finish && kind <= TileKind.Balloon) Assert.That(course.Tiles.Exists(t => t.Kind == kind), Is.True);
            var bytes = CourseCodec.Encode(course);
            Assert.That(bytes[4], Is.EqualTo(2));
            Assert.That(CourseCodec.Decode(bytes).Tiles, Is.EqualTo(course.Tiles));
            bytes[4] = 1;
            Assert.Throws<InvalidDataException>(() => CourseCodec.Decode(bytes));
            // 0.10.0 형식으로 저장한 "A" 빈 맵의 실제 필드 순서와 두 광장 좌표.
            byte[] old = { 87, 80, 84, 84, 1, 1, 1, 65, 2, 4, 0, 0, 0, 0, 5, 0, 111, 0, 0, 0 };
            Assert.That(CourseCodec.Encode(CourseCodec.Decode(old)), Is.EqualTo(old));
        }

        [Test]
        public void DecorationCanStandOnFlatGroundInEitherOrderOrFloatOutside()
        {
            var map = CourseLayout.Empty();
            var deck = CourseTile.At(TileKind.Truss, 0, 30, 2);
            var sign = CourseTile.At(TileKind.Sign, 1, 31, 2);
            Assert.That(map.Put(sign, out _), Is.True);
            Assert.That(map.Put(deck, out _), Is.True);
            Assert.That(map.Put(sign, out _), Is.False);
            Assert.That(map.Put(CourseTile.At(TileKind.Flag, -1, 34, 0), out _), Is.False);
            Assert.That(map.Put(CourseTile.At(TileKind.Flag, -2, 34, 2), out _), Is.False);
            Assert.That(map.Put(CourseTile.At(TileKind.Pinwheel, -1, 34, 2), out _), Is.True);
            Assert.That(map.Put(CourseTile.At(TileKind.Balloon, -6, 22, 3), out _), Is.True);
            Assert.That(map.Put(CourseTile.At(TileKind.Ramp, -6, 22), out _), Is.False);
            Assert.That(map.Put(CourseTile.At(TileKind.Flag, 0, 7), out _), Is.False);
        }

        [Test]
        public void PropsAndInclinesBlockBridgesAndDoNotCreateSupport()
        {
            using var room = new RoomSession();
            var map = CourseLayout.Empty();
            map.Tiles.Add(CourseTile.At(TileKind.Deck, 0, 20));
            map.Tiles.Add(CourseTile.At(TileKind.Ramp, 0, 28));
            map.Tiles.Add(CourseTile.At(TileKind.Balloon, 0, 14));
            map.Tiles.Add(CourseTile.At(TileKind.Flag, 0, 20));
            Assert.That(room.StartLab(map, out var error), Is.True, error);
            bool Can(DeviceKind kind, float x, float z) => room.CanPlace(kind, x, z, 0, 0, 0, out _, out _);
            Assert.That(Can(DeviceKind.JumpPad, 0, 20), Is.False);
            Assert.That(Can(DeviceKind.FakeFloor, 0, 26), Is.False);
            Assert.That(Can(DeviceKind.MovingPlatform, 0, 11), Is.False);
            Assert.That(Can(DeviceKind.JumpPad, 0, 14), Is.False);
            Assert.That(Can(DeviceKind.JumpPad, 0, 28), Is.False);
            Assert.That(Can(DeviceKind.JumpPad, 0, 17), Is.True);
            Assert.That(room.CanPlace(DeviceKind.TeleportPortal, 0, 17, 0, 0, 20, out _, out _), Is.False);
            var clear = map.Clone();
            clear.Tiles.RemoveRange(3, 3);
            Assert.That(room.SetLabLayout(clear, out _), Is.True);
            Assert.That(Can(DeviceKind.FakeFloor, 0, 26), Is.True);
            Assert.That(Can(DeviceKind.MovingPlatform, 0, 11), Is.True);
        }

        [Test]
        public void ExistingDevicesRejectCoveringPropsWithoutChangingUndoHistory()
        {
            using var room = new RoomSession();
            var map = CourseLayout.Festival();
            map.Devices.Add(new PlacedDevice { Kind = DeviceKind.JumpPad, Position = new Vector3(1, 0, 32) });
            Assert.That(room.StartLab(map, out var error), Is.True, error);
            var editor = new CourseWorkshop(room);
            Assert.That(room.Devices[0].Position.Y, Is.EqualTo(2));
            var changed = room.Layout.Clone();
            changed.Tiles.Add(CourseTile.At(TileKind.Flag, 1, 32, 2));
            Assert.That(editor.Change(changed, out _), Is.False);
            Assert.That(editor.Dirty || editor.CanUndo, Is.False);
            Assert.That(room.Layout.Tiles, Is.EqualTo(map.Tiles));
        }
    }
}
