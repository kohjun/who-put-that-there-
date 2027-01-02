using UnityEngine;
using static UnityEngine.Vector3;

namespace WhoPutThatThere
{
    internal sealed partial class ToyMould
    {
        // 반원 지붕을 깊이 방향으로 압출한다. 끝에 붙이는 둥근 마감보다
        // 앞벽을 물려 정면에서 창과 처마의 차이가 보이게 한다.
        internal void Vault(Vector3 center, float radius, float halfDepth, int roof, int glass, int border)
        {
            const int count = 18;
            var d = forward * halfDepth;
            var pane = d - forward * .53f;
            Vector3 Arc(int i)
            {
                float angle = Mathf.PI * i / count;
                return center + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * radius;
            }
            for (int i = 0; i < count; ++i)
            {
                var a = Arc(i);
                var b = Arc(i + 1);
                Facet(roof, a - d, b - d, b + d, a + d);
                int k = points.Count;
                Add(center + pane, forward, glass);
                Add(a + pane, forward, glass);
                Add(b + pane, forward, glass);
                Add(center - pane, back, roof);
                Add(b - pane, back, roof);
                Add(a - pane, back, roof);
                indices.Add(k); indices.Add(k + 1); indices.Add(k + 2);
                indices.Add(k + 3); indices.Add(k + 4); indices.Add(k + 5);
                if (i > 0 && i % 3 == 0)
                    Cord(border, center + pane, a + pane, radius * .087f);
            }
            Hoop(border, center + d, radius, .34f, count, 0, 180);
            Hoop(border, center - d, radius, .34f, count, 0, 180);
        }
    }
}
