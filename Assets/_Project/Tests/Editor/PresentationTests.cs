using System;
using System.Diagnostics;
using System.Numerics;
using System.Threading;
using NUnit.Framework;

namespace WhoPutThatThere.Tests
{
    public sealed class PresentationTests
    {
        [TestCase("  ab9x  ", "AB9X")]
        [TestCase("1234567890123456", "1234567890123456")]
        [TestCase(null, "")]
        [TestCase("한글", "")]
        [TestCase("aa bb", "")]
        [TestCase("12345678901234567", "")]
        [TestCase("https://example.com", "")]
        public void InvitesOnlyAcceptStandaloneCodes(string input, string expected)
        {
            Assert.That(RoomInvite.TryRead(input, out string code), Is.EqualTo(expected.Length > 0));
            Assert.That(code, Is.EqualTo(expected));
        }

        [Test]
        public void EveryEffectHasBoundedSamplesAndSilentEdges()
        {
            foreach (SoundCue cue in Enum.GetValues(typeof(SoundCue)))
            {
                float[] samples = EffectSamples.Create(cue);
                Assert.That(samples.Length, Is.InRange(1000, EffectSamples.Rate), cue.ToString());
                Assert.That(samples[0], Is.Zero);
                Assert.That(samples[samples.Length - 1], Is.Zero);
                float peak = 0f;
                foreach (float value in samples) peak = Math.Max(peak, Math.Abs(value));
                Assert.That(peak, Is.InRange(.025f, .7f), cue.ToString());
            }
        }

        [Test]
        public void LiveOrderUsesServerPosesButCannotOverrideFinishOrElimination()
        {
            using var host = new RoomSession();
            using var guest = new RoomSession();
            void Wait(Func<bool> condition)
            {
                var timeout = Stopwatch.StartNew();
                while (!condition())
                {
                    guest.Poll(.001);
                    host.Poll(.001);
                    if (timeout.ElapsedMilliseconds > 5000) Assert.Fail("순위 테스트 연결 시간 초과");
                    Thread.Sleep(1);
                }
            }

            host.Host("태엽", 0, 0);
            Assert.That(host.SetOptions(MatchOptions.Classic), Is.True);
            guest.Join("공장", 1, host.Port);
            Wait(() => guest.State == RoomState.Lobby);
            guest.ToggleReady();
            Wait(() => host.CanStart);
            host.StartMatch();
            Wait(() => guest.State == RoomState.Building && guest.Players[1].Cards.Length == 3);
            guest.SkipBuild();
            host.SkipBuild();
            Wait(() => guest.State == RoomState.Countdown);
            host.Poll(RoomSession.CountdownDuration);
            Wait(() => guest.State == RoomState.Racing);

            Assert.That(RaceOrder.Position(host.Players, 0), Is.EqualTo(1));
            Assert.That(RaceOrder.Position(host.Players, 1), Is.EqualTo(2));
            Assert.That(RaceOrder.Position(host.Players, 3), Is.Zero);
            var pose = new RunnerPose { Position = new Vector3(0, 0, 70) };
            host.SetResult(1, pose, false, false, false);
            host.Publish(2);
            Wait(() => guest.SnapshotTick == 2);
            Assert.That(RaceOrder.Position(guest.Players, 1), Is.EqualTo(1));
            Assert.That(RaceOrder.Position(guest.Players, 0), Is.EqualTo(2));
            host.SetResult(0, default, false, false, true);
            host.SetResult(1, pose, true, false, false);
            Wait(() => guest.State == RoomState.RoundResult);
            Assert.That(RaceOrder.Position(guest.Players, 0), Is.EqualTo(1));
            Assert.That(RaceOrder.Position(guest.Players, 1), Is.Zero);
        }
    }
}
