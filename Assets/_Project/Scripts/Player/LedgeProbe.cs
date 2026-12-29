using UnityEngine;

namespace WhoPutThatThere
{
    // 입력 방향으로 보이는 윗면과 실제 앞쪽 절벽을 대조한다.
    // 발이 올라갈 곳에 머리 높이만큼의 공간이 있고 플랫폼 안쪽까지 이어져야 한다.
    internal static class LedgeProbe
    {
        private const QueryTriggerInteraction Ignore = QueryTriggerInteraction.Ignore;

        internal static bool Find(CharacterController capsule, Vector3 feet, Vector3 heading,
            float reach, float height, int layers, out Vector3 toward, out Vector3 hang)
        {
            toward = hang = default;
            float gap = capsule.radius + capsule.skinWidth + .01f;
            float handRange = gap + reach;
            var probe = feet + heading * handRange + Vector3.up * (height + .18f);
            if (!Physics.Raycast(probe, Vector3.down, out var lip, .57f, layers, Ignore) ||
                lip.normal.y < .99f || lip.rigidbody || lip.collider.GetComponentInParent<DeviceView>())
                return false;

            Vector3 hand = feet;
            hand.y = lip.point.y - .09f;
            if (!Physics.Raycast(hand, heading, out var face, handRange, layers, Ignore) ||
                lip.collider != face.collider || Mathf.Abs(face.normal.y) > .05f ||
                Vector3.Dot(-face.normal, heading) < .68f) return false;

            toward = new Vector3(-face.normal.x, 0, -face.normal.z).normalized;
            hang = face.point - toward * gap;
            hang.y = lip.point.y - height;
            // 얇은 난간, 사라지는 바닥, 낮은 천장을 이용한 관통을 막는다.
            var land = hang + toward * (2 * gap) + Vector3.up * (height + .08f);
            if (!Physics.Raycast(land, Vector3.down, out var deck, .11f, layers, Ignore) ||
                deck.collider != lip.collider || deck.normal.y < .99f) return false;
            float radius = capsule.radius - .01f;
            return !Physics.CheckCapsule(hang + Vector3.up * capsule.radius,
                       hang + Vector3.up * (height + capsule.height - capsule.radius + .1f), radius, layers, Ignore)
                && !Physics.CheckCapsule(land + Vector3.up * capsule.radius,
                       land + Vector3.up * (capsule.height - capsule.radius), radius, layers, Ignore);
        }

        internal static bool Wall(CharacterController capsule, Vector3 center, Vector3 heading, int layers,
            out Vector3 away)
        {
            away = default;
            if (!Physics.Raycast(center, heading, out var face, capsule.radius + capsule.skinWidth + .16f, layers, Ignore)
                || Mathf.Abs(face.normal.y) > .12f || face.rigidbody || face.collider.GetComponentInParent<DeviceView>())
                return false;
            away = new Vector3(face.normal.x, 0, face.normal.z).normalized;
            return true;
        }
    }
}
