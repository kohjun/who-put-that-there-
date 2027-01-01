using System;
using UnityEngine;

namespace WhoPutThatThere
{
    // 기존 연습 씬도 다시 생성할 필요 없이 F2로 이 진행자에게 입력 소유권을 넘긴다.
    [DefaultExecutionOrder(40)]
    public sealed class LocalMultiplayer : MonoBehaviour
    {
        private SoloTrial solo;
        private TrialHud practiceHud;
        private MultiplayerHud multiplayerHud;
        private LocalPlayerInput controls;
        private RaceCamera view;
        private NetworkRace race;
        private BuildController building;
        private CourseDevices construction;
        private int buildingRace;
        private CourseTerrain terrain;
        private CourseLayout applied;
        private CourseWorkshop workshop;
        private int renderedDevices;
        public CourseLibrary Library { get; private set; }
        private int spectatedTeleports;
        private bool wasRunningInBackground;
        private bool reset;
        private float accumulated;
#if UNITY_EDITOR
        // 오프라인 촬영만 호스트와 시험 참가자를 같은 간격으로 진행한다.
        // 렌더링과 PNG 기록에 쓴 벽시계 시간은 네트워크 틱 수에 포함하지 않는다.
        internal float CaptureInterval { get; set; }
#endif

        public RoomSession Room { get; } = new RoomSession();
        private LocalPair pair;
        public int Spectating { get; private set; } = -1;
        internal bool FinishCamera => view && view.Shots.Playing;
        internal Vector3 ReplayFeet => view.Shots.Feet;
        internal bool Replay => view && view.Shots.ShowingRun;
        public bool Busy => Room.Busy;
        internal SoloTrial Practice => solo;
        internal float DeviceFraction => Mathf.Clamp01(accumulated / NetworkRace.Step);
        internal int DeviceTick => race?.DeviceTick ?? Room.SnapshotTick;
        internal SteamParty Steam => solo ? solo.Steam : null;
        public string ConnectionStatus => Room.ConnectionStatus;
        public string Message => Room.Message;
        public bool Captured => controls.Captured;
        // 비대화형 에디터에는 클릭할 창이 없다. 실제 입력 권한이나 커서 상태는 바꾸지 않는다.
        internal bool NeedsFocus => !Application.isBatchMode && !Captured;
        internal bool Cheering => solo && solo.Course && solo.Runner &&
            CheerPad.Affects(Room.CheerTick, DeviceTick, solo.Course.Spawn, solo.Runner.transform.position);
        internal bool ShowCheer => LandmarkRule.ShowNotice(Room.Power, Room.CheerTick, DeviceTick, Cheering);
        public bool MenuOpen => controls.MenuOpen;
        public Camera Lens { get; private set; }

        public Transform Runner(int slot) => race?.DisplayRoot(slot);

        public void Open(SoloTrial practice, LocalPlayerInput input, RaceCamera cameraRig)
        {
            solo = practice;
            Library ??= new CourseLibrary(Application.persistentDataPath);
            terrain ??= new CourseTerrain(solo.Course);
            controls = input;
            view = cameraRig;
            Lens = view.GetComponent<Camera>();
            practiceHud = solo.GetComponent<TrialHud>();
            if (!multiplayerHud)
            {
                multiplayerHud = gameObject.AddComponent<MultiplayerHud>();
                multiplayerHud.Configure(this, practiceHud.KoreanFont);
            }

            wasRunningInBackground = Application.runInBackground;
            Application.runInBackground = true;
            solo.enabled = false;
            practiceHud.enabled = false;
            controls.enabled = false;
            ClosePause();
            controls.ExternalSimulation = true;
            multiplayerHud.enabled = true;
            enabled = true;
        }

        private bool PrepareDevices()
        {
            var definitions = new DeviceSpec[DeviceSpec.Count];
            for (int i = 0; i < definitions.Length; i++)
            {
                var kind = (DeviceKind)i;
                var asset = DeviceDefinition.Load(kind);
                if (!asset || !asset.Prefab || !asset.Spec.Valid(kind))
                {
                    Room.Leave($"Setup Project에서 장치 설정을 확인하세요. {kind}");
                    return false;
                }
                definitions[i] = asset.Spec;
            }
            var match = Resources.Load<MatchSettings>("MatchSettings");
            Room.Scores = match ? match.Scores : new ScoreRules();
            Room.ConfigureBuild(SkyBuildField.Read(solo.Course), definitions);
            // 자동 참가도 OnGUI를 기다리지 않고 미리 보기의 카메라와 텍스처를 정리한다.
            if (multiplayerHud) multiplayerHud.CloseOutfit();
            return Room.SelectOutfit(solo.Outfit);
        }

