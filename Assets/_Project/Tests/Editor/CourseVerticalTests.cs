using System;
using System.IO;
using System.Numerics;
using NUnit.Framework;

namespace WhoPutThatThere.Tests
{
    public sealed class CourseVerticalTests
    {
        private static CourseLayout Stacked()
        {
            var map = CourseLayout.Empty();
            map.Name = "V";
            map.Tiles[0] = CourseTile.At(TileKind.Start, -152, -160, 80, 1, 1);
            map.Tiles[1] = CourseTile.At(TileKind.Finish, -152, -160, 200, 3, 2);
            map.Tiles.Add(CourseTile.At(TileKind.Deck, -136, -160, 80, 1, 3).Sized(16, 16));
            map.Tiles.Add(CourseTile.At(TileKind.Deck, -136, -160, 200, 3, 4).Sized(16, 16));
            return map;
        }

        [Test]
        public void StackedGateAndDeckCoordinatesRoundTripWithPortalAndTint()
        {
            var map = Stacked();
            var portal = new PlacedDevice
            {
                Kind = DeviceKind.TeleportPortal, Owner = -1,
                Position = new Vector3(-136.5f, 80, -160), Exit = new Vector3(-136.5f, 200, -160)
            };
            map.Devices.Add(portal);
            using var room = new RoomSession();
            Assert.That(room.StartLab(map, out var reason), Is.True, reason);
            var bytes = CourseCodec.Encode(room.Layout);
            Assert.That(bytes[4], Is.EqualTo(4));
            var decoded = CourseCodec.Decode(bytes);
            Assert.That(decoded.Tiles, Is.EqualTo(map.Tiles));
            Assert.That(decoded.Devices[0].Exit, Is.EqualTo(portal.Exit));
            Assert.That(decoded.Devices[0].Position, Is.EqualTo(portal.Position));
            Assert.That(CourseCodec.Encode(decoded), Is.EqualTo(bytes));
            var selection = new CourseSelection();
            selection.ToggleTile(decoded, 2);
            selection.ToggleTile(decoded, 3);
            selection.ToggleDevice(decoded, 0);
            Assert.That(selection.TryTransform(decoded, true, 0, 48, 1, -6, out var copy, out reason), Is.True, reason);
            Assert.That(copy.Devices[1].Position.Y, Is.EqualTo(74));
            Assert.That(copy.Devices[1].Exit.Y, Is.EqualTo(194));
            Assert.That(copy.Tiles[4].Tint, Is.EqualTo(3));
            Assert.That(room.SetLabLayout(copy, out reason), Is.True, reason);
        }

        [Test]
        public void HostAcceptsSeparateFloorsAndRejectsFalseHeightOrOccupiedPortalExit()
        {
            using var room = new RoomSession();
            Assert.That(room.StartLab(Stacked(), out var reason), Is.True, reason);
            room.Place(DeviceKind.JumpPad, -136, -160, 0, 0, 0, 130, 0);
            Assert.That(room.Devices, Is.Empty);
            foreach (float y in new[] { 80, 200 })
            {
                room.Place(DeviceKind.JumpPad, -136, -160, 0, 0, 0, y, 0);
                Assert.That(room.BuildMessage, Is.Empty);
                Assert.That(room.Devices[room.Devices.Count - 1].Position.Y, Is.EqualTo(y));
            }
            room.Place(DeviceKind.TeleportPortal, -131, -160, 0, -131, -160, 80, 140);
            Assert.That(room.Devices.Count, Is.EqualTo(2));
            room.Place(DeviceKind.TeleportPortal, -131, -160, 0, -131, -160, 80, 200);
            Assert.That(room.Devices.Count, Is.EqualTo(3), room.BuildMessage);
            room.Place(DeviceKind.Mine, -131, -160, 0, 0, 0, 200, 0);
            Assert.That(room.Devices.Count, Is.EqualTo(3));
            room.Place(DeviceKind.BlinkPlatform, -136, -150, 0, 0, 0, 80, 0);
            room.Place(DeviceKind.FakeFloor, -136, -150, 0, 0, 0, 200, 0);
            Assert.That(room.Devices.Count, Is.EqualTo(5), room.BuildMessage);
        }

        [Test]
        public void WallsAndMovedProtectedAreasBlockOnlyTheirOwnLevel()
        {
            var map = Stacked();
            map.Tiles.Add(CourseTile.At(TileKind.Wall, -134, -160, 80));
            using var room = new RoomSession();
            Assert.That(room.StartLab(map, out var error), Is.True, error);
            bool Can(float x, float y, DeviceKind kind, int turn = 0) =>
                room.CanPlace(kind, x, -160, turn, 0, 0, out _, out _, y);
            Assert.That(Can(-134, 80, DeviceKind.Mine), Is.False);
            Assert.That(Can(-134, 200, DeviceKind.Mine), Is.True);
            Assert.That(Can(-138, 80, DeviceKind.Laser, 1), Is.False);
            Assert.That(Can(-138, 200, DeviceKind.Laser, 1), Is.True);
            Assert.That(Can(-142, 80, DeviceKind.RotatingHammer), Is.False);
            Assert.That(Can(-142, 200, DeviceKind.Punch, 3), Is.False);
            Assert.That(Can(-152, 80, DeviceKind.IceFloor), Is.False);
            Assert.That(Can(-152, 200, DeviceKind.IceFloor), Is.False);
            Assert.That(map.Put(CourseTile.At(TileKind.Finish, -136, -160, 200), out _), Is.False);
            Assert.That(map.Tiles[1].X, Is.EqualTo(-152));
        }

