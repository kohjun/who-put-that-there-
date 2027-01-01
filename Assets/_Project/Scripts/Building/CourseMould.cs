using System.Collections.Generic;
using UnityEngine;

namespace WhoPutThatThere
{
    internal sealed partial class CourseTileMesh
    {
        // 평면과 곡면에서 같은 조각의 인쇄 밀도를 유지한다. 실제 판정 사각형은 바꾸지 않는다.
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

        // 기존 공장은 1m 기본 큐브에 배율을 썼다. 배율 역변환 전에 실제 폭으로 UV를 계산한다.
        internal Mesh FactoryPanel(Vector3 size)
        {
            float span = Mathf.Min(size.x, size.z);
            // 기본 공장의 넓은 판은 모서리 받침과 중앙 금형을 분리한다. 광장 리벳과
            // 출발 위치는 원래 자리에 두고 아래 두 겹의 섀시도 금형을 따라 둥글게 깎는다.
            if (Mathf.Approximately(size.y, .68f) && span >= 1.6f)
            {
                float top = size.y * .5f;
                Mould(Top, size.x, size.z, top - .022f, .144f, .39f);
                Mould(Top, size.x - .154f, size.z - .154f, top, size.y, span * .24f);
                printX = printZ = 1 / (DeckCoating.PrintScale(CourseTheme.Sky) * Mathf.Clamp(span * 1.2f, 5, 11));
            }
            else Mould(Top, size.x, size.z, size.y * .5f, size.y, span * .23f);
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

        private float printX = .4f, printZ = .4f, offsetX, offsetZ, grade, rise;

        // 한 조각에 시계면 하나를 가운데 맞춘다. 좁은 폭에 가로세로를 따로 압축하지
        // 않고 길이에 맞춰 늘이며, 경사지에서도 같은 높이의 마디가 이어지도록 투영한다.
        private void PreparePrint(CourseTile tile, CourseTheme theme, byte pattern)
        {
            grade = (float)tile.Rise / tile.Length;
            rise = tile.Rise * .5f;
            bool other = (pattern & CourseSeams.Alternate) != 0;
            float widest = Mathf.Max(tile.Breadth, tile.Length);
            float narrowest = Mathf.Min(tile.Breadth, tile.Length);
            // 인쇄 재질의 _BaseMap 배율까지 반영한 1m당 인쇄 수다.
            float scale = 1f / DeckCoating.PrintScale(theme);
            if (theme == CourseTheme.Clockwork)
            {
                float diameter = Mathf.Max(widest * .52f, narrowest);
                printX = printZ = scale / (diameter * (other ? 1.17f : .96f));
                offsetX = offsetZ = scale * .5f;
                return;
            }
            // 같은 웨하스와 파도도 조각이 넓을수록 크게 인쇄한다. 이웃한 섬에서
            // 같은 표식이 반복되지 않도록 독립 섬의 두 번째 금형은 인쇄 원점도 옮긴다.
            float span = Mathf.Clamp(narrowest, 5, tile.IsGate ? 12 : 10);
            // 출발대에서도 한 개의 원이 주자보다 커지지 않게 한다.
            span = Mathf.Min(span, theme switch
            {
                CourseTheme.Bubble => 5.4f, CourseTheme.Midnight => 5.6f,
                CourseTheme.Candy => 6.6f, CourseTheme.Express => 7f, CourseTheme.Scrap => 6.4f,
                _ => span
            });
            printX = printZ = scale / (span * (other ? 1.22f : 1));
            if (other)
            {
                offsetX = scale * .28f;
                offsetZ = scale * .14f;
            }
        }

        private List<Vector2> Projection()
        {
            // 상판은 XZ 평면 인쇄, 하부도 UV 면적을 갖도록 높이를 약간 비스듬히 투영한다.
            var uv = new List<Vector2>(points.Count);
            foreach (var p in points)
            {
                float height = p.y - rise - p.z * grade;
                uv.Add(new Vector2((p.x + height * .63f) * printX + offsetX,
                    (p.z + height * .79f) * printZ + offsetZ));
            }
            return uv;
        }

        private void Seal(Mesh mesh, List<Vector2> uv, bool smooth = false)
        {
            mesh.SetUVs(0, uv);
            mesh.RecalculateNormals();
            if (smooth) SmoothShoulders(mesh);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
        }
    }
}
