using System;
using System.Numerics;

namespace WhoPutThatThere
{
    internal static class DeviceImpact
    {
        // 캐릭터 캡슐과 구형 타격체의 상대 이동을 한 틱 구간에서 연속 검사한다.
        // 몸통의 원기둥과 양 끝 구 중 가장 빠른 접촉을 고른다.
        private const float BodyRadius = .38f, BodyHeight = 1.7f;
        public static bool SweptBall(Vector3 from, Vector3 to, float radius, out float hitTime)
        {
            radius += BodyRadius;
            const float bottom = BodyRadius, top = BodyHeight - BodyRadius;
            hitTime = float.PositiveInfinity;
            if (Math.Min(from.Y, to.Y) > top + radius || Math.Max(from.Y, to.Y) < bottom - radius ||
                Math.Min(from.X, to.X) > radius || Math.Max(from.X, to.X) < -radius ||
                Math.Min(from.Z, to.Z) > radius || Math.Max(from.Z, to.Z) < -radius) return false;

            Vector3 delta = to - from;
            Vector3 horizontal = new Vector3(from.X, 0, from.Z);
            float side = Entry(horizontal, new Vector3(delta.X, 0, delta.Z), radius);
            if (side <= 1)
            {
                float height = from.Y + delta.Y * side;
                if (height >= bottom && height <= top) hitTime = side;
            }
            hitTime = Math.Min(hitTime, Entry(from - Vector3.UnitY * bottom, delta, radius));
            hitTime = Math.Min(hitTime, Entry(from - Vector3.UnitY * top, delta, radius));
            return hitTime <= 1f;
        }

        private static float Entry(Vector3 from, Vector3 delta, float radius)
        {
            float c = from.LengthSquared() - radius * radius;
            if (c <= 0) return 0;
            float b = Vector3.Dot(from, delta);
            if (b >= 0) return float.PositiveInfinity;
            float d = b * b - delta.LengthSquared() * c;
            return d < 0 ? float.PositiveInfinity : c / (-b + (float)Math.Sqrt(d));
        }

        // 상자와 수직 구간의 교집합을 구한 뒤 호출한다. 면에서 들어왔으면 바로 확정하고
        // 귀퉁이의 빈 공간에서 시작한 경우에만 원호와 이동 선분의 교차 시각을 다시 푼다.
        public static bool RoundCorners(Vector3 from, Vector3 to, float halfX, float halfZ, float radius,
            ref float entry, float leave, out Vector3 normal)
        {
            float x = halfX - radius, z = halfZ - radius;
            Vector3 point = Vector3.Lerp(from, to, entry);
            var center = new Vector3(Math.Clamp(point.X, -x, x), 0, Math.Clamp(point.Z, -z, z));
            normal = new Vector3(point.X - center.X, 0, point.Z - center.Z);
            float distance = normal.LengthSquared();
            if (distance > radius * radius + .000001f)
            {
                Vector3 delta = to - from;
                delta.Y = 0;
                float advance = Entry(normal, delta, radius);
                entry += advance;
                if (entry > leave) return false;
                normal += delta * advance;
            }
            else if (entry == 0)
            {
                float dx = Math.Max(0, Math.Abs(to.X) - x);
                float dz = Math.Max(0, Math.Abs(to.Z) - z);
                if (dx * dx + dz * dz > radius * radius + .000001f) return false;
            }

            if (normal.LengthSquared() > .000001f)
                normal = Vector3.Normalize(normal);
            else
            {
                // 초기 겹침은 가까운 면을 고른다. 정확한 중심에서는 설치 방향이 우선이다.
                normal = x - Math.Abs(point.X) < z - Math.Abs(point.Z)
                    ? Vector3.UnitX * (point.X < 0 ? -1 : 1)
                    : Vector3.UnitZ * (point.Z < 0 ? -1 : 1);
            }
            return true;
        }

        public static void Strike(Vector3 direction, in DeviceSpec spec, ref RunnerPose pose)
        {
            pose.Planar += direction * spec.Force;
            pose.Vertical += spec.Lift;
            pose.Velocity = pose.Planar + Vector3.UnitY * pose.Vertical;
            pose.Stun = Math.Max(pose.Stun, spec.Stun);
            pose.Ledge = pose.Dive = pose.Recovery = pose.Coyote = pose.Buffer = 0f;
            // 수평 타격은 다음 틱에도 발판과 함께 이동한다. 실제로 떴을 때만 접촉을 끊는다.
            if (pose.Vertical > 0f) pose.Grounded = false;
        }
    }
}
