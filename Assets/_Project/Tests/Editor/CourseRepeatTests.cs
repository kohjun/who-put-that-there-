using System.Numerics;
using NUnit.Framework;

namespace WhoPutThatThere.Tests
{
    public sealed class CourseRepeatTests
    {
        private static readonly LayerFilter All = new LayerFilter(float.PositiveInfinity);

        private static CourseLayout PortalMap()
        {
            var map = CourseLayout.Empty();
            map.Tiles.Add(CourseTile.At(TileKind.Deck, 40, 40, 0, 0, 4));
            map.Tiles.Add(CourseTile.At(TileKind.Deck, 40, 40, 12, 0, 6));
            map.Devices.Add(new PlacedDevice
            {
                Kind = DeviceKind.TeleportPortal, Owner = -1, Rotation = 3,
                Position = new Vector3(40, 0, 38), Exit = new Vector3(40, 12, 42)
            });
            return map;
        }

        [Test]
        public void RotatedPortalStacksUseConstantSpacingAndOneHistoryStep()
        {
            using var room = new RoomSession();
            Assert.That(room.StartLab(PortalMap(), out var reason), Is.True, reason);
            var workshop = new CourseWorkshop(room);
            var before = CourseCodec.Encode(room.Layout);
            var group = new CourseSelection();
            group.ToggleTile(room.Layout, 3);
            group.ToggleTile(room.Layout, 2);
            group.ToggleDevice(room.Layout, 0);
            Assert.That(workshop.PreviewGroup(group, true, 4, 20, -4, 1, 2, All, out var next, out reason), Is.True, reason);
            Assert.That(CourseCodec.Encode(room.Layout), Is.EqualTo(before));
            Assert.That(workshop.Dirty, Is.False);
            for (int n = 1; n <= 4; n++)
            {
                int x = 40 + 10 * n, z = 40 - 2 * n;
                Assert.That(next.Tiles[2 * n + 2], Is.EqualTo(CourseTile.At(TileKind.Deck, x, z, 2 * n, 1, 4)));
                Assert.That(next.Tiles[2 * n + 3], Is.EqualTo(CourseTile.At(TileKind.Deck, x, z, 12 + 2 * n, 1, 6)));
                Assert.That(next.Devices[n].Position, Is.EqualTo(new Vector3(x - 2, n * 2, z)));
                Assert.That(next.Devices[n].Exit, Is.EqualTo(new Vector3(x + 2, 12 + n * 2, z)));
                Assert.That(next.Devices[n].Rotation, Is.Zero);
                Assert.That(next.Devices[n].Owner, Is.EqualTo(-1));
            }
            var bytes = CourseCodec.Encode(next);
            Assert.That(workshop.Change(next, out reason), Is.True, reason);
            Assert.That(CourseCodec.Encode(room.Layout), Is.EqualTo(bytes));
            Assert.That(CourseCodec.Encode(CourseCodec.Decode(bytes)), Is.EqualTo(bytes));
            Assert.That(workshop.Undo(out reason), Is.True, reason);
            Assert.That(workshop.CanUndo || workshop.Dirty, Is.False);
            Assert.That(CourseCodec.Encode(room.Layout), Is.EqualTo(before));
            Assert.That(workshop.Redo(out reason), Is.True, reason);
            Assert.That(CourseCodec.Encode(room.Layout), Is.EqualTo(bytes));
        }

        [Test]
        public void HiddenFloorRejectsLastCopyWithoutApplyingEarlierCopies()
        {
            using var room = new RoomSession();
            Assert.That(room.StartLab(PortalMap(), out var reason), Is.True, reason);
            var workshop = new CourseWorkshop(room);
            var group = new CourseSelection();
            group.ToggleTile(room.Layout, 2);
            var original = room.Layout;
            var onlyBase = new LayerFilter(0, true);
            Assert.That(workshop.PreviewGroup(group, true, 1, 0, 0, 0, 6, onlyBase, out _, out reason), Is.True, reason);
            Assert.That(workshop.PreviewGroup(group, true, 2, 0, 0, 0, 6, onlyBase, out var red, out _), Is.False);
            Assert.That(red.Tiles[5].Height, Is.EqualTo(12));
            Assert.That(workshop.Change(red, out _), Is.False);
            group.ToggleTile(room.Layout, 3);
            Assert.That(workshop.PreviewGroup(group, true, 2, 24, 0, 0, 0, onlyBase, out _, out _), Is.False);
            Assert.That(room.Layout, Is.SameAs(original));
            Assert.That(workshop.CanUndo || workshop.Dirty, Is.False);
        }

