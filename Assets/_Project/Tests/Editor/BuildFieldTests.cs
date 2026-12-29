using System.Numerics;
using NUnit.Framework;

namespace WhoPutThatThere.Tests
{
    // 소켓과 씬을 제외하고 설치 요청의 좌표, 차지하는 면적과 장치 간 간격만 확인한다.
    public sealed class BuildFieldTests
    {
        private BuildField field;
        private DeviceSpec[] specs;

        [SetUp]
        public void SetUp()
        {
            field = new BuildField();
            specs = new DeviceSpec[DeviceSpec.Count];
            for (int i = 0; i < specs.Length; i++) specs[i] = DeviceSpec.Default((DeviceKind)i);
        }

        private static PlacedDevice At(DeviceKind kind, float x, float z, int rotation = 0) =>
            new PlacedDevice { Kind = kind, Position = new Vector3(x, 0, z), Rotation = rotation };

        private PlacedDevice Accept(PlacedDevice request, params PlacedDevice[] existing)
        {
            bool valid = field.Validate(request, specs, existing, false, out var placed, out string reason);
            Assert.That(valid, Is.True, reason);
            Assert.That(reason, Is.Empty);
            return placed;
        }

        private void Reject(PlacedDevice request, params PlacedDevice[] existing)
        {
            bool valid = field.Validate(request, specs, existing, false, out _, out string reason);
            Assert.That(valid, Is.False, $"{request.Kind} {request.Position} {request.Exit}");
            Assert.That(reason, Is.Not.Empty);
        }

        [Test]
        public void GloveTipCannotCrossProtectedLine()
        {
            field.AddDeck(-4, 4, 92, 103, 0);
            Reject(At(DeviceKind.Punch, 0, 100));
            Accept(At(DeviceKind.Punch, 0, 99));
        }

        [TestCase(1, 255)]
        [TestCase(3, -255)]
        public void BeamMustStayWithinBothSidesOfUserCourse(int rotation, int x)
        {
            field = new BuildField(true);
            field.AddDeck(-256, 256, 16, 24, 0);
            Reject(At(DeviceKind.Laser, x, 20, rotation));
            Accept(At(DeviceKind.Laser, x, 20, (rotation + 2) % 4));
        }

        [TestCase(.25f, 20f)]
        [TestCase(0f, 20.4999f)]
        [TestCase(float.NaN, 20f)]
        [TestCase(0f, float.PositiveInfinity)]
        public void CoordinatesMustLieOnHalfMetreGrid(float x, float z)
        {
            field.AddDeck(-4, 4, 16, 24, 0);
            Accept(At(DeviceKind.IceFloor, -.5f, 20.5f));
            Reject(At(DeviceKind.IceFloor, x, z));
        }

        [Test]
        public void UnknownDeviceOrRotationIsRejectedBeforeIndexing()
        {
            field.AddDeck(-4, 4, 16, 24, 0);
            Reject(At((DeviceKind)255, 0, 20));
            Reject(At(DeviceKind.JumpPad, 0, 20, -1));
            Reject(At(DeviceKind.JumpPad, 0, 20, 4));
        }

        [Test]
        public void QuarterTurnSwapsWidthAndDepthAndUsesDeckHeight()
        {
            field.AddDeck(-1, 1, 18, 22, .7f);
            specs[(int)DeviceKind.JumpPad].Width = 4;
            specs[(int)DeviceKind.JumpPad].Depth = 2;
            foreach (int rotation in new[] { 1, 3 })
            {
                var request = At(DeviceKind.JumpPad, 0, 20, rotation);
                request.Position.Y = 300;
                Assert.That(Accept(request).Position.Y, Is.EqualTo(.7f));
            }
            Reject(At(DeviceKind.JumpPad, 0, 20, 0));
            Reject(At(DeviceKind.JumpPad, 0, 20, 2));
        }

        [TestCase(-21, 20, -21.5f, 20)]
        [TestCase(14, 20, 14.5f, 20)]
        [TestCase(0, 9, 0, 8.5f)]
        [TestCase(0, 102, 0, 102.5f)]
        public void FootprintMayTouchButCannotCrossMapLimit(float x, float z, float outsideX, float outsideZ)
        {
            field.AddDeck(-30, 30, 0, 125, 0);
            specs[(int)DeviceKind.IceFloor].Width = specs[(int)DeviceKind.IceFloor].Depth = 2;
            Accept(At(DeviceKind.IceFloor, x, z));
            Reject(At(DeviceKind.IceFloor, outsideX, outsideZ));
        }

