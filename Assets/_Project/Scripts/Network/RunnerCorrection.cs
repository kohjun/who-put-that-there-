using UnityEngine;

namespace WhoPutThatThere
{
    // 참가자 본인의 캡슐과 입력은 즉시 복원하고 모델의 기준점만 짧게 따라잡는다.
    // 월드 좌표 차이로 보관해야 달리던 중 방향을 돌려도 오차가 함께 회전하지 않는다.
    internal sealed class RunnerCorrection : System.IDisposable
    {
        private readonly PlayerMotor motor;
        private readonly CharacterController capsule;
        private const float NearSurface = .15f;
        private const float FreeFlight = .5f;
        internal float LastVerticalStep { get; private set; }
        private readonly RunnerVisual model;
        private readonly Transform parent;
        private readonly int sibling;
        private Vector3 offset;
        // (1 + x) e^-x = e^-1인 x. 기존 Inspector의 '37%까지 걸리는 시간'을 그대로 유지한다.
        private const float Response = 2.1461932f;
        private float decayRate;
        internal Transform Root { get; }

        internal RunnerCorrection(PlayerMotor runner)
        {
            motor = runner;
            capsule = runner.GetComponent<CharacterController>();
            model = runner.GetComponentInChildren<RunnerVisual>(true);
            parent = model.transform.parent;
            sibling = model.transform.GetSiblingIndex();
            Root = new GameObject("LocalPresentation").transform;
            Root.SetParent(parent, false);
            model.transform.SetParent(Root, false);
        }

        internal void Snap()
        {
            offset = Vector3.zero;
            decayRate = 0;
            Root.localPosition = Vector3.zero;
        }

        // 즉각적인 표시 이동량을 따로 측정한다. 실제 판정 오차를 줄여서 기록하지 않는다.
        internal float Reconcile(Vector3 previous)
        {
            var before = previous + offset;
            var next = before - motor.transform.position;
            // 비행 중 한 스냅샷의 높이 차이를 곧바로 화면에 옮기지 않는다.
            // 착지·매달리기와 피격은 기존의 더 작은 범위를 유지한다.
            float height = !motor.IsGrounded && motor.CanControl ? FreeFlight : NearSurface;
            next.y = Mathf.Clamp(next.y, -height, height);
            next = Vector3.ClampMagnitude(next, model.CorrectionLimit);
            // 새 오차로 향하는 속도 성분만 이어받는다. 방향이 반대면 정지에서 시작한다.
            decayRate *= Mathf.Max(0, Vector3.Dot(offset, next)) / Mathf.Max(.000001f, next.sqrMagnitude);
            offset = next;
            Apply();
            Vector3 movement = motor.transform.position + offset - before;
            LastVerticalStep = movement.y;
            return movement.magnitude;
        }

        internal void Advance(float delta)
        {
            if (offset == Vector3.zero) return;
            // 임계 감쇠의 해를 직접 적분한다. 프레임 간격이 바뀌어도 목표를 지나치지 않고
            // 보정 직후 한 프레임에 최대 속도부터 적용하는 현상을 줄인다.
            float dt = Mathf.Max(0, delta);
            float omega = Response / Mathf.Max(.001f, model.CorrectionTime);
            float slope = Mathf.Max(0, omega - decayRate);
            float weight = 1 + slope * dt;
            offset *= weight * Mathf.Exp(-omega * dt);
            decayRate = omega - slope / weight;
            Apply();
        }

        private void Apply()
        {
            // 실제 위치와 모델 사이의 벽·난간을 뚫지 않는다. 이동 중 막히면 같은 프레임에 복귀한다.
            bool airborne = Mathf.Abs(offset.y) > NearSurface;
            if (airborne && (motor.IsGrounded || !motor.CanControl))
            {
                offset.y = Mathf.Clamp(offset.y, -NearSurface, NearSurface);
                airborne = false;
            }
            float length = offset.magnitude;
            if (length < .005f || Blocked(length, airborne))
            {
                Snap();
                return;
            }
            Root.position = parent.position + offset;
        }

        private bool Blocked(float length, bool airborne)
        {
            if (!airborne)
                return Physics.SphereCast(motor.Center, .28f, offset / length, out _,
                    length, motor.GroundMask, QueryTriggerInteraction.Ignore);
            // 허용 범위를 늘린 경우에만 머리·발 끝도 검사한다. 실내 천장과 발판을 통과하지 않는다.
            Vector3 end = Vector3.up * Mathf.Max(0, capsule.height * .5f - capsule.radius);
            Vector3 center = motor.Center;
            return Physics.CapsuleCast(center - end, center + end, capsule.radius * .95f,
                offset / length, length, motor.GroundMask, QueryTriggerInteraction.Ignore);
        }

        public void Dispose()
        {
            if (!Root) return;
            if (model && model.transform.parent == Root)
            {
                model.transform.SetParent(parent, false);
                model.transform.SetSiblingIndex(sibling);
            }
            Root.SetParent(null, false);
            Object.Destroy(Root.gameObject);
        }
    }
}
