using UnityEngine;
using NVector3 = System.Numerics.Vector3;

namespace WhoPutThatThere
{
    [DisallowMultipleComponent, RequireComponent(typeof(CharacterController))]
    public sealed class PlayerMotor : MonoBehaviour
    {
        [Header("이동")]
        [SerializeField, Min(0f)] private float walkSpeed = 5.8f;
        [SerializeField, Min(0f)] private float sprintSpeed = 8.6f;
        [SerializeField, Min(0f)] private float acceleration = 38f;
        [SerializeField, Min(0f)] private float braking = 46f;
        [SerializeField, Min(0f)] private float turnSpeed = 850f;
        [SerializeField, Min(0f)] private float airAcceleration = 15f;
        [SerializeField, Min(0f)] private float airBraking = 4f;
        [Tooltip("현재 속도와 다른 방향을 눌렀을 때 적용할 공중 조향 가속 비율")]
        [SerializeField, Range(0f, 1.5f)] private float airTurnBoost = .65f;
        [Tooltip("기절한 채 바닥에 닿았을 때의 감속도 (m/s²)")]
        [SerializeField, Min(0f)] private float stunGroundBraking = 12f;

        [Header("지면과 점프")]
        [SerializeField] private LayerMask groundLayers = 1;
        [SerializeField, Min(0f)] private float groundTolerance = 0.08f;
        [SerializeField, Min(0f)] private float groundStickSpeed = 3f;
        [Tooltip("지상 이동 중 내리막을 따라 발을 내릴 수 있는 최대 거리 (m)")]
        [SerializeField, Min(0f)] private float downhillSnapDistance = 0.16f;
        [SerializeField, Min(0.1f)] private float gravity = 25f;
        [SerializeField, Min(1f)] private float fallSpeedLimit = 40f;
        [SerializeField, Min(0f)] private float jumpHeight = 1.75f;
        [SerializeField, Min(0f)] private float coyoteTime = 0.12f;
        [SerializeField, Min(0f)] private float jumpBuffer = 0.14f;

        [Header("턱과 절벽")]
        [Tooltip("네이티브 캡슐이 점프 없이 넘는 단차 (m)")]
        [SerializeField, Range(0f, .6f)] private float stepHeight = .4f;
        [SerializeField] private bool grabLedges = true;
        [SerializeField, Range(.75f, 1.3f)] private float handHeight = .96f;
        [SerializeField, Range(.06f, .28f)] private float handReach = .18f;
        [SerializeField, Range(.4f, 5f)] private float hangSeconds = 1.6f;
        [Tooltip("방향을 계속 누르면 자동으로 올라오기까지 걸리는 시간 (초). 0이면 점프 키로만 오른다.")]
        [SerializeField, Range(0f, 1f)] private float autoClimbDelay = .24f;
        [SerializeField, Min(0f)] private float maxGrabFallSpeed = 16f;
        [SerializeField, Range(.1f, 1f)] private float regrabDelay = .35f;
        [SerializeField, Min(.1f)] private float climbSpeed = 4.5f;
        [SerializeField, Min(.1f)] private float climbClearance = .35f;

        [Header("선택형 공중 도약 (한 번 착지할 때까지 한 번만)")]
        [SerializeField] private bool allowAirJump;
        [SerializeField] private bool allowWallKick;
        [SerializeField, Range(.25f, 1.5f)] private float airJumpHeightRatio = .8f;
        [SerializeField, Min(0f)] private float wallKickSpeed = 7f;

        // 방장이 보내는 활성 구간에서만 적용한다. 기본 수치를 바꾸지 않아 재경기·연습에 남지 않는다.
        internal const int BoostSpeedPercent = 20;
        internal const int BoostHeightPercent = 35;

        [Header("발판에서 이탈할 때")]
        [SerializeField, Range(0f, 1f)] private float platformMomentum = 1f;
        [SerializeField, Min(0f)] private float maxPlatformLaunchSpeed = 15f;

