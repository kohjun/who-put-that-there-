using UnityEngine;
using static UnityEngine.Vector3;

namespace WhoPutThatThere
{
    internal sealed partial class CourseTileMesh
    {
        // 비눗방울 만에서는 뒷판과 장식 링 대신 하나의 공기주머니를 쓴다.
        // 같은 고리의 정점을 공유하므로 네 재질 경계에서도 하이라이트가 끊기지 않는다.
        private void HarborCushion(CourseTile tile, byte pattern)
        {
            const int arc = 8;
            int ribs = Mathf.Max(tile.Breadth, tile.Length) >= 6 ? 8 : 1;
            int stride = arc + ribs, count = stride * 4;
            float x = tile.Breadth * .5f, z = tile.Length * .5f;
            float span = Mathf.Min(x, z);
            float band = Mathf.Clamp(span * .25f, .28f, tile.IsGate ? 1.02f : .92f);
            // 다리 끝의 흰 착지선은 넓은 다리에서도 낙차에서 40cm 안에 남긴다.
            if (tile.Kind == TileKind.Bridge) band = Mathf.Min(band, .48f);
            bool wing = tile.Kind is TileKind.Step or TileKind.Piston;
            float corner = Mathf.Min(wing ? .86f : .81f, span * .56f);

            // 연결된 변은 말림을 줄여 이웃한 조각까지 평평하게 이어진다.
            // 0~3번 비트는 로컬 앞, 오른쪽, 뒤, 왼쪽에 대응한다.
            bool Linked(int side) => (pattern & (1 << (side & 3))) != 0;
            int Ring(float depth, float height, float radius)
            {
                int first = points.Count;
                for (int c = 0; c < 4; ++c)
                {
                    bool joinedX = Linked(c < 2 ? 3 : 1);
                    bool joinedZ = Linked(c == 0 || c == 3 ? 2 : 0);
                    float dx = x - depth * (joinedX ? .13f : 1);
                    float dz = z - depth * (joinedZ ? .13f : 1);
                    float r = Mathf.Min(Mathf.Min(dx, dz) * .82f, radius);
                    float cx = (c < 2 ? -1 : 1) * (dx - r);
                    float cz = (c == 0 || c == 3 ? -1 : 1) * (dz - r);
                    for (int j = 0; j <= arc; ++j)
                    {
                        // 양옆에 발판이 있어도 앞뒤가 열린 다리의 착지선은 낮추지 않는다.
                        float angle = (c * arc + j) * (Mathf.PI / (2 * arc));
                        float px = cx - Mathf.Sin(angle) * r;
                        float pz = cz - Mathf.Cos(angle) * r;
                        bool seam = (joinedX && x - Mathf.Abs(px) < .4f) || (joinedZ && z - Mathf.Abs(pz) < .4f);
                        points.Add(new Vector3(px, seam ? Mathf.Min(height, 0) : height, pz));
                    }
                    for (int j = 1; j < ribs; ++j) points.Add(zero);
                }

                // 넓은 변의 두 매듭을 안쪽으로 당겨 공기주머니 세 칸이 보이게 한다.
                // 맞닿은 변은 직선으로 두고, 바깥 꼭짓점과 변 중앙의 폭은 유지한다.
                for (int side = 0; side < 4; ++side)
                {
                    int a = first + side * stride + arc;
                    int b = first + ((side + 1) & 3) * stride;
                    float spanAlong = (side & 1) == 0 ? z : x;
                    bool cinch = !Linked(side + 3) && spanAlong >= 3;
                    for (int j = 1; j < ribs; ++j)
                    {
                        var p = Vector3.LerpUnclamped(points[a], points[b], j / (float)ribs);
                        if (cinch)
                        {
                            float pinch = (j & 3) == 0 ? 0 : (j & 1) == 0 ? 1 : .4f;
                            float scale = 1 - pinch * Mathf.Clamp01(-p.y * 4) * Mathf.Min(.1f, .34f / Mathf.Max(x, z));
                            p.x *= scale;
                            p.z *= scale;
                            if (p.y < 0) p.y *= 1 - pinch * .29f;
                        }
                        points[a + j] = p;
                    }
                }
                return first;
            }

            void Cap(int ring, int paint, float height, bool bottom)
            {
                int center = points.Count;
                points.Add(up * height);
                var indices = faces[paint];
                for (int i = 0; i < count; ++i)
                {
                    int a = ring + i, b = ring + (i + 1) % count;
                    indices.Add(center);
                    indices.Add(bottom ? b : a);
                    indices.Add(bottom ? a : b);
                }
            }

            // 흰색 착지선과 모서리 네 곳의 구명환 띠까지 같은 외피에 직접 칠한다.
            int upper = Ring(band, 0, corner + band * (wing ? 1.7f : 1.5f));
            // 물결이 안쪽으로 접히는 두 개의 둥근 홈을 원래 표면과 같은 정점으로 봉합한다.
            // 각 고리의 원점 비율을 보존하므로 좁은 발판에서도 면이 뒤집히지 않는다.
            if (span >= 3 && (tile.IsGate || tile.Kind is TileKind.Deck or TileKind.Plaza))
            {
                int outer = upper;
                void Tide(float radius, float y, bool foam)
                {
                    int inner = points.Count;
                    for (int i = 0; i < count; i++)
                    {
                        float wave = .036f * Mathf.Cos(i * (Mathf.PI / 4));
                        points.Add(points[upper + i] * (radius + wave) + up * y);
                        int side = i / stride + (i % stride < arc / 2 ? 2 : 3);
                        var indices = faces[foam && !Linked(side) && (i & 7) < 6 ? Rim : Top];
                        int j = (i + 1) % count;
                        indices.Add(inner + i); indices.Add(outer + i); indices.Add(outer + j);
                        indices.Add(inner + i); indices.Add(outer + j); indices.Add(inner + j);
                    }
                    outer = inner;
                }
                Tide(.91f, .003f, false);
                Tide(.86f, -.008f, true);
                Tide(.81f, 0, false);
                Cap(outer, Top, 0, false);
            }
            else Cap(upper, Top, 0, false);
            void Wrap(float inset, float y, float radius, int paint)
            {
                int lower = Ring(inset, y, radius);
                for (int i = 0; i < count; ++i)
                {
                    int j = (i + 1) % count;
                    int step = i % stride;
                    int side = i / stride + (step < arc / 2 ? 2 : 3);
                    int color = paint;
                    if (Linked(side) && y >= 0) color = Top;
                    else if (paint == Rim && step >= arc / 4 && step < 3 * arc / 4) color = Mark;
                    else if (paint == Rim && !Linked(side) && step >= arc + 3 && step < arc + 5 &&
                        ((side & 1) == 0 ? x : z) >= 4) color = Mark;
                    var indices = faces[color];
                    indices.Add(upper + i); indices.Add(lower + i); indices.Add(lower + j);
                    indices.Add(upper + i); indices.Add(lower + j); indices.Add(upper + j);
                }
                upper = lower;
            }

            Wrap(band * .79f, .005f, corner + band * 1.35f, Mark);
            Wrap(band * .48f, 0, corner + band * .75f, Rim);
            Wrap(band * .23f, -.036f, corner + band * .36f, Rim);
            Wrap(band * .08f, -.116f, corner + band * .12f, Rim);
            Wrap(band * .02f, -.238f, corner, Rim);
            Wrap(0, -.412f, corner, Rim);
            Wrap(.021f, -.589f, corner, Rim);
            Wrap(.086f, -.732f, corner, Rim);
            Wrap(.188f, -.837f, corner, Rim);
            Wrap(.28f, -.898f, corner, Ink);
            Wrap(.48f, -.96f, corner, Ink);
            Cap(upper, Ink, -.96f, true);
        }

