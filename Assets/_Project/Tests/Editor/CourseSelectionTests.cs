using System.Numerics;
using NUnit.Framework;

namespace WhoPutThatThere.Tests
{
    public sealed class CourseSelectionTests
    {
        private static CourseLayout TwoDecks()
        {
            var map = CourseLayout.Empty();
            map.Tiles.Add(CourseTile.At(TileKind.Deck, 0, 32));
            map.Tiles.Add(CourseTile.At(TileKind.Deck, 0, 44));
            map.Devices.Add(new PlacedDevice
            {
                Kind = DeviceKind.TeleportPortal, Rotation = 3, Owner = -1,
                Position = new Vector3(.5f, 0, 33), Exit = new Vector3(-1, 0, 44)
            });
            map.Devices.Add(new PlacedDevice
            {
                Kind = DeviceKind.JumpPad, Owner = -1, Position = new Vector3(0, 0, 30)
            });
            return map;
        }

        [Test]
        public void GatesAreProtectedAndPivotFollowsSelectionOrder()
        {
            var map = TwoDecks();
            var group = new CourseSelection();
            Assert.That(group.ToggleTile(map, -1) || group.ToggleTile(map, 0) || group.ToggleTile(map, 1), Is.False);
            Assert.That(group.ToggleDevice(map, 2), Is.False);
            Assert.That(group.TryDelete(map, out _, out _), Is.False);
            group.ToggleDevice(map, 1);
            Assert.That(group.Pivot(map), Is.EqualTo(map.Devices[1].Position));
            group.ToggleTile(map, 3);
            group.ToggleTile(map, 2);
            Assert.That(group.Pivot(map), Is.EqualTo(new Vector3(0, 0, 44)));
            group.ToggleTile(map, 3);
            Assert.That(group.Pivot(map), Is.EqualTo(new Vector3(0, 0, 32)));
            Assert.That(group.HasTile(2) && !group.HasTile(3) && group.HasDevice(1), Is.True);
            group.Clear();
            Assert.That(group.Count, Is.Zero);
            Assert.That(group.TryTransform(map, true, 0, 0, 0, 0, out _, out _), Is.False);
        }

        [Test]
        public void MixedCopyRotatesBothPortalEndsAndCommitsAsOneValidatedEdit()
        {
            using var room = new RoomSession();
            Assert.That(room.StartLab(TwoDecks(), out var reason), Is.True, reason);
            var editor = new CourseWorkshop(room);
            var map = room.Layout;
            var group = new CourseSelection();
            group.ToggleTile(map, 2);
            group.ToggleTile(map, 3);
            group.ToggleDevice(map, 1);
            group.ToggleDevice(map, 0);
            Assert.That(group.TryTransform(map, true, -12, 56, 1, 2, out var copy, out reason), Is.True, reason);
            Assert.That(room.CanUseLayout(copy, out reason), Is.True, reason);
            Assert.That(room.Layout, Is.SameAs(map));
            Assert.That(editor.Change(copy, out reason), Is.True, reason);
            Assert.That(map.Tiles.Count, Is.EqualTo(4));
            Assert.That(map.Devices.Count, Is.EqualTo(2));
            Assert.That(room.Layout.Tiles[4], Is.EqualTo(CourseTile.At(TileKind.Deck, -6, 60, 2, 1)));
            Assert.That(room.Layout.Tiles[5], Is.EqualTo(CourseTile.At(TileKind.Deck, 6, 60, 2, 1)));
            var portal = room.Devices[2];
            Assert.That(portal.Kind, Is.EqualTo(DeviceKind.TeleportPortal));
            Assert.That(portal.Position, Is.EqualTo(new Vector3(-5, 2, 59.5f)));
            Assert.That(portal.Exit, Is.EqualTo(new Vector3(6, 2, 61)));
            Assert.That(portal.Rotation, Is.Zero);
            Assert.That(room.Devices[3].Position, Is.EqualTo(new Vector3(-8, 2, 60)));
            Assert.That(room.Devices[3].Exit, Is.EqualTo(Vector3.Zero));
            var bytes = CourseCodec.Encode(room.Layout);
            Assert.That(CourseCodec.Decode(bytes).Devices, Is.EqualTo(room.Devices));
            Assert.That(editor.Undo(out reason), Is.True, reason);
            Assert.That(room.Layout.Tiles, Is.EqualTo(map.Tiles));
            Assert.That(room.Devices, Is.EqualTo(map.Devices));
            Assert.That(editor.CanUndo || editor.Dirty, Is.False);
            room.SetLabPlaying(true);
            Assert.That(editor.Redo(out _), Is.False);
            Assert.That(editor.CanRedo, Is.True);
            room.SetLabPlaying(false);
            Assert.That(editor.Redo(out reason), Is.True, reason);
            Assert.That(CourseCodec.Encode(room.Layout), Is.EqualTo(bytes));
            Assert.That(editor.Dirty, Is.True);
        }

