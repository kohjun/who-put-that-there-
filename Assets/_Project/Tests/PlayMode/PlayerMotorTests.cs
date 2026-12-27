using NUnit.Framework;
using UnityEngine;

namespace WhoPutThatThere.Tests
{
    public sealed class PlayerMotorTests
    {
        private const float Dt = 1f / 60f;
        private static readonly Vector3 Origin = new Vector3(125f, 50f, 125f);
        private static readonly PlayerCommand Jump = new PlayerCommand(Vector3.zero, false, true, false);
        private GameObject root;
        private BoxCollider floor;
        private PlayerMotor motor;

        [SetUp]
        public void SetUp()
        {
            // 실제 테스트 씬의 충돌체와 겹치지 않게 별도 위치에서 검사한다.
            root = new GameObject("MotorFixture");
            floor = Child("Floor", Origin - Vector3.up * 0.5f).AddComponent<BoxCollider>();
            floor.size = new Vector3(60f, 1f, 60f);
            var player = Child("Runner", Origin + Vector3.up * 0.05f);
            player.layer = 2;
            var controller = player.AddComponent<CharacterController>();
            controller.height = 1.7f;
            controller.radius = 0.38f;
            controller.center = Vector3.up * 0.85f;
            controller.skinWidth = 0.04f;
            controller.minMoveDistance = 0f;
            motor = player.AddComponent<PlayerMotor>();
            Physics.SyncTransforms();
        }

        [TearDown]
        public void TearDown()
        {
            root.SetActive(false);
            Object.Destroy(root);
        }

        [Test]
        public void JumpReachesConfiguredHeightAndLands()
        {
            Advance(5);
            Assert.That(motor.IsGrounded, Is.True);
            float start = motor.transform.position.y;
            motor.Simulate(Jump, Dt);
            Assert.That(motor.IsGrounded, Is.False);
            Advance(21);
            Assert.That(motor.transform.position.y - start, Is.EqualTo(1.75f).Within(0.12f));
            Advance(40);
            Assert.That(motor.IsGrounded, Is.True);
            Assert.That(motor.transform.position.y, Is.EqualTo(start).Within(0.1f));
        }

        [Test]
        public void CoyoteTimeAllowsJumpJustAfterSupportDisappears()
        {
            Advance(5);
            floor.enabled = false;
            Physics.SyncTransforms();
            Advance(3);
            Assert.That(motor.Velocity.y, Is.LessThan(0f));
            motor.Simulate(Jump, Dt);
            Assert.That(motor.Velocity.y, Is.GreaterThan(8f));
        }

        [Test]
        public void JumpBufferedWhileFallingFiresAtLanding()
        {
            motor.Respawn(Origin + Vector3.up, Quaternion.identity);
            Advance(14);
            motor.Simulate(Jump, Dt);
            Assert.That(motor.Velocity.y, Is.LessThan(0f));
            Advance(7);
            Assert.That(motor.Velocity.y, Is.GreaterThan(5f));
        }

        [Test]
        public void DiveHasBurstAndRecovery()
        {
            Advance(5);
            motor.Simulate(new PlayerCommand(Vector3.forward, false, false, true), Dt);
            Assert.That(motor.IsDiving, Is.True);
            Advance(6);
            Assert.That(motor.transform.position.z - Origin.z, Is.GreaterThan(1f));
            Advance(13);
            Assert.That(motor.IsDiving, Is.False);
            Assert.That(motor.CanControl, Is.False);
            Advance(20);
            Assert.That(motor.CanControl, Is.True);
        }

        [Test]
        public void FallingAfterKnockbackAndRespawnClearMotion()
        {
            Advance(5);
            floor.enabled = false;
            Physics.SyncTransforms();
            motor.ApplyKnockback(Vector3.right * 5f, 2f);
            Advance(60);
            Assert.That(motor.IsStunned, Is.True);
            Assert.That(motor.transform.position.y, Is.LessThan(Origin.y - 10f));
            Assert.That(motor.transform.position.x, Is.GreaterThan(Origin.x + 4f));
            motor.Respawn(Origin, Quaternion.identity);
            Assert.That(motor.CanControl, Is.True);
            Assert.That(motor.Velocity, Is.EqualTo(Vector3.zero));
            Assert.That(motor.transform.position, Is.EqualTo(Origin));
        }