        // 출발대에 고래 문양과 양쪽으로 갈라지는 물살을 그린다. 중앙 시야와
        // 장치가 놓일 자리는 남기고, 실제 4열 출발 간격에 맞춰 발밑에만 흰 선을 둔다.
        private void HarborLaunch(CourseProfile profile)
        {
            Stripe(Ink, 0, 2.48f, 8.4f, .36f);
            GridMarks(CourseTheme.Bubble, profile);

            for (int sign = -1; sign <= 1; sign += 2)
            {
                var badge = right * (5.72f * sign) + forward * 1.37f;
                Disc(Mark, badge + up * .015f, right, back, 1.28f, 32);
                Disc(Ink, badge + up * .022f, right, back, 1.13f, 32);
                Badge(CourseTheme.Bubble, profile, badge + up * .022f, right, back, 1.05f);

                Vector3 Wake(float t, float edge)
                {
                    float x = .96f + t * 5.32f;
                    float z = 5.6f - 2.32f * t + .76f * t * t;
                    return new Vector3(sign * x, .024f, z + edge * (.48f - .41f * t));
                }
                for (int i = 0; i < 12; ++i)
                {
                    float a = i / 12f, b = (i + 1) / 12f;
                    Quad(Mark, Wake(a, sign), Wake(b, sign), Wake(b, -sign), Wake(a, -sign));
                }
            }
        }
    }
}
