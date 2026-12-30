using System;
using System.IO;
using NUnit.Framework;

namespace WhoPutThatThere.Tests
{
    public sealed class CourseLibraryTests
    {
        private string root;
        private CourseLibrary library;

        [SetUp]
        public void Create()
        {
            root = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            library = new CourseLibrary(root);
        }

        [TearDown]
        public void Cleanup()
        {
            if (Directory.Exists(root)) Directory.Delete(root, true);
        }

        [Test]
        public void SaveDoesNotReplaceAnOccupiedSlotWithoutConfirmation()
        {
            var original = CourseLibrary.Showcase();
            Assert.That(library.Save(0, original, false, out string reason), Is.True, reason);
            Assert.That(library.Save(0, CourseLayout.Template(), false, out _), Is.False);
            Assert.That(library.Read(0, out var saved, out reason), Is.True, reason);
            Assert.That(saved.Name, Is.EqualTo(original.Name));
            Assert.That(saved.Devices.Count, Is.EqualTo(DeviceSpec.Count));
            Assert.That(library.Save(0, CourseLayout.Template(), true, out reason), Is.True, reason);
            Assert.That(library.Read(0, out saved, out reason), Is.True, reason);
            Assert.That(saved.IsCustom, Is.True);
            Assert.That(library.Exists(1), Is.False);
            Assert.That(Directory.GetFiles(Path.Combine(root, "Courses")).Length, Is.EqualTo(1));
            Assert.Throws<ArgumentOutOfRangeException>(() => library.Exists(-1));
            Assert.Throws<ArgumentOutOfRangeException>(() => library.Exists(CourseLibrary.Slots));
        }

        [Test]
        public void CorruptOrOversizedMapDoesNotReplaceTheActiveMap()
        {
            Assert.That(library.Save(1, CourseLayout.Template(), false, out _), Is.True);
            var path = Path.Combine(root, "Courses", "Course2.wptt");
            foreach (var data in new[] { new byte[] { 0, 1 }, new byte[CourseCodec.MaxBytes + 1] })
            {
                File.WriteAllBytes(path, data);
                Assert.That(library.Read(1, out var layout, out _), Is.False);
                Assert.That(layout, Is.Null);
            }
        }

        [Test]
        public void EditingTerrainPreservesDevicesAndUndoHistoryAcrossTestRuns()
        {
            using var room = new RoomSession();
            Assert.That(room.StartLab(CourseLayout.Template(), out string reason), Is.True, reason);
            var editor = new CourseWorkshop(room);
            room.Place(DeviceKind.JumpPad, 0, 13, 0, 0, 0);
            Assert.That(room.Devices.Count, Is.EqualTo(1));
            var unsupported = room.Layout.Clone();
            Assert.That(unsupported.RemoveAt(unsupported.IndexAt(0, 13)), Is.True);
            Assert.That(editor.Change(unsupported, out _), Is.False);
            Assert.That(editor.CanUndo, Is.False);
            var changed = room.Layout.Clone();
            Assert.That(changed.Put(CourseTile.At(TileKind.Step, -10, 13, 1), out _), Is.True);
            Assert.That(editor.Change(changed, out reason), Is.True, reason);
            Assert.That(editor.Dirty, Is.True);
            room.SetLabPlaying(true);
            room.SetLabPlaying(false);
            Assert.That(editor.Save(library, 4, "../", false, out _), Is.False);
            Assert.That(editor.Save(library, 4, "스타트 공장", false, out reason), Is.True, reason);
            Assert.That(editor.Dirty, Is.False);
            Assert.That(editor.Undo(out reason), Is.True, reason);
            Assert.That(room.Layout.IndexAt(-10, 13), Is.EqualTo(-1));
            Assert.That(room.Devices.Count, Is.EqualTo(1));
            Assert.That(library.Read(4, out var saved, out _), Is.True);
            Assert.That(saved.Name, Is.EqualTo("스타트 공장"));
            Assert.That(saved.IndexAt(-10, 13), Is.GreaterThanOrEqualTo(0));
        }

