using System;
using System.IO;
using System.Linq;
using System.Diagnostics;
using System.Threading;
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
            Assert.That(encoded[4], Is.EqualTo(8));
            Assert.That(CourseWorkshop.TryReadCode("WPTT8-" + Convert.ToBase64String(encoded), out var shared), Is.True);
            Assert.That(shared.Theme, Is.EqualTo(theme));
            Assert.That(shared.Tiles, Is.EqualTo(map.Tiles));
            Assert.That(room.SetLabLayout(shared, out reason), Is.True, reason);
            Assert.That(CourseCodec.Encode(room.Layout), Is.EqualTo(encoded));
            Assert.That(CourseWorkshop.TryReadCode("WPTT4-" + Convert.ToBase64String(encoded), out _), Is.False);
            room.SetLabPlaying(true);
            Assert.That(room.Layout.Theme, Is.EqualTo(theme));
        }

        [TestCase(0, CourseTheme.Clockwork, 96, 5)]
        [TestCase(1, CourseTheme.Scrap, -96, 3)]
        [TestCase(2, CourseTheme.Candy, 0, 4)]
        public void ChallengeSurvivesEditingAndReliableCourseTransfer(int index, CourseTheme theme,
            int rise, int gates)
        {
            var map = ChallengeCourses.Create(index);
            Assert.That(map.Name, Is.EqualTo(ChallengeCourses.Name(index)));
            Assert.That(map.Theme, Is.EqualTo(theme));
            Assert.That(map.Tiles[1].Height - map.Tiles[0].Height, Is.EqualTo(rise));
            Assert.That(map.Tiles.Count(t => t.Kind == TileKind.Checkpoint), Is.EqualTo(gates));
            Assert.That(map.Devices.Select(d => d.Kind).Distinct().Count(), Is.AtLeast(7));
            Assert.That(map.Validate(out string reason), Is.True, reason);
            var bytes = CourseCodec.Encode(map);
            Assert.That(bytes[4], Is.EqualTo(8));
            Assert.That(CourseWorkshop.TryReadCode("WPTT8-" + Convert.ToBase64String(bytes), out var copy), Is.True);
            using var lab = new RoomSession();
            Assert.That(lab.StartLab(copy, out reason), Is.True, reason);
            // 지형 높이 보정 때문에 저장 후 발판의 위치가 달라지지 않아야 한다.
            Assert.That(CourseCodec.Encode(lab.Layout), Is.EqualTo(bytes));

            using var host = new RoomSession();
            using var guest = new RoomSession();
            host.Host("방장", 0, 0);
            guest.Join("도전자", 1, host.Port);
            void Sync(Func<bool> ready)
            {
                var time = Stopwatch.StartNew();
                while (!ready())
                {
                    host.Poll(0);
                    guest.Poll(0);
                    if (time.ElapsedMilliseconds > 5000) Assert.Fail("대기 시간 초과 " + guest.State);
                    Thread.Sleep(1);
                }
            }
            Sync(() => guest.State == RoomState.Lobby);
            Assert.That(host.SelectCourse(map, out reason), Is.True, reason);
            Sync(() => guest.RaceId == host.RaceId);
            Assert.That(CourseCodec.Encode(guest.Layout), Is.EqualTo(bytes));
            guest.ToggleReady();
            Sync(() => host.CanStart);
            host.StartMatch();
            Sync(() => guest.State == RoomState.Building);
            Assert.That(guest.Devices, Is.EqualTo(host.Devices));
            Assert.That(guest.Devices.Count, Is.EqualTo(map.Devices.Count));
            Assert.That(guest.Devices.All(d => d.Owner == -1 && d.Round == 0), Is.True);
        }

        [TestCase(CourseTheme.Bubble, 4)]
        [TestCase(CourseTheme.Clockwork, 1)]
        public void RecoveryPortalsReturnFallenRunnersToTheUpperCourse(CourseTheme theme, int expected)
        {
            using var room = new RoomSession();
            Assert.That(room.StartLab(OfficialCourses.Create(theme), out string reason), Is.True, reason);
            room.SetLabPlaying(true);
            var simulation = new DeviceSimulation(room);
            int count = 0;
            foreach (var portal in room.Devices.Where(d => d.Kind == DeviceKind.TeleportPortal))
            {
                var pose = new RunnerPose { Position = portal.Position, Grounded = true };
                Assert.That(simulation.Resolve(1 + 90 * count++, 0, ref pose, out bool warped), Is.True);
                Assert.That(warped, Is.True);
                Assert.That(pose.Position.Y, Is.GreaterThan(portal.Position.Y + 7));
                Assert.That(pose.Position.X, Is.EqualTo(portal.Exit.X));
                Assert.That(pose.Position.Z, Is.EqualTo(portal.Exit.Z));
            }
            Assert.That(count, Is.EqualTo(expected));
        }

        [Test]
        public void ReefRescuesDoNotBypassTheEntireIslandCourse()
        {
            var map = OfficialCourses.Create(CourseTheme.Bubble);
            var floor = map.Tiles.Where(t => !t.IsProp && t.Height == 0).OrderBy(t => t.Z).ToArray();
            var portals = map.Devices.Where(d => d.Kind == DeviceKind.TeleportPortal).ToList();
            int groups = 0, exits = 0;
            float previousEnd = float.NegativeInfinity;
            foreach (var tile in floor)
            {
                float begin = tile.Z - tile.Depth / 2;
                if (begin > previousEnd)
                {
                    if (groups > 0) Assert.That(exits, Is.EqualTo(1));
                    Assert.That(begin - previousEnd, Is.GreaterThanOrEqualTo(12f));
                    ++groups;
                    exits = 0;
                }
                previousEnd = tile.Z + tile.Depth / 2;
                exits += portals.Count(p => p.Position.Z >= begin && p.Position.Z < previousEnd);
            }
            Assert.That(groups, Is.EqualTo(4));
            Assert.That(exits, Is.EqualTo(1));
        }

        [Test]
        public void CrossingRoutesKeepDistinctWalkableSurfaces()
        {
            float[] Heights(CourseTheme theme, int x, int z) => OfficialCourses.Create(theme).Tiles
                .Where(t => !t.IsProp && Math.Abs(x - t.X) < t.Width * .5f && Math.Abs(z - t.Z) < t.Depth * .5f)
                .Select(t => t.SurfaceHeight(x, z)).OrderBy(h => h).ToArray();
            Assert.That(Heights(CourseTheme.Candy, 0, 26), Is.EqualTo(new float[] { 0, 8 }));
            Assert.That(Heights(CourseTheme.Midnight, 0, 58), Is.EqualTo(new float[] { 0, 8 }));
            Assert.That(Heights(CourseTheme.Clockwork, 12, 26), Is.EqualTo(new float[] { 22, 30 }));
            Assert.That(Heights(CourseTheme.Bubble, -6, 34), Is.EqualTo(new float[] { 0 }));
            Assert.That(Heights(CourseTheme.Scrap, 7, 64), Is.EqualTo(new float[] { 6, 16 }));
            Assert.That(Heights(CourseTheme.Express, 0, 56), Is.Empty);
            Assert.That(Heights(CourseTheme.Express, 14, 56), Is.EqualTo(new float[] { 0 }));
        }

        [Test]
        public void ClonedNamesDoNotSetThemeAndUnknownThemesAreRejected()
        {
            var map = CourseLayout.Empty();
            map.Name = OfficialCourses.Name(CourseTheme.Candy);
            Assert.That(CourseCodec.Decode(CourseCodec.Encode(map)).Theme, Is.EqualTo(CourseTheme.Sky));
            // 형식 5는 테마 필수, 형식 7은 하늘 테마인 사용자 코스에도 함정을 추가할 수 있다.
            var themed = OfficialCourses.Create(CourseTheme.Candy);
            themed.Tiles.RemoveAll(t => t.IsShaped);
            var trapCode = CourseCodec.Encode(themed);
            trapCode[6] = (byte)CourseTheme.Sky;
            Assert.That(CourseCodec.Decode(trapCode).Theme, Is.EqualTo(CourseTheme.Sky));
            trapCode[6] = 7;
            Assert.Throws<InvalidDataException>(() => CourseCodec.Decode(trapCode));
            themed.Tiles.RemoveAll(t => t.IsTrap);
            var bytes = CourseCodec.Encode(themed);
            Assert.That(bytes[4], Is.EqualTo(5));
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