        [Test]
        public void StandingPlayerMovesWithPlatform()
        {
            Advance(5);
            var start = motor.transform.position;
            floor.transform.position += Vector3.right * 1.25f;
            Physics.SyncTransforms();
            Advance(1);
            Assert.That(motor.transform.position.x - start.x, Is.EqualTo(1.25f).Within(0.05f));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void DisabledPlatformCannotCarryItsFormerRider(bool disableObject)
        {
            Advance(5);
            Assert.That(motor.IsGrounded, Is.True);
            var start = motor.transform.position;
            if (disableObject) floor.gameObject.SetActive(false);
            else floor.enabled = false;
            floor.transform.position += Vector3.right * 3;
            Physics.SyncTransforms();
            Advance(1);
            Assert.That(motor.transform.position.x, Is.EqualTo(start.x).Within(.01f));
            Assert.That(motor.IsGrounded, Is.False);
        }

        [TestCase(true)]
        [TestCase(false)]
        public void SprintAndBrakeRespectSurface(bool ice)
        {
            if (ice) floor.gameObject.AddComponent<PlayerSurface>();
            Advance(120, new PlayerCommand(Vector3.forward, true, false, false));
            Assert.That(motor.Velocity.z, Is.EqualTo(8.6f).Within(0.2f));
            Advance(10);
            if (ice) Assert.That(motor.Velocity.z, Is.GreaterThan(6f));
            else Assert.That(motor.Velocity.z, Is.LessThan(2f));
        }

        [Test]
        public void CameraStaysInFrontOfWall()
        {
            var rig = Child("Camera", Origin);
            var lens = rig.AddComponent<Camera>();
            lens.enabled = false;
            lens.nearClipPlane = 0.06f;
            var view = rig.AddComponent<RaceCamera>();
            view.Configure(motor.transform);
            view.Snap();
            Assert.That(rig.transform.position.z - Origin.z, Is.LessThan(-4f));
            var wall = Child("Wall", Origin + new Vector3(0f, 2f, -2.5f)).AddComponent<BoxCollider>();
            wall.size = new Vector3(6f, 6f, 0.5f);
            Physics.SyncTransforms();
            view.Snap();
            Assert.That(rig.transform.position.z - Origin.z, Is.InRange(-2.2f, -1f));
        }

        [Test]
        public void CameraCannotSkipWallAlreadyInsideProbeRadius()
        {
            var rig = Child("CloseCamera", Origin);
            var lens = rig.AddComponent<Camera>();
            lens.enabled = false;
            lens.nearClipPlane = .5f;
            lens.aspect = 16f / 9;
            var view = rig.AddComponent<RaceCamera>();
            view.Configure(motor.transform);
            // 벽의 앞면은 피벗에서 0.5m다. 캐릭터는 벽 앞, 카메라 검사 구체는 벽과 겹친다.
            var wall = Child("CloseWall", Origin + new Vector3(0, 2, -.7f)).AddComponent<BoxCollider>();
            wall.size = new Vector3(6, 6, .4f);
            Physics.SyncTransforms();
            view.Snap();
            Assert.That(rig.transform.position.z, Is.GreaterThan(wall.bounds.max.z));
        }

        private GameObject Child(string name, Vector3 position)
        {
            var child = new GameObject(name);
            child.transform.SetParent(root.transform, false);
            child.transform.position = position;
            return child;
        }

        private void Advance(int frames, PlayerCommand command = default)
        {
            for (int i = 0; i < frames; ++i)
                motor.Simulate(command, Dt);
        }
    }
}
