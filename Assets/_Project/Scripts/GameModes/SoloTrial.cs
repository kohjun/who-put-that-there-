using UnityEngine;

namespace WhoPutThatThere
{
    // 싱글플레이 전용 진행자. 멀티플레이에서는 이 컴포넌트를 호스트의 진행자로 교체한다.
    [DefaultExecutionOrder(30)]
    public sealed class SoloTrial : MonoBehaviour
    {
        [SerializeField] private RaceCourse course;
        [SerializeField] private PlayerMotor runner;
        [SerializeField] private RaceCamera view;
        [SerializeField] private LocalPlayerInput controls;
        [SerializeField, Min(0)] private float startRadius = 0.1f;
        [SerializeField] private KeyCode retryKey = KeyCode.T;

        private Vector3 previousCenter;
        private bool onPad;
        internal int CheerTick { get; private set; } = CheerClock.Ready;
        internal int RaceTick => (int)(Clock.Seconds * RoomSession.TickRate);
        internal bool Cheering => CheerPad.Affects(CheerTick, RaceTick, course.Spawn, runner.transform.position);

        public SteamParty Steam { get; set; }
        public TrialClock Clock { get; } = new TrialClock();
        public RaceCourse Course => course;
        public PlayerMotor Runner => runner;
        public byte Outfit { get; private set; }

        internal void ApplyOutfit(byte style)
        {
            if (!RoomOutfit.IsValid(style)) return;
            Outfit = style;
            var model = runner.GetComponentInChildren<RunnerVisual>(true);
            if (model) model.SetOutfit(style);
        }

        internal Vector3 ReplayFeet => view.Shots.Feet;
        internal bool Replay => view && view.Shots.ShowingRun;
        public bool Captured => controls.Captured;
        public float Progress => Clock.State == TrialClock.Stage.Finished
            ? 1f : course.Progress(runner.transform.position);

        public void Configure(RaceCourse raceCourse, PlayerMotor motor, RaceCamera cameraRig, LocalPlayerInput input)
        {
            course = raceCourse;
            runner = motor;
            view = cameraRig;
            controls = input;
        }

        private PauseMenu pause;

        private void Start()
        {
            ApplyOutfit(GamePreferences.LoadOutfit());
            Restart();
            pause = gameObject.AddComponent<PauseMenu>();
            int pairPort = 0;
            bool onlineGuest = false;
#if WPTT_LOCAL_PLAYER && UNITY_STANDALONE && !UNITY_EDITOR
            // 로컬 테스트 빌드에서만 에디터가 넘긴 루프백 포트를 받는다.
            var args = System.Environment.GetCommandLineArgs();
            LocalPair.TryReadPort(args, out pairPort);
            onlineGuest = LocalPair.IsOnlineGuest(args);
#endif
            pause.Configure(this, controls, view, GetComponent<TrialHud>()?.KoreanFont, pairPort != 0 || onlineGuest);
            gameObject.AddComponent<RaceAudio>().Configure(this);
            gameObject.AddComponent<GameMusic>().Configure(this);
            RacePresentation.Attach(this);
            if (pairPort != 0 || onlineGuest)
            {
                OpenMultiplayer();
                var multiplayer = GetComponent<LocalMultiplayer>();
                if (onlineGuest) multiplayer.OpenOnlineMenu(false);
                else multiplayer.OpenLocalPair(pairPort);
            }
        }

        public void OpenMultiplayer()
        {
            if (!enabled) return;
            var multiplayer = GetComponent<LocalMultiplayer>();
            if (!multiplayer) multiplayer = gameObject.AddComponent<LocalMultiplayer>();
            multiplayer.Open(this, controls, view);
        }

        public void Restart()
        {
            Clock.Restart();
            CheerTick = CheerClock.Ready;
            controls.CheerBoost = onPad = false;
            controls.MovementEnabled = true;
            ReturnToStart();
        }

        private void ReturnToStart()
        {
            runner.Respawn(course.Spawn.position, course.Spawn.rotation);
            runner.GetComponentInChildren<RunnerVisual>()?.Perform(RobotGesture.Idle);
            previousCenter = runner.Center;
            view.Snap();
        }

        private void Update()
        {
            view.Shots.Restore();
            if (pause && pause.IsOpen) return;
            if (Application.isFocused && Input.GetKeyDown(KeyCode.F2))
            {
                OpenMultiplayer();
                return;
            }

            if (Application.isFocused && Input.GetKeyDown(retryKey))
            {
                Restart();
                return;
            }

            var action = RobotAct.Key();
            if (action != RobotGesture.Idle) runner.GetComponentInChildren<RunnerVisual>()?.Perform(action);
            Tick(Time.deltaTime);
            bool playing = view.Shots.Track(runner.transform, course.Goal, Clock.State == TrialClock.Stage.Finished,
                view.enabled && view.Reaction > 0, Time.deltaTime);
            if (playing && Application.isFocused && Input.GetKeyDown(KeyCode.Space)) view.Shots.Skip();
        }

        private void LateUpdate()
        {
            if (view && (!pause || !pause.IsOpen)) view.Shots.Present(view);
        }

        private void OnDisable()
        {
            if (controls) controls.CheerBoost = false;
            if (view) view.Shots.Reset();
        }

        // 이동 처리 직후 한 번 실행한다. 자동 테스트에서도 같은 순서를 사용한다.
        public void Tick(float deltaTime)
        {
            Vector3 feet = runner.transform.position;
            Vector3 offset = feet - course.Spawn.position;
            offset.y = 0;
            if (Clock.State != TrialClock.Stage.Finished)
            {
                Vector3 center = runner.Center;
                Clock.Advance(deltaTime, offset.sqrMagnitude > startRadius * startRadius,
                    course.CrossedGoal(previousCenter, center));
                previousCenter = center;
                if (Clock.State == TrialClock.Stage.Finished)
                {
                    controls.MovementEnabled = false;
                    runner.SettleAtGoal(course.Goal);
                    runner.GetComponentInChildren<RunnerVisual>()?.Perform(RobotGesture.Victory);
                }
            }

            bool contact = Clock.State == TrialClock.Stage.Running &&
                CheerPad.Touching(course.Spawn, feet, runner.CapturePose());
            if (contact && !onPad && CheerClock.Available(CheerTick, RaceTick)) CheerTick = RaceTick;
            onPad = contact;
            controls.CheerBoost = Clock.State == TrialClock.Stage.Running && Cheering;
            if (feet.y >= course.FallY) return;

            Clock.RecordFall();
            ReturnToStart();
        }
    }
}