        [Test]
        public void HammerCannotReachRunnerInsideProtectedPlazas()
        {
            field.AddDeck(-6, 6, 8.5f, 15, 0);
            field.AddDeck(-5, 5, 96, 102, 0);
            // 머리의 중심뿐 아니라 머리와 플레이어 캡슐의 반지름도 보호 구역에 포함한다.
            Accept(At(DeviceKind.RotatingHammer, 0, 10.5f));
            Accept(At(DeviceKind.RotatingHammer, 0, 100.5f));
            Reject(At(DeviceKind.RotatingHammer, 0, 9.5f));
            Reject(At(DeviceKind.RotatingHammer, 0, 101));
        }

        [Test]
        public void DeckDeviceCannotStraddleAdjacentDecks()
        {
            field.AddDeck(-4, 0, 16, 24, 0);
            field.AddDeck(0, 4, 16, 24, .5f);
            Accept(At(DeviceKind.JumpPad, 1, 20));
            Reject(At(DeviceKind.JumpPad, 0, 20));
        }

        [TestCase(DeviceKind.MovingPlatform)]
        [TestCase(DeviceKind.FakeFloor)]
        public void BridgeMustBeNearDeckButNeverOnIt(DeviceKind kind)
        {
            field.AddDeck(-6, 6, 28, 34, 0);
            Accept(At(kind, 0, 27, 1));
            Reject(At(kind, 0, 27.5f, 1));
            Reject(At(kind, 0, 24, 1));
        }

        [Test]
        public void MovingPlatformChecksFarEndpointAgainstMapLimit()
        {
            field.AddDeck(8, 15, 20, 24, 0);
            Accept(At(DeviceKind.MovingPlatform, 11, 18, 1));
            Reject(At(DeviceKind.MovingPlatform, 11.5f, 18, 1));
            Accept(At(DeviceKind.MovingPlatform, 11.5f, 18, 3));
        }

        [Test]
        public void MovingPlatformCannotSweepThroughDeckBetweenClearEndpoints()
        {
            field.AddDeck(-6, 6, 22, 24, 0);
            specs[(int)DeviceKind.MovingPlatform].Travel = 6;
            Accept(At(DeviceKind.MovingPlatform, 0, 20, 1));
            Reject(At(DeviceKind.MovingPlatform, 0, 20, 0));
            Reject(At(DeviceKind.MovingPlatform, 0, 26, 2));
        }

        [Test]
        public void MovingCorridorIsReservedInEitherPlacementOrder()
        {
            field.AddDeck(-6, 6, 17, 19, 0);
            specs[(int)DeviceKind.MovingPlatform].Travel = 6;
            var platform = Accept(At(DeviceKind.MovingPlatform, -3, 20, 1));
            var floor = Accept(At(DeviceKind.FakeFloor, 0, 20));
            Reject(platform, floor);
            Reject(floor, platform);
            Accept(At(DeviceKind.FakeFloor, 0, 22.5f), platform);
        }

        [Test]
        public void PortalChecksExitGridSupportSpacingAndHeight()
        {
            field.AddDeck(-8, 8, 16, 24, .35f);
            field.AddDeck(-8, 8, 28, 34, .7f);
            var portal = At(DeviceKind.TeleportPortal, 0, 20);
            portal.Exit = new Vector3(2.5f, 0, 20);
            Reject(portal);
            portal.Exit.X = 3;
            Accept(portal);
            portal.Exit = new Vector3(0, 0, 26);
            Reject(portal);
            portal.Exit.Z = 30.25f;
            Reject(portal);
            portal.Exit.Z = 30;
            var placed = Accept(portal);
            Assert.That(placed.Position.Y, Is.EqualTo(.35f));
            Assert.That(placed.Exit.Y, Is.EqualTo(.7f));
            Reject(At(DeviceKind.IceFloor, 0, 30), placed);
        }

