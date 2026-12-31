using UnityEngine;

namespace WhoPutThatThere
{
    /// <summary>로컬 소유 캐릭터에만 활성화한다. 원격 캐릭터는 입력과 카메라를 사용하지 않는다.</summary>
    [DisallowMultipleComponent, RequireComponent(typeof(PlayerMotor))]
    public sealed class LocalPlayerInput : MonoBehaviour
    {
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private RaceCamera view;

        // 렌더 프레임 사이에 점프 후 다이빙을 차례로 누르면 서로 다른 틱에 전달한다.
        // 같은 프레임의 동시 입력은 모터가 판단하며 버튼을 뗀 뒤에도 이동을 반복하지 않는다.
        public struct CommandBuffer
        {
            private PlayerCommand held;
            private PlayerCommand? first, second;

            public void Record(PlayerCommand sample)
            {
                if (!sample.JumpPressed && !sample.DivePressed && !sample.RescuePressed && !sample.ShovePressed)
                {
                    held = sample;
                    return;
                }

                held = new PlayerCommand(sample.Direction, sample.Sprint, false, false);
                if (!first.HasValue) first = sample;
                else if (!second.HasValue) second = sample;
            }

            public PlayerCommand Consume()
            {
                if (!first.HasValue) return held;
                var command = first.Value;
                first = second;
                second = null;
                return command;
            }
        }

        private CommandBuffer pending;
        private bool movementEnabled = true;
        private bool externalSimulation;
        private bool skipLook;
        private int menuClosedFrame = -1;

        public bool MovementEnabled
        {
            get => movementEnabled;
            set
            {
                if (movementEnabled == value) return;
                movementEnabled = value;
                if (!value) ClearCommands();
                // LocalMultiplayer는 이 컴포넌트의 Update 뒤에 출발을 승인한다.
                // 이미 지나간 출발 프레임의 키 입력을 첫 네트워크 틱 전에 한 번 읽는다.
                else if (ExternalSimulation && Captured && CanCapture) ReadMovement();
            }
        }

        public bool ExternalSimulation
        {
            get => externalSimulation;
            set
            {
                if (value != externalSimulation) ClearCommands();
                externalSimulation = value;
            }
        }

        private bool ownsCursor;
        private int focusFrame = -1;
#if UNITY_EDITOR
        // PlayMode 촬영은 1프레임 분량의 상대 이동만 공급한다. OS 커서를 옮기지 않는다.
        private Vector2? replayMouse;
        private int replayFrame = -1;
        internal void ReplayMouse(Vector2 delta)
        {
            if (isActiveAndEnabled && !MenuOpen) replayMouse = delta;
        }
        public bool Captured => ownsCursor || replayFrame == Time.frameCount;
#else
        public bool Captured => ownsCursor;
#endif
        public bool MenuOpen { get; private set; }
        // Setup Project에서도 Configure를 호출하므로 편집 중인 창에는 잠금을 걸지 않는다.
        private bool CanCapture => Application.isPlaying && Application.isFocused &&
            motor && view && isActiveAndEnabled && !MenuOpen;

        // 메뉴를 여는 순간 누적된 단발 명령까지 버린다. 멀티플레이 틱은 계속 빈 입력을 소비한다.
        internal void SetMenuOpen(bool open)
        {
            if (MenuOpen && !open) menuClosedFrame = Time.frameCount;
            MenuOpen = open;
            SetCaptured(CanCapture);
        }

        public void Configure(PlayerMotor playerMotor, RaceCamera raceCamera)
        {
            motor = playerMotor;
            view = raceCamera;
            ClearCommands();
            SetCaptured(CanCapture);
        }

        public PlayerCommand ConsumeCommand() => pending.Consume();

        public void ClearCommands() => pending = default;

        private void OnEnable() => SetCaptured(CanCapture);

        private void OnDisable() => SetCaptured(false);

        private void OnApplicationFocus(bool focused)
        {
            focusFrame = Time.frameCount;
            if (!focused) SetCaptured(false);
        }

        private void SetCaptured(bool capture)
        {
            if (!capture)
            {
                ClearCommands();
#if UNITY_EDITOR
                replayMouse = null;
                replayFrame = -1;
#endif
            }
            // 마우스를 소유한 적 없는 복제본은 전역 커서 상태를 변경하지 않는다.
            if (ownsCursor == capture) return;
            ownsCursor = capture;
            skipLook = capture;
            Cursor.lockState = capture ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !capture;
        }

