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
        public void ElevatedShuttleReachesBothEdgesOfTheSideStations()
        {
            var map = CourseCodec.Decode(CourseCodec.Encode(KineticCourses.Create(0)));
            var train = map.Tiles.Single(t => t.Kind == TileKind.Train);
            Assert.That(train.Height, Is.EqualTo(6));
            var boarding = map.Tiles.Single(t => t.X == train.X && t.Z == 44);
            var exit = map.Tiles.Single(t => t.X == -2 && t.Z == 99);
            float Center(int tick) => train.Z + new KineticMotion(train.MotionKind, train.Rotation, tick).Travel;
            Assert.That(Center(0) - 9, Is.EqualTo(boarding.Z + boarding.Depth / 2));
            Assert.That(Center(KineticMotion.TrainPeriod / 2) + 9, Is.EqualTo(exit.Z - exit.Depth / 2));
            Assert.That(exit.Height, Is.EqualTo(train.Height));
            Assert.That(boarding.Height, Is.EqualTo(train.Height));
        }

        [TestCase(120)]
        [TestCase(360)]
        public void OpposedBridgeEndsMeetWithTheSameTangent(int tick)
        {
            var map = CourseCodec.Decode(CourseCodec.Encode(KineticCourses.Create(1)));
            var pair = map.Tiles.Where(t => t.Kind == TileKind.Rotor && t.Height == 6).OrderBy(t => t.X).ToArray();
            Assert.That(pair.Length, Is.EqualTo(2));
            float Angle(CourseTile t, int frame) =>
                (90 * t.Rotation + new KineticMotion(t.MotionKind, t.Rotation, frame).Yaw) * (MathF.PI / 180);
            float Distance(CourseTile t) => 15 * MathF.Abs(MathF.Sin(Angle(t, tick)));
            float Drift(CourseTile t) => MathF.Sign(MathF.Sin(Angle(t, tick))) *
                (MathF.Cos(Angle(t, tick + 1)) - MathF.Cos(Angle(t, tick - 1)));
            Assert.That(pair[1].X - pair[0].X - Distance(pair[0]) - Distance(pair[1]), Is.EqualTo(2f).Within(.001f));
            Assert.That(pair[0].Z, Is.EqualTo(pair[1].Z));
            // 오른쪽 다리는 -X 쪽 끝을 사용하므로 방금 계산한 접선의 부호를 뒤집는다.
            Assert.That(Drift(pair[0]), Is.EqualTo(-Drift(pair[1])).Within(.0001f));
        }

        [Test]
        public void RooftopWalkKeepsTheTwoDifferentCyclesAfterSharing()
        {
            var map = CourseCodec.Decode(CourseCodec.Encode(KineticCourses.Create(2)));
            using var room = new RoomSession();
            Assert.That(room.StartLab(map, out string why), Is.True, why);
            DeviceEffects Bridge(DeviceKind kind)
            {
                var p = room.Devices.Single(d => d.Kind == kind);
                Assert.That(p.Owner, Is.EqualTo(-1));
                Assert.That(p.Position.Y, Is.EqualTo(6f));
                Assert.That(p.Position.X, Is.EqualTo(-28f));
                return new DeviceEffects(p, DeviceSpec.Default(kind));
            }
            var moving = Bridge(DeviceKind.MovingPlatform);
            var blink = Bridge(DeviceKind.BlinkPlatform);
            Assert.That(moving.At(36).Position.Z, Is.EqualTo(14f));
            Assert.That(moving.At(72).Position, Is.EqualTo(moving.At(0).Position));
            Assert.That(blink.At(71).Shaking, Is.True);
            Assert.That(blink.At(72).Solid, Is.False);
            Assert.That(blink.At(102).Solid, Is.True);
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
