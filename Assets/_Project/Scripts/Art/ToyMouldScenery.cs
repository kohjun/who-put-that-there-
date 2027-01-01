using UnityEngine;

namespace WhoPutThatThere
{
    // 원경용 구름과 기구를 한 메시 안에서 만든다. 비균일 축을 쓸 때도 법선은 표면에 수직이다.
    internal sealed partial class ToyMould
    {
        internal int VertexCount => points.Count;

        // 랜드마크·완구의 공기 주입식 외피. 기본 금형의 정점 수와 외곽 치수는 그대로 쓴다.
        internal void Bolster(int paint, Vector3 center, Vector3 size, Vector3 angles = default) =>
            Box(paint, center, size, angles, true, .19f);

        internal void Oval(int paint, Vector3 center, Vector3 radius, int sides = 10, int rows = 6)
        {
            int south = points.Count;
            Add(center - Vector3.up * radius.y, Vector3.down, paint);
            for (int i = 1; i < rows; i++)
            {
                float angle = Mathf.PI * (i / (float)rows - .5f);
                float height = Mathf.Sin(angle), width = Mathf.Cos(angle);
                for (int j = 0; j < sides; j++)
                {
                    float yaw = 2 * Mathf.PI * j / sides;
                    var p = new Vector3(width * Mathf.Cos(yaw), height, width * Mathf.Sin(yaw));
                    var n = new Vector3(p.x / radius.x, p.y / radius.y, p.z / radius.z).normalized;
                    Add(center + Vector3.Scale(p, radius), n, paint);
                }
                int first = points.Count - sides;
                for (int j = 0; j < sides; j++)
                {
                    int a = first + j, b = first + (j + 1) % sides;
                    if (i == 1)
                    {
                        indices.Add(south); indices.Add(a); indices.Add(b);
                    }
                    else Quad(a - sides, a, b, b - sides);
                }
            }
            int north = points.Count;
            Add(center + Vector3.up * radius.y, Vector3.up, paint);
            for (int j = 0; j < sides; j++)
            {
                indices.Add(north); indices.Add(north - sides + (j + 1) % sides); indices.Add(north - sides + j);
            }
        }

        internal void Spar(int paint, Vector3 a, Vector3 b, float width)
        {
            var d = b - a;
            float run = Mathf.Sqrt(d.x * d.x + d.z * d.z);
            Box(paint, (a + b) * .5f, new Vector3(width, width, d.magnitude),
                new Vector3(-Mathf.Atan2(d.y, run), Mathf.Atan2(d.x, d.z), 0) * Mathf.Rad2Deg);
        }
    }
}
