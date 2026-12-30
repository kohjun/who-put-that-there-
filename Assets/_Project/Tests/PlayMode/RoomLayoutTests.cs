#if UNITY_EDITOR
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using static WhoPutThatThere.MultiplayerHud;

namespace WhoPutThatThere.Tests
{
    public sealed class RoomLayoutTests
    {
        [TestCase(1280, 720)]
        [TestCase(1280, 960)]
        [TestCase(1680, 720)]
        public void TrialLeavesSkylineAndRecoveryNoticeClear(int w, int h)
        {
            var strip = new MultiplayerHud.TrialLayout(w, h);
            var notice = new Rect(w / 2 - 226, h - 161, 452, 48);
            Assert.GreaterOrEqual(strip.Title.xMin, 24);
            Assert.LessOrEqual(strip.Recovery.xMax, w - 24);
            Assert.Greater(strip.Controls.xMin, strip.Title.xMax);
            Assert.Greater(strip.Recovery.xMin, strip.Controls.xMax);
            Assert.AreEqual(strip.Controls.xMin, strip.Complete.xMin);
            Assert.AreEqual(strip.Recovery.xMax, strip.Complete.xMax);
            foreach (var area in new[] { strip.Title, strip.Controls, strip.Recovery, strip.Complete })
            {
                Assert.Greater(area.yMin, notice.yMax);
                Assert.LessOrEqual(area.yMax, h - 24);
            }
        }

        [Test]
        public void TitleKeepsCharacterAndAllFourActionsSeparate()
        {
            var areas = new List<Rect> { RoomLayout.TitleStage };
            for (int i = 0; i < 4; ++i)
            {
                Rect option = RoomLayout.TitleMode(i);
                Assert.That(option.xMax, Is.EqualTo(RoomLayout.Width - 36));
                Assert.That(option.yMax, Is.LessThanOrEqualTo(452));
                areas.Add(option);
            }
            Assert.That(RoomLayout.TitleMode(0).height, Is.GreaterThan(RoomLayout.TitleMode(1).height));
            AssertSeparate(areas, 36, RoomLayout.TitleHeight - 36);
            CheckContrast(Showroom.Sky, Ink);
        }

        [Test]
        public void EveryRosterSizeReservesRoomForNamesAndTheStage()
        {
            for (int count = 1; count <= RoomSession.Capacity; ++count)
            {
                var areas = new List<Rect> { RoomLayout.Stage };
                bool wide = count <= 8;
                for (int index = 0; index < count; ++index)
                {
                    var seat = RoomLayout.Seat(index, wide);
                    Assert.That(seat.width, Is.GreaterThanOrEqualTo(wide ? 478 : 239));
                    areas.Add(seat);
                }
                AssertSeparate(areas, 222, 562);
                var image = RoomLayout.Lineup(count > 4);
                Assert.That(image.xMin, Is.GreaterThanOrEqualTo(RoomLayout.Stage.xMin));
                Assert.That(image.xMax, Is.LessThanOrEqualTo(RoomLayout.Stage.xMax));
                Assert.That(image.yMin, Is.GreaterThanOrEqualTo(count > 4 ? 264 : 222));
                Assert.That(image.yMax, Is.LessThanOrEqualTo(483));
            }
        }

        [Test]
        public void RoomFormHasSpaceForSixteenColorsAndTheRobotInBothTabs()
        {
            Assert.AreEqual(OutfitMenu.Width, RoomLayout.Width);
            Assert.AreEqual(RoomLayout.Width - 36, RoomLayout.Robot.xMax);
            Assert.AreEqual(24, RoomLayout.Robot.x - (36 + 44 * RoomSession.Capacity));
            Assert.That(RoomLayout.FieldSplit - 56, Is.GreaterThanOrEqualTo(12 * 20));
            Assert.That(740 - RoomLayout.FieldSplit, Is.GreaterThanOrEqualTo(18 * (RoomInvite.MaxLength + 1) + 30));
        }