        [Header("다이빙")]
        [SerializeField, Min(0f)] private float diveSpeed = 12f;
        [SerializeField, Min(0f)] private float diveLift = 2.6f;
        [SerializeField, Min(0.01f)] private float diveDuration = 0.28f;
        [SerializeField, Min(0f)] private float recoveryDuration = 0.23f;
        [Tooltip("다이빙이 끝난 뒤 회복 중 바닥에서의 감속도 (m/s²)")]
        [SerializeField, Min(0f)] private float recoveryGroundBraking = 28f;

        public Vector3 Velocity { get; private set; }
        internal int GroundMask => groundLayers;
        public Vector3 Center => transform.TransformPoint(controller.center);
        public bool IsGrounded { get; private set; }
        public bool IsDiving => diveLeft > 0f;
        public bool IsStunned => stunLeft > 0f;
        public bool IsHanging => ledgeLeft > 0f;
        public bool AllowAirJump { get => allowAirJump; set => allowAirJump = value; }
        public bool AllowWallKick { get => allowWallKick; set => allowWallKick = value; }
        public bool CanControl => !IsStunned && !IsDiving && !IsHanging && recoveryLeft <= 0f;

        // 모터가 이동한 직후 같은 틱에 망치가 타격할 때만 판정기에 전달한다.
        internal Vector3 SupportMomentum { get; private set; }

        private CharacterController controller;
        private Vector3 planarVelocity;
        private float verticalSpeed;
        private float coyoteLeft;
        private float bufferLeft;
        private float stunLeft;
        private float diveLeft;
        private float recoveryLeft;
        private bool usedDive, airJumpUsed;
        private float ledgeLeft;
        private TileKind trap;
        private bool trapPushed;
        private int trapIndex, trapTicks, trapCooldown;

        private Collider support;
        private Vector3 supportLocalPoint;
        private PlayerSurface surface;
        private float steeringGrip = 1f;
        private float brakingGrip = 1f;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            controller.stepOffset = Mathf.Min(stepHeight, controller.height * .5f);
            // 플레이어가 서로 길을 막지 않도록 전용 레이어만 제외한다.
            if (gameObject.layer != 0)
                controller.excludeLayers |= 1 << gameObject.layer;
        }

        public void Respawn(Vector3 position, Quaternion rotation)
        {
            Teleport(position, rotation);
            LoadMotion(default);
        }

        // 결승선 끝에서 다이빙으로 완주해도 남은 수평 관성이나 예약 점프로 다시 추락하지 않는다.
        // 공중에서 통과한 경우에는 높이를 유지하고 아래로 착지하게 한다.
        internal RunnerPose SettleAtGoal(BoxCollider goal)
        {
            var center = Center;
            Vector3 correction = goal.ClosestPoint(center) - center;
            correction.y = 0;
            var pose = new RunnerPose
            {
                Position = ToNumerics(transform.position + correction),
                Yaw = transform.eulerAngles.y,
                Grounded = IsGrounded,
                Vertical = Mathf.Min(0f, verticalSpeed)
            };
            RestorePose(pose);
            return pose;
        }

        public static Vector3 ToUnity(NVector3 value) => new Vector3(value.X, value.Y, value.Z);
        public static NVector3 ToNumerics(Vector3 value) => new NVector3(value.x, value.y, value.z);

        public RunnerPose CapturePose() => new RunnerPose
        {
            Position = ToNumerics(transform.position),
            Yaw = transform.eulerAngles.y,
            Velocity = ToNumerics(Velocity),
            Planar = ToNumerics(planarVelocity),
            Vertical = verticalSpeed,
            Coyote = coyoteLeft,
            Buffer = bufferLeft,
            Stun = stunLeft,
            Dive = diveLeft,
            Recovery = recoveryLeft,
            Ledge = ledgeLeft,
            AirJumpUsed = airJumpUsed,
            Grounded = IsGrounded,
            UsedDive = usedDive,
            Trap = trap, TrapPushed = trapPushed, TrapIndex = trapIndex, TrapTicks = trapTicks, TrapCooldown = trapCooldown
        };

        /// <summary>호스트가 확인한 틱으로 복구한 후 미확인 명령만 다시 실행한다.</summary>
        public void RestorePose(RunnerPose pose)
        {
            Teleport(ToUnity(pose.Position), Quaternion.Euler(0f, pose.Yaw, 0f));
            LoadMotion(pose);
            if (!pose.Grounded) return;

            // 호스트 틱의 발판 위치에서 접점을 다시 잡아 첫 재실행 틱부터 탑승 이동을 반영한다.
            UpdateGround(out _);
            if (support)
                supportLocalPoint = support.transform.InverseTransformPoint(transform.position);
            IsGrounded = pose.Grounded;
        }

