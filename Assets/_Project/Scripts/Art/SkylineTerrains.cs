using UnityEngine;
using static UnityEngine.Vector3;

namespace WhoPutThatThere
{
    internal sealed partial class ToyMould
    {
        // 비대칭 해안선을 여러 높이로 압출한다. 절벽의 면은 분리하고 평평한 뚜껑은 정점을 공유한다.
        internal void Bluff(Vector3 center, float width, float length, float depth, int rim, int sides)
        {
            Vector3 Coast(int k)
            {
                float angle = (k + .33f) * (2 * Mathf.PI / sides);
                float reach = k % 3 == 0 ? 1.07f : k % 2 == 0 ? .94f : 1;
                return new Vector3(width * Mathf.Cos(angle), 0, length * Mathf.Sin(angle)) * reach;
            }
            int cap = points.Count;
            Add(center, up, rim);
            for (int i = 0; i < sides; ++i)
            {
                Add(center + Coast(i) * .95f, up, rim);
                indices.Add(cap); indices.Add(cap + 1 + (i + 1) % sides); indices.Add(cap + i + 1);
            }
            // 광택이 절벽까지 번지지 않게 법선은 층마다 분리한다.
            var foot = center + new Vector3(width * .19f, -depth, -length * .21f);
            for (int i = 0; i < sides; ++i)
            {
                var a = Coast(i);
                var b = Coast((i + 1) % sides);
                var baseA = foot + a * .31f;
                var baseB = foot + b * .31f;
                var midA = center + a * .86f + down * 2.5f;
                var midB = center + b * .86f + down * 2.5f;
                var edgeA = center + a + down * .86f;
                var edgeB = center + b + down * .86f;
                Facet(i % 3 == 0 ? 1 : 0, baseA, midA, midB, baseB);
                Facet(i % 3 == 2 ? 1 : 2, midA, edgeA, edgeB, midB);
                Facet(rim, edgeA, center + a * .95f, center + b * .95f, edgeB);
                int k = points.Count;
                Add(foot, down, 0);
                Add(baseA, down, 0);
                Add(baseB, down, 0);
                indices.Add(k); indices.Add(k + 1); indices.Add(k + 2);
            }
        }

        // 아치의 앞뒷면과 안쪽 곡면. 두 끝과 상단은 계단식 절벽과 상판 안에 묻는다.
        internal void Viaduct(Vector3 center, int trim)
        {
            Vector3 Soffit(int i)
            {
                float a = Mathf.PI * (1 - i / 8f);
                return center + new Vector3(3.67f * Mathf.Cos(a), 3.26f * Mathf.Sin(a) - 4.61f);
            }
            var offset = forward * 1.32f;
            for (int i = 0; i < 8; i++)
            {
                var a = Soffit(i);
                var b = Soffit(i + 1);
                var c = new Vector3(a.x, center.y - .44f, a.z);
                var d = new Vector3(b.x, center.y - .44f, b.z);
                int paint = i is 3 or 4 ? trim : i % 2 == 0 ? 1 : 2;
                Facet(paint, a + offset, b + offset, d + offset, c + offset);
                Facet(paint, b - offset, a - offset, c - offset, d - offset);
                Facet(0, a - offset, b - offset, b + offset, a + offset);
            }
        }

        private void Facet(int paint, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            var n = Cross(b - a, d - a).normalized;
            int k = points.Count;
            Add(a, n, paint);
            Add(b, n, paint);
            Add(c, n, paint);
            Add(d, n, paint);
            Quad(k, k + 1, k + 2, k + 3);
        }
    }
}
