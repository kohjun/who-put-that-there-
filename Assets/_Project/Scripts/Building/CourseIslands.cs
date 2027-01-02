using UnityEngine;
using static UnityEngine.Vector3;

namespace WhoPutThatThere
{
    internal sealed partial class CourseTileMesh
    {
        // 사각 충돌 범위까지 펼친 어깨와 코스별 문양을 한 장으로 잇는다.
        // 외곽과 하부까지 정점을 공유해 재질 경계에서도 반사광이 연속된다.
        private void Island(CourseTile tile, CourseTheme theme, CourseProfile profile, byte pattern)
        {
            float w = tile.Breadth, d = tile.Length;
            float x = w * .5f, z = d * .5f;
            bool other = (pattern & CourseSeams.Alternate) != 0;
            bool round = tile.Kind is TileKind.Step or TileKind.Piston;
            // 시계 방향 단면을 딱 한 번 계산한 뒤 여러 높이에서 재사용한다.
            const int count = 48;
            var loop = new Vector3[count];
            var cuff = new Vector3[count];
            var scallop = new float[count];
            // 넓은 광장에서도 모서리를 깎는 거리는 30cm 이내로 제한한다.
            float corner = Mathf.Min(round ? .1f : .08f, .30f / Mathf.Max(x, z));
            for (int i = 0; i < count; ++i)
            {
                float a = i * (2 * Mathf.PI / count);
                float u = Mathf.Sin(a), v = Mathf.Cos(a);
                float ax = Mathf.Abs(u), az = Mathf.Abs(v);
                float limit = 1 / Mathf.Max(ax, az);
                float radius = theme switch
                {
                    // 아이싱의 열두 꽃잎과 길게 늘인 엿가락의 물결 무늬
                    CourseTheme.Candy when profile == CourseProfile.Sprint =>
                        .919f + .041f * Mathf.Cos(4 * a) + (other ? .028f : -.028f) * Mathf.Sin(6 * a),
                    CourseTheme.Candy => .936f + .057f * Mathf.Cos((other ? 8 : 12) * a),
                    // 실제 톱니, 나선형 부챗살의 끝과 회전교 축의 삼중 캠
                    CourseTheme.Clockwork when profile == CourseProfile.Ascent =>
                        .992f - (i % 6) * .027f,
                    CourseTheme.Clockwork when profile == CourseProfile.Transit =>
                        .912f + .078f * Mathf.Cos(3 * a),
                    CourseTheme.Clockwork => (i + (other ? 2 : 0)) % 4 < 2 ? .992f : .889f,
                    // 야시장 공연장의 육각 무대, 옥상의 팔각 전망대
                    CourseTheme.Midnight => Polygon(a, profile == CourseProfile.Transit ? 8 : 6),
                    // 비행기 날개는 앞쪽이 좁고, 승강장은 양쪽 끝을 둥글게 깎는다.
                    CourseTheme.Express when profile == CourseProfile.Transit => .982f,
                    CourseTheme.Express => .982f - .25f * ax * Mathf.Max(0, v),
                    CourseTheme.Scrap when profile == CourseProfile.Descent => Polygon(a, 6),
                    // 고철은 하나씩 엇갈리는 찌그러진 단면이다.
                    _ => Polygon(a, 8) * (1 - .071f * ((i / 6 + (other ? 1 : 0)) % 2))
                };
                float straight = round ? .035f : tile.IsGate ? .54f :
                    theme == CourseTheme.Express ? .58f : tile.Kind == TileKind.Deck ? .37f : .16f;
                // 양쪽 도로가 실제로 만나는 곳은 둥근 단면을 끝까지 밀어낸다.
                int side = ax > az ? (u > 0 ? 1 : 3) : (v > 0 ? 0 : 2);
                float edge = (pattern & (1 << side)) != 0 ?
                    Mathf.Clamp01(1.55f - 2.4f * Mathf.Min(ax, az)) : 0;
                float stretch = straight + (1 - straight) * edge;
                float r = radius + (limit * .994f - radius) * stretch;
                float diagonal = Mathf.Min(ax, az) * 1.41421356f;
                float edgeRadius = limit * (1 - corner * Mathf.Pow(diagonal, 8));
                var ray = new Vector3(u * x, 0, v * z);
                // 어깨 아래로 갈수록 층을 걷어 올린다. 같은 줄의 정점은 같은 비율로
                // 움직여 2m짜리 발판에서도 앞뒤 면이 교차하지 않는다.
                scallop[i] = theme switch
                {
                    CourseTheme.Candy => .195f * (1 - Mathf.Cos((other ? 8 : 6) * a)),
                    CourseTheme.Clockwork => (i + (other ? 2 : 0)) % 4 < 2 ? 0 : .32f,
                    CourseTheme.Midnight => .19f * (1 - Mathf.Cos((profile == CourseProfile.Transit ? 8 : 6) * a)),
                    CourseTheme.Express => .46f * Mathf.Max(0, v) + .20f * ax,
                    _ => (i % 6) * .075f
                };
                cuff[i] = ray * edgeRadius;
                loop[i] = ray * Mathf.Min(r, edgeRadius * .986f);
            }

            // 착지선은 외피에 인쇄한다. 평평한 상판과 옆면 사이를 네 단으로 둥글게 접는다.
            // 2×16m 좁은 판도 짧은 축의 비율 때문에 긴 쪽 끝이 수 m씩 물러나지 않는다.
            float insetX = Mathf.Clamp(.45f / x, .056f, .19f);
            float insetZ = Mathf.Clamp(.45f / z, .056f, .19f);
            int Ring(float scale, float level, float shape, float lip = 0)
            {
                int start = points.Count;
                var size = new Vector3(scale - lip * insetX, 1, scale - lip * insetZ);
                for (int i = 0; i < count; ++i)
                {
                    var point = Vector3.LerpUnclamped(cuff[i], loop[i], shape);
                    float lift = Mathf.Max(0, -.2f - level) * scallop[i];
                    // 열린 가장자리의 홈은 테마 외곽을 따라간다. 이음부의 높이는 그대로 둔다.
                    if (level < 0 && level >= -.2f && (pattern & (1 << ((i + 6) / 12 % 4))) == 0)
                        lift += level * .68f * scallop[i];
                    points.Add(Vector3.Scale(point, size) + up * (level + lift));
                }
                return start;
            }

            // 큰 갑판에는 테마마다 홈과 투톤 패널을 한 겹씩 끼운다. 바깥쪽에서
            // 안으로 파고드는 간격을 다르게 둬 코스마다 위에서 본 윤곽도 달라진다.
            bool wide = w >= 6 && d >= 6 && !round;
            float apron = theme switch
            {
                CourseTheme.Candy => .15f,
                CourseTheme.Clockwork => .20f,
                CourseTheme.Midnight => .13f,
                CourseTheme.Express => .17f,
                _ => .14f
            };
            int ring = Ring(wide ? 1 - apron : 1, 0, 1, 1);
            void Cap(int color, bool bottom)
            {
                int center = points.Count;
                points.Add(up * (bottom ? -.996f : 0));
                for (int i = 0; i < count; ++i)
                {
                    int a = ring + i, b = ring + (i + 1) % count;
                    faces[color].Add(center);
                    faces[color].Add(bottom ? b : a);
                    faces[color].Add(bottom ? a : b);
                }
            }

            void Band(float scale, float level, int color, int stripe = -1, int interval = 3,
                float shape = 1, float lip = 0, bool landing = false)
            {
                int next = Ring(scale, level, shape, lip);
                for (int i = 0; i < count; ++i)
                {
                    int j = (i + 1) % count;
                    int ink = stripe >= 0 && (i / interval & 1) != 0 ? stripe : color;
                    // 다음 판으로 이어지는 방향에는 착지선을 인쇄하지 않는다.
                    int side = ((i + count / 8) / (count / 4)) % 4;
                    if (landing && (pattern & (1 << side)) != 0) ink = Top;
                    var f = faces[ink];
                    f.Add(ring + i); f.Add(next + i); f.Add(next + j);
                    f.Add(ring + i); f.Add(next + j); f.Add(ring + j);
                }
                ring = next;
            }

            Cap(Top, false);
            if (wide)
            {
                // 12mm 홈보다 깊게 파지 않아 주행 중 발이 뜨지 않는다.
                Band(1 - apron * .85f, -.009f, Rim, Top, 6, lip: 1, landing: true);
                switch (theme)
                {
                    case CourseTheme.Clockwork:
                        Band(1 - apron * .43f, -.004f, Top, Rim, 2, lip: 1, landing: true);
                        Band(1 - apron * .24f, .003f, Rim, Top, 6, lip: 1, landing: true);
                        break;
                    case CourseTheme.Candy:
                        Band(1 - apron * .24f, .004f, Rim, Top, profile == CourseProfile.Sprint ? 2 : 4,
                            lip: 1, landing: true);
                        break;
                    case CourseTheme.Express:
                        Band(1 - apron * .24f, .004f, Top, Rim, 6, lip: 1, landing: true);
                        break;
                    case CourseTheme.Midnight:
                        Band(1 - apron * .24f, -.004f, Top, lip: 1);
                        break;
                    default:
                        Band(1 - apron * .24f, .004f, Top, Rim, 3, lip: 1, landing: true);
                        break;
                }
                Band(1, 0, Top, lip: 1);
            }
            Band(1, .005f, Mark, lip: .63f, landing: true);
            // 넓은 몰딩을 평면으로 덮지 않고 안쪽 골과 둥근 어깨로 연결한다.
            Band(1, -.048f, Rim, shape: .73f, lip: .46f);
            Band(1, .004f, Rim, shape: .29f, lip: .27f);
            Band(1, -.029f, Rim, shape: .09f, lip: .13f);
            Band(1, -.105f, Rim, shape: 0, lip: .026f);
            Band(1, -.17f, Rim, shape: 0);
            switch (theme)
            {
                case CourseTheme.Candy:
                    Band(.978f, -.31f, Rim);
                    Band(.946f, -.37f, Ink);
                    Band(.975f, -.53f, Mark);
                    Band(.962f, -.59f, Mark, Rim, 2);
                    Band(.91f, -.66f, Ink);
                    Band(.96f, -.74f, Top);
                    Band(.955f, -.87f, Top);
                    Band(.88f, -.97f, Ink);
                    break;
                case CourseTheme.Clockwork:
                    Band(.992f, -.34f, Rim, Ink, 2);
                    Band(.8f, -.42f, Ink);
                    Band(.77f, -.53f, Mark);
                    Band(.77f, -.69f, Ink, Rim, 4);
                    Band(.903f, -.78f, Rim);
                    Band(.898f, -.92f, Rim, Ink, 2);
                    Band(.764f, -.984f, Ink);
                    break;
                case CourseTheme.Midnight:
                    Band(.948f, -.28f, Mark);
                    Band(.893f, -.34f, Ink);
                    Band(.891f, -.63f, Ink, Mark, 3);
                    Band(.926f, -.71f, Ink);
                    Band(.923f, -.79f, Rim);
                    Band(.718f, -.978f, Ink);
                    break;
                case CourseTheme.Express:
                    Band(.977f, -.28f, Top);
                    Band(.963f, -.492f, Ink, Rim, 4);
                    Band(.94f, -.56f, Mark);
                    Band(.922f, -.73f, Rim);
                    Band(.65f, -.92f, Ink);
                    break;
                default:
                    Band(.955f, -.341f, Rim, Ink, 2);
                    Band(.78f, -.431f, Ink);
                    Band(.673f, -.624f, Mark, Rim);
                    Band(.888f, -.697f, Ink);
                    Band(.879f, -.856f, Rim);
                    Band(.699f, -.978f, Ink);
                    break;
            }
            Cap(Ink, true);
        }