        [Test]
        public void SettingsSurviveSlotCodeAndUndoAfterAnEdit()
        {
            var map = CourseLayout.Empty();
            map.Tiles.Add(CourseTile.At(TileKind.Curve, 0, 32, 3, 1, 7).Shaped(18, 24, -5, 4));
            map.Tiles.Add(CourseTile.At(TileKind.RoundIsland, 0, 60, 12, 3).Shaped(16, 10, 5, 0));
            map.Tiles.Add(CourseTile.At(TileKind.Spiral, 0, 84, 16, 2).Shaped(20, 22, 7, 9));
            map.Tiles.Add(CourseTile.At(TileKind.RoundIsland, -40, 60));
            using var room = new RoomSession();
            Assert.IsTrue(room.StartLab(map, out var reason), reason);
            var editor = new CourseWorkshop(room);
            room.SetLabPlaying(true);
            room.SetResult(0, default, false, false, true);
            editor.RecordClear();
            room.SetLabPlaying(false);
            Assert.IsTrue(editor.Save(library, 2, "굽은 길", false, out reason), reason);
            Assert.IsTrue(library.Read(2, out var saved, out reason), reason);
            Assert.AreEqual(map.Tiles, saved.Tiles);
            Assert.IsTrue(editor.TryExport(out var code));
            StringAssert.StartsWith("WPTT9-", code);
            Assert.IsTrue(CourseWorkshop.TryReadCode(code, out var copy));
            Assert.AreEqual(saved.Tiles, copy.Tiles);
            saved.Tiles[2] = saved.Tiles[2].Shaped(18, 24, 5, 4);
            Assert.IsTrue(editor.Change(saved, out reason), reason);
            Assert.IsFalse(editor.TryExport(out _));
            Assert.IsTrue(editor.Undo(out reason), reason);
            Assert.IsTrue(editor.TryExport(out var restored));
            Assert.AreEqual(code, restored);
        }

        [Test]
        public void SavedReefTrapsSurviveRenamingAndLoadingIntoTheLab()
        {
            var reef = OfficialCourses.Create(CourseTheme.Bubble);
            var traps = reef.Tiles.FindAll(t => t.IsTrap);
            Assert.That(traps.Count, Is.EqualTo(3));
            Assert.That(traps[0], Is.EqualTo(CourseTile.At(TileKind.Bubble, 0, 11, 8)));
            using var room = new RoomSession();
            Assert.That(room.StartLab(reef, out string reason), Is.True, reason);
            var editor = new CourseWorkshop(room);
            Assert.That(editor.Save(library, 1, "새 이름", false, out reason), Is.True, reason);
            Assert.That(library.Read(1, out var copy, out reason), Is.True, reason);
            Assert.That(room.SetLabLayout(copy, out reason), Is.True, reason);
            Assert.That(room.Layout.Name, Is.EqualTo("새 이름"));
            Assert.That(room.Layout.Tiles.FindAll(t => t.IsTrap), Is.EqualTo(traps));
            Assert.That(room.Layout.Devices, Is.EqualTo(reef.Devices));
        }

        [Test]
        public void ShareLastSlotAfterClearAndRejectChangedOrCorruptContents()
        {
            using var room = new RoomSession();
            Assert.That(room.StartLab(CourseRoutes.Tower(), out var reason), Is.True, reason);
            var edits = new CourseWorkshop(room);
            room.SetLabPlaying(true);
            edits.RecordClear();
            Assert.That(edits.TryExport(out _), Is.False);
            room.SetResult(0, default, false, false, true);
            edits.RecordClear();
            room.SetLabPlaying(false);
            Assert.That(edits.Save(library, 29, "나선길", false, out reason), Is.True, reason);
            Assert.That(library.Read(29, out var saved, out reason), Is.True, reason);
            Assert.That(edits.TryExport(out var code), Is.True);
            Assert.That(CourseWorkshop.TryReadCode(code, out var copy), Is.True);
            Assert.That(copy.Name, Is.EqualTo("나선길"));
            Assert.That(copy.Tiles, Is.EqualTo(saved.Tiles));
            Assert.That(edits.Change(CourseLayout.Empty(), out reason), Is.True, reason);
            Assert.That(edits.TryExport(out _), Is.False);
            Assert.That(edits.Undo(out reason), Is.True, reason);
            Assert.That(edits.TryExport(out _), Is.True);
            foreach (string input in new[] { null, "WPTT4-??", "WPTT4-AA==", code + "0000", new string('x', 6000) })
                Assert.That(CourseWorkshop.TryReadCode(input, out _), Is.False);
        }
    }
}
