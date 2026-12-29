using System;
using System.IO;
using System.Numerics;
using NUnit.Framework;

namespace WhoPutThatThere.Tests
{
    public sealed class CourseConnectionTests
    {
        private static CourseLayout HighDeck()
        {
            var map = CourseLayout.Empty();
            map.Name = "A";
            map.Tiles.Add(CourseTile.At(TileKind.Deck, 0, 40, 12).Sized(10, 14));
            return map;
        }

        [Test]
        public void ResizedFloorRotatesItsSupportAndRoundTripsWithGuardsAndCheckpoint()
        {
            var map = HighDeck();
            map.Tiles[0] = CourseTile.At(TileKind.Start, 3, 0, 20);
            map.Tiles[1] = CourseTile.At(TileKind.Finish, -1, CourseLayout.FinishZ, 9);
            map.Tiles[2] = CourseTile.At(TileKind.Deck, 0, 40, 12, 1).Sized(10, 14);
            Assert.That(map.Tiles[2].Width, Is.EqualTo(14));
            Assert.That(map.Tiles[2].Depth, Is.EqualTo(10));
            Assert.That(map.Put(CourseTile.At(TileKind.Wall, -7, 40, 12).Sized(0, 10), out var error), Is.True, error);
            Assert.That(map.Put(CourseTile.At(TileKind.Railing, 0, 45, 12, 1).Sized(0, 14), out error), Is.True, error);
            Assert.That(map.Put(CourseTile.At(TileKind.Checkpoint, 0, 40, 12), out error), Is.True, error);
            var bytes = CourseCodec.Encode(map);
            Assert.That(bytes[4], Is.EqualTo(3));
            var result = CourseCodec.Decode(bytes);
            Assert.That(result.Tiles, Is.EqualTo(map.Tiles));
            Assert.That(CourseCodec.Encode(result), Is.EqualTo(bytes));
            result.Tiles.Reverse();
            Assert.That(result.Validate(out error), Is.True, error);
            using var room = new RoomSession();
            Assert.That(room.StartLab(result, out error), Is.True, error);
            Assert.That(room.CanPlace(DeviceKind.JumpPad, 6, 40, 0, 0, 0, out var pad, out _), Is.True);
            Assert.That(pad.Position.Y, Is.EqualTo(12));
            Assert.That(room.CanPlace(DeviceKind.JumpPad, 0, 40, 0, 0, 0, out _, out _), Is.False);
            Assert.That(room.CanPlace(DeviceKind.JumpPad, 0, 44, 0, 0, 0, out _, out _), Is.False);
            Assert.That(room.CanPlace(DeviceKind.TeleportPortal, 5, 40, 0, 0, 40, out _, out _), Is.False);
        }

        [TestCase(TileKind.Wall)]
        [TestCase(TileKind.Railing)]
        [TestCase(TileKind.Checkpoint)]
        public void SolidFixturesAndCheckpointsRequireOneLevelSupportEvenAfterEditing(TileKind kind)
        {
            var map = HighDeck();
            Assert.That(map.Put(CourseTile.At(kind, 0, 12), out _), Is.False);
            Assert.That(map.Put(CourseTile.At(kind, 0, 40, 10), out _), Is.False);
            Assert.That(map.Put(CourseTile.At(kind, 0, 47, 12), out _), Is.False);
            Assert.That(map.Put(CourseTile.At(kind, 0, 40, 12), out _), Is.True);
            Assert.That(map.Put(CourseTile.At(kind, 0, 40, 12, 1), out _), Is.False);
            Assert.That(map.Put(CourseTile.At(TileKind.Sign, 0, 40, 12), out _), Is.False);
            using var room = new RoomSession();
            Assert.That(room.StartLab(map, out var error), Is.True, error);
            var workshop = new CourseWorkshop(room);
            var edited = map.Clone();
            edited.Tiles[2] = edited.Tiles[2].Sized(2, 2);
            Assert.That(workshop.Change(edited, out _), Is.False);
            Assert.That(workshop.Dirty || workshop.CanUndo, Is.False);
            var group = new CourseSelection();
            group.ToggleTile(map, 2);
            Assert.That(group.TryDelete(map, out _, out _), Is.False);
            group.ToggleTile(map, 3);
            Assert.That(group.TryTransform(map, true, 0, 32, 1, 1, out var next, out error), Is.True, error);
            Assert.That(workshop.Change(next, out error), Is.True, error);
            Assert.That(room.Layout.Tiles[4].Width, Is.EqualTo(14));
            Assert.That(room.Layout.Tiles[5].Height, Is.EqualTo(13));
            Assert.That(workshop.Undo(out error) && workshop.Redo(out error), Is.True, error);
            Assert.That(room.Layout.Tiles, Is.EqualTo(next.Tiles));
        }

