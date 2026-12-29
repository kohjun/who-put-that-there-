using System.Numerics;
using NUnit.Framework;

namespace WhoPutThatThere.Tests
{
    public sealed class CourseDragTests
    {
        private static Vector2 Top(Vector3 point) => new Vector2(point.X * 10, point.Z * 10);

        private static CourseLayout Course()
        {
            var layout = CourseLayout.Empty();
            layout.Tiles.Add(CourseTile.At(TileKind.Plaza, 0, 32));
            layout.Tiles.Add(CourseTile.At(TileKind.Flag, 0, 29));
            layout.Tiles.Add(CourseTile.At(TileKind.Ramp, 8, 48, 1, 1));
            layout.Devices.Add(new PlacedDevice
            {
                Kind = DeviceKind.TeleportPortal, Owner = -1,
                Position = new Vector3(-2, 0, 32), Exit = new Vector3(2, 0, 32)
            });
            return layout;
        }

        [Test]
        public void SmallPointerMotionRemainsClickAndCancelledBoxLeavesSelectionAlone()
        {
            var map = Course();
            var selected = new CourseSelection();
            selected.ToggleTile(map, 4);
            var drag = new CourseDrag();
            drag.Begin(map, new Vector2(-30, 280), 6, false, false);
            drag.Move(map, selected, new Vector2(-27, 284), Top);
            Assert.That(drag.Held && !drag.Dragging, Is.True);
            drag.Move(map, selected, new Vector2(30, 330), Top);
            Assert.That(drag.Dragging, Is.True);
            Assert.That(drag.Preview.Count, Is.EqualTo(3));
            Assert.That(selected.Count, Is.EqualTo(1));
            drag.Cancel();
            drag.Commit(selected);
            Assert.That(drag.Held || drag.Dragging, Is.False);
            Assert.That(selected.HasTile(4), Is.True);
            Assert.That(selected.Count, Is.EqualTo(1));
        }

        [Test]
        public void ReverseDragIncludesCenterOnEdgeAndBothPortalEndsOnlyOnce()
        {
            var map = Course();
            var selected = new CourseSelection();
            var drag = new CourseDrag();
            drag.Begin(map, new Vector2(20, 320), 6, false, false);
            drag.Move(map, selected, new Vector2(12, 300), Top);
            Assert.That(drag.Preview.Count, Is.EqualTo(1), "출구만 포함");
            Assert.That(drag.Preview.HasDevice(0), Is.True);
            drag.Move(map, selected, new Vector2(-20, 290), Top);
            drag.Commit(selected);
            Assert.That(selected.DeviceCount, Is.EqualTo(1));
            Assert.That(selected.TileCount, Is.EqualTo(2));
            Assert.That(selected.HasTile(2) && selected.HasTile(3), Is.True);
        }

        [Test]
        public void ShiftDragKeepsOrderAndRecomputesUnionAfterShrinking()
        {
            var map = Course();
            var selected = new CourseSelection();
            selected.ToggleTile(map, 4);
            selected.ToggleDevice(map, 0);
            var drag = new CourseDrag();
            drag.Begin(map, new Vector2(-40, 270), 6, true, false);
            drag.Move(map, selected, new Vector2(100, 490), Top);
            Assert.That(drag.Preview.Count, Is.EqualTo(4));
            drag.Move(map, selected, new Vector2(40, 310), Top);
            drag.Commit(selected);
            Assert.That(selected.TileCount, Is.EqualTo(2));
            Assert.That(selected.HasTile(3) && selected.HasTile(4) && selected.HasDevice(0), Is.True);
            Assert.That(selected.Pivot(map), Is.EqualTo(new Vector3(8, 2, 48)));
        }

        [Test]
        public void GroundOnlyExcludesGatesDecorationsAndDevices()
        {
            var map = Course();
            var selected = new CourseSelection();
            selected.ToggleTile(map, 3);
            var drag = new CourseDrag();
            drag.Begin(map, new Vector2(-500, -500), 6, false, true);
            drag.Move(map, selected, new Vector2(500, 1500), Top);
            drag.Commit(selected);
            Assert.That(selected.Count, Is.EqualTo(2));
            Assert.That(selected.HasTile(2) && selected.HasTile(4), Is.True);
        }

        [Test]
        public void RotatedCameraUsesInclineMidpointAndSwitchingMapCancelsGesture()
        {
            var map = Course();
            var selected = new CourseSelection();
            var drag = new CourseDrag();
            Vector2 Side(Vector3 p) => new Vector2(800 - p.Z * 10, p.X * 8 + p.Y * 6);
            drag.Begin(map, new Vector2(315, 72), 6, false, false);
            drag.Move(map, selected, new Vector2(325, 80), Side);
            Assert.That(drag.Preview.HasTile(4), Is.True);
            drag.Move(map.Clone(), selected, new Vector2(330, 90), Side);
            Assert.That(drag.Held, Is.False);
            drag.Commit(selected);
            Assert.That(selected.Count, Is.Zero);
        }

        [Test]
        public void ConfirmedBoxCopiesDecoratedPortalAsOneUndoableChange()
        {
            using var room = new RoomSession();
            Assert.That(room.StartLab(Course(), out var reason), Is.True, reason);
            var edits = new CourseWorkshop(room);
            var selected = new CourseSelection();
            var drag = new CourseDrag();
            drag.Begin(room.Layout, new Vector2(35, 340), 6, false, false);
            drag.Move(room.Layout, selected, new Vector2(-35, 260), Top);
            drag.Commit(selected);
            Assert.That(selected.TryTransform(room.Layout, true, -12, 52, 1, 1, out var copy, out reason), Is.True, reason);
            Assert.That(edits.Change(copy, out reason), Is.True, reason);
            Assert.That(room.Layout.Tiles[6], Is.EqualTo(CourseTile.At(TileKind.Flag, -9, 58, 1, 1)));
            Assert.That(room.Devices[1].Position, Is.EqualTo(new Vector3(-6, 1, 60)));
            Assert.That(room.Devices[1].Exit, Is.EqualTo(new Vector3(-6, 1, 56)));
            var saved = CourseCodec.Encode(room.Layout);
            Assert.That(edits.Undo(out reason), Is.True, reason);
            Assert.That(room.Devices.Count, Is.EqualTo(1));
            Assert.That(edits.Redo(out reason), Is.True, reason);
            Assert.That(CourseCodec.Encode(room.Layout), Is.EqualTo(saved));
        }

        [Test]
        public void FixedLabSelectsOnlyDevicesAndEmptyDragReplacesSelection()
        {
            var layout = CourseLibrary.Showcase();
            var selected = new CourseSelection();
            var drag = new CourseDrag();
            drag.Begin(layout, new Vector2(-300, 0), 6, false, false);
            drag.Move(layout, selected, new Vector2(300, 1000), Top);
            drag.Commit(selected);
            Assert.That(selected.DeviceCount, Is.EqualTo(DeviceSpec.Count));
            Assert.That(selected.TileCount, Is.Zero);

            drag.Begin(layout, Vector2.Zero, 6, false, false);
            drag.Move(layout, selected, new Vector2(20, 20), Top);
            drag.Commit(selected);
            Assert.That(selected.Count, Is.Zero);
        }
    }
}