        [Test]
        public void WrongExitDeckCannotSilentlyChangeTheHeightOfTheLastPortal()
        {
            var map = PortalMap();
            foreach (int x in new[] { 50, 60 })
            {
                map.Tiles.Add(CourseTile.At(TileKind.Deck, x, 40));
                map.Tiles.Add(CourseTile.At(TileKind.Deck, x, 40, x == 60 ? 13 : 12));
            }
            using var room = new RoomSession();
            Assert.That(room.StartLab(map, out var reason), Is.True, reason);
            var workshop = new CourseWorkshop(room);
            var group = new CourseSelection();
            group.ToggleDevice(room.Layout, 0);
            var onlyExit = new LayerFilter(12, true);
            Assert.That(workshop.PreviewGroup(group, true, 2, 20, 0, 0, 0, onlyExit, out var red, out _), Is.False);
            Assert.That(red.Devices[2].Exit.Y, Is.EqualTo(12));
            Assert.That(room.Devices.Count, Is.EqualTo(1));
            Assert.That(workshop.CanUndo, Is.False);
            map.Tiles[7] = CourseTile.At(TileKind.Deck, 60, 40, 12);
            Assert.That(room.SetLabLayout(map, out reason), Is.True, reason);
            Assert.That(workshop.PreviewGroup(group, true, 2, 20, 0, 0, 0, onlyExit, out var valid, out reason), Is.True, reason);
            Assert.That(valid.Devices[2].Position, Is.EqualTo(new Vector3(60, 0, 38)));
            Assert.That(valid.Devices[2].Exit, Is.EqualTo(new Vector3(60, 12, 42)));
        }

        [Test]
        public void DeviceOnlyRowAllowsHalfMetersButRejectsOverlappingHitsAndUnsupportedEnd()
        {
            var map = CourseLayout.Empty();
            map.Tiles.Add(CourseTile.At(TileKind.Deck, 40, 40).Sized(16, 16));
            map.Devices.Add(new PlacedDevice
            {
                Kind = DeviceKind.IceFloor, Owner = -1, Position = new Vector3(35, 0, 40)
            });
            using var room = new RoomSession();
            Assert.That(room.StartLab(map, out var reason), Is.True, reason);
            var workshop = new CourseWorkshop(room);
            var group = new CourseSelection();
            group.ToggleDevice(room.Layout, 0);
            Assert.That(workshop.PreviewGroup(group, true, 4, 5, 0, 0, 0, All, out var next, out reason), Is.True, reason);
            Assert.That(next.Devices[1].Position.X, Is.EqualTo(37.5f));
            Assert.That(next.Devices[4].Position.X, Is.EqualTo(45));
            Assert.That(workshop.PreviewGroup(group, true, 4, 1, 0, 0, 0, All, out _, out _), Is.False);
            Assert.That(workshop.PreviewGroup(group, true, 6, 5, 0, 0, 0, All, out _, out _), Is.False);
            Assert.That(workshop.PreviewGroup(group, false, 2, 5, 0, 0, 0, All, out _, out _), Is.False);
            Assert.That(room.Devices.Count, Is.EqualTo(1));
        }

