using System.Linq;
using System.Numerics;
using NUnit.Framework;

namespace WhoPutThatThere.Tests
{
    public sealed class CourseAttractionTests
    {
        // 테스트 전용 나열 순서. 네트워크에는 코스 번호가 아니라 지형과 장치 목록을 보낸다.
        private static CourseLayout Course(int number) =>
            number < 6 ? OfficialCourses.Create((CourseTheme)(number + 1)) :
            number < 9 ? ChallengeCourses.Create(number - 6) : KineticCourses.Create(number - 9);

        [TestCase(0, DeviceKind.SpeedPad, 13, 0, 10)]
        [TestCase(1, DeviceKind.Conveyor, 0, 30, 36)]
        [TestCase(2, DeviceKind.JumpPad, 14, 9, 22)]
        [TestCase(3, DeviceKind.Laser, 17, 0, 31)]
        [TestCase(4, DeviceKind.SpeedPad, 40, 6, 68)]
        [TestCase(5, DeviceKind.BlackHole, 25, 21, 39)]
        [TestCase(6, DeviceKind.TeleportPortal, -40, 40, 52)]
        [TestCase(7, DeviceKind.Lava, 0, 62, 79)]
        [TestCase(8, DeviceKind.JumpPad, -30, 8, 58)]
        [TestCase(9, DeviceKind.SpeedPad, 27, 0, 96)]
        [TestCase(10, DeviceKind.Conveyor, 0, 0, 76)]
        [TestCase(11, DeviceKind.JumpPad, 50, 12, 59)]
        public void SharedBranchAffectsTheRunnerAtTheIntendedHeight(int index, DeviceKind kind, int x, int y, int z)
        {
            var original = Course(index);
            var bytes = CourseCodec.Encode(original);
            using var room = new RoomSession();
            Assert.That(room.StartLab(CourseCodec.Decode(bytes), out string error), Is.True, error);
            Assert.That(CourseCodec.Encode(room.Layout), Is.EqualTo(bytes));
            room.SetLabPlaying(true);
            var device = room.Devices.Single(d => d.Kind == kind && d.Position == new Vector3(x, y, z));
            Assert.That(device.Owner, Is.EqualTo(-1));
            var pose = new RunnerPose { Position = device.Position, Grounded = true };
            var simulation = new DeviceSimulation(room);

            if (kind == DeviceKind.BlackHole || kind == DeviceKind.Conveyor)
            {
                if (kind == DeviceKind.BlackHole) pose.Position.X += 1;
                var motion = simulation.EnvironmentVelocity(pose, out _, out _);
                Assert.That(kind == DeviceKind.BlackHole ? -motion.X : motion.Z, Is.Positive);
                return;
            }

            if (kind == DeviceKind.Laser) pose.Position.X += 3;
            Assert.That(simulation.Resolve(1, 0, ref pose, out bool warped), Is.True);
            Assert.That(warped, Is.EqualTo(kind == DeviceKind.TeleportPortal));
            Assert.That(simulation.LethalHit(1, 0), Is.EqualTo(kind == DeviceKind.Lava));
            if (warped)
            {
                Assert.That(pose.Position.X, Is.EqualTo(76));
                Assert.That(pose.Position.Z, Is.EqualTo(-8));
                Assert.That(pose.Position.Y, Is.GreaterThanOrEqualTo(56));
            }
            if (kind == DeviceKind.Laser) Assert.That(pose.Stun, Is.Positive);
            if (kind == DeviceKind.JumpPad) Assert.That(pose.Vertical, Is.Positive);
            if (kind == DeviceKind.SpeedPad) Assert.That(pose.Planar.Length(), Is.Positive);
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void StartDeckStillAcceptsAllThreeIcePlacements(int index)
        {
            using var room = new RoomSession();
            Assert.That(room.StartLab(KineticCourses.Create(index), out string error), Is.True, error);
            int prior = room.Devices.Count;
            foreach (int x in new[] { -2, 1, 4 })
                room.Place(DeviceKind.IceFloor, x, 4, 0, 0, 0);
            Assert.That(room.Devices.Count, Is.EqualTo(prior + 3), room.BuildMessage);
        }

        [TestCase(CourseTheme.Candy, -62, 106, 18, -69)]
        [TestCase(CourseTheme.Midnight, 26, 126, 2, 34)]
        [TestCase(CourseTheme.Express, 29, 153, 0, 36)]
        public void GalleryAndRoofTakeIndependentDevicesAfterTransmission(CourseTheme theme,
            int x, int z, int y, int stair)
        {
            var source = OfficialCourses.Create(theme);
            var map = CourseCodec.Decode(CourseCodec.Encode(source));
            Assert.That(map.Tiles, Is.EqualTo(source.Tiles));
            var walk = map.Tiles.Where(t => t.X == stair && t.IsIncline && t.Z >= z - 3 && t.Z <= z + 9)
                .OrderBy(t => t.Z).ToArray();
            Assert.That(walk.Length, Is.EqualTo(3));
            for (int i = 0; i < walk.Length; ++i)
            {
                Assert.That(walk[i].SurfaceHeight(stair, z - 6 + i * 6), Is.EqualTo(y + 2 * i));
                Assert.That(walk[i].SurfaceHeight(stair, z + i * 6), Is.EqualTo(y + 2 * i + 2));
            }
            var landing = map.Tiles.Single(t => t.Kind == TileKind.Step && t.Z == z + 14 && t.Height == y + 6);
            Assert.That(landing.Width, Is.EqualTo(8));
            Assert.That(System.Math.Abs(landing.X - stair), Is.EqualTo(2));
            Assert.That(System.Math.Abs(landing.X - x), Is.LessThan(System.Math.Abs(stair - x)));
            using var room = new RoomSession();
            Assert.That(room.StartLab(map, out var reason), Is.True, reason);
            int count = room.Devices.Count;
            foreach (int height in new[] { y, y + 6 })
            {
                room.Place(DeviceKind.IceFloor, x, z, 0, 0, 0, height, 0);
                Assert.That(room.Devices.Count, Is.EqualTo(++count), room.BuildMessage);
                Assert.That(room.Devices[count - 1].Position, Is.EqualTo(new Vector3(x, height, z)));
            }
            var saved = CourseCodec.Decode(CourseCodec.Encode(room.Layout));
            Assert.That(saved.Devices[count - 2].Position.Y, Is.EqualTo(y));
            Assert.That(saved.Devices[count - 1].Position.Y, Is.EqualTo(y + 6));
        }

        [Test]
        public void ShortcutRoofCollapsePropagatesInTheDirectionOfTravel()
        {
            var towers = KineticCourses.Create(0).Tiles.Where(t => t.Kind == TileKind.Tower).OrderBy(t => t.Z).ToArray();
            Assert.That(towers.Length, Is.EqualTo(5));
            int fall = 159;
            foreach (var tile in towers)
            {
                Assert.That(new KineticMotion(tile.MotionKind, tile.Rotation, fall - 1).Solid, Is.True);
                Assert.That(new KineticMotion(tile.MotionKind, tile.Rotation, fall).Solid, Is.False);
                fall += KineticMotion.TowerPeriod / 4;
            }
        }
    }
}
