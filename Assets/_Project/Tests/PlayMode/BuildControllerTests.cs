using System;
using System.Diagnostics;
using System.Threading;
using NUnit.Framework;
using UnityEngine;
using Object = UnityEngine.Object;

namespace WhoPutThatThere.Tests
{
    public sealed class BuildControllerTests
    {
        private RoomSession host, client;
        private BuildController build;
        private Camera lens;
        private int portal, fake;
        private static readonly Vector3 Entry = new Vector3(.12f, 0, 20.18f);
        private static readonly Vector3 Exit = new Vector3(-4.88f, 0, 25.97f);

        [SetUp]
        public void Start()
        {
            // 실제 카드 배부와 응답까지 왕복하되 마우스 대신 월드 좌표로 커서를 지정한다.
            host = new RoomSession(57100);
            client = new RoomSession();
            var field = new BuildField();
            field.AddDeck(-10, 10, 10, 30, .5f);
            var specs = new DeviceSpec[DeviceSpec.Count];
            for (int i = 0; i < specs.Length; i++) specs[i] = DeviceSpec.Default((DeviceKind)i);
            host.ConfigureBuild(field, specs);
            client.ConfigureBuild(field, specs);
            host.Host("방장", 0, 0);
            client.Join("손님", 1, host.Port);
            Until(() => client.State == RoomState.Lobby);
            client.ToggleReady();
            Until(() => host.CanStart);
            host.StartRace();
            Until(() => client.State == RoomState.Building && client.Players[1].Cards.Length == 3);
            portal = Array.IndexOf(client.Players[1].Cards, DeviceKind.TeleportPortal);
            fake = Array.IndexOf(client.Players[1].Cards, DeviceKind.FakeFloor);
            Assert.That(portal, Is.GreaterThanOrEqualTo(0));
            Assert.That(fake, Is.GreaterThanOrEqualTo(0));
            lens = new GameObject("BuildCameraFixture").AddComponent<Camera>();
            lens.enabled = false;
            build = lens.gameObject.AddComponent<BuildController>();
            build.Configure(client, lens, null);
        }

        private void Until(Func<bool> ready)
        {
            var timer = Stopwatch.StartNew();
            while (!ready())
            {
                host.Poll(.001);
                client.Poll(.001);
                if (timer.ElapsedMilliseconds > 3000) Assert.Fail("설치 응답 시간 초과");
                Thread.Sleep(1);
            }
        }

        [TearDown]
        public void Stop()
        {
            if (lens)
            {
                lens.gameObject.SetActive(false);
                Object.Destroy(lens.gameObject);
            }
            client?.Dispose();
            host?.Dispose();
        }

        [Test]
        public void PortalRequiresTwoClicksAndSnapsBothEndpointsBeforeApproval()
        {
            build.Select(portal);
            build.Rotate();
            Assert.That(build.AimAt(Entry, true), Is.True);
            Assert.That(build.PickingExit, Is.True);
            Assert.That(client.BuildPending, Is.False);
            Assert.That(build.AimAt(Entry + Vector3.right * 2, true), Is.False);
            Assert.That(build.PickingExit, Is.True);
            Assert.That(build.AimAt(Exit, true), Is.True);
            Assert.That(client.BuildPending, Is.True);
            build.Select(fake);
            Assert.That(build.AimAt(Entry, true), Is.False);
            Until(() => !client.BuildPending);
            Assert.That(host.Devices.Count, Is.EqualTo(1));
            var placement = host.Devices[0];
            Assert.That(placement.Kind, Is.EqualTo(DeviceKind.TeleportPortal));
            Assert.That(placement.Rotation, Is.EqualTo(1));
            Assert.That(PlayerMotor.ToUnity(placement.Position), Is.EqualTo(new Vector3(0, .5f, 20)));
            Assert.That(PlayerMotor.ToUnity(placement.Exit), Is.EqualTo(new Vector3(-5, .5f, 26)));
        }

