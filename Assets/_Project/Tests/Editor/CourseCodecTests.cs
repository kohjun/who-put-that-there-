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
        public void AChangedDimensionOrBendOrRiseRequiresVersionNine()
        {
            var map = CourseLayout.Empty();
            var ramp = CourseTile.At(TileKind.Spiral, 0, 40);
            map.Tiles.Add(ramp);
            var basic = CourseCodec.Encode(map);
            Assert.AreEqual(8, basic[4]);
            foreach (var tile in new[] {
                ramp.Shaped(20, 20, 5, 6),
                ramp.Shaped(16, 16, 4, 6),
                ramp.Shaped(16, 16, 5, 7)
            })
            {
                map.Tiles[2] = tile;
                var data = CourseCodec.Encode(map);
                Assert.AreEqual(9, data[4]);
                Assert.AreEqual(basic.Length + 1, data.Length);
                Assert.AreEqual(tile, CourseCodec.Decode(data).Tiles[2]);
                Assert.IsFalse(CourseWorkshop.TryReadCode("WPTT8-" + Convert.ToBase64String(data), out _));
            }
            map.Tiles[2] = ramp.Shaped(16, 16, 5, 6);
            Assert.AreEqual(basic, CourseCodec.Encode(map));
        }

        [Test]
        public void RejectsTunedBytesInAnOldSlotAndInvalidOrRedundantShapeSettings()
        {
            var map = CourseLayout.Empty();
            map.Tiles.Add(CourseTile.At(TileKind.RoundIsland, 0, 40));
            var basic = CourseCodec.Encode(map);
            // 형식 8의 곡면은 고정 크기였다. 조각 끝의 크기 바이트만 고쳐도 읽지 않는다.
            basic[basic.Length - 2] = 0x66;
            Assert.Throws<InvalidDataException>(() => CourseCodec.Decode(basic));
            map.Tiles[2] = map.Tiles[2].Shaped(8, 8, 5, 0);
            var edited = CourseCodec.Encode(map);
            foreach (byte invalid in new byte[] { 0, 255 })
            {
                edited[edited.Length - 2] = invalid;
                Assert.Throws<InvalidDataException>(() => CourseCodec.Decode(edited));
                Assert.IsFalse(CourseWorkshop.TryReadCode("WPTT9-" + Convert.ToBase64String(edited), out _));
            }
            Array.Resize(ref edited, edited.Length - 2);
            Assert.Throws<InvalidDataException>(() => CourseCodec.Decode(edited));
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