        /// <summary>충돌체를 꺼 둔 원격 캐릭터의 표시용이다. 물리 이동을 실행하지 않는다.</summary>
        public void DisplayPose(RunnerPose pose)
        {
            transform.SetPositionAndRotation(ToUnity(pose.Position), Quaternion.Euler(0f, pose.Yaw, 0f));
            LoadMotion(pose);
        }

        private void Teleport(Vector3 position, Quaternion rotation)
        {
            if (!controller)
                controller = GetComponent<CharacterController>();

            bool wasEnabled = controller.enabled;
            controller.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            controller.enabled = wasEnabled;
        }

        // 호스트와 소유자 예측이 동일한 입력을 소비한다. 접지·이동 발판과 충돌체는 그대로 둔다.
        internal Vector3 AdvanceTrap(CourseLayout layout, ref PlayerCommand command)
        {
            if (trapTicks <= 0 && trapCooldown <= 0) return Vector3.zero;
            var pose = CapturePose();
            var push = MapTrapRules.Advance(layout, ref pose, command.JumpPressed, out bool locked);
            if (locked) command = default;
            LoadVelocity(pose);
            return ToUnity(push);
        }

        private void LoadVelocity(in RunnerPose pose)
        {
            trap = pose.Trap;
            trapPushed = pose.TrapPushed;
            trapIndex = pose.TrapIndex;
            trapTicks = pose.TrapTicks;
            trapCooldown = pose.TrapCooldown;
            Velocity = ToUnity(pose.Velocity);
            planarVelocity = ToUnity(pose.Planar);
            verticalSpeed = pose.Vertical;
            coyoteLeft = pose.Coyote;
            bufferLeft = pose.Buffer;
            stunLeft = pose.Stun;
            diveLeft = pose.Dive;
            recoveryLeft = pose.Recovery;
            IsGrounded = pose.Grounded;
            usedDive = pose.UsedDive;
            airJumpUsed = pose.AirJumpUsed;
            // 기절로 풀린 뒤의 재잡기 제한(음수)도 예측 재실행 중 그대로 유지한다.
            bool interrupted = pose.Ledge > 0f && (pose.Stun > 0f || pose.Dive > 0f);
            ledgeLeft = pose.Grounded || interrupted ? 0 : pose.Ledge;
        }

        private void LoadMotion(in RunnerPose pose)
        {
            LoadVelocity(pose);
            // 되감기 전의 발판 접점과 바닥 마찰을 버린다.
            support = null;
            surface = null;
            SupportMomentum = Vector3.zero;
            SetGrip(1f, 1f);
        }

        /// <summary>틱마다 이동 직전에 적용한다. 얼음 영역 밖에서는 두 값 모두 1이다.</summary>
        public void SetGrip(float steering, float braking)
        {
            steeringGrip = steering;
            brakingGrip = braking;
        }

        /// <summary>장치 판정에서 호출한다. 충격량은 속도 변화량(m/s)이다.</summary>
        public void ApplyKnockback(Vector3 impulse, float stunSeconds)
        {
            if (IsHanging) ledgeLeft = -regrabDelay;
            planarVelocity += new Vector3(impulse.x, 0f, impulse.z);
            verticalSpeed += impulse.y;
            stunLeft = Mathf.Max(stunLeft, stunSeconds);
            diveLeft = recoveryLeft = coyoteLeft = bufferLeft = 0f;
            if (verticalSpeed > 0f)
            {
                if (IsGrounded && HasSupport) planarVelocity += SupportMomentum;
                SupportMomentum = Vector3.zero;
                IsGrounded = false;
                support = null;
                surface = null;
            }
            Velocity = planarVelocity + Vector3.up * verticalSpeed;
        }

        private bool HasSupport => support && support.enabled && !support.isTrigger && support.gameObject.activeInHierarchy;

