using UnityEngine;

namespace WhoPutThatThere
{
    // 메인 조형물 반대쪽의 비행 공간. 카메라를 따라오지 않고 출발할 때 한 번 배치한다.
    // 모든 회전에서 렌더러가 들어갈 구와 비행 진폭을 합해 주행 구역에서 9m 이상 띄운다.
    internal readonly struct ParadeBerth
    {
        private readonly Vector3 eye, home;
        private readonly Quaternion heading;
        private readonly float radius;
        private readonly int side;
        internal readonly float Scale;

        internal ParadeBerth(Vector3 min, Vector3 max, Vector3 start, bool toRight, Bounds box,
            CourseTheme theme, CourseProfile profile)
        {
            eye = start + new Vector3(0, 3, -5);
            side = toRight ? 1 : -1;
            float bearing = theme switch
            {
                CourseTheme.Sky => .46f,
                CourseTheme.Clockwork when profile == CourseProfile.Standard => .51f,
                CourseTheme.Clockwork => .71f,
                CourseTheme.Midnight => .49f,
                CourseTheme.Candy when profile == CourseProfile.Sprint => .71f,
                _ => .57f
            };
            float elevation = theme switch
            {
                CourseTheme.Sky => .047f,
                CourseTheme.Candy => profile == CourseProfile.Sprint ? .014f : -.024f,
                CourseTheme.Clockwork => .027f,
                _ => .065f
            };
            float extent = (box.extents + new Vector3(Mathf.Abs(box.center.x), Mathf.Abs(box.center.y),
                Mathf.Abs(box.center.z))).magnitude;
            const float angle = .0189f;
            float reserve = (extent + 2.1f) * angle;
            float edge = toRight ? max.x - eye.x : eye.x - min.x;
            float distance = Mathf.Max(54, Mathf.Min((edge + 9) / Mathf.Max(.05f, bearing - reserve),
                (max.z - eye.z + 9) / Mathf.Max(.05f, 1 - reserve)));
            Scale = Mathf.Min(distance * angle, 2.22f);
            radius = (extent + 2.1f) * Scale;
            home = eye + new Vector3(bearing * side, elevation, 1) * distance;
            heading = Quaternion.LookRotation(new Vector3(-bearing * side, 0, -1));
        }

        internal Vector3 ClearSight(Vector3 p)
        {
            float distance = p.z - eye.z;
            float run = home.z - eye.z;
            if (distance < 0 || distance > run + radius + 11) return p;
            float lateral = (p.x - eye.x) * side;
            if (lateral < 0) return p;
            float edge = (Mathf.Abs(home.x - eye.x) + radius * .64f) * Mathf.Min(distance / run, 1) + 11;
            if (lateral < edge) p.x += side * (edge - lateral);
            return p;
        }

        internal void Present(Transform target, in LandmarkSignal signal)
        {
            float t = signal.Seconds;
            float sway = Mathf.Sin(t * .64f);
            float heave = Mathf.Sin(t * 1.56f);
            var offset = new Vector3(side * 1.35f * sway, heave * .76f + .54f * signal.Cheer, .57f * Mathf.Cos(t * .64f));
            var turn = Quaternion.Euler(3 * heave, 14 * sway + 9 * side, -6 * side * Mathf.Cos(t * .64f));
            target.SetLocalPositionAndRotation(home + offset * Scale, heading * turn);
        }
    }
}
