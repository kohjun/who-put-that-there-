using System.Numerics;
using NUnit.Framework;

namespace WhoPutThatThere.Tests
{
    public sealed class TrapReactionTests
    {
        private static CourseLayout Arena(TileKind kind, out RunnerPose pose, int rotation = 0)
        {
            var map = CourseLayout.Empty();
            map.Tiles.Add(CourseTile.At(TileKind.Plaza, 0, 30));
            map.Tiles.Add(CourseTile.At(kind, 0, 30, 0, rotation));
            pose = new RunnerPose
            {
                TrapIndex = 3, Trap = kind, TrapTicks = MapTrapRules.Duration(kind),
                Position = new Vector3(.5f, .3f, 30), Planar = new Vector3(3, 0, 5), Vertical = 1.5f,
                Buffer = .1f, Dive = .12f, Recovery = .2f, Coyote = .06f
            };
            return map;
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
        public void BothReactionsUseTheMotorAndRespectEachTrap(TileKind kind)
        {
            var map = Arena(kind, out var start);
            var saved = start;
            var shoved = start;
            saved.Stun = .32f;
            MapTrapRules.React(map, ref saved, Vector3.UnitX, false);
            MapTrapRules.React(map, ref shoved, Vector3.UnitX, true);
            Assert.That(saved.Stun, Is.Zero);
            Assert.That(saved.TrapTicks, Is.Zero);
            Assert.That(saved.TrapCooldown, Is.EqualTo(MapTrapRules.Immunity));
            Assert.That(shoved.TrapPushed, Is.EqualTo(kind == TileKind.Bubble));
            Assert.That(shoved.TrapCooldown, Is.EqualTo(kind == TileKind.Bubble ? 0 : MapTrapRules.Immunity));
            Assert.That(shoved.TrapTicks, Is.EqualTo(kind == TileKind.Bubble ? start.TrapTicks : 0));

            foreach (var body in new[] { saved, shoved })
            {
                Assert.That(body.Position, Is.EqualTo(start.Position));
                Assert.That(body.Velocity, Is.EqualTo(body.Planar + body.Vertical * Vector3.UnitY));
                Assert.That(body.Planar.Y, Is.Zero);
                Assert.That(body.Buffer + body.Coyote + body.Dive + body.Recovery, Is.Zero);
            }
            switch (kind)
            {
                case TileKind.Taffy:
                    Assert.That(saved.Planar.X < 0 && shoved.Planar.X > 0 && shoved.Vertical > saved.Vertical, Is.True);
                    break;
                case TileKind.ClockLock:
                    Assert.That(shoved.Velocity, Is.EqualTo(Vector3.Zero));
                    Assert.That(shoved.Stun, Is.GreaterThan(start.TrapTicks / (float)RoomSession.TickRate));
                    break;
                case TileKind.Bubble:
                    Assert.That(saved.Planar.X < 0 && saved.Vertical == 0 && shoved.Vertical > 0, Is.True);
                    break;
                case TileKind.Neon:
                    Assert.That(saved.Planar, Is.EqualTo(Vector3.UnitZ * 5));
                    Assert.That(shoved.Planar.X > 0 && shoved.Stun > 0, Is.True);
                    break;
                case TileKind.Jet:
                    Assert.That(saved.Planar.Z < 0 && shoved.Planar.Z > 0 && shoved.Vertical > 0, Is.True);
                    break;
                case TileKind.Magnet:
                    Assert.That(saved.Planar.X < 0 && shoved.Planar.X > 0 && shoved.Vertical < saved.Vertical, Is.True);
                    break;
                case TileKind.Downdraft:
                    Assert.That(saved.Vertical > 0 && shoved.Vertical < -12f && shoved.Stun > 0, Is.True);
                    break;
                case TileKind.Geyser:
                    Assert.That(saved.Vertical == 0 && shoved.Vertical > 13f, Is.True);
                    break;
                case TileKind.Popcorn:
                    Assert.That(saved.Vertical < 0 && shoved.Vertical > 5.4f && shoved.Planar.X > 0, Is.True);
                    break;
                case TileKind.Vortex:
                    Assert.That(saved.Planar.X > 0 && shoved.Planar.Z > 0, Is.True);
                    Assert.That(Vector3.Dot(saved.Planar, shoved.Planar), Is.Zero);
                    break;
                case TileKind.Switch:
                    Assert.That(saved.Planar.Z < 0 && shoved.Planar.Z > 0 && shoved.Vertical == 0, Is.True);
                    break;
                case TileKind.Wreck:
                    Assert.That(saved.Vertical == 0 && shoved.Stun > .32f && shoved.Planar.Z > 12, Is.True);
                    break;
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void BubblePushHasNoTimerResetAndNoMomentumAfterEscape(bool jump)
        {
            var map = Arena(TileKind.Bubble, out var body);
            body.TrapTicks = 25;
            MapTrapRules.React(map, ref body, Vector3.UnitX, true);
            MapTrapRules.React(map, ref body, -Vector3.UnitX, true);
            Assert.That(body.TrapTicks, Is.EqualTo(25));
            int tick = 0;
            while (body.TrapTicks > 0 && ++tick <= 25)
            {
                body.Planar *= .97f; // 모터의 공중 제동 후에도 방향과 추진력을 유지한다.
                var drift = MapTrapRules.Advance(map, ref body, jump && tick % 2 != 0, out bool locked);
                Assert.That(locked, Is.True);
                Assert.That(body.Planar + drift, Is.EqualTo(Vector3.UnitX * 14f));
            }
            Assert.That(tick, Is.EqualTo(jump ? 5 : 25));
            Assert.That(body.TrapTicks, Is.Zero);
            Assert.That(body.TrapPushed, Is.False);
            Assert.That(body.Planar, Is.EqualTo(Vector3.Zero));
            Assert.That(body.TrapCooldown, Is.EqualTo(MapTrapRules.Immunity));
        }

        [Test]
        public void RescuingAPushedBubbleOrApplyingAnExternalStrikeEndsDrift()
        {
            var map = Arena(TileKind.Bubble, out var body);
            MapTrapRules.React(map, ref body, Vector3.UnitZ, true);
            var rescued = body;
            MapTrapRules.React(map, ref rescued, Vector3.UnitX, false);
            Assert.That(rescued.TrapPushed, Is.False);
            Assert.That(rescued.TrapTicks, Is.Zero);
            Assert.That(rescued.Planar.X < 0 && rescued.Planar.Z == 0, Is.True);
            body.Planar = -Vector3.UnitZ * 9f;
            MapTrapRules.Release(ref body);
            Assert.That(body.TrapPushed, Is.False);
            Assert.That(body.Planar.Z, Is.EqualTo(-9f));
        }

        [Test]
        public void RotatedSwitchAndCenteredVortexHaveDeterministicExitDirections()
        {
            var map = Arena(TileKind.Switch, out var body, 3);
            MapTrapRules.React(map, ref body, Vector3.UnitZ, true);
            Assert.That(body.Planar.X < 0 && body.Planar.Z == 0, Is.True);
            map = Arena(TileKind.Vortex, out body);
            body.Position = new Vector3(0, 0, 30);
            MapTrapRules.React(map, ref body, Vector3.UnitX, true);
            Assert.That(body.Planar.Z < 0 && body.Planar.X == 0, Is.True);
        }
    }
}
