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

        [TestCase(false, 5.8f)]
        [TestCase(true, 8.6f)]
        public void FinalBoostChangesOnlyActiveRunSpeedAndJumpHeight(bool sprint, float speed)
        {
            Advance(5);
            var command = new PlayerCommand(Vector3.forward, sprint, false, false);
            for (int i = 0; i < 30; ++i) motor.Simulate(command, Dt, boosted: true);
            Assert.That(motor.Velocity.z, Is.EqualTo(speed * 1.2f).Within(.03f));
            float start = motor.transform.position.y;
            motor.Simulate(Jump, Dt, boosted: true);
            Advance(25);
            Assert.That(motor.transform.position.y - start, Is.EqualTo(1.75f * 1.35f).Within(.12f));
            Advance(45);
            for (int i = 0; i < 30; ++i) motor.Simulate(command, Dt);
            Assert.That(motor.Velocity.z, Is.EqualTo(speed).Within(.03f));
            motor.Simulate(Jump, Dt);
            Advance(21);
            Assert.That(motor.transform.position.y - start, Is.EqualTo(1.75f).Within(.12f));
        }

        [Test]
        public void ExternalMotionStopsAtWallAndDoesNotAccumulateOnExit()
        {
            Advance(5);
            var wall = Child("Rail", Origin + new Vector3(2, 1, 0)).AddComponent<BoxCollider>();
            wall.size = new Vector3(.2f, 2, 5);
            Physics.SyncTransforms();
            for (int i = 0; i < 30; ++i) motor.Simulate(default, Dt, Vector3.right * 8f);
            Assert.That(motor.transform.position.x - Origin.x, Is.InRange(1.4f, 1.7f));
            wall.enabled = false;
            Advance(5);
            Assert.That(motor.Velocity.x, Is.EqualTo(0).Within(.02f));
            Assert.That(motor.transform.position.x - Origin.x, Is.InRange(1.4f, 1.7f));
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
        public void LandingOnLastSubstepGrantsGraceEvenIfFloorImmediatelyBreaks()
        {
            motor.Respawn(Origin + Vector3.up, Quaternion.identity);
            for (int i = 0; i < 30 && !motor.IsGrounded; i++) Advance(1);
            var landed = motor.CapturePose();
            Assert.That(landed.Grounded, Is.True);
            Assert.That(landed.Vertical, Is.Zero);
            Assert.That(landed.Coyote, Is.GreaterThan(0f));
            floor.enabled = false;
            Physics.SyncTransforms();
            motor.Simulate(Jump, Dt);
            Assert.That(motor.CapturePose().Vertical, Is.GreaterThan(8f));
        }

#if UNITY_EDITOR
        [TestCase(6f)]
        [TestCase(8f)]
        public void DiagonalTravelOnInclinePreservesHeadingAndSpeed(float run)
        {
            var normal = new Vector3(0f, run, -2f).normalized;
            foreach (float direction in new[] { -1f, 1f })
            {
                var command = new Vector3(1f, 0f, direction).normalized * 8.6f;
                var tangent = PlayerMotor.GroundVelocity(command, normal);
                Assert.That(Vector3.Dot(tangent, normal), Is.EqualTo(0f).Within(.0001f));
                Assert.That(tangent.magnitude, Is.EqualTo(command.magnitude).Within(.0001f));
                Assert.That(tangent.z, Is.EqualTo(tangent.x * direction).Within(.0001f));
                Assert.That(tangent.y * direction, Is.GreaterThan(0f));
            }
        }
#endif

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
        public void LowLedgeBesideFootDoesNotHideWalkableFloorDuringTakeoff()
        {
            // 발끝에서 32cm 옆의 단차 모서리가 구 검사에 먼저 닿을 수 있다.
            var ledge = Child("Ledge", Origin + new Vector3(.42f, -.015f, 0)).AddComponent<BoxCollider>();
            ledge.size = new Vector3(.2f, .5f, 2f);
            Physics.SyncTransforms();
            motor.Simulate(Jump, Dt);
            Assert.That(motor.CapturePose().Vertical, Is.GreaterThan(8f));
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
        public void LandedDiveBrakesDuringRecoveryAndReplaysFromConfirmedPose()
        {
            Advance(5);
            motor.Simulate(new PlayerCommand(Vector3.forward, false, false, true), Dt);
            Advance(20);
            var confirmed = motor.CapturePose();
            Assert.That(confirmed.Grounded, Is.True);
            Assert.That(confirmed.Recovery, Is.EqualTo(.28f + .23f - 21 * Dt).Within(.0001f));
            Assert.That(confirmed.Planar.Z, Is.InRange(8f, 11.5f));
            Assert.That(motor.CanControl, Is.False);
            Advance(6);
            var expected = motor.CapturePose();
            Assert.That(expected.Planar.Z, Is.LessThan(confirmed.Planar.Z));
            motor.RestorePose(confirmed);
            Advance(6);
            var actual = motor.CapturePose();
            Assert.That(actual.Planar.Z, Is.EqualTo(expected.Planar.Z).Within(.001f));
            Assert.That(actual.Position.Z, Is.EqualTo(expected.Position.Z).Within(.01f));
        }

        [TestCase(false)]
        [TestCase(true)]
        public void GroundedStunSlidesWithFloorFrictionButRejectsInputs(bool ice)
        {
            Advance(5);
            motor.SetGrip(ice ? .15f : 1f, ice ? .06f : 1f);
            motor.ApplyKnockback(Vector3.right * 8f, 1f);
            Advance(20, new PlayerCommand(Vector3.left, true, true, true));
            var pose = motor.CapturePose();
            Assert.That(motor.IsStunned, Is.True);
            Assert.That(motor.IsDiving, Is.False);
            Assert.That(pose.Grounded, Is.True);
            Assert.That(pose.Buffer, Is.Zero);
            Assert.That(pose.Planar.X, Is.EqualTo(ice ? 7.76f : 4f).Within(.02f));
        }

        [Test]
        public void ImpactAtWallKeepsSlideButDoesNotRelaunchWhenWallDisappears()
        {
            Advance(5);
            var wall = Child("Wall", Origin + new Vector3(1.2f, 1.8f, 0f)).AddComponent<BoxCollider>();
            wall.size = new Vector3(.5f, 4f, 6f);
            Physics.SyncTransforms();
            motor.ApplyKnockback(new Vector3(10f, 0f, 6f), .7f);
            Advance(10);
            var slide = motor.CapturePose();
            Assert.That(slide.Planar.X, Is.EqualTo(0f).Within(.1f));
            Assert.That(slide.Planar.Z, Is.GreaterThan(1f));
            wall.enabled = false;
            Physics.SyncTransforms();
            Advance(3);
            Assert.That(motor.transform.position.x, Is.EqualTo(slide.Position.X).Within(.02f));
            Assert.That(motor.transform.position.z, Is.GreaterThan(slide.Position.Z));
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

        [Test]
        public void LaunchFromMovingFloorAddsMomentumOnceThenRespawnClearsIt()
        {
            Advance(5);
            floor.transform.position += Vector3.right * (3f * Dt);
            Physics.SyncTransforms();
            Advance(1);
            Assert.That(motor.CapturePose().Planar.X, Is.Zero);
            motor.ApplyKnockback(Vector3.up * 4f, .2f);
            motor.ApplyKnockback(Vector3.forward, .2f);
            var pose = motor.CapturePose();
            Assert.That(pose.Grounded, Is.False);
            Assert.That(pose.Planar.X, Is.EqualTo(3f).Within(.03f));
            Assert.That(pose.Planar.Z, Is.EqualTo(1f).Within(.01f));
            Assert.That(pose.Vertical, Is.EqualTo(4f));
            motor.Respawn(Origin + Vector3.up * .05f, Quaternion.identity);
            Advance(1);
            motor.Simulate(Jump, Dt);
            Assert.That(motor.CapturePose().Planar.X, Is.Zero);
        }

        [Test]
        public void LargePlatformDisplacementDoesNotBecomeUnlimitedLaunchSpeed()
        {
            Advance(5);
            floor.transform.position += Vector3.right * 1.25f;
            Physics.SyncTransforms();
            motor.Simulate(Jump, Dt);
            Assert.That(motor.CapturePose().Planar.X, Is.EqualTo(15f).Within(.01f));
            Assert.That(motor.transform.position.x - Origin.x, Is.EqualTo(1.25f).Within(.05f));
        }

        [Test]
        public void WalkingOverEdgeRetainsPlatformMotionForCoyoteJump()
        {
            floor.size = new Vector3(6, 1, 2);
            Physics.SyncTransforms();
            Advance(5);
            var forward = new PlayerCommand(Vector3.forward, false, false, false);
            for (int i = 0; i < 40 && motor.IsGrounded; ++i)
            {
                floor.transform.position += Vector3.right * (3f * Dt);
                Physics.SyncTransforms();
                motor.Simulate(forward, Dt);
            }
            Assert.That(motor.IsGrounded, Is.False);
            Assert.That(motor.CapturePose().Planar.X, Is.EqualTo(3f).Within(.03f));
            motor.Simulate(Jump, Dt);
            Assert.That(motor.CapturePose().Vertical, Is.GreaterThan(8f));
            Assert.That(motor.CapturePose().Planar.X, Is.InRange(2.8f, 3.05f));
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