        [Test]
        public void HalfGridAndPortalRotationApplyToDeviceOnly()
        {
            var map = TwoDecks();
            var group = new CourseSelection();
            group.ToggleDevice(map, 0);
            Assert.That(group.TryTransform(map, false, 1, -1, -1, 0, out var moved, out _), Is.True);
            Assert.That(moved.Devices[0].Position, Is.EqualTo(new Vector3(1, 0, 32.5f)));
            Assert.That(moved.Devices[0].Exit, Is.EqualTo(new Vector3(-10, 0, 31)));
            Assert.That(moved.Devices[0].Rotation, Is.EqualTo(2));
            Assert.That(moved.Devices[1], Is.EqualTo(map.Devices[1]));
            Assert.That(moved.Tiles, Is.EqualTo(map.Tiles));
            Assert.That(group.TryTransform(moved, false, -1, 1, 1, 0, out var back, out _), Is.True);
            Assert.That(back.Devices, Is.EqualTo(map.Devices));
            group.ToggleTile(map, 2);
            Assert.That(group.TryTransform(map, false, 1, 0, 0, 0, out _, out _), Is.False);
        }

        [Test]
        public void InvalidGroupOrMissingSupportPreservesLiveCourseAndHistory()
        {
            using var room = new RoomSession();
            Assert.That(room.StartLab(TwoDecks(), out _), Is.True);
            var editor = new CourseWorkshop(room);
            var map = room.Layout;
            var group = new CourseSelection();
            group.ToggleTile(map, 3);
            Assert.That(group.TryTransform(map, false, 0, -24, 0, 0, out var overlap, out _), Is.False);
            Assert.That(overlap.Tiles[3].Z, Is.EqualTo(32));
            Assert.That(group.TryTransform(map, false, 0, 0, 0, CourseLayout.MaxHeight + 1, out _, out _), Is.False);
            Assert.That(group.TryTransform(map, true, CourseLayout.MaxX * 2, 0, 0, 0, out _, out _), Is.False);
            Assert.That(group.TryDelete(map, out var unsupported, out _), Is.True);
            Assert.That(room.CanUseLayout(unsupported, out _), Is.False);
            Assert.That(editor.Change(unsupported, out _), Is.False);
            Assert.That(editor.CanUndo || editor.Dirty, Is.False);
            Assert.That(room.Layout, Is.SameAs(map));
            group.ToggleDevice(map, 0);
            Assert.That(group.TryDelete(map, out var removed, out _), Is.True);
            Assert.That(editor.Change(removed, out var reason), Is.True, reason);
            Assert.That(room.Devices.Count, Is.EqualTo(1));
            Assert.That(room.Devices[0], Is.EqualTo(map.Devices[1]));
            Assert.That(group.TryDelete(removed, out _, out _), Is.False);
            Assert.That(editor.Undo(out _), Is.True);
            Assert.That(room.Devices, Is.EqualTo(map.Devices));
        }

        [Test]
        public void FullDeviceBudgetRejectsCopyAndAllowsMoveOnFixedTerrain()
        {
            using var room = new RoomSession();
            var field = new BuildField();
            field.AddDeck(-20, 15, 10, 35, 1.5f);
            var specs = new DeviceSpec[DeviceSpec.Count];
            for (int i = 0; i < specs.Length; i++) specs[i] = DeviceSpec.Default((DeviceKind)i);
            room.ConfigureBuild(field, specs);
            var map = new CourseLayout();
            for (int i = 0; i < CourseCodec.MaxDevices; i++)
                map.Devices.Add(new PlacedDevice
                {
                    Kind = DeviceKind.IceFloor,
                    Position = new Vector3(-19 + 2 * (i % 16), 0, 11 + 2 * (i / 16))
                });
            Assert.That(room.StartLab(map, out var reason), Is.True, reason);
            var group = new CourseSelection();
            int last = map.Devices.Count - 1;
            group.ToggleDevice(room.Layout, last);
            Assert.That(group.TryTransform(room.Layout, true, 6, 0, 0, 0, out _, out _), Is.False);
            Assert.That(group.TryTransform(room.Layout, false, 6, 0, 0, 0, out var moved, out _), Is.True);
            Assert.That(room.CanUseLayout(moved, out reason), Is.True, reason);
            Assert.That(moved.Devices[last].Position.X, Is.EqualTo(14));
            Assert.That(room.Devices[last].Position.X, Is.EqualTo(11));
        }

        [Test]
        public void UndoLimitTracksSavedRevisionAndNewBranchDiscardsRedo()
        {
            using var room = new RoomSession();
            Assert.That(room.StartLab(CourseLayout.Empty(), out _), Is.True);
            var editor = new CourseWorkshop(room);
            for (int i = 1; i <= 42; i++)
            {
                var map = CourseLayout.Empty();
                map.Name = $"코스{i}";
                Assert.That(editor.Change(map, out _, i == 10), Is.True);
            }
            for (int i = 41; i >= 2; i--)
            {
                Assert.That(editor.Undo(out _), Is.True);
                Assert.That(room.Layout.Name, Is.EqualTo($"코스{i}"));
                Assert.That(editor.Dirty, Is.EqualTo(i != 10));
            }
            Assert.That(editor.Undo(out _), Is.False);
            for (int i = 3; i <= 9; i++) Assert.That(editor.Redo(out _), Is.True);
            Assert.That(editor.Change(new CourseLayout { Name = "" }, out _), Is.False);
            Assert.That(editor.CanRedo, Is.True);
            var before = room.Layout.Clone();
            Assert.That(room.SetLabLayout(CourseLayout.Template(), out _), Is.True);
            editor.Remember(before);
            Assert.That(editor.Dirty, Is.True);
            Assert.That(editor.Redo(out _), Is.False);
        }
    }
}
