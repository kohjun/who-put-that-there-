#if UNITY_EDITOR
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;

namespace WhoPutThatThere.Tests
{
    public sealed class VisualBudgetTests
    {
        [Test]
        public void EconomyUsesAPrivatePipelineAndRestoresTheExactQualityOverride()
        {
            var original = QualitySettings.renderPipeline;
            float scale = VisualBudget.Scale;
            using var budget = new VisualBudget();
            Assert.That(VisualBudget.Economy, Is.False);
            budget.Apply(true);
            var copy = QualitySettings.renderPipeline;
            Assert.That(copy, Is.Not.Null.And.Not.EqualTo(original));
            Assert.That(VisualBudget.Scale, Is.EqualTo(Mathf.Min(.75f, scale)).Within(.0001f));
            Assert.That(VisualBudget.Economy, Is.True);
            budget.Apply(true);
            Assert.That(QualitySettings.renderPipeline, Is.EqualTo(copy));
            budget.Apply(false);
            Assert.That(QualitySettings.renderPipeline, Is.EqualTo(original));
            Assert.That(VisualBudget.Scale, Is.EqualTo(scale));
            Assert.That(VisualBudget.Economy, Is.False);
        }

        [Test]
        public void CopyUsesFreshFramesAndKeepsMissingRoomMetricsDistinctFromZero()
        {
            var meter = new FrameMeter();
            Assert.IsEmpty(meter.Snapshot(null));
            for (int i = 0; i < 98; i++) meter.Record(.013f);
            meter.Record(.050f);
            meter.Record(.090f);
            string[] exported = meter.Snapshot(null).Split('\n');
            Assert.AreEqual(exported[0].Split('\t').Length, exported[1].Split('\t').Length);
            StringAssert.Contains("\t100\t13.00\t13.00\t50.00\t2\tNA\tNA\t0\tNA\tNA\tNA", exported[1]);
            using var guest = new RoomSession();
            guest.Timing.Correction(.64f, .12f);
            StringAssert.EndsWith("\t1\t64\t64\t12", meter.Snapshot(guest));
        }

        [Test]
        public void RenderTimingRejectsStaleSnapshotsMissingValuesAndWarmup()
        {
            var samples = new RenderSamples();
            samples.Restart();
            string Export() => samples.Append("role\nHost", .75f, "Test\tGPU\n");
            for (ulong i = 1; i <= 30; ++i)
                samples.Record(new FrameTiming { frameStartTimestamp = i, gpuFrameTime = 200 });
            StringAssert.EndsWith("0\tNA\tNA\t0\tNA\tNA", Export());
            for (ulong i = 31; i <= 50; ++i)
            {
                samples.Record(new FrameTiming { frameStartTimestamp = i, gpuFrameTime = i - 30, cpuMainThreadFrameTime = 7 });
                samples.Record(new FrameTiming { frameStartTimestamp = i, gpuFrameTime = 999 });
            }
            samples.Record(new FrameTiming { frameStartTimestamp = 51, gpuFrameTime = double.NaN, cpuMainThreadFrameTime = -1 });
            StringAssert.EndsWith("20\t7.00\t7.00\t20\t10.00\t19.00", Export());
            string[] rows = Export().Split('\n');
            Assert.AreEqual(2, rows.Length);
            Assert.AreEqual(rows[0].Split('\t').Length, rows[1].Split('\t').Length);
            for (int i = 0; i < 180; ++i) samples.Record(default);
            StringAssert.EndsWith("0\tNA\tNA\t0\tNA\tNA", Export());
        }

        [Test]
        public void FrameTailIncludesSpikesAndExpiresWhenTheWindowRolls()
        {
            var meter = new FrameMeter();
            meter.Record(0);
            meter.Record(float.NaN);
            Assert.That(meter.Count, Is.Zero);
            for (int i = 0; i < 169; ++i) meter.Record(.01f);
            for (int i = 0; i < 11; ++i) meter.Record(.6f);
            Assert.That(meter.Count, Is.EqualTo(180));
            Assert.That(meter.P50, Is.EqualTo(10).Within(.01f));
            Assert.That(meter.P95, Is.EqualTo(600).Within(.01f));
            for (int i = 0; i < 250; ++i) meter.Record(.02f);
            Assert.That(meter.P95, Is.EqualTo(20).Within(.01f));
        }
    }
}
#endif
