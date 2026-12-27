#if UNITY_EDITOR
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace WhoPutThatThere.Tests
{
    // Setup Project가 만든 두 프리팹을 실제 게임과 같은 명령으로 조작한다.
    public sealed class SkyFactoryPlayTests
    {
        private const float Dt = 1f / 60;
        private RaceCourse course;
        private PlayerMotor motor;
        private SoloTrial trial;
        private GameObject fixture;

        [SetUp]
        public void LoadCourse()
        {
            fixture = new GameObject("TrialFixture");
            fixture.transform.position = new Vector3(500, 0, 0);
            course = Spawn<RaceCourse>("Environment/SkyFactory");
            motor = Spawn<PlayerMotor>("Characters/WhoPutThatThereRunner");
            var rig = new GameObject("CameraRig");
            rig.transform.SetParent(fixture.transform, false);
            var lens = rig.AddComponent<Camera>();
            lens.enabled = false;
            var view = rig.AddComponent<RaceCamera>();
            view.Configure(motor.transform);
            var controls = motor.gameObject.AddComponent<LocalPlayerInput>();
            controls.Configure(motor, view);
            controls.enabled = false;
            trial = fixture.AddComponent<SoloTrial>();
            trial.Configure(course, motor, view, controls);
            Physics.SyncTransforms();
            trial.Restart();
            for (int i = 0; i < 10; i++) Step(default);
            Assert.That(motor.IsGrounded, Is.True);
        }

        private T Spawn<T>(string path) where T : Component
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/" + path + ".prefab");
            Assert.That(prefab, Is.Not.Null, "Setup Project가 필요합니다.");
            return Object.Instantiate(prefab, fixture.transform, false).GetComponent<T>();
        }

        [TearDown]
        public void Cleanup()
        {
            fixture.SetActive(false);
            Object.Destroy(fixture);
        }

        [Test]
        public void FallReturnsRunnerToSpawnAndKeepsClock()
        {
            Go(0, 3);
            motor.Respawn(course.Spawn.position + Vector3.down * 15, Quaternion.identity);
            trial.Tick(Dt);
            Assert.That(motor.transform.position, Is.EqualTo(course.Spawn.position));
            Assert.That(trial.Clock.Falls, Is.EqualTo(1));
            Assert.That(trial.Clock.State, Is.EqualTo(TrialClock.Stage.Running));
            Assert.That(trial.Clock.Seconds, Is.Positive);
        }

        [Test]
        public void SoloDiveAcrossGoalEdgeStopsAtFinishAndLands()
        {
            motor.Respawn(course.Goal.transform.position + new Vector3(9f, .1f, 0), Quaternion.identity);
            Step(new PlayerCommand(Vector3.right, false, false, true));
            Assert.That(trial.Clock.State, Is.EqualTo(TrialClock.Stage.Finished));
            Assert.That(motor.IsDiving, Is.False);
            float x = motor.transform.position.x;
            double time = trial.Clock.Seconds;
            for (int i = 0; i < 90; ++i) Step(default);
            Assert.That(motor.IsGrounded, Is.True);
            Assert.That(motor.transform.position.x, Is.EqualTo(x).Within(.02f));
            Assert.That(course.ContainsGoal(motor.Center), Is.True);
            Assert.That(trial.Clock.Seconds, Is.EqualTo(time));
            trial.Restart();
            Assert.That(motor.CanControl, Is.True);
            Assert.That(trial.Clock.Best, Is.EqualTo(time));
        }

        [Test]
        public void ImpactMovesOnlyThePresentationAndReleasesOnRespawn()
        {
            var visual = motor.GetComponentInChildren<RunnerVisual>();
            var position = motor.transform.position;
            motor.ApplyKnockback(new Vector3(9, 5, 2), .35f);
            visual.SendMessage("LateUpdate");
            Assert.That(visual.RagdollActive, Is.True);
            Assert.That(motor.transform.position, Is.EqualTo(position));
            Assert.That(motor.GetComponentInChildren<Rigidbody>(), Is.Null);
            Assert.That(motor.GetComponent<CharacterController>().enabled, Is.True);
            motor.Respawn(position, Quaternion.identity);
            visual.SendMessage("LateUpdate");
            Assert.That(visual.RagdollActive, Is.False);
        }

        [TestCase(-1)]
        [TestCase(0)]
        [TestCase(1)]
        public void WalkAndJumpToFinish(int lane)
        {
            JumpAt(6.2f);
            JumpAt(14.2f);
            JumpAt(21.7f);
            Go(0, 30);
            if (lane == 0)
            {
                for (int i = 0; i < 5; ++i) JumpAt(35.2f + i * 7.5f);
            }
            else
            {
                Go(lane * 11, 30);
                if (lane < 0)
                {
                    Go(-11, 47);
                    Go(-19, 47);
                    Go(-19, 57);
                    Go(-11, 57);
                }
                Go(lane * 11, 74);
            }
            Go(0, 74);
            JumpAt(93.2f);
            JumpAt(101.2f);
            Go(0, 112);
            Assert.That(trial.Clock.Falls, Is.Zero);
            Assert.That(trial.Clock.State, Is.EqualTo(TrialClock.Stage.Finished));
            trial.Restart();
            Assert.That(trial.Clock.State, Is.EqualTo(TrialClock.Stage.Ready));
            Assert.That(trial.Clock.Best, Is.Positive);
        }

        private void Step(PlayerCommand command)
        {
            motor.Simulate(command, Dt);
            trial.Tick(Dt);
        }

        private void JumpAt(float z)
        {
            Go(0, z);
            Assert.That(motor.IsGrounded, Is.True, "점프 직전 접지 실패 " + z);
            Step(new PlayerCommand(Vector3.forward, false, true, false));
        }

        private void Go(float x, float z)
        {
            Vector3 target = course.transform.TransformPoint(new Vector3(x, 0, z));
            for (int tick = 0; tick < 600; ++tick)
            {
                Vector3 delta = target - motor.transform.position;
                delta.y = 0;
                if (delta.sqrMagnitude < .12f * .12f || trial.Clock.State == TrialClock.Stage.Finished) return;
                Step(new PlayerCommand(delta.normalized, false, false, false));
                Assert.That(trial.Clock.Falls, Is.Zero, "이동 중 추락 " + target);
            }
            Assert.Fail("목표 지점에 도달하지 못했습니다. " + target);
        }
    }
}
#endif