        [Test]
        public void CancelStepsBackAndChangingCardsDiscardsUnconfirmedEntrance()
        {
            build.Select(portal);
            Assert.That(build.AimAt(Entry, true), Is.True);
            build.Cancel();
            Assert.That(build.PickingExit, Is.False);
            Assert.That(build.AimAt(Entry, true), Is.True);
            build.Select(fake);
            Assert.That(build.PickingExit, Is.False);
            Assert.That(build.AimAt(Entry, true), Is.False);
            Assert.That(build.AimAt(new Vector3(0, 0, 31), false), Is.True);
            build.Cancel();
            Assert.That(build.AimAt(new Vector3(0, 0, 31), true), Is.False);
            Assert.That(client.BuildPending, Is.False);
            Assert.That(host.Devices, Is.Empty);
        }

        [Test]
        public void RaisedBridgeUsesDeckHeightWhenPickingFromAnAngledView()
        {
            build.Select(fake);
            // y=0에서는 z=31.5를, 실제 발판 높이인 y=.5에서는 z=31을 가리킨다.
            var ray = new Ray(new Vector3(0, 10.5f, 21), new Vector3(0, -1, 1));
            Assert.That(build.AimAt(ray, true), Is.True);
            Until(() => host.Devices.Count == 1);
            Assert.That(PlayerMotor.ToUnity(host.Devices[0].Position), Is.EqualTo(new Vector3(0, .5f, 31)));
        }

        [Test]
        public void OccupiedEntranceRequiresNewClickBeforeRetry()
        {
            build.Select(portal);
            build.AimAt(Entry, true);
            var deck = Array.Find(host.Players[0].Cards, kind =>
                kind != DeviceKind.MovingPlatform && kind != DeviceKind.FakeFloor && kind != DeviceKind.BlinkPlatform);
            host.Place(deck, 0, 20, 0, 7, 20);
            Until(() => client.Devices.Count == 1);
            Assert.That(build.AimAt(Exit, true), Is.False);
            Assert.That(build.PickingExit, Is.False);
            Assert.That(client.BuildPending, Is.False);
            Assert.That(build.AimAt(Exit, true), Is.True);
            Assert.That(build.PickingExit, Is.True);
            Assert.That(build.AimAt(new Vector3(6, 0, 26), true), Is.True);
            Until(() => host.Devices.Count == 2);
            Assert.That(host.Devices[1].Owner, Is.EqualTo(1));
        }

        private void EnterCreditShop()
        {
            build.enabled = false;
            host.ReturnToLobby();
            Until(() => client.State == RoomState.Lobby);
            client.ToggleReady();
            Until(() => host.CanStart);
            host.StartMatch();
            Until(() => client.State == RoomState.Building && client.Players[1].Cards.Length == DeviceSpec.Count);
            build.enabled = true;
            build.Configure(client, lens, null);
            Assert.That(build.Choosing && build.CanEdit, Is.True);
        }

        [Test]
        public void FilteredShortcutsSendTheDisplayedDeviceAndRepriceAfterHostApproval()
        {
            EnterCreditShop();
            build.FilterShop(ShopGroup.Attack, true);
            build.TurnPage(-1);
            build.Select(build.Shelf.Index(build.ShopPage, 0));
            Assert.That(build.Kind, Is.EqualTo(DeviceKind.MovingWall));
            build.Cancel();
            build.FilterShop(ShopGroup.Travel, true);
            Assert.That(build.ShopPage, Is.Zero);
            build.Select(build.Shelf.Index(0, 1));
            Assert.That(build.Kind, Is.EqualTo(DeviceKind.TeleportPortal));
            Assert.That(build.AimAt(Entry, true) && build.AimAt(Exit, true), Is.True);
            Until(() => !client.BuildPending);
            Assert.That(host.Devices[0].Kind, Is.EqualTo(DeviceKind.TeleportPortal));
            Assert.That(build.Shelf.AffordableOnly, Is.True);
            Assert.That(build.Shelf.Group, Is.EqualTo(ShopGroup.Travel));
            Assert.That(build.Local.Credits, Is.EqualTo(3));
            build.Select(build.Shelf.Index(0, 1));
            Assert.That(build.Kind, Is.EqualTo(DeviceKind.JumpPad));
            Assert.That(build.AimAt(new Vector3(6, 0, 18), true), Is.True);
            Until(() => client.Players[1].Built);
            Assert.That(host.Devices[1].Kind, Is.EqualTo(DeviceKind.JumpPad));
            Assert.That(host.Players[1].Credits, Is.Zero);
        }

