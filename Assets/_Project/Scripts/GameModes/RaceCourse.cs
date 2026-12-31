using UnityEngine;

namespace WhoPutThatThere
{
    // 로컬 연습과 향후 호스트 모두 같은 좌표와 판정 영역을 사용한다.
    public sealed class RaceCourse : MonoBehaviour
    {
        [SerializeField] private Transform spawn;
        [SerializeField] private BoxCollider goal;
        [SerializeField] private float fallY = -9f;

        internal CourseTerrain Terrain { get; set; }
        public Transform Spawn => spawn;
        public BoxCollider Goal => goal;
        public float FallY => fallY;

        internal FactoryRibbons Ribbons { get; private set; }

        private void Awake() => Ribbons = FactoryRibbons.Attach(transform);
        private void OnDestroy() => Ribbons?.Dispose();

        public void Configure(Transform start, BoxCollider finish)
        {
            spawn = start;
            goal = finish;
        }

        public bool ContainsGoal(Vector3 worldPoint)
        {
            Vector3 local = goal.transform.InverseTransformPoint(worldPoint) - goal.center;
            Vector3 half = goal.size * 0.5f;
            return Mathf.Abs(local.x) <= half.x && Mathf.Abs(local.y) <= half.y &&
                   Mathf.Abs(local.z) <= half.z;
        }

        // 낮은 FPS에서 한 프레임에 얇은 결승선을 지나쳐도 두 위치 사이의 선분으로 검출한다.
        public bool CrossedGoal(Vector3 previous, Vector3 current)
        {
            if (ContainsGoal(current)) return true;

            var inverse = goal.transform.worldToLocalMatrix;
            Vector3 start = inverse.MultiplyPoint3x4(previous);
            Vector3 displacement = inverse.MultiplyPoint3x4(current) - start;
            if (displacement.sqrMagnitude < .000001f) return false;

            var box = new Bounds(goal.center, goal.size);
            return box.IntersectRay(new Ray(start, displacement), out float distance) &&
                   distance <= displacement.magnitude;
        }

        public float Progress(Vector3 position)
        {
            Vector3 route = goal.transform.TransformPoint(goal.center) - spawn.position;
            if (Mathf.Abs(route.y) < 2) route.y = 0;
            return Mathf.Clamp01(Vector3.Dot(position - spawn.position, route) /
                                 Mathf.Max(route.sqrMagnitude, 0.001f));
        }
    }
}
