using UnityEngine;

namespace WhoPutThatThere
{
    [DisallowMultipleComponent, RequireComponent(typeof(Camera))]
    public sealed class RaceCamera : MonoBehaviour
    {
        private const float DefaultPivotHeight = 1.53f;
        private const float DefaultDistance = 4.9f;
        [SerializeField] private Transform target;
        [SerializeField, Min(0f)] private float pivotHeight = DefaultPivotHeight;
        [SerializeField, Min(0.1f)] private float distance = DefaultDistance;
        [SerializeField, Min(0f)] private float sensitivity = 2.1f;
        [SerializeField] private bool invertY;
        [SerializeField] private float initialPitch = 18f;
        [SerializeField] private float minPitch = -24f;
        [SerializeField] private float maxPitch = 72f;
        [SerializeField, Min(0f)] private float followTime = 0.07f;
        [Tooltip("급강하나 큰 넉백 때 주자 중심과 추적점이 벌어지는 최대 거리 (m)")]
        [SerializeField, Min(0f)] private float maxFollowLag = 1f;
        [SerializeField, Min(0f)] private float restoreTime = 0.16f;
        [SerializeField] private LayerMask obstacleLayers = 1;
        [SerializeField, Min(0.01f)] private float probeRadius = 0.24f;
        [SerializeField, Min(0f)] private float clearance = 0.06f;

        [Tooltip("착지·충격에 대한 이동 반응. 0이면 시점을 흔들지 않습니다.")]
        [SerializeField, Range(0, 1)] private float reaction = .8f;
        [Tooltip("전력 질주와 가속 발판에서 넓어지는 최대 세로 시야각(도)")]
        [SerializeField, Range(0, 10)] private float speedField = 6f;
        [Tooltip("착지와 피격 순간 줄어드는 최대 세로 시야각(도)")]
        [SerializeField, Range(0, 4)] private float impactField = 2.4f;
        private float normalField, appliedField;
        private bool ownsField;
        private PlayerMotor followed;
        private CameraReaction response;

        public float Reaction
        {
            get => reaction;
            set
            {
                reaction = float.IsFinite(value) ? Mathf.Clamp01(value) : 0;
                if (reaction == 0)
                {
                    Shots.Skip();
                    RestoreField();
                }
            }
        }

        public float Yaw { get; private set; }
        public float Sensitivity
        {
            get => sensitivity;
            set => sensitivity = Mathf.Max(0, value);
        }
        public bool InvertY
        {
            get => invertY;
            set => invertY = value;
        }

        internal RaceShots Shots { get; } = new RaceShots();
        private Camera lens;
        private float pitch;
        private Vector3 pivot;
        private Vector3 pivotVelocity;
        private float currentDistance;
        private float distanceVelocity;
        private bool initialized;

        // 기존 생성 씬에서도 감도, 상하 반전, 마우스 각도 범위는 보존한다.
        [ContextMenu("기본 주행 구도 적용")]
        private void ApplyDefaultFraming()
        {
            pivotHeight = DefaultPivotHeight;
            distance = DefaultDistance;
            if (Application.isPlaying) Snap();
        }

        public void Configure(Transform followTarget)
        {
            RestoreField();
            Shots.Reset();
            target = followTarget;
            initialized = false;
        }

        private void OnEnable() => Snap();
        private void OnDisable()
        {
            Shots.Reset();
            RestoreField();
        }

        // 설치 카메라나 외부 연출에서 직접 바꾼 값은 덮어쓰지 않는다.
        private void RestoreField()
        {
            if (ownsField && lens && Mathf.Approximately(lens.fieldOfView, appliedField))
                lens.fieldOfView = normalField;
            ownsField = false;
        }

        private void AdjustField()
        {
            float offset = reaction * (speedField * response.SpeedBlend - impactField * response.ImpactBlend);
            if (Mathf.Abs(offset) < .001f || lens.orthographic || lens.usePhysicalProperties)
            {
                RestoreField();
                return;
            }
            if (!ownsField || !Mathf.Approximately(lens.fieldOfView, appliedField))
                normalField = lens.fieldOfView;
            lens.fieldOfView = Mathf.Clamp(normalField + offset, 1, 179);
            appliedField = lens.fieldOfView;
            ownsField = true;
        }

        /// <summary>리스폰 때 이전 위치에서 맵을 가로지르는 카메라 이동을 막는다.</summary>
        public void Snap()
        {
            RestoreField();
            Shots.Reset();
            if (!target) return;
            if (!lens) lens = GetComponent<Camera>();
            followed = target.GetComponentInParent<PlayerMotor>();
            response = default;
            if (followed) response.Step(followed.CapturePose(), 0);
            pivot = target.position + Vector3.up * pivotHeight;
            pivotVelocity = Vector3.zero;
            Yaw = target.eulerAngles.y;
            pitch = Mathf.Clamp(initialPitch, minPitch, maxPitch);
            distanceVelocity = 0f;
            currentDistance = distance;
            initialized = true;
            Place(0f);
        }

        public void Look(Vector2 delta)
        {
            if (!initialized) Snap();
            if (delta.sqrMagnitude > .01f) Shots.Skip();
            // 축 값은 프레임당 마우스 변위이므로 deltaTime을 다시 곱하지 않는다.
            Yaw = Mathf.Repeat(Yaw + delta.x * sensitivity, 360f);
            pitch = Mathf.Clamp(pitch + (invertY ? delta.y : -delta.y) * sensitivity, minPitch, maxPitch);
        }

        private void LateUpdate()
        {
            if (!target)
            {
                RestoreField();
                return;
            }
            if (!initialized)
            {
                Snap();
                return;
            }
            if (Time.deltaTime <= 0f) return;
            Place(Time.deltaTime);
        }