        [Test]
        public void CountsAndBoundsAreCheckedBeforeAnyLiveChange()
        {
            var map = CourseLayout.Empty();
            map.Tiles.Add(CourseTile.At(TileKind.Step, 40, 40));
            using var room = new RoomSession();
            Assert.That(room.StartLab(map, out var reason), Is.True, reason);
            var workshop = new CourseWorkshop(room);
            var group = new CourseSelection();
            Assert.That(group.ToggleTile(map, 0) || group.ToggleTile(map, 1), Is.False);
            group.ToggleTile(map, 2);
            Assert.That(group.CopyLimit(map), Is.EqualTo(16));
            Assert.That(workshop.PreviewGroup(group, true, 16, 0, 8, 0, 10, All, out var row, out reason), Is.True, reason);
            Assert.That(row.Tiles[18].Height, Is.EqualTo(160));
            foreach (int count in new[] { -1, 0, 17, int.MaxValue })
                Assert.That(workshop.PreviewGroup(group, true, count, 0, 8, 0, 10, All, out _, out _), Is.False);
            Assert.That(workshop.PreviewGroup(group, true, 16, 0, 8, 0, 13, All, out _, out _), Is.False);
            Assert.That(workshop.PreviewGroup(group, true, 16, 0, 40, 0, 0, All, out _, out _), Is.False);
            Assert.That(workshop.PreviewGroup(group, true, 16, int.MinValue, 8, 0, 0, All, out _, out _), Is.False);
            Assert.That(room.Layout.Tiles.Count, Is.EqualTo(3));
            Assert.That(workshop.Dirty, Is.False);
        }

        [Test]
        public void CopyLimitUsesTheSmallerRemainingTileOrDeviceBudget()
        {
            var map = PortalMap();
            var group = new CourseSelection();
            group.ToggleDevice(map, 0);
            group.ToggleTile(map, 2);
            group.ToggleTile(map, 3);
            while (map.Tiles.Count < CourseLayout.MaxTiles - 7) map.Tiles.Add(map.Tiles[2]);
            Assert.That(group.CopyLimit(map), Is.EqualTo(3));
            while (map.Devices.Count < CourseCodec.MaxDevices - 2) map.Devices.Add(map.Devices[0]);
            Assert.That(group.CopyLimit(map), Is.EqualTo(2));
            Assert.That(group.Compose(map, true, 3, 24, 0, 0, 0, All, out var rejected, out _), Is.False);
            Assert.That(rejected, Is.Null);
        }

        [Test]
        public void CachedMembershipMatchesSelectionAcrossLargeDragShiftAndRemoval()
        {
            var map = CourseLayout.Empty();
            for (int i = 0; i < CourseLayout.MaxTiles - 2; ++i)
                map.Tiles.Add(CourseTile.At(TileKind.Step, 20 + i % 10 * 5, 32 + i / 10 * 5));
            for (int i = 0; i < CourseCodec.MaxDevices; ++i)
                map.Devices.Add(new PlacedDevice { Kind = DeviceKind.IceFloor, Position = new Vector3(i, 12, 80) });
            var drag = new CourseDrag();
            var selected = new CourseSelection();
            var buffer = drag.Preview;
            Vector2 Project(Vector3 p) => new Vector2(p.X, p.Z);
            drag.Begin(map, new Vector2(-1, -1), 1, false, false);
            for (int i = 0; i < 50; ++i)
            {
                bool all = i % 2 == 1;
                drag.Move(map, selected, all ? new Vector2(200, 200) : new Vector2(10, 10), Project);
                Assert.That(drag.Preview, Is.SameAs(buffer));
                Assert.That(buffer.Count, Is.EqualTo(all ? 318 : 0));
                Assert.That(buffer.HasTile(159), Is.EqualTo(all));
                Assert.That(buffer.HasDevice(159), Is.EqualTo(all));
            }
            drag.Commit(selected);
            Assert.That(selected.Restrict(map, new LayerFilter(0, true)), Is.True);
            Assert.That(selected.HasDevice(159), Is.False);
            selected.ToggleTile(map, 159);
            Assert.That(selected.HasTile(159), Is.False);
            drag.Begin(map, new Vector2(-1, -1), 1, true, false);
            drag.Move(map, selected, new Vector2(200, 200), Project);
            drag.Commit(selected);
            Assert.That(selected.Count, Is.EqualTo(318));
            Assert.That(selected.HasTile(159) && selected.HasDevice(159), Is.True);
            selected.Clear();
            Assert.That(selected.HasTile(159) || selected.HasDevice(159), Is.False);
        }
    }
}
