using NUnit.Framework;
using UnityEngine;
using NVector3 = System.Numerics.Vector3;

namespace WhoPutThatThere.Tests
{
    public sealed class NetworkMotorTests
    {
        private const float Tick = 1f / 30f;
        private static readonly Vector3 Origin = new Vector3(140f, 80f, 140f);
        private CharacterController capsule;
        private PlayerMotor motor;

        [SetUp]
        public void SetUp()
        {
            var player = new GameObject("NetworkRunner");
            player.layer = 2;
            player.transform.position = Origin;
            capsule = player.AddComponent<CharacterController>();
            motor = player.AddComponent<PlayerMotor>();
        }

        [TearDown]
        public void TearDown()
        {
            motor.gameObject.SetActive(false);
            Object.Destroy(motor.gameObject);
        }

        [Test]
        public void RestoreRetainsPhysicsAndTimers()
        {
            var source = new RunnerPose
            {
                Position = PlayerMotor.ToNumerics(Origin + Vector3.left), Yaw = 315f, Grounded = true, UsedDive = true,
                Velocity = NVector3.UnitZ, Planar = NVector3.UnitX, Vertical = -2f,
                Coyote = 0.1f, Buffer = 0.05f, Stun = 0.4f, Dive = 0.2f, Recovery = 0.3f
            };
            motor.RestorePose(source);
            var restored = motor.CapturePose();
            Assert.That(capsule.enabled, Is.True);
            Assert.That(restored.Position, Is.EqualTo(source.Position));
            Assert.That(Mathf.DeltaAngle(restored.Yaw, source.Yaw), Is.EqualTo(0f).Within(0.001f));
            Assert.That(restored.Velocity, Is.EqualTo(source.Velocity));
            Assert.That(restored.Planar, Is.EqualTo(source.Planar));
            Assert.That(restored.Vertical, Is.EqualTo(source.Vertical));
            Assert.That(restored.Coyote, Is.EqualTo(source.Coyote));
            Assert.That(restored.Buffer, Is.EqualTo(source.Buffer));
            Assert.That(restored.Stun, Is.EqualTo(source.Stun));
            Assert.That(restored.Dive, Is.EqualTo(source.Dive));
            Assert.That(restored.Recovery, Is.EqualTo(source.Recovery));
            Assert.That(restored.Grounded && restored.UsedDive, Is.True);
        }

        [Test]
        public void ReplayFromMidDiveResumesRecoveryAndRejectsSecondAirDive()
        {
            var dive = new PlayerCommand(Vector3.right, false, false, true);
            motor.Simulate(dive, Tick);
            var confirmed = motor.CapturePose();
            Assert.That(confirmed.Dive, Is.GreaterThan(0f));
            var expected = Replay();
            motor.Respawn(Origin, Quaternion.identity);
            motor.RestorePose(confirmed);
            var actual = Replay();
            Assert.That(NVector3.Distance(expected.Position, actual.Position), Is.LessThan(0.001f));
            Assert.That(NVector3.Distance(expected.Velocity, actual.Velocity), Is.LessThan(0.001f));
            Assert.That(motor.CanControl, Is.True);
            motor.Simulate(dive, Tick);
            Assert.That(motor.IsDiving, Is.False);
        }

        private RunnerPose Replay()
        {
            var turn = new PlayerCommand(Vector3.forward, true, false, false);
            for (int i = 0; i < 20; ++i) motor.Simulate(turn, Tick);
            return motor.CapturePose();
        }

        [Test]
        public void DisplayUpdatesAnimationWithoutEnablingRemotePhysics()
        {
            capsule.enabled = false;
            var remote = new RunnerPose
            {
                Position = PlayerMotor.ToNumerics(Origin + Vector3.forward),
                Yaw = 90f, Velocity = NVector3.UnitX, Dive = 0.1f
            };
            motor.DisplayPose(remote);
            Assert.That(capsule.enabled, Is.False);
            Assert.That(motor.transform.position, Is.EqualTo(Origin + Vector3.forward));
            Assert.That(motor.transform.forward.x, Is.EqualTo(1f).Within(0.001f));
            Assert.That(motor.Velocity, Is.EqualTo(Vector3.right));
            Assert.That(motor.IsDiving, Is.True);
        }
    }
}