        // OpenKCC의 접점 속도와 전달 가중치 개념을 사용한다. 반전 직후에는 직전 방향이
        // 섞이지 않도록 현재 틱에 충돌체가 실제 운반한 변위만 측정한다.
        private Vector3 FollowSupport(float dt)
        {
            if (!IsGrounded || !HasSupport) return Vector3.zero;
            Vector3 before = transform.position;
            Vector3 carry = support.transform.TransformPoint(supportLocalPoint) - before;
            if (carry.sqrMagnitude <= 0.0000001f) return Vector3.zero;

            controller.Move(carry);
            Vector3 actual = transform.position - before;
            actual.y = 0f; // 지면 보정이나 계단 오르기로 점프 높이가 커지지 않는다.
            return Vector3.ClampMagnitude(actual / dt, maxPlatformLaunchSpeed) * platformMomentum;
        }

        // 로컬 프레임 또는 네트워크 틱 중 한 곳에서만 호출한다.
        public void Simulate(PlayerCommand command, float deltaTime, Vector3 externalVelocity = default,
            bool boosted = false) => SimulatePowered(command, deltaTime, externalVelocity, boosted, LandmarkPower.None);

        // 능력을 캐릭터에 저장하지 않는다. 재예측 시 해당 틱의 위치와 발동 시각으로 다시 선택한다.
        internal void SimulatePowered(PlayerCommand command, float deltaTime, Vector3 externalVelocity,
            bool boosted, LandmarkPower power)
        {
            if (!controller || !controller.enabled || deltaTime <= 0f)
                return;

            var previousSupport = support;
            Vector3 momentum = FollowSupport(deltaTime);
            Vector3 start = transform.position;
            // 긴 프레임도 짧게 나누되 버튼을 누른 사건은 한 번만 소비한다.
            int count = Mathf.Max(1, Mathf.CeilToInt(deltaTime * 60f));
            float dt = deltaTime / count;
            Vector3 normal = ResolveGround();
            for (int i = 0; i < count; ++i)
            {
                Vector3 groundTravel = Step(command, dt, i == 0, normal, externalVelocity, boosted, power);
                normal = ResolveGround(groundTravel);
            }
            Velocity = IsHanging ? Vector3.zero : (transform.position - start) / deltaTime;

            // 마지막 이동 후의 접촉은 같은 프레임의 포즈와 다음 프레임의 발판 추적에 쓴다.
            if (IsGrounded)
            {
                SupportMomentum = previousSupport == support ? momentum : Vector3.zero;
                supportLocalPoint = support.transform.InverseTransformPoint(transform.position);
            }
            else
            {
                // 이번 틱의 운반은 이미 끝났다. 다시 Move하지 않고 다음 틱의 수평 속도에
                // 한 번만 더한다. 탑승 중 가만히 있을 때는 달리기 모션이 나오지 않는다.
                if (!IsHanging)
                {
                    planarVelocity += momentum;
                    Velocity += momentum;
                }
                SupportMomentum = Vector3.zero;
            }
        }

