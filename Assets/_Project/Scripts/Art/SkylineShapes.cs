using UnityEngine;

namespace WhoPutThatThere
{
    internal sealed partial class ToyMould
    {
        // 회전 단면의 다음 색으로 넘어갈 때도 같은 접선을 사용한다. 노말은 실루엣을 따라
        // 이어지지만 팔레트는 면마다 따로 칠해 작은 모델에서도 띠가 번지지 않는다.
        internal void Lathe(Vector3 hub, int count, params (float height, float radius, int paint)[] cut)
        {
            Vector2 Tangent(int i)
            {
                var a = cut[Mathf.Max(i - 1, 0)];
                var b = cut[Mathf.Min(i + 1, cut.Length - 1)];
                return new Vector2(b.height - a.height, a.radius - b.radius).normalized;
            }
            for (int row = 1; row < cut.Length; row++)
            {
                var a = cut[row - 1];
                var b = cut[row];
                Vector2 low = Tangent(row - 1), high = Tangent(row);
                int start = points.Count;
                for (int j = 0; j < count; ++j)
                {
                    float angle = 2 * Mathf.PI * j / count;
                    var spoke = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle));
                    Add(hub + spoke * a.radius + Vector3.up * a.height, spoke * low.x + Vector3.up * low.y, b.paint);
                    Add(hub + spoke * b.radius + Vector3.up * b.height, spoke * high.x + Vector3.up * high.y, b.paint);
                    int i = start + 2 * j, next = start + 2 * ((j + 1) % count);
                    if (b.radius > 0) { indices.Add(i); indices.Add(i + 1); indices.Add(next + 1); }
                    if (a.radius > 0) { indices.Add(next + 1); indices.Add(next); indices.Add(i); }
                }
            }
        }

        // 정면이 +Z인 둥근 테두리. 시곗바늘 반대 방향으로 호를 따라가며 단면을 감는다.
        internal void Hoop(int paint, Vector3 center, float radius, float tube, int count = 18,
            float from = 0, float arc = 360)
        {
            const int section = 8;
            bool closed = arc == 360;
            int start = points.Count;
            for (int i = 0; i <= (closed ? count - 1 : count); i++)
            {
                float a = (from + arc * i / count) * Mathf.Deg2Rad;
                var spoke = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                for (int k = 0; k < section; k++)
                {
                    float v = 2 * Mathf.PI * k / section;
                    var n = spoke * Mathf.Cos(v) + Vector3.forward * Mathf.Sin(v);
                    Add(center + spoke * radius + n * tube, n, paint);
                    if (i == count) continue;
                    int current = start + i * section, next = closed && i == count - 1 ? start : current + section;
                    int k1 = (k + 1) % section;
                    Quad(current + k, next + k, next + k1, current + k1);
                }
            }
        }
    }
}
