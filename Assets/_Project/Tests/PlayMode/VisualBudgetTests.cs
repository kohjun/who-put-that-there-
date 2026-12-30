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