        [Test]
        public void LobbyFitsAllSixteenSeatsWithoutMovingCourseMatchOrStage()
        {
            var controls = new List<Rect> { RoomLayout.Course, RoomLayout.Match, RoomLayout.Stage };
            for (int i = 0; i < RoomSession.Capacity; ++i) controls.Add(RoomLayout.Seat(i));
            Assert.AreEqual(19, controls.Count);
            AssertSeparate(controls, 110, 572);
            for (int count = 1; count <= 4; ++count)
            {
                controls.Clear();
                for (int i = 0; i < count; ++i)
                {
                    var name = RoomLayout.StageName(i, 472f / count);
                    Assert.That(name.width, Is.GreaterThanOrEqualTo(146f));
                    Assert.That(name.xMax, Is.LessThanOrEqualTo(RoomLayout.Stage.xMax));
                    controls.Add(name);
                }
                AssertSeparate(controls, 483, 530, 23);
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void EachClickableCourseShowsItsRealTrap(bool english)
        {
            bool before = UiLanguage.English;
            try
            {
                UiLanguage.English = english;
                var traps = new HashSet<TileKind>();
                var controls = new List<Rect>();
                for (int i = 0; i < RoomLayout.CourseCount; ++i)
                {
                    controls.Add(RoomLayout.Official(i));
                    var choice = new RoomLayout.Choice(i);
                    var map = choice.Create();
                    Assert.IsNotEmpty(choice.Name);
                    if (!english) Assert.AreEqual(map.Name, choice.Name);
                    Assert.IsNotEmpty(MapTrapText.Name(choice.Trap));
                    Assert.IsTrue(traps.Add(choice.Trap), choice.Name);
                    Assert.AreEqual(map.Tiles.Find(tile => tile.IsTrap).Kind, choice.Trap, choice.Name);
                }
                Assert.AreEqual(12, traps.Count);
                AssertSeparate(controls, 64, 259);
            }
            finally { UiLanguage.English = before; }
        }

        [Test]
        public void ChaseAndLastSecondsKeepDigitsAndLabelsLegible()
        {
            foreach (int left in new[] { 90, 11, 10, 0 })
            foreach (bool chase in new[] { false, true })
            {
                var (face, accent) = MatchHud.ClockColors(left, chase);
                Assert.AreEqual(left <= 10 ? Danger : Ink, face);
                Assert.AreEqual(left <= 10 ? Paper : chase ? Gold : Mint, accent);
                // 두 표면은 버튼이 아니므로 실제 계기판 색으로 대비를 측정한다.
                foreach (var label in new[] { Paper, accent })
                    Assert.GreaterOrEqual(Luminance(label) / Luminance(face), 4.5);
            }
        }

        [Test]
        public void MenuLabelsKeepContrastInEveryButtonState()
        {
            foreach (var surface in new[] { Paper, Cloud, Well })
                foreach (var caption in new[] { Ink, Muted, Teal, Danger, Honey })
                    CheckContrast(surface, caption);
            foreach (var color in new[] { Mint, Gold, Coral })
            {
                CheckContrast(color, Ink);
                CheckContrast(Ink, color);
            }
            CheckContrast(Ink, Paper);
            CheckContrast(ControlFill(Well, false, false, false), Muted);
        }

        private static void CheckContrast(Color background, Color foreground)
        {
            double text = Luminance(foreground);
            for (int state = 0; state < 3; ++state)
            {
                double fill = Luminance(ControlFill(background, true, state != 0, state == 2));
                Assert.That(System.Math.Max(text, fill) / System.Math.Min(text, fill),
                    Is.AtLeast(4.5), $"Menu contrast in state {state}");
            }
        }

        // sRGB 색상값 자체의 대비다. 배경 장면을 합성한 뒤의 판독성은 Game 뷰에서 확인한다.
        private static double Luminance(Color c)
        {
            double Linear(float f) => f <= .04045f ? f / 12.92 : System.Math.Pow((f + .055) / 1.055, 2.4);
            return .05 + .2126 * Linear(c.r) + .7152 * Linear(c.g) + .0722 * Linear(c.b);
        }

        private static void AssertSeparate(List<Rect> controls, float start, float end, float minHeight = 36)
        {
            for (int i = 0; i < controls.Count; ++i)
            {
                Rect row = controls[i];
                Assert.That(row.xMin, Is.GreaterThanOrEqualTo(36f));
                Assert.That(row.xMax, Is.LessThanOrEqualTo(RoomLayout.Width - 36));
                Assert.That(row.yMin, Is.GreaterThanOrEqualTo(start));
                Assert.That(row.yMax, Is.LessThanOrEqualTo(end));
                Assert.That(row.height, Is.GreaterThanOrEqualTo(minHeight));
                for (int j = 0; j < i; ++j)
                    Assert.IsFalse(controls[j].Overlaps(row), $"Controls {j} and {i}");
            }
        }
    }
}
#endif
