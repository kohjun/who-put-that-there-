using System;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace WhoPutThatThere.Tests
{
    public sealed class OfficialCourseTests
    {
        [TestCase(CourseTheme.Candy)]
        [TestCase(CourseTheme.Clockwork)]
        [TestCase(CourseTheme.Bubble)]
        [TestCase(CourseTheme.Midnight)]
        [TestCase(CourseTheme.Express)]
        [TestCase(CourseTheme.Scrap)]
        public void RaceReadyAndThemeSurvivesEditorCopy(CourseTheme theme)
        {
            using var room = new RoomSession();
            var map = OfficialCourses.Create(theme);
            Assert.That(room.StartLab(map, out string reason), Is.True, reason);
            Assert.That(room.Layout.Tiles.Count(t => t.Kind == TileKind.Checkpoint), Is.AtLeast(2));
            Assert.That(room.Devices.Count, Is.Positive);
            Assert.That(room.Devices.All(d => d.Owner == -1), Is.True);
            var copy = room.Layout.Clone();
            copy.Name = "다른 이름";
            var encoded = CourseCodec.Encode(copy);
            Assert.That(encoded[4], Is.EqualTo(5));
            Assert.That(CourseWorkshop.TryReadCode("WPTT5-" + Convert.ToBase64String(encoded), out var shared), Is.True);
            Assert.That(shared.Theme, Is.EqualTo(theme));
            Assert.That(shared.Tiles, Is.EqualTo(map.Tiles));
            Assert.That(room.SetLabLayout(shared, out reason), Is.True, reason);
            Assert.That(CourseCodec.Encode(room.Layout), Is.EqualTo(encoded));
            Assert.That(CourseWorkshop.TryReadCode("WPTT4-" + Convert.ToBase64String(encoded), out _), Is.False);
            room.SetLabPlaying(true);
            Assert.That(room.Layout.Theme, Is.EqualTo(theme));
        }

        [Test]
        public void ClonedNamesDoNotSetThemeAndUnknownThemesAreRejected()
        {
            var map = CourseLayout.Empty();
            map.Name = OfficialCourses.Name(CourseTheme.Candy);
            Assert.That(CourseCodec.Decode(CourseCodec.Encode(map)).Theme, Is.EqualTo(CourseTheme.Sky));
            var bytes = CourseCodec.Encode(OfficialCourses.Create(CourseTheme.Candy));
            foreach (int theme in new[] { 0, 7, 255 })
            {
                bytes[6] = (byte)theme;
                Assert.Throws<InvalidDataException>(() => CourseCodec.Decode(bytes));
            }
            map.Theme = (CourseTheme)255;
            Assert.That(map.Validate(out _), Is.False);
        }
    }
}