        public void OpenLab(bool custom)
        {
            if (Busy || Room.State != RoomState.Menu || !PrepareDevices()) return;
            if (!Room.StartLab(custom ? CourseLayout.Template() : CourseLibrary.Showcase(), out string reason))
            {
                Room.Leave(reason);
                return;
            }
            workshop = new CourseWorkshop(Room);
        }

        // F5와 화면 버튼은 하나의 전환 경로를 쓴다. 실제 카메라와 조작이 인계되기 전에는
        // 같은 프레임에 다시 들어온 입력으로 방금 시작한 주행을 종료할 수 없다.
        public bool ToggleLabPlay()
        {
            if (!Room.IsLab || controls.MenuOpen) return false;
            if (Room.State == RoomState.Building)
            {
                if (!building || building.Lab == null || building.Lab.DialogOpen || buildingRace != Room.RaceId)
                    return false;
                building.Lab.Deselect();
                Room.SetLabPlaying(true);
                return true;
            }
            if (Room.State != RoomState.Racing || race == null || race.RaceId != Room.RaceId) return false;
            workshop.RecordClear();
            Room.SetLabPlaying(false);
            return true;
        }

        internal void ExitLab()
        {
            BackToSolo();
            if (TryGetComponent<PauseMenu>(out var menu)) menu.ShowTitle();
        }

        public void Host(string name, int color, int port)
        {
            if (!Busy && Room.State == RoomState.Menu && PrepareDevices()) Room.Host(name, color, port);
        }

        public void Join(string name, int color, int port)
        {
            if (!Busy && Room.State == RoomState.Menu && PrepareDevices()) Room.Join(name, color, port);
        }

        public void OpenLocalPair(int port, bool withDevices = false)
        {
            if (!isActiveAndEnabled || Busy || Room.State != RoomState.Menu || !PrepareDevices()) return;
            pair = new LocalPair(Room, port, withDevices);
            multiplayerHud.SetLocalPlayer(port == 0 ? LocalPair.HostName : LocalPair.ClientName,
                port == 0 ? LocalPair.HostColor : LocalPair.ClientColor, port == 0 ? Room.Port : port);
        }

        public bool PresentInvite(string value)
        {
            if (!isActiveAndEnabled || !multiplayerHud || Busy || Room.State != RoomState.Menu ||
                !RoomInvite.TryRead(value, out var code)) return false;
            multiplayerHud.SetInvite(code);
            return true;
        }

        public void HostOnline(string name, int color) => ConnectOnline(name, color, null);
        public void JoinOnline(string name, int color, string code) => ConnectOnline(name, color, code ?? "");

        // 두 창 인터넷 시험도 일반 빌드와 동일하게 사용자가 버튼을 눌러야 서비스에 접속한다.
        public void OpenOnlineMenu(bool host)
        {
            if (!isActiveAndEnabled || Busy || Room.State != RoomState.Menu) return;
            multiplayerHud.SetOnlinePlayer(host ? LocalPair.HostName : LocalPair.ClientName,
                host ? LocalPair.HostColor : LocalPair.ClientColor);
        }

        private void ConnectOnline(string name, int color, string code)
        {
            if (Busy || Room.State != RoomState.Menu || !PrepareDevices()) return;
            bool host = code == null;
            _ = Room.ConnectOnlineAsync(host, name, color, async (token, report) =>
            {
                var link = await RelayRoomTransport.OpenAsync(host, code, token, report);
                return (link, link.JoinCode);
            });
        }

        public void StartMatch() => Room.StartMatch();
        public void Rematch() => Room.Rematch();
        public void ToggleReady() => Room.ToggleReady();
        public void StartRace() => Room.StartRace();
        public void ReturnToLobby()
        {
            Room.ReturnToLobby();
            // 참가자의 F3은 방의 상태도, 현재 시점도 바꾸지 않는다.
            if (Room.State == RoomState.Lobby) ClearRound();
        }

        public void Leave()
        {
            pair = null;
            Room.Leave();
            workshop = null;
            // OnGUI에서 나간 경우에도 다음 Update까지 카메라와 커서를 붙잡아 두지 않는다.
            ClearRound();
            ApplyLayout(null);
        }

