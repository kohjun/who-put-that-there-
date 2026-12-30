using System;
using System.Numerics;
using NUnit.Framework;

namespace WhoPutThatThere.Tests
{
    public sealed class MapTrapRulesTests
    {
        private static CourseLayout Arena(TileKind kind, int rotation = 0)
        {
            var map = CourseLayout.Empty();
            map.Tiles.Add(CourseTile.At(TileKind.Plaza, 0, 30));
            map.Tiles.Add(CourseTile.At(kind, 0, 30, 0, rotation));
            return map;
        }

        private static int First(TileKind kind)
        {
            for (int i = 1; i <= 90; i++)
                if (MapTrapRules.Active(kind, i)) return i;
            throw new InvalidOperationException(kind.ToString());
        }

        [TestCase(TileKind.Taffy)]
        [TestCase(TileKind.ClockLock)]
        [TestCase(TileKind.Bubble)]
        [TestCase(TileKind.Neon)]
        [TestCase(TileKind.Jet)]
        [TestCase(TileKind.Magnet)]
        [TestCase(TileKind.Downdraft)]
        [TestCase(TileKind.Geyser)]
        [TestCase(TileKind.Popcorn)]
        [TestCase(TileKind.Vortex)]
        [TestCase(TileKind.Switch)]
        [TestCase(TileKind.Wreck)]
        public void HazardFiresOnlyDuringItsWindowAndAppliesItsOwnResponse(TileKind kind)
        {
            var map = Arena(kind);
            using var room = new RoomSession();
            Assert.That(room.StartLab(map, out var why), Is.True, why);
            room.SetLabPlaying(true);
            var sim = new DeviceSimulation(room);
            int tick = First(kind);
            var body = new RunnerPose { Position = new Vector3(.5f, kind == TileKind.Downdraft ? 1 : 0, 30),
                Grounded = kind != TileKind.Downdraft, Planar = Vector3.UnitX };
            Assert.That(MapTrapRules.Warning(kind, tick - 1), Is.True);
            Assert.That(sim.Resolve(tick - 1, 0, body, ref body, out _), Is.False);
            Assert.That(sim.Resolve(tick, 0, body, ref body, out var warp), Is.True);
            Assert.That(warp, Is.False);
            Assert.That(body.Trap, Is.EqualTo(kind));
            Assert.That(body.TrapTicks, Is.EqualTo(MapTrapRules.Duration(kind)));
            Assert.That(sim.LastActivationTick, Is.EqualTo(tick));
            Assert.That(room.Players[0].LastDevice, Is.EqualTo(-1));
            Assert.That(room.Players[0].HitPoints, Is.Zero);

            int pops = 0;
            var wind = MapTrapRules.Advance(map, ref body, false, out bool locked);
            switch (kind)
            {
                case TileKind.ClockLock: case TileKind.Taffy:
                    Assert.That(locked && body.Planar == Vector3.Zero, Is.True); break;
                case TileKind.Bubble:
                    Assert.That(locked && body.Vertical > 0 && !body.Grounded, Is.True); break;
                case TileKind.Neon:
                    Assert.That(wind.X, Is.Positive); break;
                case TileKind.Jet: case TileKind.Switch:
                    Assert.That(wind.Z, Is.Positive); break;
                case TileKind.Magnet:
                    Assert.That(wind.X, Is.Negative); break;
                case TileKind.Downdraft:
                    Assert.That(body.Vertical, Is.LessThan(-10f)); break;
                case TileKind.Geyser:
                    Assert.That(body.Vertical > 10 && body.Planar.Z > 0, Is.True); break;
                case TileKind.Popcorn:
                    Assert.That(body.Vertical, Is.Positive); pops++; break;
                case TileKind.Vortex:
                    Assert.That(Math.Abs(wind.Z), Is.GreaterThan(5)); break;
                case TileKind.Wreck:
                    Assert.That(body.Stun > 0 && body.Planar.Z > 8, Is.True); break;
            }

            for (int i = 1; i < MapTrapRules.Duration(kind); i++)
            {
                body.Vertical = 0;
                wind = MapTrapRules.Advance(map, ref body, false, out _);
                if (body.Vertical > 0) pops++;
                if (kind == TileKind.Neon && i == 8) Assert.That(wind.X, Is.Negative);
            }
            if (kind == TileKind.Popcorn) Assert.That(pops, Is.EqualTo(3));
            if (kind == TileKind.Taffy) Assert.That(body.Planar.Z, Is.Positive);
            Assert.That(body.TrapTicks, Is.Zero);
            Assert.That(body.TrapCooldown, Is.EqualTo(MapTrapRules.Immunity));
            Assert.That(sim.Resolve(tick, 0, body, ref body, out _), Is.False);
        }

