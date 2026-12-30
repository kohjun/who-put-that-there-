#if UNITY_EDITOR
using NUnit.Framework;
using UnityEngine;

namespace WhoPutThatThere.Tests
{
    public sealed class CeremonyTests
    {
        [TestCase(false)]
        [TestCase(true)]
        public void SpecialPrizesUseFinalRoundPointsAndStrictOvertakes(bool english)
        {
            bool previous = UiLanguage.English;
            try
            {
                UiLanguage.English = english;
                var players = new RoomPlayer[RoomSession.Capacity];
                // 누적 70점에서 170점으로 올라간 주자가 120점, 90점이었던 두 명을 추월한다.
                players[15] = new RoomPlayer { Score = 170, Breakdown = new ScoreBreakdown { Base = 100 } };
                players[6] = new RoomPlayer { Score = 155,
                    Breakdown = new ScoreBreakdown { Hit = 15, Trap = 20 } };
                players[4] = new RoomPlayer { Score = 125, Breakdown = new ScoreBreakdown { Hit = 5, Leader = 30 } };
                players[0] = new RoomPlayer { Score = 70 };
                int[] order = { 15, 6, 4, 0 };
                var first = SpecialPrize.Pick(players, order);
                var second = SpecialPrize.Pick(players, order, first);
                Assert.AreEqual(6, first.Slot);
                Assert.AreEqual(PrizeKind.Traps, first.Kind);
                var card = new PrizeCard(first);
                Assert.AreEqual(english ? "35 pts" : "35점", card.Result);
                Assert.AreEqual(15, second.Slot);
                Assert.AreEqual(PrizeKind.Comeback, second.Kind);
                Assert.AreEqual(english ? "Passed 2" : "2명 추월", new PrizeCard(second).Result);
                Assert.AreEqual(170, players[15].Score);
                UiLanguage.English = !english;
                Assert.AreEqual(english ? "함정왕" : "Trap ace", card.Title);
                Assert.AreEqual(english ? "35점" : "35 pts", card.Result);
            }
            finally { UiLanguage.English = previous; }
        }

        [Test]
        public void CeremonyClipsResolveWithoutFallback()
        {
            using var bank = new SfxBank();
            foreach (CeremonyCue cue in System.Enum.GetValues(typeof(CeremonyCue)))
            {
                var clip = bank.Cue(cue);
                Assert.AreEqual(cue.ToString(), clip.name);
                Assert.AreEqual(48000, clip.frequency);
                Assert.AreEqual(1, clip.channels);
                Assert.AreSame(Resources.Load<AudioClip>("Ceremony/" + cue), clip);
            }
        }

        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void CameraKeepsPlatesAndCupClearOfPrizes(int count)
        {
            var scene = new Rect(0, 0, 1280, 720);
            var left = MatchHud.PrizePanel(scene, false, 1);
            var right = MatchHud.PrizePanel(scene, true, 1);
            Assert.AreNotEqual(new AwardCamera(0).Position, new AwardCamera(2.9f).Position);
            for (int frame = 0; frame < 420; frame++)
            {
                float time = frame / 60f;
                var camera = new AwardCamera(time);
                Rect Plate(int rank) => camera.Plate(AwardShow.Position(rank, count, time), 1280, 720);
                for (int seat = 0; seat < count; ++seat)
                {
                    var p = Plate(seat);
                    Assert.Greater(p.xMin, 0);
                    Assert.Less(p.xMax, scene.width);
                    Assert.Greater(p.yMin, left.yMax);
                    if (time > 2) Assert.Less(p.yMax, 640);
                    for (int j = 0; j < seat; j++) Assert.IsFalse(p.Overlaps(Plate(j)));
                }
                if (time < 2.9f) continue;
                var cup = new Vector3(AwardShow.Position(0, count, time).x, 2.55f, 4.77f);
                float x = 640 + (Quaternion.Inverse(camera.Rotation) * (cup - camera.Position)).x * camera.Zoom * 100;
                Assert.Greater(x - 100, left.xMax);
                Assert.Less(x + 100, right.xMin);
            }
        }
    }
}
#endif
