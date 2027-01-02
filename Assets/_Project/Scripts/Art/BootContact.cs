using UnityEngine;

namespace WhoPutThatThere
{
    // 캐릭터를 이동시키지 않는 표시용 발 접촉. 가까운 표시 모델만 보간 뒤에 조사한다.
    internal struct BootContact
    {
        private Transform hip, knee, ankle, platform;
        private Quaternion hipBase, kneeBase, ankleBase;
        private Vector3 socket, normal, anchor, drift;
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

        internal void Probe(Transform sole, float floor, int mask, float stance, float follow, bool moving = false)
        {
            if (stance < .01f)
            {
                this = default;
                return;
            }
            var start = sole.position;
            start.y = floor + .29f;
            bool support = Ground(start, mask, out var hit);
            Vector3 plane = hit.normal;
            float height = hit.point.y;
            if (!support || moving)
            {
                // 허공에 내딛은 발은 뒤꿈치가 남았는지, 이동 중에는 앞코에 계단이 걸리는지 본다.
                // 질주 중에도 한 발당 최대 두 번만 조사한다. 같은 경사면은 두 번 기울이지 않는다.
                var forward = Vector3.ProjectOnPlane(sole.forward, Vector3.up).normalized;
                var offset = forward * (support ? .135f : -.105f);
                if (Ground(start + offset, mask, out var edge))
                {
                    if (!support)
                    {
                        support = true;
                        hit = edge;
                        plane = edge.normal;
                        height = edge.point.y + Vector3.Dot(plane, offset) / plane.y;
                    }
                    else
                    {
                        float step = edge.point.y - height + Vector3.Dot(plane, offset) / plane.y;
                        if (step > .008f && step <= .19f)
                        {
                            height += step * .36f;
                            plane = Vector3.RotateTowards(plane, -forward, Mathf.Min(.48f, step * 3.4f), 0);
                            plane = Vector3.RotateTowards(Vector3.up, plane, .82f, 0);
                        }
                    }
                }
            }
            drift = Vector3.zero;
            if (support && stance > .4f)
            {
                // 지지점은 움직이는 발판 좌표로 기억한다. 보간 중 발만 미끄러지지 않도록
                // 약 3cm까지 붙들고, 발을 떼거나 면이 바뀌거나 순간이동하면 바로 놓는다.
                var surface = hit.collider.transform;
                if (platform == surface)
                {
                    var offset = surface.TransformPoint(anchor) - start;
                    offset.y = 0;
                    if (offset.sqrMagnitude < .04f)
                        drift = Vector3.ClampMagnitude(offset, .028f) * Mathf.SmoothStep(0, 1, (stance - .4f) * 2);
                }
                platform = surface;
                anchor = surface.InverseTransformPoint(new Vector3(start.x, height, start.z) + drift);
            }
            else platform = null;
            if (support)
            {
                // 세계 높이를 저장하면 승강기에서 발이 뒤늦게 따라온다. 매번 주자의 발밑을 원점으로 둔다.
                float blend = tracking ? follow : 1f;
                level = Mathf.Lerp(level, height - floor, blend);
                normal = Vector3.Lerp(normal, plane, blend).normalized;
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
            float depth = Vector3.Dot(contact - sole.position - drift, normal) + .5f * extent.magnitude;
            rise = Mathf.Clamp(depth / normal.y, -.16f, .2f);
        }

        private static bool Ground(Vector3 start, int mask, out RaycastHit hit) =>
            Physics.Raycast(start, Vector3.down, out hit, .54f, mask, QueryTriggerInteraction.Ignore)
                && hit.normal.y >= .68f;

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
            float lift = rise - pelvis;
            if ((lift * lift + drift.sqrMagnitude) * weight * weight < .000001f) return;
            var foot = ankle.rotation;
            var from = ankle.position;
            // 올라갈 때뿐 아니라 내려갈 때도 다리를 펴서 전후·좌우 목표 위치를 함께 맞춘다.
            LimbIK.Solve(ankle, from + drift + Vector3.up * lift, weight);
            ankle.rotation = foot;
            ankle.localRotation = Quaternion.RotateTowards(Quaternion.identity, ankle.localRotation, 65);
            // 짧은 금속 다리는 늘리지 않고 남은 단차만 몸통 안쪽의 고관절 레일로 흡수한다.
            float travel = Mathf.Clamp(lift * weight - (ankle.position.y - from.y), -.054f * weight, .064f * weight);
            hip.position += Vector3.up * travel;
        }
    }
}
