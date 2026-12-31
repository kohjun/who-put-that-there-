using UnityEngine;

namespace WhoPutThatThere
{
    // 참가자 본인의 캡슐과 입력은 즉시 복원하고 모델의 기준점만 짧게 따라잡는다.
    // 월드 좌표 차이로 보관해야 달리던 중 방향을 돌려도 오차가 함께 회전하지 않는다.
    internal sealed class RunnerCorrection : System.IDisposable
    {
        private readonly PlayerMotor motor;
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
            // 큰 수직 보정을 끌면 착지와 턱 잡기가 늦게 보이므로 높이 차이는 더 작게 제한한다.
            next.y = Mathf.Clamp(next.y, -.15f, .15f);
            next = Vector3.ClampMagnitude(next, model.CorrectionLimit);
            // 새 오차로 향하는 속도 성분만 이어받는다. 방향이 반대면 정지에서 시작한다.
            decayRate *= Mathf.Max(0, Vector3.Dot(offset, next)) / Mathf.Max(.000001f, next.sqrMagnitude);
            offset = next;
            Apply();
            return Vector3.Distance(before, motor.transform.position + offset);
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
            float length = offset.magnitude;
            if (length < .005f || Physics.SphereCast(motor.Center, .28f, offset / length, out _,
                    length, motor.GroundMask, QueryTriggerInteraction.Ignore))
            {
                Snap();
                return;
            }
            Root.position = parent.position + offset;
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
