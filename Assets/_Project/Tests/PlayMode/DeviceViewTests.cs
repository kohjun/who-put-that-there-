#if UNITY_EDITOR
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace WhoPutThatThere.Tests
{
    public sealed class DeviceViewTests
    {
        private static readonly Vector3 Origin = new Vector3(160, 50, 160);
        private const float Tick = 1f / RoomSession.TickRate;
        private GameObject fixture;

        [SetUp]
        public void Prepare() => fixture = new GameObject("DeviceFixture");

        [TearDown]
        public void Cleanup()
        {
            fixture.SetActive(false);
            Object.Destroy(fixture);
        }

        private DeviceView Spawn(DeviceKind kind, DeviceSpec spec, bool preview = false, int owner = 2, bool exit = false)
        {
            var view = DeviceView.Spawn(kind, spec, owner, exit, preview);
            Assert.That(view, Is.Not.Null, kind + " 프리팹이 없습니다. Setup Project를 실행하세요.");
            view.transform.SetParent(fixture.transform, false);
            view.Show(Origin, 90, true, false, true);
            return view;
        }

        [TestCase(DeviceKind.MovingPlatform)]
        [TestCase(DeviceKind.RotatingHammer)]
        [TestCase(DeviceKind.TeleportPortal)]
        [TestCase(DeviceKind.FakeFloor)]
        [TestCase(DeviceKind.JumpPad)]
        [TestCase(DeviceKind.IceFloor)]
        [TestCase(DeviceKind.Fan)]
        [TestCase(DeviceKind.Conveyor)]
        [TestCase(DeviceKind.Cannon)]
        [TestCase(DeviceKind.Mine)]
        [TestCase(DeviceKind.Turntable)]
        [TestCase(DeviceKind.Pendulum)]
        [TestCase(DeviceKind.Punch)]
        [TestCase(DeviceKind.Crusher)]
        [TestCase(DeviceKind.ElectricFloor)]
        [TestCase(DeviceKind.SpeedPad)]
        [TestCase(DeviceKind.Banana)]
        [TestCase(DeviceKind.BlackHole)]
        [TestCase(DeviceKind.Lava)]
        [TestCase(DeviceKind.BlinkPlatform)]
        [TestCase(DeviceKind.Laser)]
        [TestCase(DeviceKind.Saw)]
        [TestCase(DeviceKind.StickyFloor)]
        [TestCase(DeviceKind.Bumper)]
        [TestCase(DeviceKind.MovingWall)]
        public void GeneratedDeviceAndPreviewHaveSeparateMaterialsAndCollision(DeviceKind kind)
        {
            var definition = DeviceDefinition.Load(kind);
            Assert.That(definition, Is.Not.Null, kind + " 설정이 없습니다. Setup Project를 실행하세요.");
            Assert.That(definition.Prefab, Is.Not.Null);
            Assert.That(definition.Spec.Valid(kind), Is.True);

            // 좌우 폭과 앞뒤 길이를 다르게 줘 회전한 지지면의 크기와 높이를 검사한다.
            var spec = definition.Spec;
            spec.Width = 2.5f;
            spec.Depth = 1.5f;
            var placed = Spawn(kind, spec);
            var surface = placed.GetComponentsInChildren<Collider>(true);
            if (kind == DeviceKind.MovingPlatform || kind == DeviceKind.FakeFloor || kind == DeviceKind.BlinkPlatform)
            {
                Assert.That(surface.Length, Is.EqualTo(1));
                Physics.SyncTransforms();
                Assert.That(surface[0].gameObject.layer, Is.Zero);
                Assert.That(surface[0].bounds.max.y, Is.EqualTo(Origin.y).Within(.001f));
                Assert.That(surface[0].bounds.size.x, Is.EqualTo(spec.Depth).Within(.001f));
                Assert.That(surface[0].bounds.size.z, Is.EqualTo(spec.Width).Within(.001f));
            }
            else Assert.That(surface, Is.Empty);

            var original = placed.GetComponentInChildren<Renderer>().sharedMaterial;
            var ghost = Spawn(kind, spec, true);
            Assert.That(ghost.GetComponentsInChildren<Collider>(true), Is.Empty);
            var part = ghost.GetComponentInChildren<Renderer>();
            var allowed = part.sharedMaterial;
            Assert.That(allowed.renderQueue, Is.EqualTo((int)RenderQueue.Transparent));
            var green = allowed.GetColor("_BaseColor");
            Assert.That(green.g, Is.GreaterThan(green.r));
            Assert.That(green.a, Is.InRange(.01f, .99f));
            ghost.Show(Origin, 0, true, false, false);
            var red = part.sharedMaterial.GetColor("_BaseColor");
            Assert.That(red.r, Is.GreaterThan(red.g));
            Assert.That(red.a, Is.InRange(.01f, .99f));
            Assert.That(placed.GetComponentInChildren<Renderer>().sharedMaterial, Is.SameAs(original));
            Assert.That(original, Is.Not.SameAs(allowed));
        }

        [Test]
        public void MachineTransformsAndBlinkCollisionReplayFromTheTick()
        {
            var fist = Spawn(DeviceKind.Punch, DeviceSpec.Default(DeviceKind.Punch));
            fist.Show(Origin, 90, false, false, true, 10);
            Assert.That(fist.transform.Find("Fist").position.x, Is.EqualTo(Origin.x + 2).Within(.001f));
            var laser = Spawn(DeviceKind.Laser, DeviceSpec.Default(DeviceKind.Laser));
            laser.Show(Origin, 0, false, false, true, 31);
            Assert.That(laser.transform.Find("Beam").gameObject.activeSelf, Is.False);
            laser.Show(Origin, 0, true, false, true, 60);
            Assert.That(laser.transform.Find("Beam").gameObject.activeSelf, Is.True);
            var platform = Spawn(DeviceKind.BlinkPlatform, DeviceSpec.Default(DeviceKind.BlinkPlatform));
            platform.Show(Origin, 0, false, false, true, 72);
            Assert.That(platform.GetComponent<BoxCollider>().enabled, Is.False);
            platform.Show(Origin, 0, true, false, true, 102);
            Assert.That(platform.GetComponent<BoxCollider>().enabled, Is.True);
        }

        [Test]
        public void ConveyorMarksKeepSpacingAndSpeedAfterLoadingAndResizingPrefab()
        {
            var spec = DeviceSpec.Default(DeviceKind.Conveyor);
            spec.Depth = 3.5f;
            var belt = Spawn(DeviceKind.Conveyor, spec);
            var marks = belt.transform.Find("Body/BeltMarks");
            Assert.That(marks.childCount, Is.EqualTo(4));
            var first = marks.GetChild(0);
            float x = first.position.x;
            Assert.That(marks.GetChild(1).position.x - x, Is.EqualTo(spec.Depth / 4).Within(.001f));
            belt.Show(Origin, 90, true, false, true, 1);
            Assert.That(first.position.x - x, Is.EqualTo(spec.Speed * Tick).Within(.001f));
        }

        [Test]
        public void CannonPendulumAndMineDisplayTheSameTickAsTheSimulation()
        {
            var cannon = DeviceSpec.Default(DeviceKind.Cannon);
            var gun = Spawn(DeviceKind.Cannon, cannon);
            gun.Show(Origin, 90, false, false, true, 7);
            var ball = gun.transform.Find("FoamBall");
            Assert.That(CannonLogic.Shot(cannon, 7, out float distance, out _), Is.True);
            Assert.That(ball.position.x, Is.EqualTo(Origin.x + distance).Within(.001f));
            gun.Show(Origin, 90, false, false, true, 28);
            Assert.That(ball.gameObject.activeSelf, Is.False);

            var swing = DeviceSpec.Default(DeviceKind.Pendulum);
            swing.ArmLength = 4;
            var pendulum = Spawn(DeviceKind.Pendulum, swing);
            pendulum.Show(Origin, 90, false, false, true, 12);
            var bob = pendulum.transform.Find("Pivot/Bob");
            float angle = PendulumLogic.Swing(swing, 12) * Mathf.Deg2Rad;
            Assert.That(bob.position.x, Is.EqualTo(Origin.x + Mathf.Sin(angle) * 4).Within(.001f));
            Assert.That(bob.position.y, Is.EqualTo(Origin.y + PendulumLogic.Height +
                (1 - Mathf.Cos(angle)) * 4).Within(.001f));

            var mine = Spawn(DeviceKind.Mine, DeviceSpec.Default(DeviceKind.Mine));
            mine.Show(Origin, 0, false, true, true, 7);
            Assert.That(mine.transform.Find("Pop").gameObject.activeSelf, Is.True);
            Assert.That(mine.transform.Find("Body/PressurePlate").gameObject.activeSelf, Is.False);
            mine.Show(Origin, 0, true, false, true, 127);
            Assert.That(mine.transform.Find("Pop").gameObject.activeSelf, Is.False);
            Assert.That(mine.transform.Find("Body/PressurePlate").gameObject.activeSelf, Is.True);
        }

        [Test]
        public void PortalPairSharesItsColorWithoutRepaintingAnotherPair()
        {
            var spec = DeviceSpec.Default(DeviceKind.TeleportPortal);
            var entry = Spawn(DeviceKind.TeleportPortal, spec, owner: 3);
            var exit = Spawn(DeviceKind.TeleportPortal, spec, owner: 3, exit: true);
            var other = Spawn(DeviceKind.TeleportPortal, spec, owner: 7);
            Assert.That(LinkColor(exit), Is.EqualTo(LinkColor(entry)));
            Assert.That(LinkColor(other), Is.Not.EqualTo(LinkColor(entry)));
            // 포털 색상 번호는 플레이어 슬롯과 달리 누적 라운드에서 16을 넘을 수 있다.
            var later = Spawn(DeviceKind.TeleportPortal, spec, owner: 16);
            var next = Spawn(DeviceKind.TeleportPortal, spec, owner: 17);
            Assert.That(LinkColor(later), Is.Not.EqualTo(LinkColor(next)));
        }

        private static Color LinkColor(DeviceView view)
        {
            var block = new MaterialPropertyBlock();
            foreach (var part in view.GetComponentsInChildren<Renderer>())
            {
                part.GetPropertyBlock(block);
                if (!block.isEmpty) return block.GetColor("_BaseColor");
            }
            Assert.Fail("포털 연결 색상 누락");
            return default;
        }

        private PlayerMotor StandOnDeck()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Project/Prefabs/Characters/WhoPutThatThereRunner.prefab");
            Assert.That(prefab, Is.Not.Null, "Setup Project를 실행하세요.");
            var motor = Object.Instantiate(prefab, fixture.transform, false).GetComponent<PlayerMotor>();
            motor.Respawn(Origin + Vector3.up * .05f, Quaternion.identity);
            Physics.SyncTransforms();
            for (int i = 0; i < 5; i++) motor.Simulate(default, Tick);
            Assert.That(motor.IsGrounded, Is.True);
            return motor;
        }

        [Test]
        public void MovingPlatformCarriesRunnerAfterSnapshotRestore()
        {
            var deck = Spawn(DeviceKind.MovingPlatform, DeviceSpec.Default(DeviceKind.MovingPlatform));
            var motor = StandOnDeck();
            var confirmed = motor.CapturePose();
            for (int i = 0; i < 2; i++)
            {
                if (i == 1)
                {
                    // 과거 틱의 발판 위치를 먼저 복원해야 탑승자의 접점도 함께 복구된다.
                    deck.Show(Origin, 90, true, false, true);
                    Physics.SyncTransforms();
                    motor.RestorePose(confirmed);
                }
                for (int step = 1; step <= 12; step++)
                {
                    deck.Show(Origin + Vector3.right * (.1f * step), 90, true, false, true);
                    Physics.SyncTransforms();
                    motor.Simulate(default, Tick);
                }
                Assert.That(motor.IsGrounded, Is.True);
                Assert.That(motor.transform.position.x, Is.EqualTo(Origin.x + 1.2f).Within(.04f));
            }
        }

        [TestCase(36, 1)]
        [TestCase(37, -1)]
        public void JumpAtTurnUsesCurrentPlatformLegAndReplaysFromGroundedSnapshot(int launch, int sign)
        {
            var spec = DeviceSpec.Default(DeviceKind.MovingPlatform);
            var deck = Spawn(DeviceKind.MovingPlatform, spec);
            var effect = new DeviceEffects(new PlacedDevice
            {
                Kind = DeviceKind.MovingPlatform, Rotation = 1, Position = PlayerMotor.ToNumerics(Origin)
            }, spec);
            void MoveDeck(int tick)
            {
                var motion = effect.At(tick);
                deck.Show(PlayerMotor.ToUnity(motion.Position), motion.Yaw, true, false, true, tick);
                Physics.SyncTransforms();
            }

            var motor = StandOnDeck();
            for (int tick = 1; tick < launch; ++tick)
            {
                MoveDeck(tick);
                motor.Simulate(default, Tick);
            }
            var confirmed = motor.CapturePose();
            Assert.That(confirmed.Grounded, Is.True);
            Assert.That(confirmed.Planar.X, Is.EqualTo(0f).Within(.01f));
            for (int replay = 0; replay < 2; ++replay)
            {
                if (replay == 1)
                {
                    MoveDeck(launch - 1);
                    motor.RestorePose(confirmed);
                }
                MoveDeck(launch);
                motor.Simulate(new PlayerCommand(Vector3.zero, false, true, false), Tick);
                var jump = motor.CapturePose();
                Assert.That(jump.Grounded, Is.False);
                Assert.That(jump.Planar.X, Is.EqualTo(spec.Speed * sign).Within(.03f));
                Assert.That(jump.Position.X - confirmed.Position.X,
                    Is.EqualTo(spec.Speed * sign * Tick).Within(.01f), "이탈한 틱에는 한 번만 이동");

                // 이미 공중에 뜬 이후에는 발판이 방향을 바꿔도 기존 진행 방향을 유지한다.
                MoveDeck(launch + 1);
                motor.Simulate(default, Tick);
                Assert.That(motor.CapturePose().Planar.X * sign, Is.InRange(2.20f, 2.49f));
            }
        }

        [Test]
        public void FakeFloorSupportsDuringWarningThenDropsRunnerAndRecovers()
        {
            var deck = Spawn(DeviceKind.FakeFloor, DeviceSpec.Default(DeviceKind.FakeFloor));
            var motor = StandOnDeck();
            deck.Show(Origin, 90, true, true, true);
            Physics.SyncTransforms();
            motor.Simulate(default, Tick);
            Assert.That(motor.IsGrounded, Is.True);
            deck.Show(Origin, 90, false, false, true);
            Physics.SyncTransforms();
            for (int i = 0; i < 15; i++) motor.Simulate(default, Tick);
            Assert.That(motor.IsGrounded, Is.False);
            Assert.That(motor.transform.position.y, Is.LessThan(Origin.y - 2));
            Assert.That(deck.GetComponentsInChildren<Renderer>(), Is.Empty);

            deck.Show(Origin, 90, true, false, true);
            Assert.That(deck.GetComponentsInChildren<Renderer>(), Is.Not.Empty);
            motor.Respawn(Origin + Vector3.up * .05f, Quaternion.identity);
            Physics.SyncTransforms();
            for (int i = 0; i < 5; i++) motor.Simulate(default, Tick);
            Assert.That(motor.IsGrounded, Is.True);
        }
    }
}
#endif