        private static float Polygon(float angle, int sides)
        {
            float half = Mathf.PI / sides;
            return .992f * Mathf.Cos(half) / Mathf.Cos(angle % (half * 2) - half);
        }

        // 연결되는 두 조각이 만나는 선에서 항상 같은 폭으로 이어지는 쌍줄.
        // 경사로의 경우 모든 꼭짓점과 함께 기울여 중간에 뜨거나 박히지 않게 한다.
        private void Splices(CourseTile tile, byte pattern)
        {
            for (int edge = 0; edge < 4; ++edge)
            {
                if ((pattern & (1 << edge)) == 0) continue;
                bool stair = tile.Kind == TileKind.Stairs;
                if (stair && edge % 2 == 1) continue;
                var along = edge switch { 0 => forward, 1 => right, 2 => back, _ => left };
                var across = Cross(up, along);
                float end = ((edge & 1) == 0 ? tile.Length : tile.Breadth) * .5f;
                // 계단의 첫 단과 마지막 단은 연속 경사 판정보다 10cm 높거나 낮다.
                // 디딤판 위에 한 단 길이보다 짧게 칠해야 표시가 뜨지 않는다.
                float height = stair ? tile.Rise * (edge == 0 ? .95f : .05f) : 0;
                float length = stair ? end * .13f : Mathf.Min(end * .32f, 1.03f);
                for (int s = -1; s <= 1; s += 2)
                {
                    var tip = along * end + across * (.623f * s) + up * (height + (stair ? .013f : .008f));
                    var tail = tip - along * length + across * (s * .106f);
                    var line = across * .127f;
                    Quad(Ink, tail - line, tip - line, tip + line, tail + line);
                    line *= .52f;
                    var lift = up * (stair ? .001f : .006f);
                    Quad(Mark, tail - line + lift, tip - line + lift, tip + line + lift, tail + line + lift);
                }
            }
        }
    }
}