        private void ApplyLayout(CourseLayout layout)
        {
            if (ReferenceEquals(layout, applied)) return;
            applied = layout;
            if (!solo || !solo.Course) return;
            terrain.Apply(layout);
            if (!solo.Runner) return;
            solo.Runner.Respawn(solo.Course.Spawn.position, solo.Course.Spawn.rotation);
            if (view && view.enabled) view.Snap();
        }

        public void BackToSolo()
        {
            enabled = false;
            controls.ExternalSimulation = false;
            controls.MovementEnabled = true;
            controls.enabled = true;
            solo.enabled = true;
            practiceHud.enabled = true;
            solo.Restart();
        }

        private void Update()
        {
            view.Shots.Restore();
            if (!Application.isFocused || controls.MenuOpen) reset = false;
            if (!controls.MenuOpen && Room.State == RoomState.Lobby && !Room.IsHost && Application.isFocused &&
                Input.GetKeyDown(KeyCode.E))
                Room.ToggleReady();
            if (!controls.MenuOpen && Room.State >= RoomState.Building && Application.isFocused)
            {
                if (Room.IsLab)
                {
                    if (Input.GetKeyDown(KeyCode.F5)) ToggleLabPlay();
                    else if (Room.State == RoomState.Racing)
                    {
                        if (Input.GetKeyDown(KeyCode.F2)) ToggleLabPlay();
                        else if (Input.GetKeyDown(KeyCode.T))
                        {
                            workshop.RecordClear();
                            Room.SetLabPlaying(true);
                        }
                    }
                }
                else if (Input.GetKeyDown(KeyCode.F2)) Leave();
                else if (Input.GetKeyDown(KeyCode.F3)) ReturnToLobby();
                else if (Room.State == RoomState.Racing && !Room.IsMatch) reset |= Input.GetKeyDown(KeyCode.T);
            }
            if (!controls.MenuOpen && Room.State is RoomState.Lobby or RoomState.Racing)
            {
                var action = RobotAct.Key();
                if (action != RobotGesture.Idle)
                {
                    if (Room.IsLab) solo.Runner.GetComponentInChildren<RunnerVisual>()?.Perform(action);
                    else Room.TryGesture(action);
                }
            }
            float elapsed = Time.unscaledDeltaTime;
#if UNITY_EDITOR
            if (CaptureInterval > 0 && !Room.IsOnline && Room.IsHost) elapsed = CaptureInterval;
#endif
            Room.Poll(elapsed);
            if (pair != null)
            {
                pair.Advance(elapsed);
                if (!pair.Waiting) pair = null;
            }
            bool onTrack = Room.State == RoomState.Countdown || Room.State == RoomState.Racing;
            if (race != null && (!onTrack || race.RaceId != Room.RaceId))
                StopRace();
            // 한 번의 Poll에서 이전 설치 종료와 다음 라운드 시작을 모두 받았을 수 있다.
            if (construction != null && buildingRace != Room.RaceId) StopBuilding(false);
            // 대기실·연결 종료 시에도 바뀐 코스의 충돌체와 시작점을 즉시 맞춘다.
            bool changed = !ReferenceEquals(applied, Room.Layout);
            ApplyLayout(Room.Layout);
            terrain?.Animate(Time.time);
            if (Room.State == RoomState.Building)
            {
                if (construction == null)
                {
                    view.enabled = false;
                    solo.Runner.Respawn(solo.Course.Spawn.position, solo.Course.Spawn.rotation);
                    if (!building) building = gameObject.AddComponent<BuildController>();
                    building.enabled = true;
                    building.Configure(Room, Lens, practiceHud.KoreanFont, terrain);
                    if (Room.IsLab) building.AttachWorkshop(this, terrain, workshop);
                    buildingRace = Room.RaceId;
                    construction = new CourseDevices(Room);
                }
                else if (Room.IsLab && (changed || renderedDevices > Room.Devices.Count))
                {
                    // 편집기는 삭제와 되돌리기를 허용한다. 경기 중에는 승인된 순번을 유지한다.
                    construction.RefreshWorkshop();
                }
                construction.AddApproved();
                building.RefreshLayers(changed);
                construction.SetCeiling(building.Ceiling, building.SingleLayer);
                renderedDevices = Room.Devices.Count;
                return;
            }

            if (construction != null) StopBuilding(onTrack);
            if (!onTrack) return;
            if (race == null)
            {
                race = new NetworkRace(Room, solo.Course, solo.Runner, construction);
                construction = null; // 이후에는 레이스가 장치를 관리한다.
                race.LocalRespawned += Snap;
                if (!Room.IsHost && Room.IsMatch) view.Configure(Runner(Room.LocalSlot));
                Snap();
                controls.MovementEnabled = false;
                controls.enabled = true;
            }

            race.Synchronize();
            if (Lens) race.SetAudience(Lens.transform.position, Spectating);
            if (Room.State == RoomState.Countdown) return;
            var local = Room.Players[Room.LocalSlot];
            controls.MovementEnabled = !local.Done;
            accumulated += Mathf.Min(elapsed, .2f);
            while (accumulated >= NetworkRace.Step)
            {
                race.Simulate(controls.ConsumeCommand(), reset);
                reset = false;
                accumulated -= NetworkRace.Step;
            }
            race.Interpolate(elapsed, accumulated / NetworkRace.Step);
            // 방장의 완주와 관전 대상의 순간이동은 위 틱에서 발생할 수 있다.
            // 보간까지 마친 표시 위치로 같은 프레임에 카메라를 옮긴다.
            if (local.Done) controls.MovementEnabled = false;
            if (!Room.IsLab && Spectating < 0 && !local.Eliminated)
            {
                bool playing = view.Shots.Track(Runner(Room.LocalSlot), solo.Course.Goal, local.FinishPlace > 0,
                    view.enabled && view.Reaction > 0 && !controls.MenuOpen, elapsed);
                if (playing && Application.isFocused &&
                    (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.RightArrow)))
                    view.Shots.Skip();
                if (view.Shots.Playing) return;
            }
            if (local.Done) UpdateSpectator();
        }

