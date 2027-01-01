#if UNITY_EDITOR
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace WhoPutThatThere.Tests
{
    public sealed class UiLabelTests
    {
        [TestCase(false)]
        [TestCase(true)]
        public void RaceAndPodiumUseTheSameOrdinals(bool english)
        {
            bool original = UiLanguage.English;
            try
            {
                UiLanguage.English = english;
                var expected = new[] { "1st", "2nd", "3rd", "4th", "5th", "6th", "7th", "8th",
                    "9th", "10th", "11th", "12th", "13th", "14th", "15th", "16th" };
                Assert.AreEqual(RoomSession.Capacity, expected.Length);
                for (int i = 0; i < expected.Length; ++i)
                {
                    Assert.AreEqual(expected[i], MatchText.RankLabel(i + 1));
                    Assert.AreEqual(expected[i] + "  태엽", MatchText.RankedName(i + 1, "태엽"));
                }
                Assert.IsEmpty(MatchText.RankLabel(0));
            }
            finally { UiLanguage.English = original; }
        }

        [Test]
        public void ShowLocalRunnerOnceAndKeepTheRankOfDisconnectedFinishersReserved()
        {
            using var room = new RoomSession();
            for (int i = 0; i < room.Players.Length; ++i) room.Players[i] = new RoomPlayer();
            var list = new LiveStandings();
            list.Refresh(room, 15);
            Assert.AreEqual(4, list.Count);
            Assert.AreEqual(16, list.Position(3));
            Assert.AreEqual(15, list.Slot(3));
            for (int i = 0; i < list.Count - 1; ++i)
                Assert.Less(LiveStandings.Row(i).yMax, LiveStandings.Row(i+1).yMin);
            Assert.Less(LiveStandings.Row(3).yMax, 220);

            room.Players[15].FinishPlace = 1;
            room.Players[4].FinishPlace = 2;
            list.Refresh(room, 15);
            Assert.AreEqual(3, list.Count);
            Assert.AreEqual(15, list.Slot(0));
            Assert.AreEqual(4, list.Slot(1));
            Assert.AreEqual(0, list.Slot(2));
            room.Players[15] = null;
            room.Players[0].Eliminated = true;
            list.Refresh(room, 0);
            Assert.AreEqual(2, list.Count);
            Assert.AreEqual(2, list.Position(0));
            Assert.AreEqual(3, list.Position(1));
            Assert.AreEqual(1, list.Slot(1));
        }

        [TestCase("16th", 20, 58, 40)]
        [TestCase("WWWWWWWWWWWW", 18, 158, 40)]
        [TestCase("WWWWVVVVVVVV", 18, 146, 26)]
        [TestCase("가나다라마바사아자차카타", 20, 146, 26)]
        [TestCase("설치 코인 8개", 20, 180, 28)]
        [TestCase("이동 경로를 따라\n발판이 왕복합니다", 18, 154, 40)]
        [TestCase("Movement speed", 20, 172, 21)]
        public void LabelFitsWithoutChangingTheSharedStyle(string text, int preferred, int width, int height)
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/_Project/Art/Fonts/Pretendard-Bold.ttf");
            Assert.IsTrue(font);
            var style = new GUIStyle { font = font, fontSize = preferred, richText = false };
            var area = new Rect(0, 0, width, height);
            int size = UiLabel.FitSize(area, text, style);
            Assert.AreEqual(preferred, style.fontSize);
            Assert.That(size, Is.InRange(12, preferred));
            var content = new GUIContent(text);
            Vector2 full = style.CalcSize(content);
            if (full.x <= width && full.y <= height) Assert.AreEqual(preferred, size);
            style.fontSize = size;
            Vector2 actual = style.CalcSize(content);
            Assert.That(actual.x, Is.LessThanOrEqualTo(width));
            Assert.That(actual.y, Is.LessThanOrEqualTo(height));
        }
    }
}
#endif