        internal bool CheerBoost { get; set; }

        private void Update()
        {
            if (!motor || !view || MenuOpen) return;
#if UNITY_EDITOR
            if (replayMouse is Vector2 sample)
            {
                replayMouse = null;
                replayFrame = Time.frameCount;
                ApplyLook(sample, Vector2.zero);
            }
            else
#endif
            if (Application.isFocused) ReadControls();
            else SetCaptured(false);
            // 커서가 풀려도 중력, 발판 이동, 기절 시간은 계속 적용한다.
            if (!ExternalSimulation)
                motor.SimulatePowered(ConsumeCommand(), Time.deltaTime, default, CheerBoost,
                    CheerBoost ? LandmarkPower.Wings : LandmarkPower.None);
        }

        // 잠금이 풀린 뒤에는 창 안에서 움직인 마우스만 인정한다. 포커스가
        // 바뀌거나 OS가 커서를 옮긴 프레임은 의도한 시점 조작으로 보지 않는다.
        internal static bool ResumePointer(Vector2 delta, Vector2 point, int width, int height, bool changingFocus) =>
            !changingFocus && point.x >= 0 && point.x < width && point.y >= 0 && point.y < height &&
            delta.sqrMagnitude > 0;

        private void ReadControls()
        {
            var mouse = new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"));
            var stick = ControllerInput.Look;
            bool lost = ownsCursor && !skipLook && Cursor.lockState != CursorLockMode.Locked;
            if (lost) SetCaptured(false);
            if (!ownsCursor)
            {
                bool moved = ResumePointer(mouse, Input.mousePosition, Screen.width, Screen.height,
                    lost || Time.frameCount == focusFrame);
                if (!moved && !Input.GetMouseButtonDown(0) && !Input.GetKeyDown(KeyCode.W) &&
                    !Input.GetKeyDown(KeyCode.A) && !Input.GetKeyDown(KeyCode.S) && !Input.GetKeyDown(KeyCode.D) &&
                    !ControllerInput.Jump && ControllerInput.Move.sqrMagnitude <= .1f && stick.sqrMagnitude <= .1f)
                    return;

                // 잠금 요청 전에 읽은 실제 이동은 바로 반영한다. 다음 프레임의 중앙 복귀량은 버린다.
                if (moved) ApplyLook(mouse, Vector2.zero);
                SetCaptured(true);
            }
            else if (!skipLook) ApplyLook(mouse, stick);
            else skipLook = false;
            if (MovementEnabled) ReadMovement();
        }

        private void ApplyLook(Vector2 mouse, Vector2 stick)
        {
            // 정지, 카운트다운, 관전 중에도 로컬 시점은 움직인다. 스틱에만 시간을 곱한다.
            view.Look(mouse + stick * (95f * Time.unscaledDeltaTime));
        }

        internal Vector3 WorldDirection(float x, float z) =>
            Quaternion.Euler(0f, view.Yaw, 0f) * new Vector3(x, 0f, z);

        private void ReadMovement()
        {
            float x = Axis(KeyCode.D, KeyCode.A);
            float z = Axis(KeyCode.W, KeyCode.S);
            Vector2 pad = ControllerInput.Move;
            if (x == 0 && z == 0) { x = pad.x; z = pad.y; }
            Vector3 direction = WorldDirection(x, z);
            RecordMovement(new PlayerCommand(direction, Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.JoystickButton5),
                Input.GetKeyDown(KeyCode.Space) || ControllerInput.Jump,
                Input.GetKeyDown(KeyCode.LeftControl) || Input.GetKeyDown(KeyCode.JoystickButton2),
                ExternalSimulation && (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.JoystickButton3)),
                ExternalSimulation && (Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.JoystickButton1))));
        }

        internal void RecordMovement(PlayerCommand sample)
        {
            // 한 프레임의 B가 메뉴 닫기와 방해를 동시에 일으키지 않도록 단발 입력만 버린다.
            if (Time.frameCount == menuClosedFrame)
                sample = new PlayerCommand(sample.Direction, sample.Sprint, false, false);
            pending.Record(sample);
        }

        private static float Axis(KeyCode positive, KeyCode negative) =>
            (Input.GetKey(positive) ? 1f : 0f) - (Input.GetKey(negative) ? 1f : 0f);
    }
}
