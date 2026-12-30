using System;
using NUnit.Framework;
using Entry = WhoPutThatThere.ScoreRules.Entry;

namespace WhoPutThatThere.Tests
{
    public sealed class ScoreRulesTests
    {
        private static PlacedDevice TrapOf(int owner) =>
            new PlacedDevice { Kind = DeviceKind.RotatingHammer, Owner = owner, Round = 1 };

        [Test]
        public void NoPrizeForMissingResultOrDuplicateWinner()
        {
            var players = new[] { new RoomPlayer(), new RoomPlayer() };
            int[] order = { 0, 1 };
            Assert.AreEqual(PrizeKind.None, SpecialPrize.Pick(players, order).Kind);
            players[0].Breakdown = new ScoreBreakdown { Hit = 10, Solo = 50 };
            players[0].Score = 60;
            players[0].FinishPlace = 1;
            var first = SpecialPrize.Pick(players, order);
            Assert.AreEqual(PrizeKind.Traps, first.Kind);
            Assert.AreEqual(PrizeKind.None, SpecialPrize.Pick(players, order, first).Kind);
            players[1].FinishPlace = 2;
            Assert.AreEqual(PrizeKind.Last, SpecialPrize.Pick(players, order, first).Kind);
        }

        [Test]
        public void FinishPlacePaysThroughSixteenthAndFailurePaysZero()
        {
            var racers = new[] { new Entry(10, 1), new Entry(20, 2), new Entry(0, 3), new Entry(0, 4),
                new Entry(0, 16), new Entry(0) };
            int[] points = new ScoreRules().Calculate(racers, Array.Empty<PlacedDevice>());
            Assert.That(points, Is.EqualTo(new[] { 100, 80, 60, 40, 40, 0 }));
        }

        [Test]
        public void SoleFinisherCanEarnTrapAndPreviousLeaderBonusesTogether()
        {
            var racers = new[] { new Entry(90, 1), new Entry(100, eliminatedBy: 0), new Entry(0) };
            int[] points = new ScoreRules().Calculate(racers, new[] { TrapOf(0) });
            Assert.That(points, Is.EqualTo(new[] { 100 + 50 + 20 + 30, 0, 0 }));
        }

        [Test]
        public void BasicTrapCapIsSharedAcrossDevicesButEachTiedLeaderPaysBonus()
        {
            var racers = new[] { new Entry(0, eliminatedBy: 0), new Entry(0, eliminatedBy: 1),
                new Entry(10, eliminatedBy: 0), new Entry(150, eliminatedBy: 1),
                new Entry(150, eliminatedBy: 0), new Entry(90) };
            int[] points = new ScoreRules().Calculate(racers, new[] { TrapOf(5), TrapOf(5) });
            Assert.That(points, Is.EqualTo(new[] { 0, 0, 0, 0, 0, 60 + 30 + 30 }));
        }

        [Test]
        public void ZeroPointLeadersAndSelfHitsDoNotPayLeaderBonus()
        {
            var rules = new ScoreRules();
            var devices = new[] { TrapOf(0) };
            var tied = new[] { new Entry(0), new Entry(0, eliminatedBy: 0) };
            Assert.That(rules.Calculate(tied, devices), Is.EqualTo(new[] { 20, 0 }));
            var self = new[] { new Entry(120, eliminatedBy: 0), new Entry(0, eliminatedBy: 0) };
            Assert.That(rules.Calculate(self, devices), Is.EqualTo(new[] { -10 + 20, 0 }));
        }

        [Test]
        public void DisconnectedSlotsAndInvalidAttributionCannotReceiveCredit()
        {
            var racers = new[] { default(Entry), new Entry(0, eliminatedBy: 0), new Entry(0, eliminatedBy: 1),
                new Entry(0, eliminatedBy: 30), new Entry(0, 1, 2), new Entry(0) };
            var devices = new[] { TrapOf(0), TrapOf(-1), TrapOf(5) };
            Assert.That(new ScoreRules().Calculate(racers, devices), Is.EqualTo(new[] { 0, 0, 0, 0, 150, 0 }));
        }

        [Test]
        public void RepeatedKindsOnlyLimitCreditPlayAndNeverBypassRoundCap()
        {
            var rules = new ScoreRules();
            Assert.That(rules.HitKindCap, Is.EqualTo(15));
            Assert.That(rules.HitAward(15, 15, false, true, out bool limited), Is.EqualTo(10));
            Assert.That(limited, Is.False, "기존 카드전 보존");
            Assert.That(rules.HitAward(15, 15, true, true, out limited), Is.Zero);
            Assert.That(limited, Is.True);
            Assert.That(rules.HitAward(29, 14, true, true, out limited), Is.EqualTo(1));
            Assert.That(limited, Is.False, "전체 상한으로 잘린 경우 이중 집계 금지");
            Assert.That(rules.HitAward(30, 15, true, true, out limited), Is.Zero);
            Assert.That(limited, Is.False);
            rules.Hit = rules.Combo = rules.HitCap = rules.HitKindCap = ushort.MaxValue;
            Assert.That(rules.HitAward(1, 1, true, true, out limited), Is.EqualTo(ushort.MaxValue - 1));
            Assert.That(limited, Is.False);
        }

        [Test]
        public void InspectorValuesAllowNonMultipleTrapCapAndSeparatePenalties()
        {
            var rules = new ScoreRules
            {
                Trap = 13, TrapCap = 21, LeaderBonus = 7, SelfPenalty = -8, First = 40, SoleBonus = 5
            };
            var racers = new[] { new Entry(0, eliminatedBy: 0), new Entry(20, eliminatedBy: 0),
                new Entry(10, eliminatedBy: 0), new Entry(0, 1) };
            Assert.That(rules.Calculate(racers, new[] { TrapOf(0) }), Is.EqualTo(new[] { 21 + 7 - 8, 0, 0, 45 }));
        }

        [Test]
        public void SettleReplacesRoundScoreAndAddsToTotalThenRankingBreaksTiesBySlot()
        {
            // 공개 정산 경로만 사용해 여러 라운드의 누적 점수를 만든다.
            var low = new RoomPlayer();
            var first = new RoomPlayer();
            var second = new RoomPlayer();
            var rules = new ScoreRules { Failed = 10 };
            var noDevices = Array.Empty<PlacedDevice>();
            rules.Settle(new[] { first, second }, noDevices);
            rules.Failed = -3;
            var players = new[] { low, first, null, second };
            rules.Settle(players, noDevices);
            Assert.That(first.RoundScore, Is.EqualTo(-3));
            Assert.That(first.Score, Is.EqualTo(7));
            Assert.That(low.Score, Is.EqualTo(-3));
            Assert.That(ScoreRules.Ranking(players), Is.EqualTo(new[] { 1, 3, 0 }));
            Assert.That(ScoreRules.Ranking(new RoomPlayer[16]), Is.Empty);
        }
    }
}
