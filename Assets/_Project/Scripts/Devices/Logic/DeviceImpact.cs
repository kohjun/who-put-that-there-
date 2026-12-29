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
