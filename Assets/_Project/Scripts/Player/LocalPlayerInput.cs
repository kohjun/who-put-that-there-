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

        public bool Captured { get; private set; }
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
            if (!focused) SetCaptured(false);
        }

        private void SetCaptured(bool capture)
        {
            if (!capture) ClearCommands();
            // 마우스를 소유한 적 없는 복제본은 전역 커서 상태를 변경하지 않는다.
            if (Captured == capture) return;
            Captured = capture;
            skipLook = capture;
            Cursor.lockState = capture ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !capture;
        }

        private void Update()
        {
            if (!motor || !view || MenuOpen) return;
            if (!Application.isFocused || (Captured && !skipLook && Cursor.lockState != CursorLockMode.Locked))
                SetCaptured(false);
            if (!Captured && Application.isFocused && (Input.GetMouseButtonDown(0) || ControllerInput.Jump || ControllerInput.Move.sqrMagnitude > .1f))
                SetCaptured(true);

            // 잠금 직후 OS가 마우스를 창 중앙으로 옮긴 변위를 시점 회전으로 해석하지 않는다.
            if (Captured && !skipLook)
                view.Look(new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) + ControllerInput.Look * (95 * Time.unscaledDeltaTime));
            skipLook = false;
            if (Captured && MovementEnabled) ReadMovement();
            // 커서가 풀려도 중력, 발판 이동, 기절 시간은 계속 적용한다.
            if (!ExternalSimulation)
                motor.Simulate(ConsumeCommand(), Time.deltaTime);
        }

        private void ReadMovement()
        {
            float x = Axis(KeyCode.D, KeyCode.A);
            float z = Axis(KeyCode.W, KeyCode.S);
            Vector2 pad = ControllerInput.Move;
            if (x == 0 && z == 0) { x = pad.x; z = pad.y; }
            Vector3 direction = Quaternion.Euler(0f, view.Yaw, 0f) * new Vector3(x, 0f, z);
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
