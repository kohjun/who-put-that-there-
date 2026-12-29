using System;
using System.Linq;
using NUnit.Framework;

namespace WhoPutThatThere.Tests
{
    public sealed class DeviceShelfTests
    {
        private readonly DeviceShelf shelf = new DeviceShelf();
        private readonly DeviceKind[] cards = (DeviceKind[])Enum.GetValues(typeof(DeviceKind));

        [Test]
        public void EveryCardHasOneCategoryAndAValidPlacementHint()
        {
            var groups = cards.GroupBy(DeviceShelf.GroupOf).ToDictionary(g => g.Key, g => g.Count());
            Assert.That(groups.Count, Is.EqualTo(3));
            Assert.That(groups[ShopGroup.Travel], Is.EqualTo(7));
            Assert.That(groups[ShopGroup.Floor], Is.EqualTo(8));
            Assert.That(groups[ShopGroup.Attack], Is.EqualTo(10));
            CollectionAssert.AreEquivalent(new[] { DeviceKind.MovingPlatform, DeviceKind.BlinkPlatform, DeviceKind.FakeFloor },
                cards.Where(DeviceShelf.NeedsGap));
        }

        [Test]
        public void EmptySlotsAndOutOfRangeShortcutsCannotSelectFromAnotherPage()
        {
            shelf.Refresh(cards, 8, ShopGroup.Attack, false);
            Assert.That(shelf.PageCount, Is.EqualTo(2));
            Assert.That(cards[shelf.Index(1, 0)], Is.EqualTo(DeviceKind.MovingWall));
            Assert.That(shelf.Index(0, 9), Is.EqualTo(-1));
            Assert.That(shelf.Index(1, 1), Is.EqualTo(-1));
            Assert.That(shelf.Index(1, -1), Is.EqualTo(-1));
            Assert.That(shelf.Index(-1, 0), Is.EqualTo(-1));
            Assert.That(shelf.Index(2, 0), Is.EqualTo(-1));
        }

        [Test]
        public void EmptyFilterCanRecoverAndFreshDealReplacesCachedSlots()
        {
            shelf.Refresh(cards, 2, ShopGroup.Attack, true);
            Assert.That(shelf.Count, Is.Zero);
            Assert.That(shelf.PageCount, Is.EqualTo(1));
            Assert.That(shelf.Index(0, 0), Is.EqualTo(-1));
            shelf.Refresh(cards, 2, ShopGroup.All, true);
            Assert.That(cards[shelf.Index(0, 0)], Is.EqualTo(DeviceKind.FakeFloor));
            var reversed = cards.Reverse().ToArray();
            shelf.Refresh(reversed, 2, ShopGroup.All, true);
            Assert.That(reversed[shelf.Index(0, 0)], Is.EqualTo(DeviceKind.StickyFloor));
        }

        [Test]
        public void AllPricesAndCategoriesMapBackToOriginalDealAfterEachPurchase()
        {
            var deal = cards.Reverse().ToArray();
            foreach (ShopGroup group in Enum.GetValues(typeof(ShopGroup)))
            for (int balance = MatchOptions.MaxCredits; balance >= 0; --balance)
            {
                shelf.Refresh(deal, balance, group, true);
                var expected = deal.Where(k => (group == ShopGroup.All || group == DeviceShelf.GroupOf(k))
                    && RoomSession.DeviceCost(k) <= balance).ToArray();
                Assert.That(shelf.Count, Is.EqualTo(expected.Length));
                for (int i = 0; i < expected.Length; ++i)
                    Assert.That(deal[shelf.Index(i / 9, i % 9)], Is.EqualTo(expected[i]));
            }
        }
    }
}
