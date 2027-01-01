#if UNITY_EDITOR
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace WhoPutThatThere.Tests
{
    public sealed class UiLabelTests
    {
        [Test]
        public void RunnerNamesAvoidTheHudAndEachOtherWithoutLeavingTheirRunner()
        {
            var labels = new RaceNameplates();
            var panel = new Rect(24, 250, 278, 36);
            labels.Reserve(panel);
            var first = new Rect(92, 258, 126, 28);
            var second = first;
            Assert.IsTrue(labels.Place(ref first));
            Assert.IsTrue(labels.Place(ref second));
            Assert.IsFalse(first.Overlaps(panel) || second.Overlaps(first));
            var hidden = new Rect(92, 120, 100, 28);
            labels.Reserve(new Rect(24, 22, 324, 133));
            Assert.IsFalse(labels.Place(ref hidden));
            labels.Clear();
            var next = new Rect(92, 258, 126, 28);
            Assert.IsTrue(labels.Place(ref next));
            Assert.AreEqual(258, next.y);
        }

        [Test]
        public void NamesProtectLocalAndRemoteFacesBeforeSortingAndStayNearTheirOwner()
        {
            var labels = new RaceNameplates();
            labels.Project(0, new Vector3(500, 300, 6), new Vector2(500, 400), 38, false, false);
            labels.Project(1, new Vector3(510, 385, 10), new Vector2(510, 441), 24, true, false);
            labels.Project(2, new Vector3(730, 346, 11), new Vector2(730, 382), 22, true, true);
            labels.Project(3, new Vector3(260, 334, 8), new Vector2(260, 390), 28, true, false);
            Assert.AreEqual(3, labels.Count);
            Assert.AreEqual(2, labels[0].Slot);
            Assert.AreEqual(3, labels[1].Slot);
            var longName = new Rect(394, labels[2].Anchor.y - 28, 232, 28);
            Assert.IsFalse(labels.Place(ref longName, 1));
            var shortName = new Rect(220, labels[1].Anchor.y - 28, 80, 28);
            Assert.IsTrue(labels.Place(ref shortName, 3));
            labels.Clear();
            labels.Project(1, new Vector3(250, 300, 7.9f), new Vector2(250, 400), 28, true, false);
            labels.Project(3, new Vector3(260, 334, 8), new Vector2(260, 390), 28, true, false);
            Assert.AreEqual(3, labels[0].Slot);
            labels.Clear();
            var cleared = new Rect(394, 326, 232, 28);
            Assert.IsTrue(labels.Place(ref cleared, 1));
        }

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
