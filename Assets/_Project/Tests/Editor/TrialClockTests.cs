using NUnit.Framework;

namespace WhoPutThatThere.Tests
{
    public sealed class TrialClockTests
    {
        [Test]
        public void WaitingDoesNotStartTimer()
        {
            var clock = new TrialClock();
            clock.Advance(50, false, false);
            Assert.That(clock.State, Is.EqualTo(TrialClock.Stage.Ready));
            Assert.That(clock.Seconds, Is.Zero);
            Assert.That(clock.Best, Is.Null);
        }

        [Test]
        public void FallKeepsElapsedTimeAndRetryClearsIt()
        {
            var clock = new TrialClock();
            clock.Advance(3, true, false);
            clock.RecordFall();
            clock.Advance(5, false, false);
            Assert.That(clock.Falls, Is.EqualTo(1));
            Assert.That(clock.Seconds, Is.EqualTo(8));
            clock.Restart();
            Assert.That(clock.State, Is.EqualTo(TrialClock.Stage.Ready));
            Assert.That(clock.Seconds, Is.Zero);
            Assert.That(clock.Falls, Is.Zero);
        }

        [Test]
        public void GoalIsCountedOnceAndOnlyFasterRunsReplaceBest()
        {
            var clock = new TrialClock();
            clock.Advance(12, true, true);
            clock.Advance(8, true, true);
            clock.RecordFall();
            Assert.That(clock.State, Is.EqualTo(TrialClock.Stage.Finished));
            Assert.That(clock.Falls, Is.Zero);
            Assert.That(clock.Seconds, Is.EqualTo(12));
            clock.Restart();
            clock.Advance(18, true, true);
            Assert.That(clock.Best, Is.EqualTo(12));
            clock.Restart();
            clock.Advance(10.5, true, true);
            Assert.That(clock.Best, Is.EqualTo(10.5));
        }

        [TestCase(0, "00:00.0")]
        [TestCase(59.99, "00:59.9")]
        [TestCase(61.45, "01:01.4")]
        public void ClockShowsTenths(double time, string expected) =>
            Assert.That(TrialText.FormatTime(time), Is.EqualTo(expected));
    }
}
