using System.Collections.Generic;
using UnityEngine;

namespace WhoPutThatThere
{
    // 한 기계의 표식·테두리·고정구를 한 메시로 굽는다. 색상은 8칸 팔레트의 중앙 UV로 선택한다.
    internal sealed partial class ToyMould
    {
        private readonly List<Vector3> points = new List<Vector3>();
        private readonly List<Vector3> normals = new List<Vector3>();
        private readonly List<Vector2> uv = new List<Vector2>();
        private readonly List<int> indices = new List<int>();

        public Mesh Finish(string name)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uv);
            mesh.SetTriangles(indices, 0);
            return mesh;
        }

        private void Add(Vector3 point, Vector3 normal, int paint)
        {
            points.Add(point);
            normals.Add(normal);
            uv.Add(new Vector2((paint + .5f) / 8, .5f));
        }

        private void Quad(int a, int b, int c, int d)
        {
            indices.Add(a); indices.Add(b); indices.Add(c);
            indices.Add(c); indices.Add(d); indices.Add(a);
        }

        // 둥근 가장자리를 기존 단위 정육면체 안에 넣어 플랫폼의 실제 외곽은 유지한다.
        public void Box(int paint, Vector3 center, Vector3 size, Vector3 angles = default, bool rounded = false)
        {
            int steps = rounded ? 4 : 2;
            var rotation = Quaternion.Euler(angles);
            for (int face = 0; face < 6; face++)
            {
                int axis = face % 3;
                float sign = face < 3 ? 1 : -1;
                for (int y = 0; y < steps; y++)
                for (int x = 0; x < steps; x++)
                {
                    var p = Vector3.zero;
                    p[axis] = sign * .5f;
                    p[(axis + 1) % 3] = sign * Offset(x, steps);
                    p[(axis + 2) % 3] = Offset(y, steps);
                    var n = Vector3.zero;
                    n[axis] = sign;
                    if (rounded)
                    {
                        var core = Vector3.Max(Vector3.one * -.42f, Vector3.Min(Vector3.one * .42f, p));
                        n = (p - core).normalized;
                        p = core + n * .08f;
                    }
                    int i = points.Count;
                    Add(center + rotation * Vector3.Scale(p, size), rotation * n, paint);
                    if (x != 0 && y != 0) Quad(i - steps - 1, i - steps, i, i - 1);
                }
            }
        }

        private static float Offset(int i, int steps) =>
            i == 0 ? -.5f : i == steps - 1 ? .5f : i == 1 ? -.42f : .42f;

        public void Stripe(int paint, Vector3 from, Vector3 to, float width, float height)
        {
            var edge = to - from;
            Box(paint, (from + to) * .5f, new Vector3(width, height, edge.magnitude),
                new Vector3(0, Mathf.Atan2(edge.x, edge.z) * Mathf.Rad2Deg, 0));
        }

        // 축을 돌려 단면을 회전시킨다. 중앙 구멍이 없는 원판의 캡에는 삼각형 하나씩만 쓴다.
        public void Ring(int paint, Vector3 center, float radius, float inner, float height,
            Vector3 angles = default, int sides = 20)
        {
            var rot = Quaternion.Euler(angles);
            float h = height * .5f;
            Band(paint, center, rot, sides, inner, -h, radius, -h);
            Band(paint, center, rot, sides, radius, -h, radius, h);
            Band(paint, center, rot, sides, radius, h, inner, h);
            if (inner > 0) Band(paint, center, rot, sides, inner, h, inner, -h);
        }

        public void Drum()
        {
            // Unity 기본 Cylinder의 높이는 2, 지름은 1이다.
            Band(0, Vector3.zero, Quaternion.identity, 20, 0, -1, .45f, -1);
            Band(0, Vector3.zero, Quaternion.identity, 20, .45f, -1, .5f, -.88f);
            Band(0, Vector3.zero, Quaternion.identity, 20, .5f, -.88f, .5f, .88f);
            Band(0, Vector3.zero, Quaternion.identity, 20, .5f, .88f, .45f, 1);
            Band(0, Vector3.zero, Quaternion.identity, 20, .45f, 1, 0, 1);
        }

        private void Band(int paint, Vector3 center, Quaternion rotation, int sides,
            float r0, float y0, float r1, float y1)
        {
            for (int j = 0; j <= sides; j++)
            {
                float a = j * (2 * Mathf.PI / sides);
                var spoke = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                var n = rotation * (spoke * (y1 - y0) + Vector3.up * (r0 - r1)).normalized;
                int i = points.Count;
                Add(center + rotation * (spoke * r0 + Vector3.up * y0), n, paint);
                Add(center + rotation * (spoke * r1 + Vector3.up * y1), n, paint);
                if (j == 0) continue;
                if (r1 > 0) { indices.Add(i - 2); indices.Add(i - 1); indices.Add(i + 1); }
                if (r0 > 0) { indices.Add(i + 1); indices.Add(i); indices.Add(i - 2); }
            }
        }
    }
}
