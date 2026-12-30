using System.Collections.Generic;
using UnityEngine;

namespace WhoPutThatThere
{
    internal sealed partial class CourseTileMesh
    {
        // 평면과 곡면에서 텍셀의 크기를 미터 단위로 유지한다. 실제 판정 사각형은 바꾸지 않는다.
        // 대형 발판은 모서리와 위·아래 어깨에만 분할을 추가한다.
        private void Mould(int color, float width, float depth, float y, float height, float radius)
        {
            const int perimeter = 16;
            float halfX = width * .5f, halfZ = depth * .5f;
            radius = Mathf.Min(radius, Mathf.Min(halfX, halfZ) * .49f);
            float lip = Mathf.Min(.125f, Mathf.Min(radius * .6f, height * .42f));
            var triangles = faces[color];

            int Loop(float shrink, float drop)
            {
                int start = points.Count;
                for (int corner = 0; corner < 4; ++corner)
                {
                    float x = (corner < 2 ? -1 : 1) * (halfX - radius);
                    float z = (corner == 0 || corner == 3 ? -1 : 1) * (halfZ - radius);
                    for (int step = 0; step <= 3; ++step)
                    {
                        float a = (corner * 3 + step) * (Mathf.PI / 6);
                        points.Add(new Vector3(x - Mathf.Sin(a) * (radius - shrink), y - drop,
                            z - Mathf.Cos(a) * (radius - shrink)));
                    }
                }
                return start;
            }

            void Stitch(int a, int b)
            {
                for (int i = 0; i < perimeter; ++i)
                {
                    int j = (i + 1) % perimeter;
                    triangles.Add(a + i); triangles.Add(b + i); triangles.Add(b + j);
                    triangles.Add(a + i); triangles.Add(b + j); triangles.Add(a + j);
                }
            }

            void Cap(float inset, float drop, bool bottom)
            {
                int first = Loop(inset, drop);
                int center = points.Count;
                points.Add(new Vector3(0, y - drop, 0));
                for (int i = 0; i < perimeter; ++i)
                {
                    int a = first + i, b = first + (i + 1) % perimeter;
                    triangles.Add(center); triangles.Add(bottom ? b : a); triangles.Add(bottom ? a : b);
                }
            }

            // 평평한 면은 정점을 별도 유지해 넓은 상판에 법선 보간 얼룩이 생기지 않도록 한다.
            Cap(lip, 0, false);
            int top = Loop(lip, 0);
            int shoulder = Loop(lip * .293f, lip * .293f);
            int side = Loop(0, lip);
            int baseEdge = Loop(0, height - lip);
            int bottom = Loop(lip, height);
            Stitch(top, shoulder);
            Stitch(shoulder, side);
            Stitch(side, baseEdge);
            Stitch(baseEdge, bottom);
            Cap(lip, height, true);
        }

        // 기존 공장은 1m 기본 큐브에 배율을 썼다. 배율 역변환 전 UV를 계산해 조각마다 인쇄 크기가 같다.
        internal Mesh FactoryPanel(Vector3 size)
        {
            Mould(Top, size.x, size.z, size.y * .5f, size.y, Mathf.Min(.29f, size.y * .67f));
            var uv = Projection();
            for (int i = 0; i < points.Count; ++i)
            {
                var p = points[i];
                points[i] = new Vector3(p.x / size.x, p.y / size.y, p.z / size.z);
            }
            var mesh = new Mesh { name = "FactoryPanel" };
            mesh.SetVertices(points);
            mesh.SetTriangles(faces[Top], 0);
            Seal(mesh, uv);
            return mesh;
        }

        private List<Vector2> Projection()
        {
            // 상판은 XZ 평면 인쇄, 하부도 UV 면적을 갖도록 높이를 약간 비스듬히 투영한다.
            var uv = new List<Vector2>(points.Count);
            foreach (var p in points)
                uv.Add(new Vector2((p.x + p.y * .63f) * .4f, (p.z + p.y * .79f) * .4f));
            return uv;
        }

        private static void Seal(Mesh mesh, List<Vector2> uv)
        {
            mesh.SetUVs(0, uv);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
        }
    }
}