        [Test]
        public void BubbleSegmentCrossingIsSweptAndCannotCatchAnotherStorey()
        {
            var map = Arena(TileKind.Bubble);
            var ids = new[] { 3 };
            bool Hit(float y, float z)
            {
                var start = new RunnerPose { Position = new Vector3(-4, y, z) };
                var end = new RunnerPose { Position = new Vector3(4, y, z) };
                return MapTrapRules.Catch(map, ids, First(TileKind.Bubble), start, ref end);
            }
            Assert.That(Hit(0, 30), Is.True);
            Assert.That(Hit(1.3f, 30), Is.False);
            Assert.That(Hit(-5, 30), Is.False);
            Assert.That(Hit(0, 32), Is.False);
            var high = new RunnerPose { Position = new Vector3(-6, 3, 30) };
            var low = new RunnerPose { Position = new Vector3(6, -4, 30) };
            Assert.That(MapTrapRules.Catch(map, ids, First(TileKind.Bubble), high, ref low), Is.True);
        }

        [Test]
        public void EachRunnerCanEscapeIndependentlyAndRespawnProtectionWins()
        {
            var map = Arena(TileKind.Bubble);
            using var room = new RoomSession();
            Assert.That(room.StartLab(map, out var reason), Is.True, reason);
            room.SetLabPlaying(true);
            room.Players[1] = new RoomPlayer();
            var a = new RunnerPose { Position = new Vector3(0, 0, 30) };
            var b = a;
            var sim = new DeviceSimulation(room);
            int tick = First(TileKind.Bubble);
            room.Players[0].ProtectedUntil = tick;
            Assert.That(sim.Resolve(tick, 0, a, ref a, out _), Is.False);
            Assert.That(sim.Resolve(tick + 1, 0, a, ref a, out _), Is.True);
            Assert.That(sim.Resolve(tick + 1, 1, b, ref b, out _), Is.True);
            for (int i = 0; i < 12; i++)
            {
                MapTrapRules.Advance(map, ref a, i % 3 == 0, out _);
                MapTrapRules.Advance(map, ref b, false, out _);
            }
            Assert.That(a.TrapTicks, Is.Zero);
            Assert.That(b.TrapTicks, Is.EqualTo(33));
            for (int i = 0; i < MapTrapRules.Immunity; ++i)
                MapTrapRules.Advance(map, ref a, false, out _);
            Assert.That(a.TrapCooldown, Is.Zero);
        }

        [Test]
        public void FloorIsSafeBelowDraftAndRotationRedirectsTheSwitch()
        {
            var ids = new[] { 3 };
            var body = new RunnerPose { Position = new Vector3(0, 0, 30), Grounded = true };
            Assert.That(MapTrapRules.Catch(Arena(TileKind.Downdraft), ids, 28, body, ref body), Is.False);
            var map = Arena(TileKind.Switch, 3);
            Assert.That(MapTrapRules.Catch(map, ids, 28, body, ref body), Is.True);
            Assert.That(MapTrapRules.Advance(map, ref body, false, out _).X, Is.Negative);
        }
    }
}