        private Vector3 Step(PlayerCommand command, float dt, bool first, Vector3 normal,
            Vector3 externalVelocity, bool boosted, LandmarkPower power)
        {
            if (trapTicks > 0 || !CanControl) power = LandmarkPower.None;
            if (ledgeLeft < 0) ledgeLeft = Mathf.Min(0, ledgeLeft + dt);
            if (IsHanging)
            {
                Hang(command, dt, first, externalVelocity);
                return Vector3.zero;
            }
            bool pressJump = first && command.JumpPressed && !IsStunned;
            if (pressJump)
                bufferLeft = jumpBuffer;

            if (CanControl)
            {
                if (first && command.DivePressed && !usedDive)
                {
                    Vector3 direction = command.Direction.sqrMagnitude > 0f
                        ? command.Direction.normalized : transform.forward;
                    // 야간에는 길게 돌진하고, 용광로에서는 한 번의 다이빙으로 아래층을 노린다.
                    planarVelocity = direction * diveSpeed * (power == LandmarkPower.Comet ? 1.45f : 1);
                    verticalSpeed = power == LandmarkPower.Plunge ? -Mathf.Max(9, diveLift) : diveLift;
                    transform.rotation = Quaternion.LookRotation(direction);
                    diveLeft = diveDuration;
                    recoveryLeft = recoveryDuration;
                    usedDive = true;
                    IsGrounded = false;
                    coyoteLeft = bufferLeft = 0f;
                }
                else
                {
                    Steer(command, dt, boosted, power);
                    float height = boosted ? jumpHeight * (1f + BoostHeightPercent * .01f) : jumpHeight;
                    if ((pressJump || bufferLeft > 0f) && (IsGrounded || coyoteLeft > 0f))
                    {
                        if (power == LandmarkPower.Spring && command.Sprint && command.Direction.sqrMagnitude > .1f)
                            height *= 1.32f;
                        verticalSpeed = Mathf.Sqrt(2f * gravity * height);
                        IsGrounded = false;
                        coyoteLeft = bufferLeft = 0f;
                    }
                    else if (pressJump && !airJumpUsed)
                        TryAirJump(command.Direction, height, power == LandmarkPower.Bubble);
                }
            }
            else if (IsGrounded && !IsDiving)
            {
                // 조작 금지 중에도 바닥 마찰은 남는다. 공중 충격과 다이빙 돌진 자체는 유지한다.
                float drag = IsStunned ? stunGroundBraking : recoveryGroundBraking;
                planarVelocity = Vector3.MoveTowards(planarVelocity, Vector3.zero, GroundRate(drag, false) * dt);
            }

            Vector3 motion;
            if (IsGrounded)
            {
                motion = GroundVelocity(planarVelocity, normal) - Vector3.up * groundStickSpeed;
            }
            else
            {
                // 시간 정지와 저중력은 주자에게만 적용한다. 다른 플레이어와 라운드 시간은 그대로 흐른다.
                float pull = power switch
                {
                    LandmarkPower.Wings when command.Sprint && verticalSpeed < 0 => .4f,
                    LandmarkPower.Pause when Mathf.Abs(verticalSpeed) <= 2.2f => .26f,
                    LandmarkPower.Moon => .64f,
                    _ => 1f
                };
                float next = Mathf.Max(verticalSpeed - gravity * pull * dt, -fallSpeedLimit);
                if (power == LandmarkPower.Chute && next < -4.2f)
                    next = Mathf.MoveTowards(next, -4.2f, gravity * 3f * dt);
                motion = planarVelocity + Vector3.up * ((verticalSpeed + next) * 0.5f);
                verticalSpeed = next;
            }

            Vector3 before = transform.position;
            // 바람과 표면 이송도 캡슐의 충돌 판정을 거친다. 매 틱 조향 속도에 누적하지 않는다.
            Vector3 requested = (motion + externalVelocity) * dt;
            CollisionFlags flags = controller.Move(requested);
            Vector3 travel = transform.position - before;
            if ((flags & CollisionFlags.Above) != 0 && verticalSpeed > 0f)
                verticalSpeed = 0f;
            if (!CanControl && (flags & CollisionFlags.Sides) != 0)
            {
                // 벽에 막힌 방향의 충격만 지운다. 모서리를 지난 뒤 이전 속도로 튀어나오지 않는다.
                Vector3 blocked = requested - travel;
                blocked.y = 0f;
                if (blocked.sqrMagnitude > .000001f && Vector3.Dot(blocked, planarVelocity) > 0f)
                    planarVelocity = Vector3.ProjectOnPlane(planarVelocity, blocked);
            }

            coyoteLeft = Mathf.Max(0f, coyoteLeft - dt);
            bufferLeft = Mathf.Max(0f, bufferLeft - dt);
            stunLeft = Mathf.Max(0f, stunLeft - dt);
            // 다이빙이 틱 중간에 끝나면 남은 시간은 같은 틱의 회복에 사용한다.
            float recoveryStep = Mathf.Max(0f, dt - diveLeft);
            diveLeft = Mathf.Max(0f, diveLeft - dt);
            recoveryLeft = Mathf.Max(0f, recoveryLeft - recoveryStep);
            if (!IsGrounded && CanControl && grabLedges && ledgeLeft == 0f &&
                verticalSpeed < 0 && verticalSpeed >= -maxGrabFallSpeed &&
                command.Direction.sqrMagnitude > .25f && externalVelocity.sqrMagnitude < .01f)
                TryGrab(command.Direction.normalized);

            return IsGrounded ? travel : Vector3.zero;
        }

