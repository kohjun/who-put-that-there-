#if UNITY_EDITOR
using NUnit.Framework;
using UnityEngine;

namespace WhoPutThatThere.Tests
{
    public sealed class AwardShowTests
    {
        [TestCase(1)]
        [TestCase(3)]
        [TestCase(5)]
        public void OnlyLastSettlementOpensTheatre(int rounds)
        {
            foreach (RoomState state in System.Enum.GetValues(typeof(RoomState)))
            {
                Assert.IsFalse(AwardShow.Plays(state, rounds, rounds, true));
                for (int round = 0; round <= rounds; round++)
                    Assert.AreEqual(state == RoomState.RoundResult && round == rounds,
                        AwardShow.Plays(state, round, rounds, false));
            }
            Assert.AreEqual(0, AwardShow.Age(RoomSession.ResultsDuration + 1));
            Assert.AreEqual(2, AwardShow.Age(RoomSession.ResultsDuration - 2));
            Assert.AreEqual((float)RoomSession.ResultsDuration, AwardShow.Age(0));
        }

        [Test]
        public void PlatesClearControlsAndRivalsDuringAscent()
        {
            Assert.Greater(AwardShow.Lift(2, .42f), AwardShow.Lift(1, .42f));
            Assert.Greater(AwardShow.Lift(1, .84f), AwardShow.Lift(0, .84f));
            var button = new Rect(1046, 648, 200, 54);
            for (int count = 1; count <= 3; ++count)
            for (int frame = 0; frame < 420; frame++)
            {
                float time = frame / 60f;
                Rect Plate(int rank) => AwardShow.Plate(AwardShow.Position(rank, count, time), 1280, 720);
                for (int i = 0; i < count; ++i)
                {
                    var p = Plate(i);
                    Assert.That(p.xMin, Is.GreaterThan(0));
                    Assert.That(p.xMax, Is.LessThan(1280));
                    Assert.That(p.yMin, Is.GreaterThan(370));
                    if (time > 2) Assert.That(p.yMax, Is.LessThan(640));
                    if (p.yMax <= 640) Assert.IsFalse(p.Overlaps(button));
                    for (int j = 0; j < i; j++) Assert.IsFalse(p.Overlaps(Plate(j)));
                }
            }
        }

        [Test]
        public void CupIsACompleteTwoHandledMeshInsideItsSlot()
        {
            var mesh = TrophyStage.Cup();
            try
            {
                Assert.That(mesh.vertexCount, Is.InRange(1000, 14000));
                Assert.AreEqual(mesh.vertexCount, mesh.uv.Length);
                Assert.That(mesh.bounds.min.x, Is.LessThan(-.71f));
                Assert.That(mesh.bounds.max.x, Is.GreaterThan(.71f));
                Assert.That(mesh.bounds.max.y * 1.22f + 2.61f, Is.LessThan(3.6f));
                Assert.That(mesh.bounds.min.y * 1.22f + 2.49f, Is.GreaterThan(1.65f));
            }
            finally { Object.Destroy(mesh); }
        }

        [Test]
        public void EveryShopModelShowsTheTopOfItsBaseDuringRotation()
        {
            for (int i = 0; i < DeviceSpec.Count; i++)
                for (int turn = 0; turn <= 54; turn++)
                {
                    var top = DeviceDisplay.Orientation((DeviceKind)i, turn) * Vector3.up;
                    Assert.Less(top.z, -.4f, ((DeviceKind)i).ToString());
                }
        }

        [Test]
        public void NineModelsKeepShelfOrderAndBothLanguages()
        {
            var old = UiLanguage.English;
            try
            {
                foreach (bool english in new[] { false, true })
                {
                    UiLanguage.English = english;
                    Assert.AreEqual(DeviceSpec.Count, BuildText.CardHints.Length);
                    foreach (var hint in BuildText.CardHints)
                    {
                        Assert.IsNotEmpty(hint);
                        Assert.IsFalse(hint.Contains(@"\n"));
                        Assert.LessOrEqual(hint.Split('\n').Length, 2);
                    }
                }
                for (int i = 0; i < BuildController.ShopSize; i++)
                {
                    var area = DeviceDisplay.Source(i);
                    Assert.AreEqual(i % 3, Mathf.FloorToInt(area.center.x * 3));
                    Assert.AreEqual(i / 3, Mathf.FloorToInt((1 - area.center.y) * 3));
                    Assert.That(area.width * area.height, Is.EqualTo(1f / 9).Within(.00001f));
                }
            }
            finally { UiLanguage.English = old; }
        }
    }
}
#endif