        [Test]
        public void VerticalClearanceIncludesInclineCrestTrussAndFinishArch()
        {
            var map = CourseLayout.Empty();
            map.Tiles.Add(CourseTile.At(TileKind.Ramp, 0, 30));
            Assert.That(map.CanPut(CourseTile.At(TileKind.Deck, 0, 30, 6), out _), Is.False);
            Assert.That(map.CanPut(CourseTile.At(TileKind.Deck, 0, 30, 7), out _), Is.True);
            Assert.That(map.CanPut(CourseTile.At(TileKind.Truss, 0, 30, 8), out _), Is.False);
            Assert.That(map.CanPut(CourseTile.At(TileKind.Truss, 0, 30, 9), out _), Is.True);
            Assert.That(map.CanPut(CourseTile.At(TileKind.Deck, 0, CourseLayout.FinishZ, 7), out _), Is.False);
            Assert.That(map.CanPut(CourseTile.At(TileKind.Deck, 0, CourseLayout.FinishZ, 8), out _), Is.True);
            Assert.That(map.CanPut(CourseTile.At(TileKind.Deck, 0, 30, 0), out _), Is.False);
        }

        [Test]
        public void FourthFormatRejectsBadPaletteLimitsAndMalformedLayerHeights()
        {
            var map = Stacked();
            Assert.That(map.CanPut(CourseTile.At(TileKind.Ramp, 0, 30, 199), out _), Is.False);
            Assert.That(map.CanPut(CourseTile.At(TileKind.Ramp, 0, 30, 198, 3, 8), out _), Is.False);
            Assert.That(map.CanPut(CourseTile.At(TileKind.Ramp, 0, 30, 198, 3, 7), out _), Is.True);
            var bytes = CourseCodec.Encode(map);
            // 9바이트 헤더 뒤 첫 번째 조각의 X 상위 바이트, 높이, 색·회전, 치수.
            foreach (int index in new[] { 11, 14, 15, 16 })
            {
                var copy = (byte[])bytes.Clone();
                copy[index] = index == 11 ? (byte)0x7f : (byte)0xff;
                Assert.Throws<InvalidDataException>(() => CourseCodec.Decode(copy));
            }
            var legacy = CourseLayout.Empty();
            legacy.Name = "A";
            legacy.Tiles.Add(CourseTile.At(TileKind.Step, 0, 40, 20));
            var old = CourseCodec.Encode(legacy);
            Assert.That(old[4], Is.EqualTo(3));
            old[24] = 21;
            Assert.Throws<InvalidDataException>(() => CourseCodec.Decode(old));
            var request = new PlacedDevice { Kind = DeviceKind.IceFloor, Position = new Vector3(-136, 80.3f, -160) };
            map.Devices.Add(request);
            Assert.Throws<InvalidDataException>(() => CourseCodec.Encode(map));
        }

        [Test]
        public void LargestWideMapAndAllPortalPairsStillFitOneMessage()
        {
            var map = CourseLayout.Empty();
            map.Name = new string('가', CourseLayout.MaxNameLength);
            for (int i = 0; i < CourseLayout.MaxTiles - 2; ++i)
                map.Tiles.Add(CourseTile.At(TileKind.Step, 150 + i % 10 * 4, -200 + i / 10 * 4, 200, i % 4, i % 8));
            for (int i = 0; i < CourseCodec.MaxDevices; ++i)
                map.Devices.Add(new PlacedDevice
                {
                    Kind = DeviceKind.TeleportPortal, Position = new Vector3(150, 200, -200),
                    Exit = new Vector3(154, 200, -200)
                });
            var bytes = CourseCodec.Encode(map);
            Assert.That(bytes.Length, Is.EqualTo(3589));
            Assert.That(bytes.Length + 1, Is.LessThanOrEqualTo(4096));
            Assert.That(CourseCodec.Encode(CourseCodec.Decode(bytes)), Is.EqualTo(bytes));
            map.Theme = CourseTheme.Midnight;
            bytes = CourseCodec.Encode(map);
            Assert.That(bytes.Length, Is.EqualTo(3590));
            Assert.That(bytes.Length, Is.LessThanOrEqualTo(CourseCodec.MaxBytes));
            Assert.That(CourseCodec.Encode(CourseCodec.Decode(bytes)), Is.EqualTo(bytes));
        }