        // 수평 속도와 타이머만 전송한다. 충돌체 ID를 들고 있지 않아도 복원한 위치와
        // 바라보는 방향으로 같은 모서리를 찾아 다시 시뮬레이션할 수 있다.
        private bool AtLedge(Vector3 heading, out Vector3 toward, out Vector3 hang) =>
            LedgeProbe.Find(controller, transform.position, heading, handReach, handHeight,
                groundLayers, out toward, out hang);

        private void TryGrab(Vector3 heading)
        {
            if (!AtLedge(heading, out var toward, out var hang)) return;
            controller.Move(hang - transform.position);
            if ((hang - transform.position).sqrMagnitude > .0025f) return;
            transform.rotation = Quaternion.LookRotation(toward);
            planarVelocity = Vector3.zero;
            coyoteLeft = verticalSpeed = 0;
            ledgeLeft = hangSeconds;
        }

        private void Hang(PlayerCommand command, float dt, bool first, Vector3 externalVelocity)
        {
            var toward = transform.forward;
            float input = Vector3.Dot(command.Direction, toward);
            if (first && command.DivePressed || input < -.4f || ledgeLeft <= dt ||
                externalVelocity.sqrMagnitude >= .01f || !AtLedge(toward, out _, out _))
            {
                // 놓은 직후 같은 벽에 다시 달라붙지 않는다. 바람과 타격도 매달림을 푼다.
                ledgeLeft = -regrabDelay;
                planarVelocity = -toward * 1.6f;
                bufferLeft = 0;
                return;
            }

            ledgeLeft -= dt;
            bool pulling = autoClimbDelay > 0 && input > .55f && hangSeconds - ledgeLeft >= autoClimbDelay;
            if ((first && command.JumpPressed) || bufferLeft > 0 || pulling)
            {
                // 벽 꼭대기로 순간 이동하지 않고 캡슐을 띄워 이동 도중의 충돌과 피격을 유지한다.
                ledgeLeft = -regrabDelay;
                bufferLeft = 0;
                verticalSpeed = Mathf.Sqrt(2f * gravity * (handHeight + climbClearance));
                planarVelocity = toward * climbSpeed;
            }
        }

        private void TryAirJump(Vector3 direction, float height, bool bubble)
        {
            var heading = direction.sqrMagnitude > .01f ? direction.normalized : transform.forward;
            if (allowWallKick && LedgeProbe.Wall(controller, Center, heading, groundLayers, out var away))
            {
                planarVelocity = away * wallKickSpeed;
                transform.rotation = Quaternion.LookRotation(away);
                ledgeLeft = -regrabDelay;
            }
            else if (!allowAirJump && !bubble) return;

            airJumpUsed = true;
            verticalSpeed = Mathf.Sqrt(2f * gravity * height * airJumpHeightRatio);
            bufferLeft = 0;
        }

        internal static Vector3 GroundVelocity(Vector3 planar, Vector3 normal)
        {
            // 경사 접선과 수평 입력이 위에서 봤을 때 평행해야 대각선으로 걸어도 옆으로 새지 않는다.
            Vector3 tangent = planar * normal.y - Vector3.up * Vector3.Dot(planar, normal);
            return tangent.normalized * planar.magnitude;
        }

        private float GroundRate(float rate, bool moving)
        {
            if (surface && surface.isActiveAndEnabled)
                rate *= moving ? surface.Steering : surface.Braking;
            return IceFloorLogic.Rate(rate, moving, steeringGrip, brakingGrip);
        }

