using NUnit.Framework;

namespace WhoPutThatThere.Tests
{
    public sealed class LandmarkRuleTests
    {
        [Test]
        public void RenamedCoursesKeepTheirPowersThroughLabAndWireFormat()
        {
            Assert.AreEqual(LandmarkPower.Wings, LandmarkRule.For(null));
            Assert.AreEqual(LandmarkPower.None, LandmarkRule.For(CourseLayout.Empty()));
            for (int i = 1; i <= 12; ++i)
            {
                var map = i <= 6 ? OfficialCourses.Create((CourseTheme)i) :
                    i <= 9 ? ChallengeCourses.Create(i - 7) : KineticCourses.Create(i - 10);
                map.Name = "사본";
                using var lab = new RoomSession();
                Assert.IsTrue(lab.StartLab(CourseCodec.Decode(CourseCodec.Encode(map)), out var reason), reason);
                Assert.AreEqual((LandmarkPower)(i + 1), lab.Power, "코스 " + i);
            }
        }

        [Test]
        public void CustomCourseRequiresTheRightMachineAndUsesGateKinds()
        {
            var map = KineticCourses.Create(1);
            map.Theme = CourseTheme.Clockwork;
            // 환승역 상층에는 회전교가 따로 있다. 마지막 회전교를 지울 때만 기본 능력으로 바뀐다.
            Assert.AreEqual(LandmarkPower.Brake, LandmarkRule.For(map));
            map.Tiles.RemoveAll(tile => tile.IsKinetic && tile.Kind != TileKind.Train);
            Assert.AreEqual(LandmarkPower.Pause, LandmarkRule.For(map));
            map.Theme = CourseTheme.Midnight;
            Assert.AreEqual(LandmarkPower.Comet, LandmarkRule.For(map));
            map = KineticCourses.Create(0);
            map.Tiles.RemoveAll(tile => tile.IsKinetic && tile.Kind != TileKind.Rotor);
            map.Theme = CourseTheme.Express;
            Assert.AreEqual(LandmarkPower.Chute, LandmarkRule.For(map));
            map = ChallengeCourses.Create(0);
            map.Tiles.Reverse();
            Assert.AreEqual(LandmarkPower.Moon, LandmarkRule.For(map));
        }

        [Test]
        public void PassengersOutsideTheStartAreaOnlySeeActiveMachineNotices()
        {
            foreach (var power in new[] { LandmarkPower.Brake, LandmarkPower.Depart, LandmarkPower.Brace })
            {
                Assert.IsTrue(LandmarkRule.ShowNotice(power, 5, 5, false));
                Assert.IsFalse(LandmarkRule.ShowNotice(power, 5, 5 + CheerClock.Duration, false));
            }
            Assert.IsFalse(LandmarkRule.ShowNotice(LandmarkPower.Bubble, 5, 12, false));
            Assert.IsTrue(LandmarkRule.ShowNotice(LandmarkPower.Bubble, 5, 12, true));
        }

        [TestCase(KineticKind.Train, .78f, KineticMotion.TrainPeriod)]
        [TestCase(KineticKind.Rotor, -.95f, KineticMotion.RotorPeriod)]
        [TestCase(KineticKind.Tower, -.85f, KineticMotion.TowerPeriod)]
        public void MachineCrossesCycleWithoutReversingAndResumesNormalPhase(KineticKind kind, float peak, int period)
        {
            int start = period - CheerClock.Duration / 2;
            var power = LandmarkRule.For(KineticCourses.Create((int)kind));
            var clock = new LandmarkClock(power, start);
            Assert.That(clock.Offset(kind, period), Is.EqualTo(peak * RoomSession.TickRate).Within(.001f));
            Assert.AreEqual(0f, clock.Offset(kind == KineticKind.Train ? KineticKind.Tower : KineticKind.Train, period));
            float last = new KineticMotion(kind, 0, start - 1).Phase;
            for (int n = 0; n <= CheerClock.Duration; n++)
            {
                int tick = start + n;
                float phase = new KineticMotion(kind, 0, tick, clock).Phase;
                Assert.That(phase, Is.InRange(0f, .9999999f));
                float step = (phase - last + 1) % 1 * period;
                Assert.That(step, Is.InRange(.2f, 1.8f));
                if (n == 0 || n == CheerClock.Duration)
                    Assert.AreEqual(new KineticMotion(kind, 0, tick).Phase, phase);
                last = phase;
            }
        }
    }
}