        [Test]
        public void CreditShopReturnsAfterApprovalAndRejectsUnaffordableSelection()
        {
            EnterCreditShop();
            build.Select((int)DeviceKind.TeleportPortal);
            Assert.That(build.AimAt(Entry, true), Is.True);
            Assert.That(client.Players[1].Credits, Is.EqualTo(8));
            Assert.That(build.AimAt(Exit, true), Is.True);
            Assert.That(build.Choosing, Is.True);
            Assert.That(build.CanEdit || build.PickingExit, Is.False);
            Until(() => !client.BuildPending);
            Assert.That(build.CanEdit && build.Choosing, Is.True);
            Assert.That(client.Players[1].Credits, Is.EqualTo(3));
            build.Select((int)DeviceKind.Cannon);
            Assert.That(build.Choosing, Is.True);
            build.Select((int)DeviceKind.Turntable);
            Assert.That(build.AimAt(new Vector3(6, 0, 18), true), Is.True);
            Until(() => client.Players[1].Built);
            Assert.That(build.Choosing && !build.CanEdit, Is.True);
            Assert.That(host.Devices.Count, Is.EqualTo(2));
            Assert.That(host.Players[1].Credits, Is.Zero);
            host.SkipBuild();
            Until(() => client.State == RoomState.Countdown);
        }

        [Test]
        public void ReenteringBuildRestoresEachCameraPoseAndProjection()
        {
            build.enabled = false;
            for (int round = 1; round <= 2; ++round)
            {
                var start = new Vector3(0, 4, -5 * round);
                var rotation = Quaternion.Euler(26, 45 * round, 0);
                lens.transform.SetPositionAndRotation(start, rotation);
                lens.orthographicSize = round + 4;
                build.enabled = true;
                build.Configure(client, lens, null);
                Assert.That(lens.orthographic, Is.True);
                build.Select(portal);
                build.AimAt(Entry, true);
                build.enabled = false;
                Assert.That(build.PickingExit, Is.False);
                Assert.That(lens.orthographic, Is.False);
                Assert.That(lens.orthographicSize, Is.EqualTo(round + 4));
                Assert.That(lens.transform.position, Is.EqualTo(start));
                Assert.That(Quaternion.Angle(lens.transform.rotation, rotation), Is.LessThan(.1f));
            }
        }

        [Test]
        public void FlightAcceleratesMovesBothWaysAndRestoresCameraWithoutMovingRunner()
        {
            var pose = client.Players[1].Pose;
            Assert.That(build.Flying, Is.False);
            build.ToggleFlight();
            Assert.That(build.Flying, Is.True);
            Vector3 initial = lens.transform.position;
            for (int i = 0; i < 10; ++i) build.Fly(Vector3.up, 0, true, .025f, default);
            Assert.That(lens.transform.position.y, Is.GreaterThan(initial.y + 6));
            for (int i = 0; i < 40; ++i) build.Fly(Vector3.down, 0, false, .025f, default);
            Assert.That(lens.transform.position.y, Is.LessThan(initial.y));
            build.ToggleFlight();
            Assert.That(lens.orthographic, Is.True);
            Assert.That(client.Players[1].Pose, Is.EqualTo(pose));
            build.TurnPage(-1);
            Assert.That(build.ShopPage, Is.EqualTo(2));
            build.TurnPage(1);
            Assert.That(build.ShopPage, Is.Zero);
            build.enabled = false;
            Assert.That(lens.transform.position, Is.EqualTo(Vector3.zero));
            Assert.That(lens.orthographic, Is.False);
            Assert.That(lens.farClipPlane, Is.EqualTo(1000).Within(.01));
        }
    }
}
