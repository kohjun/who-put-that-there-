using UnityEngine;
using static UnityEngine.Vector3;

namespace WhoPutThatThere
{
    internal sealed partial class CourseTileMesh
    {
        // 한 겹의 얇은 모서리 받침도 실제 발판이다. 위에는 인쇄한 본체와 몰딩,
        // 아래에는 코스마다 단면이 다른 배, 과자, 구동축을 연결한다.
        // 부품 수가 늘어나도 기존 네 재질에 합쳐지고 새 충돌체는 생기지 않는다.
        private void Island(CourseTile tile, CourseTheme theme, CourseProfile profile, byte pattern)
        {
            float w = tile.Breadth, d = tile.Length;
            float x = w * .5f, z = d * .5f;
            bool other = (pattern & CourseSeams.Alternate) != 0;
            bool round = tile.Kind is TileKind.Step or TileKind.Piston;
            int backing = theme switch
            {
                CourseTheme.Bubble => Mark, CourseTheme.Express => Rim, _ => Ink
            };
            Mould(backing, w, d, -.016f, .117f, Mathf.Min(.41f, .157f * Mathf.Min(w, d)));

            // 시계 방향 단면을 딱 한 번 계산한 뒤 여러 높이에서 재사용한다.
            const int count = 48;
            var loop = new Vector3[count];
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
                    CourseTheme.Bubble => .957f + .035f * Mathf.Cos((other ? 5 : 3) * a),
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
                loop[i] = new Vector3(u * (x - .012f) * r, 0, v * (z - .012f) * r);
            }

            // 커다란 인쇄 한 장과 좁은 색 띠는 서로 다른 법선을 쓴다. 외곽과 옆면은
            // 물결과 기어의 볼륨을 따라가고, 하부는 각 코스의 지지 구조로 좁아진다.
            float band = Mathf.Min(.146f, .051f + .25f / Mathf.Min(w, d));
            float scale = 1 - band;
            float height = 0;
            Cap(Top, false);
            void Cap(int color, bool bottom)
            {
                int first = points.Count;
                points.Add(up * height);
                foreach (var p in loop) points.Add(p * scale + up * height);
                for (int i = 0; i < count; ++i)
                {
                    int a = first + 1 + i, b = first + 1 + (i + 1) % count;
                    faces[color].Add(first);
                    faces[color].Add(bottom ? b : a);
                    faces[color].Add(bottom ? a : b);
                }
            }

            void Band(float to, float level, int color, int stripe = -1, int interval = 3)
            {
                for (int i = 0; i < count; ++i)
                {
                    int j = (i + 1) % count;
                    int ink = stripe >= 0 && (i / interval & 1) != 0 ? stripe : color;
                    Quad(ink, loop[i] * scale + up * height, loop[i] * to + up * level,
                        loop[j] * to + up * level, loop[j] * scale + up * height);
                }
                scale = to;
                height = level;
            }

            Band(1 - band * .54f, .004f, Mark);
            Band(1 - band * .13f, .005f, Rim, theme == CourseTheme.Bubble ? Mark : Rim);
            Band(.997f, -.004f, theme == CourseTheme.Candy ? Mark : Ink);
            Band(1, -.155f, Rim);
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
                    Band(.77f, -.69f, Ink, Rim, 2);
                    Band(.903f, -.78f, Rim);
                    Band(.898f, -.92f, Rim, Ink, 2);
                    Band(.764f, -.984f, Ink);
                    break;
                case CourseTheme.Bubble:
                    // 공기 튜브는 큰 색 덩어리로 읽히고, 상판 바로 아래에 남색 고무 패킹이 보인다.
                    Band(.945f, -.195f, Ink);
                    Band(.927f, -.25f, Ink);
                    Band(.968f, -.295f, Rim, Mark, 6);
                    Band(.994f, -.409f, Rim, Mark, 6);
                    Band(.994f, -.568f, Rim, Mark, 6);
                    Band(.964f, -.69f, Rim, Mark, 6);
                    Band(.903f, -.76f, Rim, Mark, 6);
                    Band(.858f, -.771f, Ink);
                    Band(.834f, -.819f, Top);
                    Band(.721f, -.90f, Ink);
                    Band(.593f, -.972f, Ink);
                    if (Mathf.Min(w, d) >= 5) HarborStraps(loop);
                    break;
                case CourseTheme.Midnight:
                    Band(.948f, -.28f, Mark);
                    Band(.893f, -.34f, Ink);
                    Band(.891f, -.63f, Ink, Mark, 1);
                    Band(.926f, -.71f, Ink);
                    Band(.923f, -.79f, Rim);
                    Band(.718f, -.978f, Ink);
                    break;
                case CourseTheme.Express:
                    Band(.977f, -.28f, Top);
                    Band(.963f, -.492f, Ink, Rim, 2);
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

            // 모서리도 딛을 수 있게 남긴 받침이다. 부두의 고리, 과자의 딸기,
            // 축의 너트를 달아 점프할 때 모서리가 빈 공간처럼 보이지 않게 한다.
            float pad = Mathf.Min(.58f, Mathf.Min(x, z) * .115f);
            int sides = theme == CourseTheme.Scrap ? 6 : theme == CourseTheme.Midnight ? 8 : 12;
            for (int a = -1; a <= 1; a += 2)
            for (int b = -1; b <= 1; b += 2)
            {
                var corner = new Vector3((x - 1.24f * pad) * a, -.006f, (z - 1.24f * pad) * b);
                Disc(Rim, corner, right, back, pad, sides, .32f);
                Disc(Mark, corner + up * .005f, right, back, pad * .75f, sides);
                Disc(theme == CourseTheme.Candy ? Rim : Ink, corner + up * .01f, right, back,
                    pad * .44f, sides);
                Disc(Ink, corner + down * .32f, right, forward, pad, sides);
            }
        }

        // 패킹의 여덟 잠금쇠는 실제 선체 윤곽을 따른다. 가로·세로 배율이 다른 섬도
        // 두 단면의 꼭짓점을 보간해 구성하므로 기존 타일 밖으로 튀어나오지 않는다.
        private void HarborStraps(Vector3[] loop)
        {
            for (int i = 0; i < loop.Length; i += 6)
            {
                var axis = loop[i];
                var prev = loop[(i + loop.Length - 1) % loop.Length];
                var next = loop[i + 1];
                Vector3 Left(float width) => Vector3.MoveTowards(axis, prev, width);
                Vector3 Right(float width) => Vector3.MoveTowards(axis, next, width);

                void Belt(int ink, float width, float a, float y, float b, float z)
                {
                    var l = Left(width);
                    var r = Right(width);
                    Quad(ink, l * a + up * y, l * b + up * z, axis * b + up * z, axis * a + up * y);
                    Quad(ink, axis * a + up * y, axis * b + up * z, r * b + up * z, r * a + up * y);
                }
                Belt(Ink, .24f, .983f, -.177f, .999f, -.396f);
                Belt(Ink, .24f, .999f, -.396f, .999f, -.581f);
                Belt(Ink, .24f, .999f, -.581f, .933f, -.783f);
                Belt(Ink, .24f, .933f, -.783f, .779f, -.826f);
                Belt(Top, .185f, 1, -.371f, 1, -.606f);
                Belt(Ink, .106f, 1.002f, -.44f, 1.002f, -.537f);
            }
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
