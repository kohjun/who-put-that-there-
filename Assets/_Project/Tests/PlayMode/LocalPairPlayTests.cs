#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace WhoPutThatThere.Tests
{
    // 생성된 실제 씬에 호스트를 띄우고 두 번째 TCP 세션에서 움직임을 보낸다.
    public sealed class LocalPairPlayTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/SkyFactory.unity";
        private Scene loaded;
        private LocalMultiplayer host;
        private RoomSession client;

        private SoloTrial trial;

        [UnitySetUp]
        public IEnumerator LoadCourse()
        {
            var scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.IsValid() || !scene.isLoaded)
            {
                yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Additive);
                loaded = scene = SceneManager.GetSceneByPath(ScenePath);
            }
            yield return null;
            trial = null;
            foreach (var root in scene.GetRootGameObjects())
                if (root.TryGetComponent(out trial)) break;
            Assert.That(trial && trial.didStart, Is.True, "Setup Project로 생성한 연습 씬을 확인하세요.");
            trial.OpenMultiplayer();
            host = trial.GetComponent<LocalMultiplayer>();
            client = new RoomSession();
        }

        [UnityTest]
        public IEnumerator PlatformInviteOnlyPrefillsMenuAndCannotReplaceALiveRoom()
        {
            Assert.That(host.PresentInvite("invalid/code"), Is.False);
            Assert.That(host.PresentInvite(" abc001 "), Is.True);
            yield return null;
            Assert.That(host.Room.State, Is.EqualTo(RoomState.Menu));
            Assert.That(host.Busy || host.Room.IsOnline, Is.False);
            host.Host("방장", 0, 0);
            Assert.That(host.Room.State, Is.EqualTo(RoomState.Lobby), host.Message);
            int port = host.Room.Port;
            Assert.That(host.PresentInvite("NEWCODE"), Is.False);
            yield return null;
            Assert.That(host.Room.Port, Is.EqualTo(port));
            Assert.That(host.Room.IsOnline || host.Busy, Is.False);
            Assert.That(host.Room.State, Is.EqualTo(RoomState.Lobby));
        }

        [UnityTest]
        public IEnumerator SkyFactoryOpensTwoSlotsAndRestoresSoloAfterDisconnect()
        {
            var music = trial.GetComponent<GameMusic>();
            var effects = trial.GetComponent<RaceAudio>();
            Assert.That(music && effects, Is.True);
            var loops = trial.GetComponents<AudioSource>();
            Assert.That(loops.Length, Is.EqualTo(GameMusic.Count));
            Assert.That(System.Array.TrueForAll(loops, v => v.clip && v.loop), Is.True);
            var input = trial.Runner.GetComponent<LocalPlayerInput>();
            host.OpenLocalPair(0);
            Assert.That(host.Room.IsHost, Is.True, host.Message);
            var guest = new LocalPair(client, host.Room.Port);
            double deadline = Time.realtimeSinceStartupAsDouble + 10;
            while (client.State != RoomState.Racing || !client.Players[1].Pose.Grounded)
            {
                Assert.That(Time.realtimeSinceStartupAsDouble, Is.LessThan(deadline), client.Message);
                client.Poll(Time.unscaledDeltaTime);
                guest.Advance(Time.unscaledDeltaTime);
                yield return null;
            }
            Assert.That(host.Runner(0), Is.SameAs(trial.Runner.transform));
            Assert.That(host.Runner(1), Is.Not.Null);
            Assert.That(host.Runner(1).GetComponentInParent<LocalPlayerInput>(), Is.Null);
            Assert.That(input.enabled && input.ExternalSimulation, Is.True);
            Assert.That(host.Room.Devices.Count, Is.Zero);

            var before = client.Players[1].Pose.Position;
            client.Submit(new MoveInput(1, 0, 1, MoveButtons.Jump));
            while (client.Players[1].Acknowledged == 0)
            {
                Assert.That(Time.realtimeSinceStartupAsDouble, Is.LessThan(deadline), client.Message);
                client.Poll(Time.unscaledDeltaTime);
                yield return null;
            }
            var after = client.Players[1].Pose;
            Assert.That(after.Grounded, Is.False);
            Assert.That(after.Position.Y, Is.GreaterThan(before.Y));
            Assert.That(after.Position.Z, Is.GreaterThan(before.Z));
            Assert.That(host.Room.Players[0].Acknowledged, Is.Zero);

            client.Leave();
            while (host.Room.State != RoomState.Lobby)
            {
                Assert.That(Time.realtimeSinceStartupAsDouble, Is.LessThan(deadline), host.Message);
                yield return null;
            }
            Assert.That(host.Runner(1), Is.Null);
            host.BackToSolo();
            Assert.That(trial.enabled && input.enabled && !input.ExternalSimulation, Is.True);
            Assert.That(trial.Runner.transform.position, Is.EqualTo(trial.Course.Spawn.position));
            // 로컬 방을 닫아도 음원과 재생 채널은 씬에 한 벌만 남아야 한다.
            CollectionAssert.AreEqual(new[] { music }, trial.GetComponents<GameMusic>());
            CollectionAssert.AreEqual(new[] { effects }, trial.GetComponents<RaceAudio>());
            CollectionAssert.AreEqual(loops, trial.GetComponents<AudioSource>());
        }

        private IEnumerator Until(System.Func<bool> ready)
        {
            double deadline = Time.realtimeSinceStartupAsDouble + 10;
            while (!ready())
            {
                Assert.That(Time.realtimeSinceStartupAsDouble, Is.LessThan(deadline),
                    $"대전 대기 시간 초과  {host.Room.State}  {client.State}  {client.Message}");
                client.Poll(Time.unscaledDeltaTime);
                yield return null;
            }
        }

        // 대기 시간만 단축한다. 이동, 추락과 결승 판정은 실제 NetworkRace에서 수행한다.
        private void AdvanceClock(double seconds)
        {
            client.Poll(seconds);
            client.Poll(0);
            host.Room.Poll(seconds);
        }

        [UnityTest]
        public IEnumerator LeavingBuildAndSpectatorModesReleasesTheirViewsImmediately()
        {
            host.Host("방장", 0, 0);
            client.Join("손님", 1, host.Room.Port);
            yield return Until(() => client.State == RoomState.Lobby);
            client.ToggleReady();
            yield return Until(() => host.Room.CanStart);
            host.StartRace();
            yield return Until(() => client.State == RoomState.Building && host.Lens.orthographic);
            host.ReturnToLobby();
            // 버튼을 누른 프레임 안에 시점도 복구되어야 한다.
            Assert.That(host.Lens.orthographic, Is.False);
            Assert.That(host.Lens.GetComponent<RaceCamera>().enabled, Is.True);
            Assert.That(host.GetComponent<BuildController>().enabled, Is.False);
            yield return Until(() => client.State == RoomState.Lobby);
            client.ToggleReady();
            yield return Until(() => host.Room.CanStart);
            host.Room.StartLocalPractice();
            yield return Until(() => client.State == RoomState.Racing && host.Runner(1));

            var input = trial.Runner.GetComponent<LocalPlayerInput>();
            trial.Runner.Respawn(trial.Course.Goal.transform.position + Vector3.up * .1f, Quaternion.identity);
            yield return Until(() => host.Room.Players[0].Done);
            Assert.That(host.Spectating, Is.EqualTo(1));
            Assert.That(input.MovementEnabled, Is.False);
            host.Leave();
            Assert.That(host.Spectating, Is.EqualTo(-1));
            Assert.That(host.Runner(1), Is.Null);
            Assert.That(input.enabled || input.Captured, Is.False);
            host.BackToSolo();
            Assert.That(input.enabled && input.MovementEnabled && !input.ExternalSimulation, Is.True);
            Assert.That(trial.Runner.transform.position, Is.EqualTo(trial.Course.Spawn.position));
        }

        [UnityTest]
        public IEnumerator ChangingModesClosesThePriorMenuBeforeInputIsReenabled()
        {
            host.OpenLocalPair(0);
            var guest = new LocalPair(client, host.Room.Port);
            yield return Until(() =>
            {
                guest.Advance(Time.unscaledDeltaTime);
                return client.State == RoomState.Racing && host.Runner(1);
            });
            var menu = trial.GetComponent<PauseMenu>();
            var input = trial.Runner.GetComponent<LocalPlayerInput>();
            float original = Time.timeScale;
            menu.SendMessage("OpenMenu", false);
            Assert.That(menu.IsOpen && input.MenuOpen, Is.True);
            Assert.That(Time.timeScale, Is.EqualTo(original));
            host.BackToSolo();
            Assert.That(menu.IsOpen || input.MenuOpen, Is.False);
            Assert.That(trial.enabled && input.enabled, Is.True);

            try
            {
                menu.SendMessage("OpenMenu", false);
                Assert.That(Time.timeScale, Is.Zero);
                trial.OpenMultiplayer();
                Assert.That(Time.timeScale, Is.EqualTo(original));
                Assert.That(menu.IsOpen || input.MenuOpen, Is.False);
                Assert.That(host.Room.State, Is.EqualTo(RoomState.Menu));
            }
            finally
            {
                if (menu.IsOpen) menu.SendMessage("Close");
                Time.timeScale = original;
            }
        }

        [UnityTest]
        public IEnumerator FiveRoundsSwitchCamerasAndResetOnRematch()
        {
            host.Host("방장", 0, 0);
            Assert.That(host.Room.SetOptions(MatchOptions.Classic), Is.True);
            client.Join("친구", 1, host.Room.Port);
            yield return Until(() => client.State == RoomState.Lobby);
            client.ToggleReady();
            yield return Until(() => host.Room.CanStart);
            host.StartMatch();
            int total = 0;
            for (int round = 1; round <= RoomSession.MaxRounds; ++round)
            {
                yield return Until(() => client.State == RoomState.Building && client.Round == round &&
                    client.Players[1].Cards.Length == 3 && host.Lens.orthographic);
                Assert.That(host.Spectating, Is.EqualTo(-1));
                if (round == 1)
                {
                    var deck = System.Array.Find(host.Room.Players[0].Cards, k =>
                        k != DeviceKind.FakeFloor && k != DeviceKind.BlinkPlatform && k != DeviceKind.MovingPlatform);
                    // 틈 전용 세 장이 함께 나온 경우 빈틈이 확인된 실험실의 좌표를 사용한다.
                    if (deck == DeviceKind.MovingPlatform)
                        host.Room.Place(DeviceKind.FakeFloor, 4, 44, 0, 0, 0);
                    else host.Room.Place(deck, 0, 30, 0, 8, 30);
                }
                else host.Room.SkipBuild();
                client.SkipBuild();
                yield return Until(() => client.State == RoomState.Countdown && host.Runner(1));
                Assert.That(host.Lens.orthographic, Is.False);
                Assert.That(client.Devices.Count, Is.EqualTo(1));
                Assert.That(client.Devices[0].Round, Is.EqualTo(1));
                AdvanceClock(RoomSession.CountdownDuration);
                yield return Until(() => client.State == RoomState.Racing);

                trial.Runner.Respawn(Vector3.up * (trial.Course.FallY - 2), Quaternion.identity);
                yield return Until(() => host.Spectating == 1 && client.Players[0].Eliminated);
                Assert.That(client.Players[0].Respawns, Is.Zero);
                var other = host.Runner(1).GetComponentInParent<PlayerMotor>();
                other.Respawn(trial.Course.Goal.transform.position + Vector3.up * .1f, Quaternion.identity);
                yield return Until(() => client.State == RoomState.RoundResult && host.Runner(1) == null);
                Assert.That(host.Spectating, Is.EqualTo(-1));
                Assert.That(client.Players[1].FinishPlace, Is.EqualTo(1));
                total += host.Room.Scores.First + host.Room.Scores.SoleBonus;
                Assert.That(client.Players[1].Score, Is.EqualTo(total));
                AdvanceClock(RoomSession.ResultsDuration);
            }

            yield return Until(() => client.State == RoomState.FinalResult);
            Assert.That(client.Standings, Is.EqualTo(host.Room.Standings));
            var results = new MatchHud(host.GetComponent<MultiplayerHud>(), host);
            // 1위와 탈락자 행을 번갈아 골라도 상대가 받은 정산값을 그대로 보여 주고 총점은 유지한다.
            foreach (int slot in new[] { 1, 0, 1 })
            {
                Assert.IsTrue(results.Inspect(slot));
                Assert.AreEqual(client.Players[slot].RoundScore.ToString("+0;-0;0"), results.Breakdown[6]);
            }
            Assert.IsFalse(results.Inspect(-1));
            Assert.IsFalse(results.Inspect(RoomSession.Capacity - 1));
            Assert.AreEqual(total, host.Room.Players[1].Score);
            host.Rematch();
            yield return Until(() => client.State == RoomState.Building && host.Lens.orthographic);
            Assert.That(client.Round, Is.EqualTo(1));
            Assert.That(client.Devices, Is.Empty);
            Assert.That(client.Players[1].Score, Is.Zero);
            host.ReturnToLobby();
            yield return Until(() => client.State == RoomState.Lobby && !host.Lens.orthographic);
            Assert.That(client.ReadyCount, Is.EqualTo(1));
            Assert.That(host.Room.CanStart, Is.False);
        }

        [UnityTest]
        public IEnumerator DeviceLabBuildsAllKindsAndRestoresTheOriginalRace()
        {
            var spawn = trial.Course.Spawn;
            var goal = trial.Course.Goal;
            host.OpenLab(false);
            yield return null;
            Assert.That(host.Room.IsLab, Is.True, host.Message);
            Assert.That(host.Room.Devices.Count, Is.EqualTo(DeviceSpec.Count));
            Assert.That(host.Lens.orthographic, Is.True);
            var controller = host.GetComponent<BuildController>();
            controller.Select((int)DeviceKind.JumpPad);
            Assert.That(controller.AimAt(new Vector3(3, 0, 13), true), Is.True);
            Assert.That(host.Room.Devices.Count, Is.EqualTo(DeviceSpec.Count + 1));
            Assert.That(host.Room.RemoveLabDevice(0), Is.True);
            yield return null;
            Assert.That(host.Room.SetLabLayout(CourseLayout.Template(), out var reason), Is.True, reason);
            yield return null;
            Assert.That(trial.Course.Goal, Is.Not.SameAs(goal));
            Assert.That(goal.gameObject.activeInHierarchy, Is.False);
            for (int i = 0; i < 2; i++)
            {
                host.Room.SetLabPlaying(true);
                yield return null;
                Assert.That(host.Lens.orthographic, Is.False);
                Assert.That(host.Runner(0), Is.SameAs(trial.Runner.transform));
                Assert.That(trial.Runner.GetComponent<LocalPlayerInput>().enabled, Is.True);
                host.Room.SetLabPlaying(false);
                yield return null;
                Assert.That(host.Lens.orthographic, Is.True);
            }
            host.BackToSolo();
            Assert.That(trial.Course.Spawn, Is.SameAs(spawn));
            Assert.That(trial.Course.Goal, Is.SameAs(goal));
            Assert.That(goal.gameObject.activeInHierarchy, Is.True);
            Assert.That(trial.enabled, Is.True);
            Assert.That(host.Lens.orthographic, Is.False);
        }

        [UnityTest]
        public IEnumerator GroupPreviewCommitsOnlyValidTargetsAndSurvivesTestDrive()
        {
            host.OpenLab(true);
            yield return null;
            var build = host.GetComponent<BuildController>();
            var lab = build.Lab;
            var map = CourseLayout.Empty();
            map.Tiles.Add(CourseTile.At(TileKind.Plaza, 0, 32));
            map.Devices.Add(new PlacedDevice
            {
                Kind = DeviceKind.TeleportPortal,
                Position = new System.Numerics.Vector3(-2, 0, 32),
                Exit = new System.Numerics.Vector3(2, 0, 32)
            });
            Assert.That(lab.Replace(map, false), Is.True);
            yield return null;
            Ray At(float x, float z) => new Ray(new Vector3(x, 12, z), Vector3.down);
            lab.SelectTool();
            lab.AimSelection(At(2, 32), true, false, false); // 출구만 클릭해도 쌍 선택
            lab.AimSelection(At(2, 32), true, true, true);   // Alt + Shift로 바닥 추가
            Assert.That(lab.Group.Count, Is.EqualTo(2));
            lab.BeginTransform(true);
            lab.AimSelection(At(0, 32), true, false, false);
            Assert.That(lab.PreviewValid, Is.False);
            Assert.That(lab.Transforming, Is.True);
            Assert.That(host.Room.Layout.Tiles.Count, Is.EqualTo(3));

            lab.RotateSelection();
            lab.ShiftHeight(1);
            lab.AimSelection(At(-5, 52), false, false, false);
            Assert.That(lab.PreviewValid, Is.True, lab.Hint);
            Assert.That(lab.Preview.Devices[1].Exit.Y, Is.EqualTo(1));
            Assert.That(host.Room.Devices.Count, Is.EqualTo(1));
            lab.AimSelection(At(-5, 52), true, false, false);
            Assert.That(lab.Group.HasDevice(1) && lab.Group.HasTile(3), Is.True);
            Assert.That(host.Room.Devices[1].Exit, Is.EqualTo(new System.Numerics.Vector3(-5, 1, 50)));
            yield return null;
            lab.BeginTransform(false);
            lab.AimSelection(At(5, 54), true, false, false);
            Assert.That(host.Room.Devices.Count, Is.EqualTo(2));
            Assert.That(host.Room.Devices[1].Position, Is.EqualTo(new System.Numerics.Vector3(5, 1, 56)));
            lab.DeleteGroup();
            Assert.That(host.Room.Devices.Count, Is.EqualTo(1));
            lab.Undo();
            Assert.That(host.ToggleLabPlay(), Is.True);
            yield return null;
            Assert.That(host.Room.Devices.Count, Is.EqualTo(2));
            Assert.That(host.ToggleLabPlay(), Is.True);
            yield return null;
            Assert.That(build.Lab.Group.Count, Is.Zero);
            build.Lab.Redo();
            Assert.That(host.Room.Devices.Count, Is.EqualTo(1));
            Assert.That(host.Room.Layout.Tiles.Count, Is.EqualTo(3));
        }

        [UnityTest]
        public IEnumerator LabToggleConsumesOneTransitionBeforeCameraHandoff()
        {
            host.OpenLab(true);
            yield return null;
            Assert.That(host.Lens.orthographic, Is.True);
            int first = host.Room.RaceId;
            Assert.That(host.ToggleLabPlay(), Is.True);
            Assert.That(host.ToggleLabPlay(), Is.False, "같은 입력으로 편집 모드에 즉시 복귀했습니다.");
            yield return null;
            Assert.That(host.Room.State, Is.EqualTo(RoomState.Racing));
            Assert.That(host.Lens.orthographic, Is.False);
            Assert.That(host.Runner(0).position.x, Is.EqualTo(trial.Course.Spawn.position.x).Within(.01f));
            Assert.That(host.ToggleLabPlay(), Is.True);
            Assert.That(host.ToggleLabPlay(), Is.False, "주행 카메라가 남은 상태에서 다시 시작했습니다.");
            yield return null;
            Assert.That(host.Room.RaceId, Is.EqualTo(first + 2));
            Assert.That(host.Room.State, Is.EqualTo(RoomState.Building));
            Assert.That(host.Lens.orthographic, Is.True);
        }

        [UnityTest]
        public IEnumerator HostSendsCustomTrackAndNeutralDevicesBeforeTheDeal()
        {
            host.Host("방장", 0, 0);
            client.Join("친구", 1, host.Room.Port);
            yield return Until(() => client.State == RoomState.Lobby);
            var layout = CourseLayout.Template();
            layout.Devices.Add(new PlacedDevice
            {
                Kind = DeviceKind.IceFloor, Position = new System.Numerics.Vector3(0, 0, 13)
            });
            Assert.That(host.Room.SelectCourse(layout, out var reason), Is.True, reason);
            yield return Until(() => client.Layout != null && client.RaceId == host.Room.RaceId);
            Assert.That(client.Layout.Tiles.Count, Is.EqualTo(layout.Tiles.Count));
            client.ToggleReady();
            yield return Until(() => host.Room.CanStart);
            host.StartMatch();
            yield return Until(() => client.State == RoomState.Building && client.Players[1].Cards.Length == DeviceSpec.Count);
            Assert.That(client.Devices.Count, Is.EqualTo(1));
            Assert.That(client.Devices[0].Owner, Is.EqualTo(-1));
            Assert.That(client.Devices[0].Position, Is.EqualTo(host.Room.Devices[0].Position));
            var controller = host.GetComponent<BuildController>();
            Assert.That(controller.Flying, Is.True);
            controller.TurnPage(-1);
            controller.Select(controller.ShopPage * BuildController.ShopSize + 6);
            Assert.That(controller.Kind, Is.EqualTo(DeviceKind.MovingWall));
            controller.Cancel();
            controller.ToggleLayers();
            Assert.That(controller.Ceiling, Is.EqualTo(0));
            host.Room.SkipBuild();
            client.SkipBuild();
            yield return Until(() => client.State == RoomState.Countdown && host.Runner(1));
            Assert.That(trial.Course.Goal.transform.position.z, Is.EqualTo(111).Within(.01f));
        }

        [UnityTest]
        public IEnumerator WorkshopPagesResizeSnapAndRejectUnsupportedShrinks()
        {
            host.OpenLab(true);
            yield return null;
            var build = host.GetComponent<BuildController>();
            var lab = build.Lab;
            Assert.That(lab.Replace(CourseLayout.Empty(), false), Is.True);
            yield return null;
            Ray At(float x, float z) => new Ray(new Vector3(x, 30, z), Vector3.down);
            lab.SetTab(WorkshopControls.Palette.Devices);
            lab.SwitchDevices();
            lab.Choose(lab.FirstTool + 5);
            Assert.That(build.Kind, Is.EqualTo(DeviceKind.Pendulum));
            for (int page = 2; page <= 4; ++page) lab.SwitchDevices();
            lab.Choose(lab.FirstTool);
            Assert.That(build.Kind, Is.EqualTo(DeviceKind.MovingWall));
            lab.SwitchDevices();
            Assert.That(lab.FirstTool, Is.Zero);

            lab.SetTab(WorkshopControls.Palette.Ground);
            lab.Choose(1);
            lab.Resize(2, 0);
            lab.PickTile(At(1, 13), true);
            Assert.That(host.Room.Layout.Tiles[2], Is.EqualTo(CourseTile.At(TileKind.Deck, 0, 12).Sized(8, 8)));
            yield return null;
            lab.SetTab(WorkshopControls.Palette.Structures);
            lab.Choose(5);
            lab.PickTile(At(3, 12), true);
            Assert.That(host.Room.Layout.Tiles[3], Is.EqualTo(CourseTile.At(TileKind.Railing, 4, 12)));
            yield return null;
            lab.SetTab(WorkshopControls.Palette.Decorations);
            lab.Choose(4);
            lab.PickTile(At(0, 12), true);
            Assert.That(host.Room.Layout.Tiles[4].Kind, Is.EqualTo(TileKind.Checkpoint));
            yield return null;
            lab.SelectTool();
            lab.AimSelection(At(0, 12), true, false, true);
            Assert.That(lab.Group.HasTile(2), Is.True);
            lab.Resize(-2, 0);
            Assert.That(host.Room.Layout.Tiles[2].Width, Is.EqualTo(8), "난간이 공중에 남으면 변경을 거부합니다.");
            lab.Resize(0, 2);
            // 출발 광장과 겹치는 확장도 거부한다. 폭 확장은 문제없이 복원할 수 있다.
            Assert.That(host.Room.Layout.Tiles[2].Depth, Is.EqualTo(8));
            lab.Resize(2, 0);
            Assert.That(host.Room.Layout.Tiles[2].Width, Is.EqualTo(10));
            lab.Undo();
            Assert.That(host.Room.Layout.Tiles[2].Width, Is.EqualTo(8));
            lab.Redo();
            Assert.That(host.Room.Layout.Tiles[2].Width, Is.EqualTo(10));
            lab.SetTab(WorkshopControls.Palette.Ground);
            lab.Choose(3);
            lab.ToggleSnap();
            lab.PickTile(At(1, 19), true);
            Assert.That(host.Room.Layout.Tiles[5], Is.EqualTo(CourseTile.At(TileKind.Step, 1, 19)));
        }

        [UnityTest]
        public IEnumerator HiddenDeckCannotReceiveClicksAndCameraRestoresAfterTestRun()
        {
            host.OpenLab(true);
            yield return null;
            var build = host.GetComponent<BuildController>();
            var lab = build.Lab;
            var map = CourseLayout.Empty();
            map.Tiles.Add(CourseTile.At(TileKind.Deck, 5, 40, 0));
            map.Tiles.Add(CourseTile.At(TileKind.Deck, 5, 40, 24));
            Assert.That(lab.Replace(map, false), Is.True);
            yield return null;
            lab.SetTab(WorkshopControls.Palette.Devices);
            lab.Choose((int)DeviceKind.IceFloor);
            var ray = new Ray(new Vector3(5, 60, 40), Vector3.down);
            Assert.That(build.AimAt(ray, false), Is.True);
            Assert.That(build.Target.y, Is.EqualTo(24));
            build.ToggleLayers();
            build.ToggleFlight();
            Assert.That(build.AimAt(ray, true), Is.True);
            Assert.That(host.Room.Devices[0].Position.Y, Is.Zero);
            Assert.That(build.AimAt(new Vector3(5, 24, 40), true), Is.False);
            lab.SetTab(WorkshopControls.Palette.Ground);
            lab.Choose(1);
            lab.CycleTint();
            lab.AdjustHeight(50);
            lab.PickTile(new Ray(new Vector3(50, 80, 40), Vector3.down), true);
            Assert.That(host.Room.Layout.Tiles[4].Height, Is.EqualTo(50));
            Assert.That(host.Room.Layout.Tiles[4].Tint, Is.EqualTo(1));
            yield return null;
            Assert.That(host.ToggleLabPlay(), Is.True);
            yield return null;
            Assert.That(Physics.Raycast(ray, out var hit, 100, 1, QueryTriggerInteraction.Ignore), Is.True);
            Assert.That(hit.point.y, Is.EqualTo(24).Within(.02f));
            Assert.That(host.Lens.orthographic, Is.False);
        }

        [UnityTest]
        public IEnumerator SingleLayerEditsEitherPortalEndWithoutShowingOrPickingHiddenFloors()
        {
            host.OpenLab(true);
            yield return null;
            var build = host.GetComponent<BuildController>();
            var lab = build.Lab;
            var map = CourseLayout.Empty();
            map.Tiles.Add(CourseTile.At(TileKind.Deck, 55, 40, 0));
            map.Tiles.Add(CourseTile.At(TileKind.Deck, 55, 40, 24));
            map.Tiles.Add(CourseTile.At(TileKind.Deck, 55, 40, 60));
            map.Tiles.Add(CourseTile.At(TileKind.Deck, 65, 40, 0));
            Assert.That(lab.Replace(map, false), Is.True);
            yield return null;
            build.ToggleLayers(true);
            lab.SetTab(WorkshopControls.Palette.Devices);
            lab.Choose((int)DeviceKind.TeleportPortal);
            var down = new Ray(new Vector3(55, 100, 40), Vector3.down);
            Assert.That(build.AimAt(down, true), Is.True, build.Reason);
            lab.JumpLayer(true);
            Assert.That(lab.Height, Is.EqualTo(24));
            Assert.That(Vector3.Distance(build.ViewCenter, new Vector3(55, 24, 40)), Is.LessThan(.01f));
            Assert.That(build.PickingExit, Is.True);
            Assert.That(build.AimAt(new Vector3(65, 0, 40), true), Is.False, "숨긴 아래층에 설치하면 안 됩니다.");
            Assert.That(build.AimAt(down, true), Is.True, build.Reason);
            Assert.That(host.Room.Devices[0].Position.Y, Is.Zero);
            Assert.That(host.Room.Devices[0].Exit.Y, Is.EqualTo(24));
            lab.SelectTool();
            yield return null;

            PortalView[] VisibleEnds() => Object.FindObjectsByType<PortalView>(FindObjectsSortMode.None);
            var visible = VisibleEnds();
            Assert.That(visible.Length, Is.EqualTo(1));
            Assert.That(visible[0].transform.position.y, Is.EqualTo(24));
            lab.AimSelection(down, true, false, false);
            Assert.That(lab.Group.HasDevice(0), Is.True);
            lab.AimSelection(down, true, true, true);
            Assert.That(lab.Group.HasTile(3), Is.True);
            lab.CycleTint();
            yield return null;
            Assert.That(VisibleEnds()[0], Is.SameAs(visible[0]), "색상만 바뀌면 장치 뷰는 재사용합니다.");

            lab.JumpLayer(true);
            Assert.That(lab.Height, Is.EqualTo(60));
            Assert.That(lab.Group.Count, Is.Zero);
            lab.AimSelection(new Ray(new Vector3(65, 100, 40), Vector3.down), true, false, false);
            Assert.That(lab.Group.Count, Is.Zero);
            yield return null;
            Assert.That(VisibleEnds().Length, Is.Zero);
            lab.JumpLayer(false);
            lab.AimSelection(down, true, false, false);
            lab.DeleteGroup();
            Assert.That(host.Room.Devices.Count, Is.Zero);
            yield return null;
            lab.Undo();
            build.Focus(55, true);
            yield return null;
            Assert.That(build.SingleLayer, Is.False);
            Assert.That(VisibleEnds().Length, Is.EqualTo(2));
        }

        [UnityTest]
        public IEnumerator RepeatGroupUpdatesThePreviewAndCommitsFourStepsAsOneChange()
        {
            host.OpenLab(true);
            yield return null;
            var build = host.GetComponent<BuildController>();
            var lab = build.Lab;
            var map = CourseLayout.Empty();
            map.Tiles.Add(CourseTile.At(TileKind.Deck, 0, 32));
            map.Devices.Add(new PlacedDevice
            {
                Kind = DeviceKind.IceFloor, Position = new System.Numerics.Vector3(0, 0, 32)
            });
            Assert.That(lab.Replace(map, false), Is.True);
            yield return null;
            build.ToggleLayers(true);
            lab.SelectTool();
            Ray At(int x) => new Ray(new Vector3(x, 40, 32), Vector3.down);
            lab.AimSelection(At(0), true, false, false);
            lab.AimSelection(At(0), true, true, true);
            Assert.That(lab.Group.Count, Is.EqualTo(2));
            lab.BeginTransform(true, 3);
            lab.AimSelection(At(0), true, false, false);
            Assert.That(lab.PreviewValid, Is.False);
            lab.StopTransform();
            Assert.That(host.Room.Layout.Tiles.Count, Is.EqualTo(3));
            lab.BeginTransform(true, 3);
            lab.ShiftHeight(2);
            lab.AimSelection(At(12), false, false, false);
            Assert.That(lab.PreviewValid, Is.True, lab.Hint);
            Assert.That(lab.Preview.Devices.Count, Is.EqualTo(4));
            lab.AimSelection(new Ray(new Vector3(12, 1, 32), Vector3.down), true, false, false);
            Assert.That(lab.PreviewValid || !lab.Transforming, Is.False, "카메라 뒤로는 배치할 수 없습니다.");
            lab.AimSelection(At(12), false, false, false);
            lab.AdjustCopies(1);
            Assert.That(lab.Preview, Is.Null);
            lab.AimSelection(At(12), false, false, false);
            Assert.That(lab.PreviewValid, Is.True, lab.Hint);
            var bytes = CourseCodec.Encode(lab.Preview);
            Assert.That(host.Room.Layout.Tiles.Count, Is.EqualTo(3));
            lab.AimSelection(At(12), true, false, false);
            Assert.That(CourseCodec.Encode(host.Room.Layout), Is.EqualTo(bytes));
            Assert.That(host.Room.Devices.Count, Is.EqualTo(5));
            Assert.That(lab.Height, Is.EqualTo(8));
            Assert.That(lab.Group.Count, Is.EqualTo(2));
            Assert.That(lab.Group.HasTile(6) && lab.Group.HasDevice(4), Is.True);
            Assert.That(lab.Copies, Is.EqualTo(1));
            yield return null;
            lab.Undo();
            Assert.That(host.Room.Devices.Count, Is.EqualTo(1));
            Assert.That(host.Room.Layout.Tiles.Count, Is.EqualTo(3));
            lab.Redo();
            Assert.That(CourseCodec.Encode(host.Room.Layout), Is.EqualTo(bytes));
            yield return null;
            Assert.That(host.ToggleLabPlay(), Is.True);
            yield return null;
            for (int i = 1; i <= 4; ++i)
            {
                Assert.That(Physics.Raycast(At(i * 12), out var hit, 50, 1, QueryTriggerInteraction.Ignore), Is.True);
                Assert.That(hit.point.y, Is.EqualTo(i * 2).Within(.02f));
            }
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            client?.Dispose();
            if (host && host.enabled) host.BackToSolo();
            if (loaded.IsValid() && loaded.isLoaded) yield return SceneManager.UnloadSceneAsync(loaded);
            loaded = default;
        }
    }
}
#endif