        private void Steer(PlayerCommand command, float dt, bool boosted, LandmarkPower power)
        {
            bool moving = command.Direction.sqrMagnitude > 0f;
            float rate = moving ? airAcceleration : airBraking;
            if (IsGrounded) rate = GroundRate(moving ? acceleration : braking, moving);
            else if (moving && planarVelocity.sqrMagnitude > .01f)
            {
                // 진행 방향을 뒤집을 때만 강하게 잡아 주고 순방향 발판 관성과 무입력 감속은 유지한다.
                float redirect = .5f * (1f - Vector3.Dot(planarVelocity.normalized, command.Direction.normalized));
                rate *= 1f + airTurnBoost * redirect;
            }
            float speed = command.Sprint ? sprintSpeed : walkSpeed;
            if (boosted) speed *= 1f + BoostSpeedPercent * .01f;
            if (!IsGrounded && power == LandmarkPower.Magnet) rate *= moving ? 2.6f : 4f;
            if (power == LandmarkPower.Rush && command.Sprint) speed *= 1.28f;
            Vector3 target = command.Direction * speed;
            planarVelocity = Vector3.MoveTowards(planarVelocity, target, rate * dt);
            if (moving)
                transform.rotation = Quaternion.RotateTowards(transform.rotation,
                    Quaternion.LookRotation(command.Direction), turnSpeed * dt);
        }

        private Vector3 ResolveGround(Vector3 travel = default)
        {
            UpdateGround(out var normal, travel);
            if (IsGrounded)
            {
                // 착지한 틱의 포즈에 즉시 기록한다. 다음 틱에 발판이 사라져도 점프 유예가 남는다.
                verticalSpeed = ledgeLeft = 0f;
                airJumpUsed = false;
                coyoteLeft = coyoteTime;
                if (!IsDiving) usedDive = false;
            }
            return normal;
        }

        private void UpdateGround(out Vector3 normal, Vector3 travel = default)
        {
            normal = Vector3.up;
            if (IsHanging)
            {
                IsGrounded = false;
                support = null;
                surface = null;
                return;
            }
            float radius = controller.radius * 0.92f;
            float lift = controller.skinWidth + 0.1f;
            Vector3 feet = transform.TransformPoint(controller.center) - Vector3.up * (controller.height * 0.5f);
            Vector3 origin = feet + Vector3.up * (controller.radius + lift);
            float distance = lift + controller.radius - radius + groundTolerance;
            if (verticalSpeed <= 0f && (TryGround(origin, radius, distance, out var hit) ||
                FollowDownhill(feet, lift, travel, out hit)))
            {
                normal = hit.normal;
                IsGrounded = true;
                if (support != hit.collider)
                {
                    support = hit.collider;
                    surface = support.GetComponentInParent<PlayerSurface>();
                }
                return;
            }

            IsGrounded = false;
            support = null;
            surface = null;
        }

        private bool FollowDownhill(Vector3 feet, float lift, Vector3 travel, out RaycastHit hit)
        {
            hit = default;
            travel.y = 0f;
            if (downhillSnapDistance <= 0f || travel.sqrMagnitude < .000001f) return false;
            if (!Physics.Raycast(feet + Vector3.up * lift, Vector3.down, out hit,
                    lift + controller.skinWidth + downhillSnapDistance, groundLayers,
                    QueryTriggerInteraction.Ignore)) return false;

            // 발 중앙 아래의 보행 가능한 내리막만 따라간다. 공중 입력·평평한 아래층·낭떠러지 제외.
            float downhill = Vector3.Dot(travel, hit.normal);
            if (downhill <= 0f || hit.normal.y >= .9999f ||
                hit.normal.y < Mathf.Cos(controller.slopeLimit * Mathf.Deg2Rad)) return false;
            float drop = hit.distance - lift - controller.skinWidth;
            if (drop <= 0f || drop * hit.normal.y > downhill + groundTolerance * hit.normal.y) return false;
            controller.Move(Vector3.down * drop);
            return true;
        }

        private bool TryGround(Vector3 origin, float radius, float distance, out RaycastHit hit)
        {
            if (!Physics.SphereCast(origin, radius, Vector3.down, out hit, distance,
                    groundLayers, QueryTriggerInteraction.Ignore)) return false;

            float minNormal = Mathf.Cos(controller.slopeLimit * Mathf.Deg2Rad);
            if (hit.normal.y >= minNormal) return true;
            // 단차 옆면에 구가 먼저 닿아도 발 중앙 바로 아래 상판은 지면으로 인정한다.
            return Physics.Raycast(origin, Vector3.down, out hit, distance + radius, groundLayers,
                QueryTriggerInteraction.Ignore) && hit.normal.y >= minNormal;
        }
    }
}