        [Test]
        public void PortalExitStaysOutsideHammerReachRegardlessOfOrder()
        {
            field.AddDeck(-10, 10, 15, 25, 0);
            var request = At(DeviceKind.TeleportPortal, -6, 20);
            request.Exit = new Vector3(0, 0, 20);
            var portal = Accept(request);
            var close = Accept(At(DeviceKind.RotatingHammer, 3, 20));
            var safe = Accept(At(DeviceKind.RotatingHammer, 3.5f, 20));
            Reject(portal, close);
            Reject(close, portal);
            Accept(portal, safe);
            Accept(safe, portal);
        }

        [TestCase(DeviceKind.MovingPlatform)]
        [TestCase(DeviceKind.FakeFloor)]
        public void BridgeAlignsWithPistonsIndependentOfDeckOrder(DeviceKind kind)
        {
            var request = At(kind, -1.5f, 44.5f, 1);
            request.Position.Y = 99;
            foreach (bool reverse in new[] { true, false })
            {
                field = new BuildField();
                if (reverse) field.AddDeck(-1.8f, 1.8f, 38, 43.5f, .35f);
                field.AddDeck(-1.8f, 1.8f, 45.5f, 51, .7f);
                if (!reverse) field.AddDeck(-1.8f, 1.8f, 38, 43.5f, .35f);
                Assert.That(Accept(request).Position.Y, Is.EqualTo(.525f).Within(.0001f));
            }
        }

        [Test]
        public void ThreeMetresToTrackIsMeasuredFromTheClosestCornerOrTravelSegment()
        {
            field.AddDeck(-4, 4, 20, 24, .35f);
            specs[(int)DeviceKind.FakeFloor].Width = specs[(int)DeviceKind.FakeFloor].Depth = 2f;
            Accept(At(DeviceKind.FakeFloor, 8, 21));
            Reject(At(DeviceKind.FakeFloor, 7.5f, 27.5f));
            // 출발점은 떨어져 있어도 왕복 경로가 상판 가까이 지나간다.
            Assert.That(Accept(At(DeviceKind.MovingPlatform, 9, 21, 3)).Position.Y, Is.EqualTo(.35f));
        }

        [Test]
        public void ConfiguredGapAtFarEndOfMapIsSymmetric()
        {
            field.AddDeck(-4, 4, 90, 102, 0);
            specs[(int)DeviceKind.IceFloor].Depth = 2f;
            var first = At(DeviceKind.IceFloor, 0, 96);
            var second = At(DeviceKind.JumpPad, 0, 98);
            Accept(first, second);
            Accept(second, first);
            specs[(int)DeviceKind.IceFloor].Depth = 2.01f;
            Reject(first, second);
            Reject(second, first);
        }

        [Test]
        public void PortalSpacingAndHammerClearanceUseHorizontalDistance()
        {
            field.AddDeck(-8, 1, 16, 24, 0);
            field.AddDeck(1, 8, 16, 24, 2);
            var portal = At(DeviceKind.TeleportPortal, 0, 20);
            portal.Exit = new Vector3(2.5f, 0, 20);
            Reject(portal);
            portal.Exit.X = 3;
            portal = Accept(portal);
            var hammer = Accept(At(DeviceKind.RotatingHammer, 0, 20));
            portal.Position.X = -6;
            Reject(portal, hammer);
            Reject(hammer, portal);
        }

        [Test]
        public void PortalExitMustBeFullySupportedOnTheUpperSurface()
        {
            field.AddDeck(-8, 8, 16, 24, 0);
            field.AddDeck(0, 4, 18, 22, .7f);
            var portal = At(DeviceKind.TeleportPortal, -5, 20);
            portal.Exit = new Vector3(0, 0, 20);
            Reject(portal);
            portal.Exit.X = 1;
            Assert.That(Accept(portal).Exit.Y, Is.EqualTo(.7f));
            specs[(int)DeviceKind.TeleportPortal].Width = .5f;
            field.AddDeck(5.2f, 5.8f, 18, 22, .7f);
            portal.Exit.X = 5.5f;
            Reject(portal);
        }

        [TestCase(DeviceKind.Cannon)]
        [TestCase(DeviceKind.Fan)]
        [TestCase(DeviceKind.Mine)]
        [TestCase(DeviceKind.Pendulum)]
        public void NewHazardsCannotHitAcrossProtectedEdges(DeviceKind kind)
        {
            field.AddDeck(-8, 8, 8, 103, 0);
            Reject(At(kind, 0, 9, 2));
            Reject(At(kind, 0, 102, 0));
            Accept(At(kind, 0, 40, 1));
        }

