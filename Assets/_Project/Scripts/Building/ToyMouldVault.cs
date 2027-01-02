using UnityEngine;

namespace WhoPutThatThere
{
    internal sealed partial class ToyMould
    {
        // 연속 단면을 따라 안쪽 천장, 바깥 지붕과 둥근 처마를 함께 뽑는다.
        // 아치와 박공의 접선을 구해 굽은 면에서도 조명이 끊기지 않게 한다.
        internal void Vault(int shell, int lining, float half, float y, float rise, float z,
            float depth, float thick, bool gable, int steps)
        {
            int start = VertexCount;
            float lip = Mathf.Min(thick, depth) * .31f;
            for (int i = 0; i <= steps; ++i)
            {
                float t = i * 2f / steps - 1;
                float curve = gable ? Mathf.Sqrt(t * t + .018f) : 1;
                float fall = gable ? (curve - .134164f) * 1.143f : t * t;
                float slope = -rise / half * (gable ? t / curve * 1.143f : 2 * t);
                float low = y - rise * fall, high = low + thick;
                float front = z - depth * .5f, back = z + depth * .5f;
                var n = new Vector3(-slope, 1, 0).normalized;

                // 면마다 독립 색을 유지하고 모서리는 인접 면과 법선을 공유한다.
                Edge(low, front + lip, -n, lining);
                Edge(low, back - lip, -n, lining);
                Edge(low, back - lip, -n, shell);
                Edge(low + lip, back, Vector3.forward, shell);
                Edge(high - lip, back, Vector3.forward, shell);
                Edge(high, back - lip, n, shell);
                Edge(high, front + lip, n, shell);
                Edge(high - lip, front, Vector3.back, shell);
                Edge(low + lip, front, Vector3.back, shell);
                Edge(low, front + lip, -n, shell);

                void Edge(float height, float along, Vector3 normal, int color) =>
                    Add(new Vector3(t * half, height, along), normal, color);

                if (i == 0) continue;
                int a = VertexCount - 20;
                for (int k = 0; k < 9; ++k)
                    if (k != 1) Quad(a + k, a + k + 10, a + k + 11, a + k + 1);
            }

            // 단면 끝이 벽과 떨어져 보이는 사선 시점에서도 빈 면이 보이지 않게 막는다.
            Cap(start, -1);
            Cap(start + steps * 10, 1);
            void Cap(int index, int side)
            {
                int p = VertexCount;
                for (int i = 2; i < 10; ++i)
                    Add(points[index + i], Vector3.right * side, shell);
                for (int i = 1; i < 7; ++i)
                {
                    indices.Add(p);
                    indices.Add(p + i + (side < 0 ? 0 : 1));
                    indices.Add(p + i + (side < 0 ? 1 : 0));
                }
            }
        }
    }
}