        [Test]
        public void RemovingAFloorCannotDropAPortalExitOntoAnotherFloor()
        {
            var map = Stacked();
            map.Devices.Add(new PlacedDevice
            {
                Kind = DeviceKind.TeleportPortal, Position = new Vector3(-139, 80, -160),
                Exit = new Vector3(-132, 200, -160)
            });
            using var room = new RoomSession();
            Assert.That(room.StartLab(map, out var error), Is.True, error);
            var workshop = new CourseWorkshop(room);
            var next = room.Layout.Clone();
            next.RemoveAt(3);
            Assert.That(workshop.Change(next, out _), Is.False);
            Assert.That(room.Layout.Devices[0].Exit.Y, Is.EqualTo(200));
            Assert.That(workshop.Dirty, Is.False);
            Assert.That(workshop.Change(next, out error, true), Is.True, error);
            Assert.That(room.Layout.Devices[0].Exit.Y, Is.EqualTo(80));
        }

        [Test]
        public void BridgeCandidatesExcludeUnusedHeightsButIncludeActualMiddleLevels()
        {
            var levels = new System.Collections.Generic.List<float>();
            BuildField.CollectBridgeHeights(Stacked(), levels);
            Assert.That(levels, Is.EqualTo(new[] { 200f, 80f }));
            var map = CourseLayout.Empty();
            map.Tiles.Add(CourseTile.At(TileKind.Piston, -2, 45, 170));
            map.Tiles.Add(CourseTile.At(TileKind.Piston, 2, 45, 171));
            map.Tiles.Add(CourseTile.At(TileKind.Flag, 2, 65, 100));
            BuildField.CollectBridgeHeights(map, levels);
            Assert.That(levels, Is.EqualTo(new[] { 171f, 170.5f, 170f, 0f }));
            using var room = new RoomSession();
            Assert.That(room.StartLab(map, out var error), Is.True, error);
            room.Place(DeviceKind.BlinkPlatform, 0, 45, 0, 0, 0, 170.5f, 0);
            Assert.That(room.Devices.Count, Is.EqualTo(1), room.BuildMessage);
            Assert.That(room.Devices[0].Position.Y, Is.EqualTo(170.5f));
        }

        [TestCase(DeviceKind.BlinkPlatform)]
        [TestCase(DeviceKind.FakeFloor)]
        [TestCase(DeviceKind.MovingPlatform)]
        public void BridgeCannotChangeFloorsOnEachCourseTransfer(DeviceKind kind)
        {
            var map = CourseLayout.Empty();
            map.Tiles.Add(CourseTile.At(TileKind.Piston, -2, 45, 0));
            map.Tiles.Add(CourseTile.At(TileKind.Piston, 3, 45, 4));
            map.Tiles.Add(CourseTile.At(TileKind.Piston, 0, 41, 12));
            using var room = new RoomSession();
            Assert.That(room.StartLab(map, out var error), Is.True, error);
            room.Place(kind, 0, 45, 0, 0, 0, 12, 0);
            Assert.That(room.Devices.Count, Is.EqualTo(1), room.BuildMessage);
            var workshop = new CourseWorkshop(room);
            var edit = room.Layout.Clone();
            // 높이가 낮을수록 가깝다. 한 번만 보정하면 편집 시 12→8, 방장 8→4, 참가자 4→0이 된다.
            int z = kind == DeviceKind.MovingPlatform ? 51 : 48;
            edit.Tiles.Add(CourseTile.At(TileKind.Piston, 3, z, 8));
            Assert.That(edit.Validate(out error), Is.True, error);
            Assert.That(workshop.Change(edit, out _), Is.False);
            Assert.That(workshop.Dirty, Is.False);
            Assert.That(room.Devices[0].Position.Y, Is.EqualTo(12));
            Assert.That(room.CanUseLayout(CourseCodec.Decode(CourseCodec.Encode(edit)), out _), Is.False);

            // 중간 기둥을 제거하면 12→8로 한 번 보정한 높이가 이후 재검사에서도 유지된다.
            edit.RemoveAt(3);
            Assert.That(workshop.Change(edit, out error), Is.True, error);
            Assert.That(room.Devices[0].Position.Y, Is.EqualTo(8));
            var transferred = CourseCodec.Decode(CourseCodec.Encode(room.Layout));
            using var other = new RoomSession();
            Assert.That(other.StartLab(transferred, out error), Is.True, error);
            Assert.That(other.Devices[0].Position, Is.EqualTo(room.Devices[0].Position));
        }

        [Test]
        public void TowerConnectsAllTwentyFiveAscentsAndEightCheckpoints()
        {
            var tower = CourseRoutes.Tower();
            using var room = new RoomSession();
            Assert.That(room.StartLab(tower, out var error), Is.True, error);
            Assert.That(tower.Tiles.Count, Is.EqualTo(158));
            Assert.That(tower.Tiles.FindAll(t => t.IsIncline).Count, Is.EqualTo(100));
            Assert.That(tower.Tiles.FindAll(t => t.Kind == TileKind.Checkpoint).Count, Is.EqualTo(8));
            Assert.That(tower.Tiles[1].Height, Is.EqualTo(200));
            Assert.That(CourseCodec.Decode(CourseCodec.Encode(tower)).Tiles, Is.EqualTo(tower.Tiles));
        }
    }
}
