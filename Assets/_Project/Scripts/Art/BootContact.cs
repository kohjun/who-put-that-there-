using UnityEngine;

namespace WhoPutThatThere
{
    // 캐릭터를 이동시키지 않는 표시용 2절 다리 해법. 보간을 마친 모델의 발마다 한 번만 조사한다.
    internal struct BootContact
    {
        private Transform hip, knee, ankle;
        private Quaternion hipBase, kneeBase, ankleBase;
        private Vector3 socket, normal;
        private float level, weight, rise;
        private bool applied, tracking;

        internal float Support => weight;

        // 직전 프레임의 관절 보정을 보행 애니메이션이 다시 보간하지 않도록 분리한다.
        internal void Restore()
        {
            if (!applied) return;
            applied = false;
            hip.SetLocalPositionAndRotation(socket, hipBase);
            knee.localRotation = kneeBase;
            ankle.localRotation = ankleBase;
        }

        internal void Probe(Transform sole, float floor, int mask, float stance, float follow)
        {
            if (stance < .01f)
            {
                this = default;
                return;
            }
            var start = sole.position;
            start.y = floor + .29f;
            bool support = Physics.Raycast(start, Vector3.down, out var hit, .54f, mask,
                QueryTriggerInteraction.Ignore) && hit.normal.y >= .68f;
            if (support)
            {
                // 세계 높이를 저장하면 승강기에서 발이 뒤늦게 따라온다. 매번 주자의 발밑을 원점으로 둔다.
                float blend = tracking ? follow : 1f;
                level = Mathf.Lerp(level, hit.point.y - floor, blend);
                normal = Vector3.Lerp(normal, hit.normal, blend).normalized;
                weight = stance;
            }
            else weight = Mathf.Min(stance, weight * (1 - follow));
            tracking = support;
            if (weight < .01f)
            {
                weight = rise = 0;
                return;
            }

            ankle = sole.parent;
            knee = ankle.parent;
            hip = knee.parent;
            applied = true;
            socket = hip.localPosition;
            hipBase = hip.localRotation;
            kneeBase = knee.localRotation;
            ankleBase = ankle.localRotation;
            var turn = Quaternion.FromToRotation(ankle.up, normal);
            ankle.rotation = Quaternion.Slerp(Quaternion.identity, turn, weight) * ankle.rotation;
            ankle.localRotation = Quaternion.RotateTowards(Quaternion.identity, ankle.localRotation, 58);

            // 회전한 타원형 밑창의 지지점을 접평면으로 투영한다. 측면 경사도 동일하게 처리한다.
            var matrix = sole.localToWorldMatrix;
            Vector3 extent = matrix.transpose.MultiplyVector(normal);
            var contact = new Vector3(start.x, floor + level, start.z);
            float depth = Vector3.Dot(contact - sole.position, normal) + .5f * extent.magnitude;
            rise = Mathf.Clamp(depth / normal.y, -.16f, .2f);
        }

        internal static float Pelvis(in BootContact left, in BootContact right)
        {
            float sum = left.weight + right.weight;
            if (sum < .01f) return 0;
            float centre = (left.weight * left.rise + right.weight * right.rise) / sum;
            // 낮은 발은 뻗는 데 한계가 있고 높은 발은 무릎을 굽힐 수 있다.
            float bias = Mathf.Min(left.weight, right.weight) * Mathf.Abs(left.rise - right.rise);
            return Mathf.Clamp(centre - .16f * bias, -.085f, .095f) * Mathf.Max(left.weight, right.weight);
        }

        internal void Plant(float pelvis)
        {
            if (!applied) return;
            float lift = (rise - pelvis) * weight;
            if (Mathf.Abs(lift) < .001f) return;
            var foot = ankle.rotation;
            float oldY = ankle.position.y;
            if (lift > 0)
            {
                float bend = Mathf.DeltaAngle(0, kneeBase.eulerAngles.x);
                var fold = RunnerMotion.TerrainFold(knee.localPosition.magnitude, ankle.localPosition.magnitude,
                    bend, lift / Mathf.Max(.5f, hip.parent.lossyScale.y));
                hip.localRotation = hipBase * Quaternion.Euler(-fold.Thigh, 0, 0);
                knee.localRotation = kneeBase * Quaternion.Euler(fold.Knee, 0, 0);
                ankle.rotation = foot;
                ankle.localRotation = Quaternion.RotateTowards(Quaternion.identity, ankle.localRotation, 65);
            }
            // 짧은 금속 다리는 늘리지 않고 남은 단차만 몸통 안쪽의 고관절 레일로 흡수한다.
            float travel = Mathf.Clamp(lift - (ankle.position.y - oldY), -.054f, .064f);
            hip.position += Vector3.up * travel;
        }
    }

    // 손바닥은 기상 초반에만 바닥을 짚는다. 태엽 모델의 장갑은 손목 아래 9.5cm에 중심이 있다.
    internal struct GloveContact
    {
        private Transform shoulder;
        private Quaternion rotation;
        private Vector3 scale;

        internal void Restore()
        {
            if (!shoulder) return;
            shoulder.localRotation = rotation;
            shoulder.localScale = scale;
            shoulder = null;
        }

        internal void Brace(Transform wrist, Vector3 reach, float floor, int mask, float weight)
        {
            if (weight < .08f) return;
            var arm = wrist.parent.parent;
            var start = arm.position + reach;
            start.y = floor + .3f;
            if (!Physics.Raycast(start, Vector3.down, out var hit, .55f, mask, QueryTriggerInteraction.Ignore)
                || hit.normal.y < .68f) return;

            shoulder = arm;
            rotation = arm.localRotation;
            scale = arm.localScale;
            float load = Mathf.SmoothStep(0, 1, weight * 1.8f);
            var target = hit.point + hit.normal * .14f - arm.position;
            var palm = wrist.TransformPoint(Vector3.down * .095f) - arm.position;
            if (palm.sqrMagnitude < .0001f || target.sqrMagnitude < .0001f) return;
            float stretch = Mathf.Clamp(scale.y * target.magnitude / palm.magnitude, .95f, 1.52f);
            arm.localScale = new Vector3(scale.x, Mathf.Lerp(scale.y, stretch, load), scale.z);
            palm = wrist.TransformPoint(Vector3.down * .095f) - arm.position;
            var aim = Quaternion.FromToRotation(palm, target);
            arm.rotation = Quaternion.Slerp(Quaternion.identity, aim, load) * arm.rotation;
        }
    }
}
