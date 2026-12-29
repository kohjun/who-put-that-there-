using System.Numerics;
using NUnit.Framework;

namespace WhoPutThatThere.Tests
{
    public sealed class CourseLayersTests
    {
        private static CourseLayout Layers()
        {
            var map = CourseLayout.Empty();
            map.Tiles.Add(CourseTile.At(TileKind.Deck, 0, 44));
            map.Tiles.Add(CourseTile.At(TileKind.Deck, 0, 44, 12));
            map.Tiles.Add(CourseTile.At(TileKind.Deck, 0, 44, 200));
            map.Devices.Add(new PlacedDevice
            {
                Kind = DeviceKind.TeleportPortal, Owner = -1,
                Position = new Vector3(-1, 0, 44), Exit = new Vector3(1, 12, 44)
            });
            return map;
        }

        [Test]
        public void OccupiedHeightsSkipGapsAndCountEachPortalOncePerLevel()
        {
            var map = Layers();
            map.Tiles.Add(CourseTile.At(TileKind.Step, 40, 40, -2));
            var levels = new CourseLayers();
            levels.Refresh(map);
            Assert.That(levels.Adjacent(0, false, -2), Is.EqualTo(-2));
            Assert.That(levels.Adjacent(0, false, 0), Is.Zero);
            Assert.That(levels.Adjacent(0, true, -2), Is.EqualTo(12));
            Assert.That(levels.Adjacent(12, true, -2), Is.EqualTo(200));
            Assert.That(levels.Adjacent(200, true, -2), Is.EqualTo(200));
            Assert.That(levels.Adjacent(176, false, -2), Is.EqualTo(12));
            Assert.That(levels.At(12).Tiles, Is.EqualTo(1));
            Assert.That(levels.At(12).Left, Is.EqualTo(-3));
            Assert.That(levels.At(12).Far, Is.EqualTo(48));
            Assert.That(levels.At(12).Devices, Is.EqualTo(1));
            Assert.That(levels.At(0).Devices, Is.EqualTo(1));
            map.Devices.Add(new PlacedDevice
            {
                Kind = DeviceKind.TeleportPortal, Owner = -1,
                Position = new Vector3(0, 200, 42), Exit = new Vector3(0, 200, 46)
            });
            levels.Refresh(map);
            Assert.That(levels.At(200).Devices, Is.EqualTo(1));
            map.Devices.Clear();
            levels.Refresh(map);
            Assert.That(levels.At(0).Devices + levels.At(12).Devices + levels.At(200).Devices, Is.Zero);
        }

        [Test]
        public void HalfMeterBridgeBelongsToTheFirstIntegerLayerAboveIt()
        {
            var map = CourseLayout.Empty();
            map.Tiles.Add(CourseTile.At(TileKind.Piston, -2, 45, -2));
            map.Tiles.Add(CourseTile.At(TileKind.Piston, 2, 45, -1));
            using var room = new RoomSession();
            Assert.That(room.StartLab(map, out string reason), Is.True, reason);
            room.Place(DeviceKind.BlinkPlatform, 0, 45, 0, 0, 0, -1.5f, 0);
            Assert.That(room.Devices.Count, Is.EqualTo(1), room.BuildMessage);
            var levels = new CourseLayers();
            levels.Refresh(room.Layout);
            Assert.That(levels.At(-1).Devices, Is.EqualTo(1));
            Assert.That(levels.At(-2).Devices, Is.Zero);
            Assert.That(new LayerFilter(-2, true).Contains(room.Devices[0]), Is.False);
            Assert.That(new LayerFilter(-1, true).Contains(room.Devices[0]), Is.True);
            Assert.That(new LayerFilter(0, true).Contains(room.Devices[0]), Is.False);
            Assert.That(new LayerFilter(0).Contains(room.Devices[0]), Is.True);
        }

        [Test]
        public void SwitchingAndShiftDraggingDiscardHiddenObjectsButRetainTheVisiblePortalEnd()
        {
            var map = Layers();
            var group = new CourseSelection();
            group.ToggleTile(map, 2);
            group.ToggleTile(map, 4);
            var drag = new CourseDrag();
            drag.Begin(map, new Vector2(-2, 46), .1f, true, false);
            drag.Move(map, group, new Vector2(2, 42), p => new Vector2(p.X, p.Z), 12, true);
            drag.Commit(group);
            Assert.That(group.TileCount, Is.EqualTo(1));
            Assert.That(group.HasTile(3), Is.True);
            Assert.That(group.DeviceCount, Is.EqualTo(1));
            Assert.That(group.Restrict(map, new LayerFilter(0, true)), Is.True);
            Assert.That(group.TileCount, Is.Zero);
            Assert.That(group.HasDevice(0), Is.True);
            Assert.That(group.Restrict(map, new LayerFilter(200, true)), Is.True);
            Assert.That(group.Count, Is.Zero);
        }

