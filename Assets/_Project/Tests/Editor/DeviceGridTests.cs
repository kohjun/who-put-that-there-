using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;

namespace WhoPutThatThere.Tests
{
    public sealed class DeviceGridTests
    {
        private static readonly Vector3 Origin = new Vector3(-16, 16, -16);

        private static RoomSession Lab(DeviceKind kind, int rotation = 0, bool packed = true)
        {
            var definitions = new DeviceSpec[DeviceSpec.Count];
            for (int i = 0; i < definitions.Length; ++i) definitions[i] = DeviceSpec.Default((DeviceKind)i);
            definitions[(int)DeviceKind.Cannon].Travel = 24;
            definitions[(int)DeviceKind.Laser].Travel = 24;
            definitions[(int)DeviceKind.Fan].Travel = 12;
            definitions[(int)DeviceKind.Mine].ArmLength = 6;
            // 사용하지 않는 사양이 격자 크기를 키우지 않아야 한다.
            definitions[(int)DeviceKind.IceFloor].Travel = float.MaxValue;
            definitions[(int)DeviceKind.IceFloor].ArmLength = float.MaxValue;
            var room = new RoomSession();
            room.ConfigureBuild(new BuildField(), definitions);
            var map = CourseLayout.Empty();
            map.Tiles.Add(CourseTile.At(TileKind.Plaza, -16, -16, 16).Sized(16, 16));
            map.Devices.Add(new PlacedDevice
            {
                Kind = kind, Rotation = rotation, Position = Origin, Exit = Origin + Vector3.UnitZ * 5
            });
            if (packed)
            {
                // 수직으로 포개진 다른 층과 멀리 있는 장치도 실제 배치 검사를 거친다.
                for (int i = 0; i < 16; ++i)
                {
                    int x = i == 0 ? -16 : 64, z = i == 0 ? -16 : 12 * i - 200;
                    map.Tiles.Add(CourseTile.At(TileKind.Deck, x, z, 96));
                    map.Devices.Add(new PlacedDevice { Kind = DeviceKind.IceFloor, Position = new Vector3(x, 96, z) });
                }
            }
            Assert.That(room.StartLab(map, out string reason), Is.True, reason);
            room.SetLabPlaying(true);
            return room;
        }

        [Test]
        public void SeparatesStackedFloorsAndFallsBackForLargeCorrections()
        {
            using var room = Lab(DeviceKind.IceFloor);
            var grid = new DeviceGrid(room, Comparer<int>.Default);
            CollectionAssert.AreEqual(new[] { 0 }, grid.At(Origin).Contacts);
            CollectionAssert.AreEqual(new[] { 1 }, grid.At(new Vector3(-16, 96, -16)).Contacts);
            Assert.That(grid.At(new Vector3(160, 0, 160)).Contacts.Count, Is.Zero);
            var corner = Origin - new Vector3(2, 2, 2);
            CollectionAssert.AreEqual(new[] { 0 }, grid.Sweep(corner, Origin).Contacts);
            Assert.That(grid.Sweep(corner - Vector3.UnitX * .01f, Origin).Contacts.Count, Is.EqualTo(room.Devices.Count));
        }

        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void LongRangeShotsBeamsAndWindKeepTheirDirectionAcrossCells(int rotation)
        {
            var forward = DeviceEffects.Forward(rotation);
            using var cannon = Lab(DeviceKind.Cannon, rotation);
            using var laser = Lab(DeviceKind.Laser, rotation);
            using var fan = Lab(DeviceKind.Fan, rotation);
            var airborne = new RunnerPose { Position = Origin + forward * 23.9f + Vector3.UnitY * .2f };
            var shot = airborne;
            var beam = airborne;
            Assert.That(new DeviceSimulation(cannon).Resolve(58, 0, airborne, ref shot, out _), Is.True);
            Assert.That(Vector3.Dot(shot.Planar, forward), Is.GreaterThan(0));
            Assert.That(new DeviceSimulation(laser).Resolve(1, 0, airborne, ref beam, out _), Is.True);
            Assert.That(Vector3.Dot(beam.Planar, forward), Is.Zero);
            airborne.Position = Origin + forward * 12 + Vector3.UnitY;
            var wind = new DeviceSimulation(fan).EnvironmentVelocity(airborne, out _, out _);
            Assert.That(wind, Is.EqualTo(forward * fan.Spec(DeviceKind.Fan).Speed));
        }

        [Test]
        public void MineKeepsBothArmAndBlastAcrossCellBoundary()
        {
            using var room = Lab(DeviceKind.Mine);
            var sim = new DeviceSimulation(room);
            var start = new RunnerPose { Position = Origin - Vector3.UnitX * 2, Grounded = true };
            var end = new RunnerPose { Position = Origin, Grounded = true };
            Assert.That(sim.Resolve(1, 0, start, ref end, out _), Is.False);
            Assert.That(room.TriggerTicks[0], Is.EqualTo(1));
            end.Position -= Vector3.UnitX * 5.9f;
            Assert.That(sim.Resolve(7, 0, ref end, out _), Is.True);
            Assert.That(end.Planar.X, Is.LessThan(0));
        }

        [Test]
        public void FastPortalCrossingAndCooldownMatchSmallRoom()
        {
            using var small = Lab(DeviceKind.TeleportPortal, packed: false);
            using var large = Lab(DeviceKind.TeleportPortal);
            var original = new DeviceSimulation(small);
            var indexed = new DeviceSimulation(large);
            var start = new RunnerPose { Position = Origin - Vector3.UnitX * 52 + Vector3.UnitY };
            for (int tick = 1; tick <= 31; tick++)
            {
                var a = new RunnerPose { Position = Origin + Vector3.UnitX * 15 + Vector3.UnitY };
                var b = a;
                bool fired = original.Resolve(tick, 0, start, ref a, out bool warped);
                Assert.That(indexed.Resolve(tick, 0, start, ref b, out bool other), Is.EqualTo(fired));
                Assert.That(fired && warped && other, Is.EqualTo(tick == 1 || tick == 31));
                Assert.That(b, Is.EqualTo(a));
                Assert.That(indexed.LastActivationTick, Is.EqualTo(original.LastActivationTick));
            }
        }
    }
}
