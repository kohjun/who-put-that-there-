#if UNITY_EDITOR
using NUnit.Framework;
using UnityEngine;

namespace WhoPutThatThere.Tests
{
    public sealed class ToyUiTests
    {
        [Test]
        public void ModeIconsStayInsideEachButtonAndOutsideItsCaption()
        {
            for (int i = 0; i < 4; i++)
            {
                var row = RoomLayout.TitleMode(i);
                var icon = ToyMarks.ModeArea(row, i == 0);
                Assert.That(icon.yMin, Is.GreaterThanOrEqualTo(row.yMin + 8));
                Assert.That(icon.yMax, Is.LessThanOrEqualTo(row.yMax - 8));
                Assert.That(icon.xMin, Is.GreaterThan(row.xMin + 8));
                Assert.That(icon.xMax, Is.LessThanOrEqualTo(row.xMin + 96));
            }
        }

        [Test]
        public void OutlinesStayLocalAndSoftButtonsKeepTheirFullWidth()
        {
            var art = new ToyControls();
            var other = new ToyControls { Outlined = true };
            foreach (int height in new[] { 26, 44, 65, 136, 298 })
            {
                var rect = new Rect(12, 32, 160, height);
                Assert.AreEqual(0f, art.Stroke(height));
                Assert.Greater(other.Stroke(height), 0f);
                foreach (float travel in new[] { -1f, 0f, 2.5f })
                {
                    var top = ToyControls.Face(rect, art.Stroke(height), 3, travel);
                    Assert.AreEqual(rect.xMin, top.xMin);
                    Assert.AreEqual(rect.xMax, top.xMax);
                    Assert.IsTrue(top.Contains(rect.center));
                }
            }
            other.Outlined = false;
            Assert.AreEqual(0f, other.Stroke(136));
        }

        [Test]
        public void WindowsAndGaugesAreFlatUnlessTheirOwnControlsOptIn()
        {
            var menu = new ToyControls();
            var lobby = new ToyControls { Outlined = true };
            // 같은 프레임 안에서도 다른 창의 외곽선 설정을 따라가지 않는다.
            foreach (bool window in new[] { false, true })
            {
                foreach (float height in new[] { 11f, 48f, 690f })
                {
                    Assert.Greater(ToyUi.PanelStroke(lobby, height, window), 0);
                    Assert.AreEqual(0, ToyUi.PanelStroke(null, height, window));
                    Assert.AreEqual(0, ToyUi.PanelStroke(menu, height, window));
                }
            }

            lobby.Outlined = false;
            Assert.AreEqual(0, ToyUi.PanelStroke(lobby, 690, true));
            Assert.AreEqual(0, ToyUi.PanelStroke(lobby, 68));
            Assert.AreEqual(0, lobby.Stroke(68));
        }

        [Test]
        public void PressAndReleaseKeepTheSameHitAreaAndSettleOnce()
        {
            Assert.AreEqual(0f, ToyControls.Kick(0));
            Assert.Greater(ToyControls.Kick(.06f), 0);
            Assert.Less(ToyControls.Kick(.18f), 0);
            Assert.AreEqual(0f, ToyControls.Kick(.24f));
            Assert.AreEqual(0f, ToyControls.Kick(5));
            foreach (int h in new[] { 24, 31, 45, 68, 84, 108, 136, 298 })
            {
                var target = new Rect(9, 31, 212, h);
                foreach (float travel in new[] { -3f, 0, .6f, 4.1f })
                {
                    var top = ToyControls.Face(target, 3, 5, travel);
                    Assert.That(top.xMin, Is.GreaterThan(target.xMin));
                    Assert.That(top.xMax, Is.LessThan(target.xMax));
                    Assert.That(top.yMin, Is.GreaterThan(target.yMin));
                    Assert.That(top.yMax, Is.LessThan(target.yMax));
                    Assert.IsTrue(top.Contains(target.center));
                }
            }
        }

        [Test]
        public void ShortNamesCanAlignUnderFourRobotsWithoutCoveringNeighbours()
        {
            const float width = 472f / 4;
            for (int i = 0; i < 4; ++i)
            {
                var name = RoomLayout.StageName(i, width, true);
                Assert.AreEqual(110f, name.width);
                Assert.AreEqual(40 + width * (i + .5f), name.center.x);
                Assert.That(name.yMin, Is.GreaterThan(RoomLayout.Lineup(false).yMax));
                Assert.That(name.yMax, Is.LessThan(530));
                if (i > 0) Assert.IsFalse(name.Overlaps(RoomLayout.StageName(i - 1, width, true)));
            }
        }

        [Test]
        public void ConfettiIsLimitedToStageEdgesAndStopsAfterAwards()
        {
            foreach (int count in new[] { 1, 4, 16 })
            {
                var scene = new MatchHud.BoardLayout(1280, 720, count, true).Robots;
                int visible = 0;
                for (int i = 0; i < 24; ++i)
                {
                    Assert.AreEqual(0, ToyMarks.Confetti(scene, i, 2.5f).width);
                    for (int sample = 0; sample < 24; sample++)
                    {
                        var piece = ToyMarks.Confetti(scene, i, sample * .1f);
                        if (piece.width == 0) continue;
                        visible++;
                        Assert.That(piece.yMin, Is.GreaterThan(scene.yMin));
                        Assert.That(piece.yMax, Is.LessThan(scene.yMax));
                        Assert.That(piece.xMin, Is.GreaterThan(scene.xMin));
                        Assert.That(piece.xMax, Is.LessThan(scene.xMax));
                        Assert.IsTrue(piece.xMax < scene.x + 48 || piece.xMin > scene.xMax - 48);
                    }
                }
                Assert.Greater(visible, 0);
            }
        }
    }
}
#endif
