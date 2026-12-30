using System;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace WhoPutThatThere.Tests
{
    public sealed class KineticCourseTests
    {
        [TestCase(0, TileKind.Rotor, 3)]
        [TestCase(1, TileKind.Train, 4)]
        [TestCase(2, TileKind.Tower, 12)]
        public void RoundTripKeepsTheKineticPlan(int index, TileKind kind, int count)
        {
            var map = KineticCourses.Create(index);
            Assert.That(map.Tiles.Count(t => t.Kind == kind), Is.EqualTo(count));
            Assert.That(map.Tiles.Count(t => t.Kind == TileKind.Checkpoint), Is.EqualTo(2));
            var bytes = CourseCodec.Encode(map);
            Assert.That(bytes[4], Is.EqualTo(8));
            string text = Convert.ToBase64String(bytes);
            Assert.That(CourseWorkshop.TryReadCode("WPTT8-" + text, out var copy), Is.True);
            Assert.That(CourseWorkshop.TryReadCode("WPTT6-" + text, out _), Is.False);
            Assert.That(CourseWorkshop.TryReadCode("WPTT5-" + text, out _), Is.False);
            Assert.That(copy.Tiles, Is.EqualTo(map.Tiles));
            using var room = new RoomSession();
            Assert.That(room.StartLab(copy, out var error), Is.True, error);
            Assert.That(CourseCodec.Encode(room.Layout), Is.EqualTo(bytes));
            var target = map.Tiles.Find(t => t.Kind == kind);
            Assert.That(room.CanPlace(DeviceKind.JumpPad, target.X, target.Z, 0, 0, 0,
                out _, out _), Is.False);
            bytes[4] = 5;
            Assert.Throws<InvalidDataException>(() => CourseCodec.Decode(bytes));
        }

        [Test]
        public void ReservedTravelAreaAndMaximumCountApplyToEditsAndNetworkData()
        {
            var map = CourseLayout.Empty();
            Assert.That(map.Put(CourseTile.At(TileKind.Train, 0, 40), out _), Is.True);
            Assert.That(map.CanPut(CourseTile.At(TileKind.Step, 0, 63), out _), Is.False);
            Assert.That(map.CanPut(CourseTile.At(TileKind.Flag, 0, 18), out _), Is.False);
            Assert.That(map.CanPut(CourseTile.At(TileKind.Train, 248, 40, 0, 1), out _), Is.False);
            Assert.That(map.CanPut(CourseTile.At(TileKind.Rotor, 15, 43), out _), Is.False);
            Assert.That(map.CanPut(CourseTile.At(TileKind.Rotor, 20, 43), out _), Is.True);
            Assert.That(map.CanPut(CourseTile.At(TileKind.Rotor, 70, 43).Sized(2, 2), out _), Is.False);
            var code = CourseCodec.Encode(map);
            Assert.That(CourseCodec.Decode(code).Theme, Is.EqualTo(CourseTheme.Sky));
            var full = KineticCourses.Create(2);
            var extra = CourseTile.At(TileKind.Tower, 100, 150);
            Assert.That(full.CanPut(extra, out _), Is.False);
            full.Tiles.Add(extra);
            Assert.That(full.Validate(out _), Is.False);
            Assert.Throws<InvalidDataException>(() => CourseCodec.Encode(full));
        }

        [Test]
        public void TowerCountdownAndRecoveryUseTheSameFrameAfterRewind()
        {
            KineticMotion Roof(int tick) => new KineticMotion(KineticKind.Tower, 0, tick);
            Assert.That(Roof(124).Warning, Is.False);
            Assert.That(Roof(125).Warning, Is.True);
            Assert.That(Roof(158).Solid, Is.True);
            Assert.That(Roof(159).Solid, Is.False);
            Assert.That(Roof(210).Failure, Is.EqualTo(1).Within(.0001f));
            Assert.That(Roof(239).Solid, Is.False);
            Assert.That(Roof(240).Solid, Is.True);
            Assert.That(Roof(240).Failure, Is.Zero);
            Assert.That(Roof(125), Is.EqualTo(Roof(125 + 240 * 1000)));
            Assert.That(new KineticMotion(KineticKind.Tower, 1, 99).Solid, Is.False);
            Assert.That(new KineticMotion(KineticKind.Train, 0, 0).Travel, Is.EqualTo(-14));
            Assert.That(new KineticMotion(KineticKind.Train, 0, 150).Travel, Is.EqualTo(14));
            Assert.That(new KineticMotion(KineticKind.Rotor, 2, 120).Yaw, Is.EqualTo(-90));
        }
    }
}
