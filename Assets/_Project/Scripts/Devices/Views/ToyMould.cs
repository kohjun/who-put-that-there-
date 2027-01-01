using System.Collections.Generic;
using UnityEngine;

namespace WhoPutThatThere
{
    // 한 기계의 표식·테두리·고정구를 한 메시로 굽는다. 색상은 8칸 팔레트의 중앙 UV로 선택한다.
    internal sealed partial class ToyMould
    {
        internal bool SoftEdges { get; set; }
        internal bool ShadeRecesses { get; set; }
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

        private void Add(Vector3 point, Vector3 normal, int paint, float recess = 0)
        {
            points.Add(point);
            normals.Add(normal);
            // 열은 도장, 행은 금형 안쪽 음영이다. 같은 열 안에서만 보간해 경고색을 섞지 않는다.
            uv.Add(new Vector2((paint + .5f) / 8, ShadeRecesses ? .75f - .5f * recess : .5f));
        }

        private void Quad(int a, int b, int c, int d)
        {
            indices.Add(a); indices.Add(b); indices.Add(c);
            indices.Add(c); indices.Add(d); indices.Add(a);
        }

        // 둥근 가장자리를 기존 단위 정육면체 안에 넣어 플랫폼의 실제 외곽은 유지한다.
        public void Box(int paint, Vector3 center, Vector3 size, Vector3 angles = default,
            bool rounded = false, float radius = .08f)
        {
            rounded |= SoftEdges;
            int steps = rounded ? 4 : 2;
            radius = Mathf.Clamp(radius, .01f, .49f);
            float half = .5f - radius;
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
                    p[(axis + 1) % 3] = sign * Offset(x, steps, half);
                    p[(axis + 2) % 3] = Offset(y, steps, half);
                    var n = Vector3.zero;
                    n[axis] = sign;
                    if (rounded)
                    {
                        var core = Vector3.Max(Vector3.one * -half, Vector3.Min(Vector3.one * half, p));
                        n = (p - core).normalized;
                        p = core + n * radius;
                    }
                    int i = points.Count;
                    Add(center + rotation * Vector3.Scale(p, size), rotation * n, paint, .5f - p.y);
                    if (x != 0 && y != 0) Quad(i - steps - 1, i - steps, i, i - 1);
                }
            }
        }

        private static float Offset(int i, int steps, float half) =>
            i == 0 ? -.5f : i == steps - 1 ? .5f : i == 1 ? -half : half;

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
            // 맵의 함정은 작아서 가장자리를 두 번 꺾어 빛을 받는 면을 만든다.
            if (SoftEdges)
            {
                float lip = Mathf.Min(h * .52f, (radius - inner) * .32f);
                Band(paint, center, rot, sides, inner, -h, radius - lip, -h);
                Band(paint, center, rot, sides, radius - lip, -h, radius, -h + lip);
                Band(paint, center, rot, sides, radius, -h + lip, radius, h - lip);
                Band(paint, center, rot, sides, radius, h - lip, radius - lip, h);
                Band(paint, center, rot, sides, radius - lip, h, inner, h);
                if (inner > 0) Band(paint, center, rot, sides, inner, h, inner, -h);
                return;
            }
            Band(paint, center, rot, sides, inner, -h, radius, -h);
            Band(paint, center, rot, sides, radius, -h, radius, h, .35f, .35f);
            Band(paint, center, rot, sides, radius, h, inner, h);
            if (inner > 0) Band(paint, center, rot, sides, inner, h, inner, -h, 1, 1);
        }

        // 본체 위에 눌러 끼우는 돌출부. 묻히는 밑면은 생략하고 외곽 경사와 안쪽 홈을 구분한다.
        public void Bezel(int paint, Vector3 foot, float outer, float inner, float height,
            Vector3 angles = default, int sides = 16)
        {
            var rot = Quaternion.Euler(angles);
            float lip = Mathf.Min((outer - inner) * .28f, height * .65f);
            Band(paint, foot, rot, sides, outer, 0, outer - lip, height, 1, .08f);
            Band(paint, foot, rot, sides, outer - lip, height, inner, height);
            if (inner > 0)
                Band(paint, foot, rot, sides, inner, height, inner - Mathf.Min(lip, inner) * .5f, 0, .3f, 1);
        }

        // 장치 본체 전용. 발판 중앙은 수평으로 남기고 위·아래 두 단씩 둥글린다.
        // 이웃한 두 모서리 사이에는 한 장의 평면을 남겨 긴 면의 반사가 휘지 않게 한다.
        public void SoftBody(bool drum)
        {
            const int count = 16;
            float half = drum ? 1f : .5f; // 원래 Unity Cylinder와 Cube 높이
            float corner = drum ? .5f : .202f;
            float shoulder = drum ? .093f : .116f;
            float roll = drum ? .29f : .32f;
            int first = points.Count;
            for (int row = 0; row < 6; row++)
            {
                float angle = (row < 3 ? row - 2 : row - 3) * (Mathf.PI * .25f);
                float radius = corner - shoulder * (1 - Mathf.Cos(angle));
                float y = (row < 3 ? -1 : 1) * half * (1 - roll + roll * Mathf.Abs(Mathf.Sin(angle)));
                for (int i = 0; i < count; i++)
                {
                    float bearing = (i / 4) * Mathf.PI * .5f;
                    float turn = bearing + i % 4 * Mathf.PI / (drum ? 8 : 6);
                    var spoke = new Vector3(Mathf.Cos(turn), 0, Mathf.Sin(turn));
                    var cornerAxis = new Vector3(i is < 4 or >= 12 ? 1 : -1, 0, i < 8 ? 1 : -1);
                    var point = cornerAxis * (.5f - corner) + spoke * radius + Vector3.up * y;
                    var normal = spoke * Mathf.Cos(angle) + Vector3.up * (Mathf.Sin(angle) * shoulder / (roll * half));
                    Add(point, normal.normalized, 0);
                }
            }
            int bottom = points.Count;
            Add(Vector3.down * half, Vector3.down, 0);
            Add(Vector3.up * half, Vector3.up, 0);
            for (int i = 0; i < count; i++)
            {
                int a = first + i, b = first + (i + 1) % count;
                indices.Add(bottom); indices.Add(a); indices.Add(b);
                for (int row = 0; row < 5; row++)
                {
                    Quad(a, a + count, b + count, b);
                    a += count;
                    b += count;
                }
                indices.Add(bottom + 1); indices.Add(b); indices.Add(a);
            }
        }

        // 곡선과 화살표의 짧은 연결부는 둥근 양끝을 겹친다. 한 마디에 34개 정점만 필요하다.
        internal void Cord(int paint, Vector3 a, Vector3 b, float width)
        {
            const int count = 8;
            Vector3 axis = (b - a).normalized;
            Vector3 x = Vector3.Cross(Mathf.Abs(axis.y) > .9f ? Vector3.forward : Vector3.up, axis).normalized;
            Vector3 z = Vector3.Cross(x, axis);
            int first = points.Count;
            float radius = width * .5f;
            for (int row = 0; row < 4; ++row)
            {
                var center = row < 2 ? a : b;
                float along = row == 0 ? -.7071068f : row == 3 ? .7071068f : 0;
                float span = along == 0 ? 1 : .7071068f;
                for (int j = 0; j < count; ++j)
                {
                    float t = j * (2 * Mathf.PI / count);
                    var n = axis * along + (x * Mathf.Cos(t) + z * Mathf.Sin(t)) * span;
                    Add(center + n * radius, n, paint);
                }
            }
            int pole = points.Count;
            Add(a - axis * radius, -axis, paint);
            Add(b + axis * radius, axis, paint);
            for (int j = 0; j < count; ++j)
            {
                int u = first + j, v = first + (j + 1) % count;
                indices.Add(pole); indices.Add(u); indices.Add(v);
                for (int row = 0; row < 3; ++row)
                {
                    Quad(u, u + count, v + count, v);
                    u += count;
                    v += count;
                }
                indices.Add(pole + 1); indices.Add(v); indices.Add(u);
            }
        }

        private void Band(int paint, Vector3 center, Quaternion rotation, int sides,
            float r0, float y0, float r1, float y1, float recess0 = 0, float recess1 = 0)
        {
            for (int j = 0; j <= sides; j++)
            {
                float a = j * (2 * Mathf.PI / sides);
                var spoke = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                var n = rotation * (spoke * (y1 - y0) + Vector3.up * (r0 - r1)).normalized;
                int i = points.Count;
                Add(center + rotation * (spoke * r0 + Vector3.up * y0), n, paint, recess0);
                Add(center + rotation * (spoke * r1 + Vector3.up * y1), n, paint, recess1);
                if (j == 0) continue;
                if (r1 > 0) { indices.Add(i - 2); indices.Add(i - 1); indices.Add(i + 1); }
                if (r0 > 0) { indices.Add(i + 1); indices.Add(i); indices.Add(i - 2); }
            }
        }
    }
}
