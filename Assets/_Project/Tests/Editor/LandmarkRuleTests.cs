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