        [Test]
        public void PortalMovesAndRotatesAroundVisibleExitWithoutReorderingEntry()
        {
            var map = Layers();
            var group = new CourseSelection();
            group.ToggleDevice(map, 0);
            Assert.That(group.Pivot(map, 12, true), Is.EqualTo(map.Devices[0].Exit));
            Assert.That(group.TryTransform(map, false, 0, 0, 1, 0, out var next, out var error, 12, true), Is.True, error);
            Assert.That(next.Devices[0].Position, Is.EqualTo(new Vector3(1, 0, 46)));
            Assert.That(next.Devices[0].Exit, Is.EqualTo(map.Devices[0].Exit));
            Assert.That(map.Devices[0].Position, Is.EqualTo(new Vector3(-1, 0, 44)));
        }

        [Test]
        public void SnappingCannotPullAnObjectToAHiddenLayerOrAnInvisibleRampEnd()
        {
            var map = CourseLayout.Empty();
            map.Tiles.Add(CourseTile.At(TileKind.Ramp, 0, 40, 10));
            var upper = CourseTile.At(TileKind.Step, 0, 46, 12);
            Assert.That(CourseConnection.TrySnap(map, upper, out _, maxHeight: 12), Is.True);
            Assert.That(CourseConnection.TrySnap(map, upper, out _, maxHeight: 12, currentOnly: true), Is.False);
            Assert.That(CourseConnection.TrySnap(map, upper, out _, maxHeight: 10, currentOnly: true), Is.False);
            var lower = CourseTile.At(TileKind.Step, 0, 34, 10);
            Assert.That(CourseConnection.TrySnap(map, lower, out _, maxHeight: 10, currentOnly: true), Is.True);
        }

        [Test]
        public void FullCourseKeepsAllLayersThroughFortyEditsUndoAndRedo()
        {
            var map = CourseLayout.Empty();
            for (int i = 0; i < CourseLayout.MaxTiles - 2; ++i)
            {
                int x = -200 + i % 10 * 12, z = -200 + i / 10 % 4 * 12, height = i / 40 * 20;
                map.Tiles.Add(CourseTile.At(TileKind.Deck, x, z, height));
                map.Devices.Add(new PlacedDevice
                {
                    Kind = DeviceKind.IceFloor, Owner = -1, Position = new Vector3(x, height, z - 2)
                });
                if (i < 2) map.Devices.Add(new PlacedDevice
                {
                    Kind = DeviceKind.JumpPad, Owner = -1, Position = new Vector3(x, height, z + 2)
                });
            }
            using var room = new RoomSession();
            Assert.That(room.StartLab(map, out var reason), Is.True, reason);
            var initial = CourseCodec.Encode(room.Layout);
            var workshop = new CourseWorkshop(room);
            var levels = new CourseLayers();
            for (int i = 0; i < 40; ++i)
            {
                var next = room.Layout.Clone();
                var tile = next.Tiles[2 + i];
                tile.Tint = 1 + i % 7;
                next.Tiles[2 + i] = tile;
                Assert.That(workshop.Change(next, out reason), Is.True, reason);
                levels.Refresh(room.Layout);
                Assert.That(levels.At(0).Devices, Is.EqualTo(42));
                Assert.That(levels.At(60).Tiles, Is.EqualTo(38));
            }
            var edited = CourseCodec.Encode(room.Layout);
            for (int i = 0; i < 40; ++i) Assert.That(workshop.Undo(out reason), Is.True, reason);
            Assert.That(CourseCodec.Encode(room.Layout), Is.EqualTo(initial));
            for (int i = 0; i < 40; ++i) Assert.That(workshop.Redo(out reason), Is.True, reason);
            Assert.That(CourseCodec.Encode(room.Layout), Is.EqualTo(edited));
            Assert.That(room.Layout.Devices.Count, Is.EqualTo(CourseCodec.MaxDevices));
        }
    }
}
