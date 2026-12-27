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

        [Header("지면과 점프")]
        [SerializeField] private LayerMask groundLayers = 1;
        [SerializeField, Min(0f)] private float groundTolerance = 0.08f;
        [SerializeField, Min(0f)] private float groundStickSpeed = 3f;
        [SerializeField, Min(0.1f)] private float gravity = 25f;
        [SerializeField, Min(1f)] private float fallSpeedLimit = 40f;
        [SerializeField, Min(0f)] private float jumpHeight = 1.75f;
        [SerializeField, Min(0f)] private float coyoteTime = 0.12f;
        [SerializeField, Min(0f)] private float jumpBuffer = 0.14f;

        [Header("다이빙")]
        [SerializeField, Min(0f)] private float diveSpeed = 12f;
        [SerializeField, Min(0f)] private float diveLift = 2.6f;
        [SerializeField, Min(0.01f)] private float diveDuration = 0.28f;
        [SerializeField, Min(0f)] private float recoveryDuration = 0.23f;

        public Vector3 Velocity { get; private set; }
        public Vector3 Center => transform.TransformPoint(controller.center);
        public bool IsGrounded { get; private set; }
        public bool IsDiving => diveLeft > 0f;
        public bool IsStunned => stunLeft > 0f;
        public bool CanControl => !IsStunned && !IsDiving && recoveryLeft <= 0f;

        private CharacterController controller;
        private Vector3 planarVelocity;
        private float verticalSpeed;
        private float coyoteLeft;
        private float bufferLeft;
        private float stunLeft;
        private float diveLeft;
        private float recoveryLeft;
        private bool usedDive;

        private Collider support;
        private Vector3 supportLocalPoint;
        private PlayerSurface surface;
        private float steeringGrip = 1f;
        private float brakingGrip = 1f;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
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
            Grounded = IsGrounded,
            UsedDive = usedDive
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

        private void LoadMotion(in RunnerPose pose)
        {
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

            // 되감기 전의 발판 접점과 바닥 마찰을 버린다.
            support = null;
            surface = null;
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
            planarVelocity += new Vector3(impulse.x, 0f, impulse.z);
            verticalSpeed += impulse.y;
            stunLeft = Mathf.Max(stunLeft, stunSeconds);
            diveLeft = recoveryLeft = coyoteLeft = bufferLeft = 0f;
            if (verticalSpeed > 0f)
            {
                IsGrounded = false;
                support = null;
            }
        }

        // 로컬 프레임 또는 네트워크 틱 중 한 곳에서만 호출한다.
        public void Simulate(PlayerCommand command, float deltaTime)
        {
            if (!controller || !controller.enabled || deltaTime <= 0f)
                return;

            if (IsGrounded && support && support.enabled && !support.isTrigger && support.gameObject.activeInHierarchy)
            {
                // 월드 속도 대신 발판 위의 접점으로 이동과 회전을 모두 반영한다.
                // 이전 틱에 밟았더라도 발판이 무너지거나 비활성화되면 더 이상 따라가지 않는다.
                Vector3 carry = support.transform.TransformPoint(supportLocalPoint) - transform.position;
                if (carry.sqrMagnitude > 0.0000001f)
                    controller.Move(carry);
            }

            Vector3 start = transform.position;
            // 긴 프레임도 짧게 나누되 버튼을 누른 사건은 한 번만 소비한다.
            int count = Mathf.Max(1, Mathf.CeilToInt(deltaTime * 60f));
            float dt = deltaTime / count;
            for (int i = 0; i < count; ++i)
                Step(command, dt, i == 0);
            Velocity = (transform.position - start) / deltaTime;

            // 마지막 이동 후의 접촉은 같은 프레임의 포즈와 다음 프레임의 발판 추적에 쓴다.
            UpdateGround(out _);
            if (IsGrounded) verticalSpeed = 0f;
            if (support)
                supportLocalPoint = support.transform.InverseTransformPoint(transform.position);
        }

        private void Step(PlayerCommand command, float dt, bool first)
        {
            UpdateGround(out Vector3 normal);
            if (IsGrounded)
            {
                verticalSpeed = 0f;
                coyoteLeft = coyoteTime;
                if (!IsDiving) usedDive = false;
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
                    planarVelocity = direction * diveSpeed;
                    verticalSpeed = diveLift;
                    transform.rotation = Quaternion.LookRotation(direction);
                    diveLeft = diveDuration;
                    recoveryLeft = recoveryDuration;
                    usedDive = true;
                    IsGrounded = false;
                    coyoteLeft = bufferLeft = 0f;
                }
                else
                {
                    Steer(command, dt);
                    if ((pressJump || bufferLeft > 0f) && (IsGrounded || coyoteLeft > 0f))
                    {
                        verticalSpeed = Mathf.Sqrt(2f * gravity * jumpHeight);
                        IsGrounded = false;
                        coyoteLeft = bufferLeft = 0f;
                    }
                }
            }

            Vector3 motion;
            if (IsGrounded)
            {
                // 경사면의 접선에 속도를 투영해 오르막과 내리막의 체감 속도를 맞춘다.
                Vector3 tangent = Vector3.ProjectOnPlane(planarVelocity, normal);
                motion = tangent.normalized * planarVelocity.magnitude - Vector3.up * groundStickSpeed;
            }
            else
            {
                float next = Mathf.Max(verticalSpeed - gravity * dt, -fallSpeedLimit);
                motion = planarVelocity + Vector3.up * ((verticalSpeed + next) * 0.5f);
                verticalSpeed = next;
            }

            CollisionFlags flags = controller.Move(motion * dt);
            if ((flags & CollisionFlags.Above) != 0 && verticalSpeed > 0f)
                verticalSpeed = 0f;

            coyoteLeft = Mathf.Max(0f, coyoteLeft - dt);
            bufferLeft = Mathf.Max(0f, bufferLeft - dt);
            stunLeft = Mathf.Max(0f, stunLeft - dt);
            if (IsDiving) diveLeft = Mathf.Max(0f, diveLeft - dt);
            else recoveryLeft = Mathf.Max(0f, recoveryLeft - dt);
        }

        private void Steer(PlayerCommand command, float dt)
        {
            bool moving = command.Direction.sqrMagnitude > 0f;
            float rate = moving ? airAcceleration : airBraking;
            if (IsGrounded)
            {
                rate = moving ? acceleration : braking;
                if (surface && surface.isActiveAndEnabled)
                    rate *= moving ? surface.Steering : surface.Braking;
                rate = IceFloorLogic.Rate(rate, moving, steeringGrip, brakingGrip);
            }
            Vector3 target = command.Direction * (command.Sprint ? sprintSpeed : walkSpeed);
            planarVelocity = Vector3.MoveTowards(planarVelocity, target, rate * dt);
            if (moving)
                transform.rotation = Quaternion.RotateTowards(transform.rotation,
                    Quaternion.LookRotation(command.Direction), turnSpeed * dt);
        }

        private void UpdateGround(out Vector3 normal)
        {
            normal = Vector3.up;
            float radius = controller.radius * 0.92f;
            float lift = controller.skinWidth + 0.1f;
            Vector3 feet = transform.TransformPoint(controller.center) - Vector3.up * (controller.height * 0.5f);
            Vector3 origin = feet + Vector3.up * (controller.radius + lift);
            float distance = lift + controller.radius - radius + groundTolerance;
            if (verticalSpeed <= 0f &&
                Physics.SphereCast(origin, radius, Vector3.down, out RaycastHit hit, distance,
                    groundLayers, QueryTriggerInteraction.Ignore) &&
                hit.normal.y >= Mathf.Cos(controller.slopeLimit * Mathf.Deg2Rad))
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
    }
}