        // 주행 방향은 고정하고 카메라 위치만 바꾼다. 연출이 끝나면 같은 프레임의 추적 위치로 돌아간다.
        internal void Frame(Vector3 aim, Vector3 arm, float follow)
        {
            if (!target || !lens) return;
            Vector3 origin = Vector3.Lerp(aim, target.position + Vector3.up * pivotHeight, follow);
            Vector3 offset = Vector3.Lerp(aim + arm, transform.position, follow) - origin;
            float reach = offset.magnitude;
            if (reach < .1f) return;
            Vector3 ray = offset / reach;
            float radius = NearRadius();
            if (Physics.SphereCast(origin, radius, ray, out var hit, reach + clearance,
                obstacleLayers, QueryTriggerInteraction.Ignore))
                reach = Mathf.Min(reach, hit.distance - clearance);
            if (Physics.Raycast(origin, ray, out hit, Mathf.Max(0, reach), obstacleLayers, QueryTriggerInteraction.Ignore))
                reach = Mathf.Min(reach, hit.distance - radius - clearance);
            if (reach < 1f) return;
            Vector3 position = origin + ray * reach;
            if (Physics.CheckSphere(position, radius, obstacleLayers, QueryTriggerInteraction.Ignore)) return;
            Quaternion rotation = Quaternion.Slerp(Quaternion.LookRotation(-ray), transform.rotation, follow);
            transform.SetPositionAndRotation(position, rotation);
        }

        private float NearRadius()
        {
            float half = lens.nearClipPlane * Mathf.Tan(lens.fieldOfView * .5f * Mathf.Deg2Rad);
            return Mathf.Max(probeRadius, Mathf.Sqrt(lens.nearClipPlane * lens.nearClipPlane
                + half * half * (1f + lens.aspect * lens.aspect)));
        }

        internal void Place(float dt)
        {
            Vector3 focus = target.position + Vector3.up * pivotHeight;
            if (dt > 0f)
                pivot = Vector3.SmoothDamp(pivot, focus, ref pivotVelocity, followTime,
                    Mathf.Infinity, dt);

            // 시야가 넓어지는 프레임부터 확장된 근평면으로 충돌을 검사한다.
            Vector3 shift = Vector3.zero;
            if (followed && dt > 0)
            {
                shift = response.Step(followed.CapturePose(), dt) * reaction;
                AdjustField();
            }
            else RestoreField();

            // 근평면의 네 귀퉁이까지 포함하는 구를 사용해 화면 가장자리가 벽을 뚫지 않게 한다.
            float radius = NearRadius();

            // 넉백이나 급격한 낙하로 추적점이 지형 너머로 뒤처지면 즉시 복귀한다.
            // 시점을 돌리지 않고 지연 거리만 제한해 급강하 도중에도 아래쪽 착지 지점을 볼 수 있게 한다.
            Vector3 lag = Vector3.ClampMagnitude(pivot - focus, maxFollowLag);
            pivot = focus + lag;
            if (lag.sqrMagnitude > 0f && Physics.SphereCast(focus, radius, lag.normalized,
                out _, lag.magnitude, obstacleLayers, QueryTriggerInteraction.Ignore))
            {
                pivot = focus;
                pivotVelocity = Vector3.zero;
            }

            // 반응 변위는 지속 추적점에 누적하지 않는다. 카메라 이동 전·후의 두 구간을 모두 검사한다.
            Vector3 eye = pivot;
            if (shift.sqrMagnitude > .000001f)
            {
                Vector3 candidate = focus + Vector3.ClampMagnitude(pivot + shift - focus, maxFollowLag);
                Vector3 path = candidate - pivot;
                // 출발 구체가 이미 벽에 걸렸을 때도 반동으로 벽 안에 더 들어가지는 않는다.
                if (path.sqrMagnitude > .000001f &&
                    !Physics.CheckSphere(candidate, radius, obstacleLayers, QueryTriggerInteraction.Ignore) &&
                    !Physics.SphereCast(pivot, radius, path.normalized, out _, path.magnitude,
                        obstacleLayers, QueryTriggerInteraction.Ignore))
                    eye = candidate;
            }
            Quaternion rotation = Quaternion.Euler(pitch, Yaw, 0f);
            Vector3 back = rotation * Vector3.back;
            float safeDistance = distance;
            if (Physics.SphereCast(eye, radius, back, out RaycastHit hit,
                distance + clearance, obstacleLayers, QueryTriggerInteraction.Ignore))
                safeDistance = Mathf.Max(0f, hit.distance - clearance);

            // SphereCast는 시작 구체가 이미 겹친 벽을 건너뛸 수 있다. 벽 바로 앞에서
            // 시점을 돌려도 카메라 중심이 반대편으로 넘어가지 않게 남은 구간을 검사한다.
            if (Physics.Raycast(eye, back, out hit, safeDistance, obstacleLayers, QueryTriggerInteraction.Ignore))
                safeDistance = Mathf.Max(0f, hit.distance - radius - clearance);

            // 장애물에 접근하면 즉시 당기고, 장애물이 사라질 때만 부드럽게 복원한다.
            if (dt <= 0f || safeDistance <= currentDistance)
            {
                currentDistance = safeDistance;
                distanceVelocity = 0f;
            }
            else
            {
                currentDistance = Mathf.SmoothDamp(currentDistance, safeDistance,
                    ref distanceVelocity, restoreTime, Mathf.Infinity, dt);
            }

            transform.SetPositionAndRotation(eye + back * currentDistance, rotation);
        }
    }
}
