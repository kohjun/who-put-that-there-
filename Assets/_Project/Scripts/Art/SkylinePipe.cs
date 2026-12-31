using UnityEngine;

namespace WhoPutThatThere
{
    internal sealed partial class ToyMould
    {
        // 곡선의 각도 변화만큼 단면의 두 축도 돌린다. 수직으로 꺾이는 배관에서도 단면이 뒤집히지 않는다.
        internal void Pipe(int paint, float radius, Vector3 a, Vector3 b, Vector3 c, Vector3 d, int count = 12)
        {
            Vector3 previous = (b - a).normalized;
            Vector3 radial = Vector3.Cross(previous, Mathf.Abs(previous.z) < .95f ? Vector3.forward : Vector3.up).normalized;
            for (int i = 0; i <= count; i++)
            {
                float t = i / (float)count, u = 1 - t;
                var center = u * u * u * a + 3 * u * u * t * b + 3 * u * t * t * c + t * t * t * d;
                var tangent = ((b - a) * (u * u) + (c - b) * (2 * u * t) + (d - c) * (t * t)).normalized;
                radial = Quaternion.FromToRotation(previous, tangent) * radial;
                Section(paint, center, tangent, radial, radius, i);
                previous = tangent;
            }
        }

        // 일정 축을 감는 나선은 바깥 방향이 언제나 진행 방향에 수직이다.
        internal void Helix(int paint, Vector3 origin, float width, float rise, float turns, float radius, int count)
        {
            float arc = turns * 2 * Mathf.PI;
            for (int i = 0; i <= count; i++)
            {
                float t = i / (float)count;
                var radial = new Vector3(Mathf.Cos(t * arc), 0, Mathf.Sin(t * arc));
                var tangent = new Vector3(-radial.z * width * arc, rise, radial.x * width * arc).normalized;
                Section(paint, origin + radial * width + Vector3.up * (rise * t), tangent, radial, radius, i);
            }
        }

        private void Section(int paint, Vector3 center, Vector3 tangent, Vector3 radial, float radius, int row)
        {
            const int count = 8;
            int start = points.Count;
            var side = Vector3.Cross(tangent, radial);
            for (int i = 0; i < count; ++i)
            {
                float a = i * (2 * Mathf.PI / count);
                var n = radial * Mathf.Cos(a) + side * Mathf.Sin(a);
                Add(center + n * radius, n, paint);
                if (row == 0) continue;
                int j = start + i, k = start + (i + 1) % count;
                Quad(j - count, k - count, k, j);
            }
        }
    }
}
