using System.Numerics;
using NUnit.Framework;

namespace WhoPutThatThere.Tests
{
    public sealed class SawContactTests
    {
        private static readonly PlacedDevice Saw = new PlacedDevice { Kind = DeviceKind.Saw };
        private static readonly DeviceSpec Spec = DeviceSpec.Default(DeviceKind.Saw);

        [TestCase(0)]
        [TestCase(12)]
        public void CrossingABladeEdgeBetweenCellsHonoursCooldown(int distantDevices)
        {
            using var room = new RoomSession();
            var map = CourseLayout.Empty();
            var center = new Vector3(-16, 0, -16);
            map.Tiles.Add(CourseTile.At(TileKind.Deck, -16, -16));
            map.Devices.Add(new PlacedDevice { Kind = DeviceKind.Saw, Position = center });
            for (int i = 0; i < distantDevices; ++i)
            {
                map.Tiles.Add(CourseTile.At(TileKind.Deck, 64, 12 * i));
                map.Devices.Add(new PlacedDevice { Kind = DeviceKind.IceFloor, Position = new Vector3(64, 0, 12 * i) });
            }
            Assert.That(room.StartLab(map, out var reason), Is.True, reason);
            room.SetLabPlaying(true);
            var sim = new DeviceSimulation(room);
            // 6m/s로 한 틱 동안 0.2m 이동한다. 양 끝은 반경 밖이고 중간에 톱날 끝을 스친다.
            var start = new RunnerPose { Position = center + new Vector3(-.1f, 0, 1.248f), Grounded = true };
            var end = new RunnerPose { Position = center + new Vector3(.1f, 0, 1.248f), Grounded = true };
            var pose = end;
            Assert.That(sim.Resolve(1, 0, start, ref pose, out _), Is.True);
            Assert.That(pose.Planar.X, Is.Positive);
            Assert.That(pose.Planar.Z, Is.Positive);
            Assert.That(room.Players[0].LastDevice, Is.Zero);
            int cooldown = DeviceEffects.Ticks(Spec.Cooldown);
            pose = end;
            Assert.That(sim.Resolve(cooldown, 0, start, ref pose, out _), Is.False);
            Assert.That(sim.LastActivationTick, Is.EqualTo(1));
            Assert.That(sim.Resolve(cooldown + 1, 0, start, ref pose, out _), Is.True);
        }

        [TestCase(290)]
        [TestCase(-290)]
        public void FastPassUsesTangentAtFirstContactForBothDirections(int angularSpeed)
        {
            var spec = Spec;
            spec.AngularSpeed = angularSpeed;
            var start = new RunnerPose { Position = Vector3.UnitX * -4 };
            var end = new RunnerPose { Position = Vector3.UnitX * 4 };
            Assert.That(FactoryHazards.TryStrike(Saw, spec, 1, start, ref end, out float time), Is.True);
            Assert.That(time, Is.EqualTo((4f - 1.25f) / 8).Within(.00001f));
            Assert.That(end.Planar, Is.EqualTo(Vector3.UnitZ * (angularSpeed > 0 ? spec.Force : -spec.Force)));
            Assert.That(end.Vertical, Is.EqualTo(spec.Lift));
        }

        [TestCase(1.25f, .42f, true)]
        [TestCase(1.25f, -.15f, true)]
        [TestCase(1.251f, 0f, false)]
        [TestCase(0f, .421f, false)]
        [TestCase(0f, -.151f, false)]
        public void RimAndHeightLimitsAreInclusive(float z, float y, bool expected)
        {
            var start = new RunnerPose { Position = new Vector3(-1.5f, y, z) };
            var end = new RunnerPose { Position = new Vector3(1.5f, y, z) };
            Assert.That(FactoryHazards.TryStrike(Saw, Spec, 1, start, ref end, out float time), Is.EqualTo(expected));
            if (!expected) return;
            Assert.That(time, Is.EqualTo(.5f).Within(.00001f));
            Assert.That(end.Planar, Is.EqualTo(Vector3.UnitX * Spec.Force));
        }

        [Test]
        public void RadialAndVerticalIntervalsMustOverlap()
        {
            var start = new RunnerPose { Position = Vector3.UnitX * -4 };
            var end = new RunnerPose { Position = new Vector3(4, 2, 0) };
            Assert.That(FactoryHazards.TryStrike(Saw, Spec, 1, start, ref end, out _), Is.False);
            start.Position = Vector3.UnitY;
            end.Position = -Vector3.UnitY;
            Assert.That(FactoryHazards.TryStrike(Saw, Spec, 1, start, ref end, out float time), Is.True);
            Assert.That(time, Is.EqualTo(.29f).Within(.00001f));
            Assert.That(end.Planar, Is.EqualTo(Vector3.UnitX * Spec.Force), "중심에서는 설치 방향을 기준으로 회전");
        }

        [Test]
        public void ExpiredCooldownDoesNotHitSomeoneAlreadyLeaving()
        {
            var start = new RunnerPose { Position = Vector3.UnitZ };
            var end = new RunnerPose { Position = Vector3.UnitZ * 2 };
            Assert.That(FactoryHazards.TryStrike(Saw, Spec, 1, start, ref end, out _), Is.False);
            end.Position = Vector3.UnitX;
            Assert.That(FactoryHazards.TryStrike(Saw, Spec, 1, start, ref end, out _), Is.True);
            Assert.That(end.Planar, Is.EqualTo(-Vector3.UnitZ * Spec.Force));
        }
    }
}
