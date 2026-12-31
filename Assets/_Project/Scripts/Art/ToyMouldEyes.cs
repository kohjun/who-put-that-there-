using UnityEngine;

namespace WhoPutThatThere
{
    // 유리창 바로 위의 발광 인쇄면이다. 두께가 보이지 않는 눈을 원기둥 수십 개로 만들지 않는다.
    internal sealed partial class ToyMould
    {
        internal void Iris(int paint, Vector3 center, float rx, float ry, int sides = 16, float inset = 1)
        {
            int first = points.Count;
            Add(center, Vector3.forward, paint);
            for (int i = 0; i < sides; i++)
            {
                float a = i * (2 * Mathf.PI / sides);
                var spoke = new Vector3(-Mathf.Sin(a) * rx, Mathf.Cos(a) * ry, 0);
                Add(center + spoke * (i % 2 == 0 ? 1 : inset), Vector3.forward, paint);
                indices.Add(first);
                indices.Add(first + i + 1);
                indices.Add(first + (i + 1) % sides + 1);
            }
        }

        // 두 끝을 잇는 이차 베지어의 접선에 직각인 방향으로 폭을 준다.
        internal void Lid(int paint, Vector3 start, Vector3 bend, Vector3 end, float radius)
        {
            const int steps = 12;
            for (int i = 0; i <= steps; i++)
            {
                float t = (float)i / steps;
                var left = Vector3.Lerp(start, bend, t);
                var right = Vector3.Lerp(bend, end, t);
                EyeStroke(paint, Vector3.Lerp(left, right, t), right - left, radius, i, steps);
            }
        }

        // 기절 시 양쪽 눈의 감기는 방향이 다르다. 안쪽은 가늘고 바깥쪽은 굵게 한다.
        internal void Coil(int paint, Vector3 eye, int side)
        {
            const int steps = 36;
            const float sweep = Mathf.PI * 3.35f;
            // 시작 반경을 붓 폭보다 크게 유지해야 맨 안쪽 삼각형이 뒤집히지 않는다.
            const float radialSpeed = .071f;
            for (int i = 0; i <= steps; i++)
            {
                float t = (float)i / steps;
                float angle = t * sweep;
                float radius = .013f + radialSpeed * t;
                var spoke = new Vector3(side * Mathf.Cos(angle), Mathf.Sin(angle), 0);
                var tangent = radialSpeed * spoke + radius * sweep * new Vector3(-side * spoke.y, side * spoke.x, 0);
                EyeStroke(paint, eye + radius * spoke, tangent, .009f + .009f * t, i, steps);
            }
        }

        private void EyeStroke(int paint, Vector3 center, Vector3 tangent, float radius, int i, int steps)
        {
            // 첫 줄을 만들기 전과 마지막 줄이 끝난 뒤에만 둥근 끝을 더한다.
            if (i == 0) Iris(paint, center, radius, radius, 10);
            int k = points.Count;
            var n = new Vector3(-tangent.y, tangent.x, 0).normalized * radius;
            Add(center - n, Vector3.forward, paint);
            Add(center + n, Vector3.forward, paint);
            if (i > 0) Quad(k - 2, k, k + 1, k - 1);
            if (i == steps) Iris(paint, center, radius, radius, 10);
        }
    }
}
