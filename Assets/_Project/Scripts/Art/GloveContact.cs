using UnityEngine;

namespace WhoPutThatThere
{
    // 한 손의 표시용 접촉 상태다. 손목부터 어깨까지 이전 보정을 걷고 나서 새 애니메이션을 샘플링한다.
    internal struct GloveContact
    {
        private Transform shoulder, elbow, hand;
        private Quaternion shoulderBase, elbowBase, wristBase;
        private Vector3 scale, wallOffset;
        private float wallLoad;

        internal bool Touching => shoulder;
        // 손목에 대한 장갑의 바인드 중심과 접촉 반경(m). 원본 모델과 새 외장의 중심이 다르다.
        private static float Radius(bool hero) => hero ? .15f : .14f;
        internal static Vector3 Centre(bool hero, bool left) =>
            hero ? new Vector3(left ? -.071f : .071f, -.124f, .011f) : Vector3.down * .095f;

        internal void Restore()
        {
            if (!shoulder) return;
            shoulder.localRotation = shoulderBase;
            shoulder.localScale = scale;
            elbow.localRotation = elbowBase;
            hand.localRotation = wristBase;
            shoulder = null;
        }

        internal void Brace(Transform wrist, Vector3 reach, float floor, int mask, float weight, bool hero = false)
        {
            wallLoad = 0;
            if (weight < .05f) return;
            var arm = wrist.parent.parent;
            var start = arm.position + reach;
            start.y = floor + .3f;
            if (!Physics.Raycast(start, Vector3.down, out var hit, .55f, mask, QueryTriggerInteraction.Ignore)
                || hit.normal.y < .68f) return;

            float load = Mathf.SmoothStep(0, 1, weight * 1.8f);
            Press(wrist, hit.point + hit.normal * Radius(hero), load, hero);
        }

        // 매달림 여부는 모터가 확정한다. 보간된 모델에서 각 손에 실제로 닿는 면만 찾는다.
        internal void Touch(Transform wrist, Transform basis, int mask, bool hanging, bool hero, float blend)
        {
            var arm = wrist.parent.parent;
            var at = arm.position;
            var origin = at - basis.forward * Vector3.Dot(at - basis.position, basis.forward);
            origin.y = hanging ? basis.position.y + .6f : at.y - .07f;
            if (hero) origin += basis.right * (arm.localPosition.x < 0 ? -.045f : .045f);

            float pressure = 0;
            if (Physics.Raycast(origin, basis.forward, out var wall, .58f, mask, QueryTriggerInteraction.Ignore) &&
                Mathf.Abs(wall.normal.y) < .3f && Vector3.Dot(wall.normal, basis.forward) < -.55f)
            {
                Vector3 centre = wall.point + wall.normal * Radius(hero);
                if (!hanging)
                    pressure = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.58f, .43f, wall.distance));
                else
                {
                    // 손마다 턱이 실제로 이어지는지 확인한다. 뒤쪽 장식이나 다른 층을 잡지 않는다.
                    var probe = wall.point - wall.normal * .06f;
                    probe.y = basis.position.y + 1.4f;
                    if (Physics.Raycast(probe, Vector3.down, out var lip, .7f, mask, QueryTriggerInteraction.Ignore)
                        && lip.collider == wall.collider && lip.normal.y >= .95f)
                    {
                        centre = lip.point + wall.normal * .18f + Vector3.up * .08f;
                        pressure = 1;
                    }
                }
                if (pressure > 0)
                {
                    var offset = basis.InverseTransformDirection(centre - at);
                    wallOffset = wallLoad < .01f ? offset : Vector3.Lerp(wallOffset, offset, blend * 1.5f);
                }
            }
            // 면을 벗어나면 짧게 힘을 뺀다. 월드 위치를 캐시하면 움직이는 발판에서 팔이 뒤에 남는다.
            wallLoad = Mathf.Lerp(wallLoad, pressure, blend);
            if (wallLoad < .01f) return;
            Press(wrist, at + basis.TransformDirection(wallOffset), wallLoad, hero);
        }

        private void Press(Transform wrist, Vector3 centre, float weight, bool hero)
        {
            hand = wrist;
            elbow = wrist.parent;
            shoulder = elbow.parent;
            shoulderBase = shoulder.localRotation;
            scale = shoulder.localScale;
            elbowBase = elbow.localRotation;
            wristBase = wrist.localRotation;
            LimbIK.Solve(hand, centre, weight, Centre(hero, shoulder.localPosition.x < 0));
        }
    }
}
