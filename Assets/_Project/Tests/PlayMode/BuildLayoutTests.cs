#if UNITY_EDITOR
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace WhoPutThatThere.Tests
{
    public sealed class BuildLayoutTests
    {
        [TestCase(1280, 720)]
        [TestCase(1920, 1080)]
        [TestCase(2560, 1080)]
        [TestCase(1024, 768)]
        public void ShopKeepsAllNineCardTargetsInsideOnePanel(int width, int height)
        {
            float scale = System.Math.Min(width / 1280f, height / 720f);
            var layout = new BuildHud.ShopLayout(width / scale, height / scale);
            var rows = new List<Rect> { layout.Timer, layout.Done, layout.Previous, layout.Next, layout.Filter };
            for (int i = 0; i < BuildText.Groups.Length; ++i) rows.Add(layout.Category(i));
            for (int slot = 0; slot < BuildController.ShopSize; ++slot)
            {
                Rect card = layout.Card(slot);
                Assert.AreEqual(layout.Card(0).size, card.size);
                Assert.That(card.width, Is.GreaterThanOrEqualTo(312f));
                Assert.That(card.height, Is.GreaterThanOrEqualTo(130f));
                rows.Add(card);
            }
            Assert.AreEqual(9, BuildController.ShopSize);
            Assert.That(layout.X, Is.GreaterThanOrEqualTo(0));
            Assert.That(layout.Y, Is.GreaterThanOrEqualTo(0));
            for (int i = 0; i < rows.Count; ++i)
            {
                var row = rows[i];
                Assert.That(row.xMin, Is.GreaterThanOrEqualTo(layout.X + 36));
                Assert.That(row.xMax, Is.LessThanOrEqualTo(layout.X + RoomLayout.Width - 36));
                Assert.That(row.yMin, Is.GreaterThanOrEqualTo(layout.Y));
                Assert.That(row.yMax, Is.LessThanOrEqualTo(layout.Y + RoomLayout.Height));
                for (int j = 0; j < i; ++j) Assert.IsFalse(row.Overlaps(rows[j]), $"Controls {i} and {j}");
            }
        }

        [TestCase(false, 422)]
        [TestCase(true, 384)]
        public void ToolRowsLeaveSpaceForPaginationOrSizing(bool terrain, int below)
        {
            for (int i = 0; i < WorkshopControls.PageSize; ++i)
            {
                var row = BuildHud.ToolRow(i, terrain);
                Assert.That(row.xMax, Is.LessThan(242));
                Assert.That(row.height, Is.GreaterThanOrEqualTo(38f));
                Assert.That(row.yMin, Is.GreaterThanOrEqualTo(122));
                Assert.That(row.yMax, Is.LessThan(below));
                if (i != 0) Assert.IsFalse(row.Overlaps(BuildHud.ToolRow(i - 1, terrain)));
            }
        }

        [TestCase(false)]
        [TestCase(true)]
        public void WorkshopShowsUnsavedChangesWithoutExtendingTheCourseName(bool english)
        {
            bool previous = UiLanguage.English;
            try
            {
                UiLanguage.English = english;
                var map = CourseLayout.Empty();
                map.Name = new string('W', CourseLayout.MaxNameLength);
                string dirty = english ? "Unsaved edits" : "저장 안 됨";
                Assert.That(WorkshopText.MapSummary(map, true), Does.Contain(dirty).And.Not.Contain(map.Name));
                Assert.That(WorkshopText.MapSummary(map, false), Does.Not.Contain(dirty));
                Assert.That(map.Name.Length, Is.EqualTo(CourseLayout.MaxNameLength));
                Assert.That(WorkshopText.GroupCount(4, 1), Does.Contain(english ? "Devices 1" : "장치 1"));
                Assert.That(BuildText.Affordable(true), Is.Not.EqualTo(BuildText.Affordable(false)));
                foreach (string text in new[] { BuildText.OpenShop, BuildText.Previous, BuildText.Next,
                    BuildText.Tip, BuildText.ShopTip, WorkshopText.Complete, WorkshopText.DragHelp,
                    WorkshopText.DragGroundHelp, WorkshopText.TerrainHelp, WorkshopText.Pick, WorkshopText.Remove })
                    Assert.That(text, Does.Not.Match(@"Tab|F5|Esc|Ctrl|클릭|Click|1[~–]\d|\[|\]"));
            }
            finally { UiLanguage.English = previous; }
        }
    }
}
#endif