        [TestCase(DeviceKind.Cannon)]
        [TestCase(DeviceKind.Mine)]
        [TestCase(DeviceKind.Pendulum)]
        public void HazardAndPortalExitAreSeparatedInEitherOrder(DeviceKind kind)
        {
            field.AddDeck(-8, 8, 8, 103, 0);
            var hazard = At(kind, 0, 20);
            var portal = At(DeviceKind.TeleportPortal, 0, 10);
            portal.Exit = new Vector3(0, 0, 22.5f);
            Reject(Accept(hazard), Accept(portal));
            Reject(portal, hazard);
        }

        [Test]
        public void LabIncludesAnApprovedExampleOfEveryDevice()
        {
            field.AddDeck(-6, 6, 8.5f, 15, 0);
            field.AddDeck(-5, 5, 16.5f, 22.5f, 0);
            field.AddDeck(-15, 15, 24, 36, 0);
            field.AddDeck(-14, -8, 60, 68, 0);
            field.AddDeck(-1.8f, 1.8f, 38, 43.5f, .35f);
            field.AddDeck(8, 14, 36, 44, 0);
            field.AddDeck(9.8f, 12.2f, 44, 60, 0);
            field.AddDeck(-15, 15, 68, 80, 0);
            field.AddDeck(-9, 9, 80, 94, 0);
            CheckShowcase();
        }

        private void CheckShowcase()
        {
            var lab = CourseLibrary.Showcase();
            var existing = new System.Collections.Generic.List<PlacedDevice>();
            foreach (var device in lab.Devices) existing.Add(Accept(device, existing.ToArray()));
            CollectionAssert.AreEquivalent(System.Enum.GetValues(typeof(DeviceKind)),
                existing.ConvertAll(d => d.Kind));
        }

        private void CheckSkyFactoryLayout()
        {
            var moving = Accept(At(DeviceKind.MovingPlatform, -1.5f, 37, 1));
            var hammer = Accept(At(DeviceKind.RotatingHammer, -5, 30), moving);
            var entry = At(DeviceKind.TeleportPortal, 3, 30);
            entry.Exit = new Vector3(-11, 0, 63);
            var portal = Accept(entry, moving, hammer);
            var fake = Accept(At(DeviceKind.FakeFloor, 0, 52), moving, hammer, portal);
            var jump = Accept(At(DeviceKind.JumpPad, -5, 32), moving, hammer, portal, fake);
            Accept(At(DeviceKind.IceFloor, 11, 52), moving, hammer, portal, fake, jump);
            Assert.That(moving.Position.Y, Is.EqualTo(.175f).Within(.0001f));
            Assert.That(fake.Position.Y, Is.EqualTo(.7f).Within(.0001f));
            Reject(At(DeviceKind.MovingPlatform, -1.5f, 37, 0));
        }

        [Test]
        public void SixDevicesFitTogetherAcrossSkyFactoryBranches()
        {
            // SkyFactoryBuilder에서 이 배치와 맞닿은 상판 치수. 실제 프리팹은 아래 에디터 검사에서도 대조한다.
            field.AddDeck(-15, 15, 24, 36, 0);
            field.AddDeck(-1.8f, 1.8f, 38, 43.5f, .35f);
            field.AddDeck(-1.8f, 1.8f, 45.5f, 51, .7f);
            field.AddDeck(-1.8f, 1.8f, 53, 58.5f, .7f);
            field.AddDeck(-14, -8, 60, 68, 0);
            field.AddDeck(9.8f, 12.2f, 44, 60, 0);
            CheckSkyFactoryLayout();
        }

#if UNITY_EDITOR
        [Test]
        public void GeneratedSkyFactorySupportsTheSameSixDevices()
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(EditorTools.ProjectSetup.MapPath);
            Assert.That(prefab, Is.Not.Null, "Setup Project를 먼저 실행하세요.");
            var map = UnityEngine.Object.Instantiate(prefab);
            try
            {
                UnityEngine.Physics.SyncTransforms();
                field = SkyBuildField.Read(map.GetComponent<RaceCourse>());
                CheckSkyFactoryLayout();
                CheckShowcase();
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(map);
            }
        }
#endif
    }
}
