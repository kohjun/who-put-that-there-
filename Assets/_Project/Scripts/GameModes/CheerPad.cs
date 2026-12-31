using UnityEngine;

namespace WhoPutThatThere
{
    // 출발대의 오른쪽에 선택 가능한 우회 동선을 둔다. 기준은 월드 원점이 아니라 출발 방향이다.
    internal static class CheerPad
    {
        internal const float Radius = 1.5f;
        internal const float Range = 28;
        private static readonly Vector3 Local = new Vector3(4.35f, -.12f, 4.15f);
        internal static Vector3 Center(Transform spawn) => spawn.TransformPoint(Local);
        internal static bool Supported(CourseLayout layout) =>
            layout == null || !layout.IsCustom || layout.Theme != CourseTheme.Sky;

        internal static bool Touching(Transform spawn, Vector3 feet, in RunnerPose pose)
        {
            if (!pose.Grounded || pose.Stun > 0 || pose.TrapTicks > 0 || pose.Ledge > 0) return false;
            Vector3 d = spawn.InverseTransformPoint(feet) - Local;
            return Mathf.Abs(d.y) <= .25f && d.x * d.x + d.z * d.z <= Radius * Radius;
        }

        internal static bool Affects(int started, int tick, Transform spawn, Vector3 feet) =>
            CheerClock.Active(started, tick) && (feet - spawn.position).sqrMagnitude <= Range * Range;
    }
}
