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
        public void EntryAndCountsLeaveTheRoadClear(int w, int h)
        {
            var counts = PopulationArea(w);
            var entry = EntryArea(w);
            Assert.LessOrEqual(counts.xMax, w - 24);
            Assert.Greater(counts.xMin, entry.xMax);
            Assert.Greater(entry.xMin, 236);
            Assert.Less(Mathf.Max(entry.yMax, counts.yMax), h * .15f);
        }

        [Test]
        public void LiveCountsIgnoreEliminationsAndDisconnectedFinishers()
        {
            var players = new RoomPlayer[RoomSession.Capacity];
            for (int i = 0; i < players.Length; ++i) players[i] = new RoomPlayer();
            Assert.AreEqual((16, 0), Population(players));
            players[15].FinishPlace = 1;
            players[2].FinishPlace = 2;
            players[4].Eliminated = true;
            Assert.AreEqual((13, 2), Population(players));
            players[15] = null;
            Assert.AreEqual((13, 1), Population(players));
            players[2] = null;
            Assert.AreEqual((13, 0), Population(players));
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
        public void TimerDrainsThroughChaseAndEndsEmpty()
        {
            int full = RaceIcons.Step(1);
            Assert.AreEqual(full, RaceIcons.Step(RaceIcons.Fraction(600.6, 600)));
            Assert.AreEqual(full / 2, RaceIcons.Step(RaceIcons.Fraction(300, 600)));
            Assert.AreEqual(0, RaceIcons.Step(RaceIcons.Fraction(-1, 600)));
            Assert.AreEqual(0, RaceIcons.Step(RaceIcons.Fraction(5, 0)));
            int previous = full;
            foreach (double left in new[] { 599, 300, 299, 45, 30, 10, 1, .01, 0 })
            {
                int current = RaceIcons.Step(RaceIcons.Fraction(left, 600));
                Assert.That(current, Is.InRange(left > 0 ? 1 : 0, previous));
                previous = current;
            }
            Assert.AreEqual(0, previous);
            foreach (var shade in new[] { Paper, Gold, Mint })
                Assert.GreaterOrEqual(Luminance(shade) / Luminance(Ink), 4.5);
            Assert.GreaterOrEqual(Luminance(Paper) / Luminance(Danger), 4.5);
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