        [Test]
        public void SnapUsesOnlyNearestMeterAndAccountsForEitherEndOfRotatedSlope()
        {
            var map = HighDeck();
            var high = CourseTile.At(TileKind.Ramp, 1, 51, 0, 2).Sized(6, 10);
            Assert.That(CourseConnection.TrySnap(map, high, out var aligned), Is.True);
            var oblique = high;
            oblique.Z += 5;
            Assert.That(CourseConnection.TrySnap(map, oblique, out var projected, -1, 0, -.5f), Is.True);
            Assert.That(projected, Is.EqualTo(aligned));
            Assert.That(aligned, Is.EqualTo(CourseTile.At(TileKind.Ramp, 0, 52, 10, 2).Sized(6, 10)));
            Assert.That(map.Put(aligned, out var error), Is.True, error);
            var next = CourseTile.At(TileKind.Step, 0, 60);
            Assert.That(CourseConnection.TrySnap(map, next, out var step), Is.True);
            Assert.That(step, Is.EqualTo(CourseTile.At(TileKind.Step, 0, 59, 10)));
            Assert.That(CourseConnection.TrySnap(map, CourseTile.At(TileKind.Step, 0, 61), out _), Is.False);
            Assert.That(CourseConnection.TrySnap(map, CourseTile.At(TileKind.Step, 4, 52), out _), Is.False);
            Assert.That(CourseConnection.TrySnap(map, CourseTile.At(TileKind.Railing, 4, 41), out var rail), Is.True);
            Assert.That(rail, Is.EqualTo(CourseTile.At(TileKind.Railing, 5, 40, 12)));
            Assert.That(map.Put(rail, out error), Is.True, error);
            Assert.That(CourseConnection.TrySnap(map, CourseTile.At(TileKind.Flag, 4, 41), out _), Is.False);
            Assert.That(CourseConnection.TrySnap(map, CourseTile.At(TileKind.Step, 0, 60), out _, 3), Is.False);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void SnapRotatesTheLongitudinalClimb(int turn)
        {
            var map = CourseLayout.Empty();
            int x = turn == 1 ? 1 : turn == 3 ? -1 : 0;
            int z = turn == 0 ? 1 : turn == 2 ? -1 : 0;
            map.Tiles.Add(CourseTile.At(TileKind.Stairs, -4, 55, 18, turn).Sized(8, 12));
            var floor = CourseTile.At(TileKind.Step, -4 + x * 9, 55 + z * 9);
            Assert.That(CourseConnection.TrySnap(map, floor, out var aligned), Is.True);
            Assert.That(aligned, Is.EqualTo(CourseTile.At(TileKind.Step, -4 + x * 8, 55 + z * 8, 20)));
            Assert.That(map.Put(aligned, out var error), Is.True, error);
        }

        [Test]
        public void LegacyHeightLimitsAndCompactSizeBytesAreValidated()
        {
            var old = CourseLayout.Empty();
            old.Name = "A";
            old.Tiles.Add(CourseTile.At(TileKind.Step, 0, 40, 3));
            var bytes = CourseCodec.Encode(old);
            Assert.That(bytes[4], Is.EqualTo(1));
            bytes[22] = 4;
            Assert.Throws<InvalidDataException>(() => CourseCodec.Decode(bytes));
            var map = HighDeck();
            bytes = CourseCodec.Encode(map);
            // 9바이트 헤더 뒤의 크기 바이트에 게이트 크기 변경, 범위 초과, 중복 표기를 주입한다.
            foreach (var pair in new[] { (14, 1), (26, 0x09), (26, 0x33), (26, 0xf1) })
            {
                var corrupt = (byte[])bytes.Clone();
                corrupt[pair.Item1] = (byte)pair.Item2;
                Assert.Throws<InvalidDataException>(() => CourseCodec.Decode(corrupt));
            }
            for (int i = 0; i < bytes.Length; i++)
            {
                var prefix = new byte[i];
                Array.Copy(bytes, prefix, i);
                Assert.Throws<InvalidDataException>(() => CourseCodec.Decode(prefix));
            }
            var bad = new[]
            {
                CourseTile.At(TileKind.Stairs, 0, 20).Sized(4, 4),
                CourseTile.At(TileKind.Ramp, 0, 20).Sized(3, 16),
                CourseTile.At(TileKind.Step, 0, 20).Sized(18, 2),
                CourseTile.At(TileKind.Finish, 0, 0, -1),
                CourseTile.At(TileKind.Start, 0, 0, CourseLayout.MaxHeight + 1),
                CourseTile.At(TileKind.Piston, 0, 20).Sized(2, 4),
                CourseTile.At(TileKind.Wall, 0, 40, 12).Sized(2, 6)
            };
            foreach (var tile in bad) Assert.That(map.CanPut(tile, out _), Is.False, tile.Label);
        }

        [Test]
        public void NewRoutesKeepGatesCheckpointsBarriersAndTheirSupportAfterSharing()
        {
            using var room = new RoomSession();
            foreach (var map in new[] { CourseRoutes.Climb(), CourseRoutes.Descent(), CourseRoutes.Straight() })
            {
                var bytes = CourseCodec.Encode(map);
                Assert.That(bytes[4], Is.EqualTo(3));
                var decoded = CourseCodec.Decode(bytes);
                Assert.That(decoded.Tiles, Is.EqualTo(map.Tiles));
                Assert.That(room.CanUseLayout(decoded, out var error), Is.True, error);
                Assert.That(map.Tiles.FindAll(t => t.Kind == TileKind.Checkpoint).Count, Is.EqualTo(2));
                Assert.That(map.Tiles.Exists(t => t.Kind == TileKind.Wall), Is.True);
                Assert.That(map.Tiles.Exists(t => t.Kind == TileKind.Railing), Is.True);
            }
        }

        [Test]
        public void AllResizedTilesAndPairedDevicesFitInsideTheCoursePayload()
        {
            var map = CourseLayout.Empty();
            map.Name = new string('가', CourseLayout.MaxNameLength);
            for (int i = 0; i < CourseLayout.MaxTiles - 2; ++i)
                map.Tiles.Add(CourseTile.At(TileKind.Step, -20 + i % 9 * 4, 10 + i / 9 * 4).Sized(2, 4));
            for (int i = 0; i < CourseCodec.MaxDevices; ++i)
                map.Devices.Add(new PlacedDevice
                {
                    Kind = DeviceKind.TeleportPortal,
                    Position = new Vector3(-20, 0, 10),
                    Exit = new Vector3(-16, 0, 10)
                });
            var bytes = CourseCodec.Encode(map);
            Assert.That(bytes.Length, Is.EqualTo(3269));
            Assert.That(bytes.Length + 1, Is.LessThanOrEqualTo(4096));
            Assert.That(CourseCodec.Encode(CourseCodec.Decode(bytes)), Is.EqualTo(bytes));
        }
    }
}
