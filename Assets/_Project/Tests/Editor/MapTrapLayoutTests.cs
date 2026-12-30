using System;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace WhoPutThatThere.Tests
{
    public sealed class MapTrapLayoutTests
    {
        [TestCase(0, TileKind.Taffy)]
        [TestCase(1, TileKind.ClockLock)]
        [TestCase(2, TileKind.Bubble)]
        [TestCase(3, TileKind.Neon)]
        [TestCase(4, TileKind.Jet)]
        [TestCase(5, TileKind.Magnet)]
        [TestCase(6, TileKind.Downdraft)]
        [TestCase(7, TileKind.Geyser)]
        [TestCase(8, TileKind.Popcorn)]
        [TestCase(9, TileKind.Vortex)]
        [TestCase(10, TileKind.Switch)]
        [TestCase(11, TileKind.Wreck)]
        public void EachCourseReservesItsOwnTrapsAndKeepsOldCopiesPlayable(int index, TileKind expected)
        {
            var map = index < 6 ? OfficialCourses.Create((CourseTheme)(index + 1)) :
                index < 9 ? ChallengeCourses.Create(index - 6) : KineticCourses.Create(index - 9);
            var traps = map.Tiles.Where(t => t.IsTrap).ToArray();
            Assert.That(traps.Length, Is.AtLeast(2));
            using var room = new RoomSession();
            Assert.That(room.StartLab(map, out string reason), Is.True, reason);
            foreach (var trap in traps)
            {
                Assert.That(trap.Kind, Is.EqualTo(expected));
                Assert.That(trap.IsDecoration && !trap.IsKinetic && !trap.CanResize, Is.True);
                Assert.That(trap.Width, Is.EqualTo(2f));
                Assert.That(trap.Depth, Is.EqualTo(2f));
                Assert.That(room.CanPlace(DeviceKind.JumpPad, trap.X, trap.Z, 0, 0, 0,
                    out _, out _, trap.Height), Is.False);
            }

            // 이전에 저장한 코스에는 새 함정이 생기지 않는다. 테마와 가동 지형 형식 모두 유지한다.
            byte previous = (byte)(index < 9 ? 5 : 6);
            string prefix = $"WPTT{previous}-";
            var bytes = CourseCodec.Encode(map);
            Assert.That(bytes[4], Is.EqualTo(8));
            Assert.That(CourseWorkshop.TryReadCode("WPTT8-" + Convert.ToBase64String(bytes), out _), Is.True);
            Assert.That(CourseWorkshop.TryReadCode("WPTT7-" + Convert.ToBase64String(bytes), out _), Is.False);
            bytes[4] = 7;
            Assert.Throws<InvalidDataException>(() => CourseCodec.Decode(bytes));
            for (int i = 0; i < map.Tiles.Count; ++i)
            {
                var t = map.Tiles[i];
                if (t.IsShaped)
                    map.Tiles[i] = CourseTile.At(TileKind.Deck, t.X, t.Z, t.Height, t.Rotation, t.Tint).Sized(t.Breadth, t.Length);
            }
            bytes = CourseCodec.Encode(map);
            Assert.That(bytes[4], Is.EqualTo(7));
            Assert.That(CourseWorkshop.TryReadCode("WPTT7-" + Convert.ToBase64String(bytes), out _), Is.True);
            Assert.That(CourseWorkshop.TryReadCode(prefix + Convert.ToBase64String(bytes), out _), Is.False);
            bytes[4] = previous;
            Assert.Throws<InvalidDataException>(() => CourseCodec.Decode(bytes));
            map.Tiles.RemoveAll(t => t.IsTrap);
            var legacy = CourseCodec.Encode(map);
            Assert.That(legacy[4], Is.EqualTo(previous));
            string code = Convert.ToBase64String(legacy);
            Assert.That(CourseWorkshop.TryReadCode("WPTT7-" + code, out _), Is.False);
            Assert.That(CourseWorkshop.TryReadCode(prefix + code, out var copy), Is.True);
            Assert.That(room.SetLabLayout(copy, out reason), Is.True, reason);
            Assert.That(CourseCodec.Encode(room.Layout), Is.EqualTo(legacy));
            legacy[4] = 7;
            Assert.Throws<InvalidDataException>(() => CourseCodec.Decode(legacy));
        }

        [Test]
        public void TrapsNeedAFullFixedSurfaceOutsideTheGates()
        {
            var map = CourseLayout.Empty();
            var trap = CourseTile.At(TileKind.Bubble, 0, 30);
            foreach (var gate in map.Tiles)
                Assert.That(map.CanPut(CourseTile.At(TileKind.Bubble, gate.X, gate.Z), out _), Is.False);
            Assert.That(map.CanPut(trap, out _), Is.False);
            foreach (var kind in new[] { TileKind.Ramp, TileKind.Stairs, TileKind.Tower })
            {
                var trial = map.Clone();
                Assert.That(trial.Put(CourseTile.At(kind, 0, 30), out _), Is.True);
                Assert.That(trial.CanPut(trap, out _), Is.False);
            }
            Assert.That(map.Put(CourseTile.At(TileKind.Deck, 0, 30).Sized(12, 12), out _), Is.True);
            Assert.That(map.CanPut(CourseTile.At(TileKind.Bubble, 6, 30), out _), Is.False);
            Assert.That(map.CanPut(trap.Sized(4, 4), out _), Is.False);
            Assert.That(map.Put(trap, out _), Is.True);
            Assert.That(map.CanPut(CourseTile.At(TileKind.Checkpoint, 0, 30), out _), Is.False);
            Assert.That(map.CanPut(CourseTile.At(TileKind.Neon, 1, 30), out _), Is.False);
            map.Tiles.RemoveAt(2);
            Assert.Throws<InvalidDataException>(() => CourseCodec.Encode(map));
        }

        [Test]
        public void WorkshopReservesOnlyTheTrapLayerAndSharesUndoState()
        {
            var map = CourseLayout.Empty();
            foreach (int height in new[] { 0, 10 })
                Assert.That(map.Put(CourseTile.At(TileKind.Deck, 0, 30, height).Sized(16, 16), out _), Is.True);
            Assert.That(map.Put(CourseTile.At(TileKind.Bubble, 0, 30, 0, 1), out _), Is.True);
            using var room = new RoomSession();
            Assert.That(room.StartLab(map, out string reason), Is.True, reason);
            var editor = new CourseWorkshop(room);
            Assert.That(room.CanPlace(DeviceKind.JumpPad, 0, 30, 0, 0, 0, out _, out _, 10), Is.True);
            Assert.That(room.CanPlace(DeviceKind.JumpPad, 2, 30, 0, 0, 0, out _, out _), Is.False);
            Assert.That(room.CanPlace(DeviceKind.JumpPad, 2.5f, 30, 0, 0, 0, out _, out _), Is.True);
            Assert.That(room.CanPlace(DeviceKind.TeleportPortal, 0, 25, 0, 0, 35, out _, out _), Is.True);
            Assert.That(room.CanPlace(DeviceKind.TeleportPortal, 0, 25, 0, 0, 30, out _, out _), Is.False);
            room.SetLabPlaying(true);
            room.SetResult(0, default, false, false, true);
            editor.RecordClear();
            room.SetLabPlaying(false);
            var edited = room.Layout.Clone();
            edited.Tiles.RemoveAll(t => t.IsTrap);
            Assert.That(editor.Change(edited, out reason), Is.True, reason);
            Assert.That(editor.TryExport(out _), Is.False);
            Assert.That(editor.Undo(out reason), Is.True, reason);
            Assert.That(editor.TryExport(out string code), Is.True);
            Assert.That(code, Does.StartWith("WPTT7-"));
            Assert.That(CourseWorkshop.TryReadCode(code, out var copy), Is.True);
            Assert.That(copy.Tiles, Is.EqualTo(map.Tiles));
            Assert.That(editor.Redo(out reason), Is.True, reason);
            room.Place(DeviceKind.JumpPad, 0, 30, 0, 0, 0);
            Assert.That(room.Devices.Count, Is.EqualTo(1));
            edited = room.Layout.Clone();
            Assert.That(edited.Put(CourseTile.At(TileKind.Bubble, 0, 30), out _), Is.True);
            Assert.That(editor.Change(edited, out reason), Is.False);
            Assert.That(room.Layout.Tiles.Exists(t => t.IsTrap), Is.False);
            Assert.That(room.Devices.Count, Is.EqualTo(1));
        }
    }
}
