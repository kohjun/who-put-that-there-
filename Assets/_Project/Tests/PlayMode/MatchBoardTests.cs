#if UNITY_EDITOR
using NUnit.Framework;
using UnityEngine;

namespace WhoPutThatThere.Tests
{
    public sealed class MatchBoardTests
    {
        [TestCase(1280, 720)]
        [TestCase(1920, 1080)]
        [TestCase(1024, 768)]
        [TestCase(2560, 1080)]
        public void PodiumAndResultsFitAtEveryRoomSize(int pixelsX, int pixelsY)
        {
            float scale = Mathf.Min(pixelsX / 1280f, pixelsY / 720f);
            float w = pixelsX / scale, h = pixelsY / scale;
            for (int count = 1; count <= RoomSession.Capacity; count++)
            {
                var result = new MatchHud.BoardLayout(w, h, count, true);
                var live = new MatchHud.BoardLayout(w, h, count, false);
                CheckTable(result, w, h, count);
                CheckTable(live, w, h, count);
                Assert.That(live.Stage, Is.EqualTo(default(Rect)));
                Assert.That(result.Robots.height, Is.InRange(154f, 194f));
                Assert.That(result.Robots.yMin - result.Stage.yMin, Is.GreaterThanOrEqualTo(72));
                Assert.That(result.Stage.yMax - result.Robots.yMax, Is.GreaterThanOrEqualTo(72));
                Assert.That(result.Stage.yMax, Is.LessThan(result.Footer));
                Assert.That(result.Stage.width / Mathf.Min(count, 3), Is.GreaterThanOrEqualTo(146f));
                Assert.That(result.Row(0).width, Is.GreaterThanOrEqualTo(546));
                Assert.That(live.Row(0).width, Is.GreaterThanOrEqualTo(990));
            }
        }

        private static void CheckTable(MatchHud.BoardLayout layout, float w, float h, int count)
        {
            Rect frame = layout.Frame;
            Assert.AreEqual(RoomLayout.Width, frame.width);
            Assert.That(frame.xMin, Is.AtLeast(0));
            Assert.That(frame.xMax, Is.AtMost(w));
            Assert.That(frame.yMin, Is.AtLeast(0));
            Assert.That(frame.yMax, Is.AtMost(h));
            Assert.That(layout.Footer + 138, Is.LessThan(frame.yMax));
            for (int i = 0; i < count; ++i)
            {
                var row = layout.Row(i);
                Assert.That(row.xMin, Is.AtLeast(frame.xMin + 24));
                Assert.That(row.xMax, Is.AtMost(frame.xMax - 24));
                Assert.That(row.height, Is.AtLeast(24));
                Assert.That(row.yMax, Is.LessThan(layout.Footer));
                Assert.IsFalse(row.Overlaps(layout.Stage));
                if (i != 0) Assert.IsFalse(row.Overlaps(layout.Row(i - 1)));
            }
        }

        [Test]
        public void SoloRecordMustImproveTheDisplayedTenth()
        {
            Assert.IsFalse(TrialHud.IsImprovement(null, 8));
            Assert.IsFalse(TrialHud.IsImprovement(14.38, 14.33));
            Assert.IsFalse(TrialHud.IsImprovement(14.38, 14.44));
            Assert.IsTrue(TrialHud.IsImprovement(14.38, 14.29));
        }

        [TestCase(1070)] // 연습 HUD 배율을 최대로 키웠을 때의 최소 가상 너비
        [TestCase(1280)]
        [TestCase(1680)]
        public void SoloProgressAndRecordsLeaveOneClearSlotForCourseAndRecovery(int width)
        {
            var (route, notice, record) = TrialHud.HeaderLayout(width);
            Assert.That(route.xMin, Is.EqualTo(24));
            Assert.That(record.xMax, Is.EqualTo(width - 24));
            Assert.That(notice.center.x, Is.EqualTo(width * .5f));
            Assert.That(notice.xMin - route.xMax, Is.AtLeast(16));
            Assert.That(record.xMin - notice.xMax, Is.AtLeast(16));
            foreach (var area in new[] { route, notice, record })
            {
                Assert.That(area.yMin, Is.AtLeast(20));
                Assert.That(area.yMax, Is.AtMost(100));
            }
        }
    }
}
#endif