        // 일반 추적과 로봇의 LateUpdate를 마친 뒤 최종 표시 자세만 기록한다.
        private void LateUpdate()
        {
            if (race == null || !view || controls.MenuOpen || Room.IsLab) return;
            if (Room.State == RoomState.Countdown) view.Shots.Grid(view, solo.Course.Spawn, Room.Remaining);
            else if (Room.State == RoomState.Racing && Spectating < 0) view.Shots.Present(view);
        }

        private void UpdateSpectator()
        {
            int direction = 0;
            if (Application.isFocused && !controls.MenuOpen)
            {
                if (Input.GetKeyDown(KeyCode.LeftArrow)) direction = -1;
                if (Input.GetKeyDown(KeyCode.RightArrow)) direction = 1;
            }
            int target = Room.SpectatorTarget(Spectating, direction);
            var player = target >= 0 ? Room.Players[target] : null;
            int teleports = player == null ? 0 : player.Respawns + player.Warps;
            // 관전 대상이 포털을 통과했을 때도 카메라가 맵 전체를 가로질러 보간되지 않게 한다.
            if (target == Spectating && teleports == spectatedTeleports) return;
            Spectating = target;
            spectatedTeleports = teleports;
            view.Configure(target < 0 ? solo.Runner.transform : Runner(target));
            view.Snap();
        }

        private void Snap()
        {
            controls.ClearCommands();
            view.Snap();
        }

        private void StopBuilding(bool keepDevices)
        {
            if (building && building.enabled)
            {
                // 설치 시간이 끝나면 도움말을 닫고 다음 모드에 마우스와 키 입력을 넘긴다.
                ClosePause();
                building.enabled = false;
                if (view) view.enabled = true;
            }
            if (keepDevices) return;
            construction?.Dispose();
            construction = null;
        }

        private void StopRace()
        {
            if (controls) controls.enabled = false;
            ClosePause();
            Spectating = -1;
            spectatedTeleports = 0;
            if (view) view.Shots.Reset();
            race.Dispose();
            race = null;
            accumulated = 0;
            reset = false;
            if (!view || !solo || !solo.Runner || !solo.Course) return;
            view.Configure(solo.Runner.transform);
            solo.Runner.Respawn(solo.Course.Spawn.position, solo.Course.Spawn.rotation);
            view.Snap();
        }

        private void ClosePause()
        {
            if (controls && controls.MenuOpen && TryGetComponent<PauseMenu>(out var menu))
                menu.Close();
        }

        private void ClearRound()
        {
            StopBuilding(false);
            if (race != null) StopRace();
        }

        private void OnDisable()
        {
            Leave();
            if (multiplayerHud) multiplayerHud.enabled = false;
            Application.runInBackground = wasRunningInBackground;
        }

        private void OnDestroy()
        {
            terrain?.Dispose();
            Room.Dispose();
        }
    }
}
