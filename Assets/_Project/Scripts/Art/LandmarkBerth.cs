using UnityEngine;

namespace WhoPutThatThere
{
    // 주행로 바깥에 놓되 긴 직선 코스에서도 첫 갈림길부터 주제를 알아볼 수 있도록
    // 출발점 쪽을 향하게 한다. 높이 차가 큰 맵에서는 출발 층이 기준이다.
    internal readonly struct LandmarkBerth
    {
        internal readonly Vector3 Position;
        internal readonly Quaternion Rotation;
        internal readonly float Scale;
        internal bool Left => Position.x < origin.x;
        private readonly Vector3 origin;
        private readonly float halfSpan;

        internal LandmarkBerth(CourseTheme theme, CourseProfile profile, Vector3 min, Vector3 max,
            Vector3 start, Bounds shape)
        {
            // 사탕 공장의 오른쪽 경사로와 가로지르는 고가 선로를 피해 왼쪽 다리 아래로 보이게 한다.
            (float bearing, float elevation, float magnification, float yaw) = (theme, profile) switch
            {
                (CourseTheme.Sky, _) => (-.72f, -.032f, .0118f, 8),
                (CourseTheme.Candy, CourseProfile.Sprint) => (-.69f, -.056f, .0109f, 11),
                (CourseTheme.Candy, _) => (-.58f, -.051f, .0115f, -9),
                (CourseTheme.Clockwork, CourseProfile.Ascent) => (-.43f, .011f, .0124f, -6),
                (CourseTheme.Clockwork, CourseProfile.Transit) => (-.45f, .012f, .0146f, 8),
                (CourseTheme.Clockwork, _) => (.64f, .017f, .0132f, -8),
                (CourseTheme.Scrap, CourseProfile.Descent) => (-.39f, .015f, .0118f, 8),
                (CourseTheme.Scrap, _) => (.68f, .015f, .0136f, 9),
                (CourseTheme.Express, CourseProfile.Transit) => (-.435f, -.009f, .0121f, 38),
                (CourseTheme.Express, _) => (.58f, .022f, .0141f, 22),
                (CourseTheme.Midnight, CourseProfile.Transit) => (-.43f, .013f, .0129f, -14),
                (CourseTheme.Midnight, _) => (.62f, .015f, .0139f, -4),
                _ => (.63f, .011f, .0127f, 6)
            };
            origin = start + new Vector3(0, 3, -5);
            Rotation = Quaternion.LookRotation(new Vector3(-bearing, 0, -1)) * Quaternion.Euler(0, yaw, 0);
            var right = Rotation * Vector3.right;
            var front = Rotation * Vector3.forward;
            float width = shape.extents.x + Mathf.Abs(shape.center.x);
            float depth = shape.extents.z + Mathf.Abs(shape.center.z);
            float horizontal = Mathf.Abs(right.x) * width + Mathf.Abs(front.x) * depth;
            float length = Mathf.Abs(right.z) * width + Mathf.Abs(front.z) * depth;
            // 회전 후의 AABB 전체가 코스 경계에서 9m 이상 떨어지는 지점까지 밀어낸다.
            float edge = bearing < 0 ? origin.x - min.x : max.x - origin.x;
            float side = (edge + 9) / Mathf.Max(.05f, Mathf.Abs(bearing) - horizontal * magnification);
            float end = (max.z - origin.z + 9) / Mathf.Max(.05f, 1 - length * magnification);
            float run = Mathf.Max(64, Mathf.Min(side, end));
            Scale = Mathf.Min(run * magnification, 2.15f);
            Position = origin + new Vector3(bearing, elevation, 1) * run;
            halfSpan = horizontal * Scale;
        }

        // 가까운 장식 역이 기념물과 맞닿거나 출발선에서 얼굴을 가리면 더 바깥쪽으로 옮긴다.
        internal Vector3 ClearSight(Vector3 station)
        {
            float run = Position.z - origin.z;
            float depth = station.z - origin.z;
            if (depth <= 0 || depth > run + halfSpan + 14) return station;
            float side = Left ? -1 : 1;
            float x = (station.x - origin.x) * side;
            if (x < 0) return station;
            float ratio = Mathf.Min(depth / run, 1);
            float outer = (Mathf.Abs(Position.x - origin.x) + halfSpan) * ratio + 13;
            if (x < outer) station.x += side * (outer - x);
            return station;
        }
    }
}
