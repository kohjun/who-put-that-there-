using System;
using System.IO;
using System.Numerics;
using NUnit.Framework;

namespace WhoPutThatThere.Tests
{
    public sealed class CourseCodecTests
    {
        private static PlacedDevice Portal() => new PlacedDevice
        {
            Kind = DeviceKind.TeleportPortal, Rotation = 3, Owner = 15, Round = 5,
            Position = new Vector3(-4.5f, .125f, 64.5f), Exit = new Vector3(2, 3, 101)
        };

        [Test]
        public void CourseRoundTripKeepsGeometryAndBothGatesButNotScoringClaims()
        {
            var course = CourseLayout.Template();
            course.Name = "2단 구름 다리!";
            course.Devices.Add(Portal());
            var bytes = CourseCodec.Encode(course);
            var result = CourseCodec.Decode(bytes);
            Assert.That(result.IsCustom, Is.True);
            Assert.That(result.Name, Is.EqualTo(course.Name));
            Assert.That(result.Tiles, Is.EqualTo(course.Tiles));
            var device = result.Devices[0];
            Assert.That(device.Owner, Is.EqualTo(-1));
            Assert.That(device.Round, Is.Zero);
            Assert.That(device.Position, Is.EqualTo(Portal().Position));
            Assert.That(device.Exit, Is.EqualTo(Portal().Exit));
            Assert.That(device.Rotation, Is.EqualTo(3));
            Assert.That(CourseCodec.Encode(result), Is.EqualTo(bytes));
        }

        [Test]
        public void SizeAllowsFullTerrainAndDeviceListsInSingleFrame()
        {
            var course = CourseLayout.Empty();
            course.Name = new string('가', CourseLayout.MaxNameLength);
            for (int i = 2; i < CourseLayout.MaxTiles; i++)
                course.Tiles.Add(CourseTile.At(TileKind.Step, -20 + 4 * (i % 9), 10 + 4 * (i / 9)));
            // 이 검사는 입출구 두 곳을 매번 기록하는 최악의 크기만 계산한다. 실제 배치는 방에서 재검사한다.
            for (int i = 0; i < CourseCodec.MaxDevices; ++i) course.Devices.Add(Portal());
            var bytes = CourseCodec.Encode(course);
            Assert.That(bytes.Length, Is.LessThanOrEqualTo(CourseCodec.MaxBytes));
            Assert.That(bytes.Length + 1, Is.LessThanOrEqualTo(4096));
            Assert.That(1 + DeviceSpec.Count * 14 * sizeof(float), Is.LessThanOrEqualTo(4096));
            Assert.That(CourseCodec.Decode(bytes).Devices.Count, Is.EqualTo(CourseCodec.MaxDevices));
            course.Devices.Add(Portal());
            Assert.Throws<InvalidDataException>(() => CourseCodec.Encode(course));
        }

        [Test]
        public void UnsupportedMalformedAndTruncatedCoursesUseOneFailurePath()
        {
            var map = CourseLayout.Empty();
            map.Name = "A";
            map.Devices.Add(Portal());
            var data = CourseCodec.Encode(map);
            Assert.Throws<InvalidDataException>(() => CourseCodec.Decode(null));
            Assert.Throws<InvalidDataException>(() => CourseCodec.Decode(new byte[CourseCodec.MaxBytes + 1]));
            for (int length = 0; length < data.Length; ++length)
            {
                var prefix = new byte[length];
                Array.Copy(data, prefix, length);
                Assert.Throws<InvalidDataException>(() => CourseCodec.Decode(prefix));
            }
            // 서명, 버전, 플래그, 이름 길이·UTF8, 타일 수·종류, 장치 수·종류·방향·위치를 차례로 오염시킨다.
            foreach (int pos in new[] { 0, 4, 5, 6, 7, 8, 9, 19, 20, 21, 23 })
            {
                var invalid = (byte[])data.Clone();
                invalid[pos] = 255;
                Assert.Throws<InvalidDataException>(() => CourseCodec.Decode(invalid), $"위치 {pos}");
            }
            Array.Resize(ref data, data.Length + 1);
            Assert.Throws<InvalidDataException>(() => CourseCodec.Decode(data));
        }

        [Test]
        public void InvalidInputCannotBeRoundedOrWrappedIntoLegalCoordinates()
        {
            foreach (float x in new[] { .1f, 300f, float.PositiveInfinity, float.NaN })
            {
                var map = new CourseLayout();
                var portal = Portal();
                portal.Position.X = x;
                map.Devices.Add(portal);
                Assert.Throws<InvalidDataException>(() => CourseCodec.Encode(map));
            }
        }
    }
}
