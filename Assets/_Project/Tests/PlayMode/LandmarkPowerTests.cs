#if UNITY_EDITOR
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace WhoPutThatThere.Tests
{
    public sealed class LandmarkPowerTests
    {
        private PlayerMotor runner;

        [SetUp]
        public void Begin()
        {
            const string path = "Assets/_Project/Prefabs/Characters/WhoPutThatThereRunner.prefab";
            runner = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path)).GetComponent<PlayerMotor>();
            runner.AllowAirJump = false;
        }

        [TearDown]
        public void End()
        {
            runner.gameObject.SetActive(false);
            Object.Destroy(runner.gameObject);
        }

        private RunnerPose Move(LandmarkPower power, float vertical = 0, bool jump = false,
            bool dive = false, bool sprint = true, bool coyote = false, int ticks = 1)
        {
            runner.Respawn(Vector3.one * 500, Quaternion.identity);
            var state = runner.CapturePose();
            state.Vertical = vertical;
            state.Coyote = coyote ? .1f : 0;
            runner.RestorePose(state);
            for (int i = 0; i < ticks; ++i)
                runner.SimulatePowered(new PlayerCommand(Vector3.forward, sprint, jump && i == 0, dive && i == 0),
                    NetworkRace.Step, default, true, power);
            return runner.CapturePose();
        }

        [Test]
        public void BubbleConsumesExactlyOneAirJumpWithoutUnlockingItPermanently()
        {
            var first = Move(LandmarkPower.Bubble, -1, jump: true);
            Assert.IsTrue(first.AirJumpUsed);
            Assert.Greater(first.Vertical, 0);
            runner.SimulatePowered(new PlayerCommand(Vector3.forward, true, true, false),
                NetworkRace.Step, default, true, LandmarkPower.Bubble);
            Assert.Less(runner.CapturePose().Vertical, first.Vertical);
            Assert.IsFalse(runner.AllowAirJump);
            Assert.Less(Move(LandmarkPower.None, -1, jump: true).Vertical, 0);
        }

        [Test]
        public void FallControlDependsOnVelocityAndSprint()
        {
            Assert.Greater(Move(LandmarkPower.Wings, -3).Vertical, Move(LandmarkPower.None, -3).Vertical);
            Assert.AreEqual(Move(LandmarkPower.Wings, -3, sprint: false).Vertical, Move(LandmarkPower.None, -3).Vertical);
            Assert.Greater(Move(LandmarkPower.Pause).Vertical, Move(LandmarkPower.None).Vertical);
            Assert.AreEqual(Move(LandmarkPower.Pause, 5).Vertical, Move(LandmarkPower.None, 5).Vertical);
            Assert.Greater(Move(LandmarkPower.Moon, 5).Vertical, Move(LandmarkPower.None, 5).Vertical);
            Assert.That(Move(LandmarkPower.Chute, -12, ticks: 12).Vertical, Is.EqualTo(-4.2f).Within(.01f));
        }

        [Test]
        public void PoweredLaunchesAndSteeringUseSharedMotor()
        {
            Assert.Greater(Move(LandmarkPower.Spring, jump: true, coyote: true).Vertical,
                Move(LandmarkPower.None, jump: true, coyote: true).Vertical);
            Assert.Greater(Move(LandmarkPower.Comet, dive: true).Planar.Z, Move(LandmarkPower.None, dive: true).Planar.Z);
            Assert.Less(Move(LandmarkPower.Plunge, dive: true).Vertical, -8);
            Assert.Greater(Move(LandmarkPower.Magnet).Planar.Z, Move(LandmarkPower.None).Planar.Z);
            Assert.Greater(Move(LandmarkPower.Rush, ticks: 35).Planar.Z, Move(LandmarkPower.None, ticks: 35).Planar.Z);
        }
    }
}
#endif
