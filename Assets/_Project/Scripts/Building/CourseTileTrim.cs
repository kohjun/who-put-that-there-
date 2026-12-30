using UnityEngine;
using static UnityEngine.Vector3;

namespace WhoPutThatThere
{
    // 규격과 무관하게 가장자리까지 걸을 수 있다. 상판에는 얇은 무늬만 두고 솟은 부품은 아래로 내린다.
    internal sealed partial class CourseTileMesh
    {
        private void DistrictFloor(CourseTile tile, CourseTheme theme)
        {
            float w = tile.Breadth, d = tile.Length;
            bool stairs = tile.Kind == TileKind.Stairs;
            if (stairs)
                Block(Top, 0, -.16f, 0, w, d, .04f, .052f);
            else
            {
                // 접촉 폭 전체를 받치는 받침 위에 과자·시계판·객차 지붕의 단면을 따로 올린다.
                float gap = theme switch
                {
                    CourseTheme.Clockwork => .096f, CourseTheme.Bubble => .17f,
                    CourseTheme.Midnight => .085f, CourseTheme.Scrap => .044f, _ => .054f
                };
                float cut = theme switch
                {
                    CourseTheme.Candy => .29f, CourseTheme.Clockwork => .47f,
                    CourseTheme.Bubble => .53f, CourseTheme.Express => .18f, _ => .07f
                };
                int edge = theme switch
                {
                    CourseTheme.Candy => Rim, CourseTheme.Bubble => Mark,
                    CourseTheme.Midnight => Mark, CourseTheme.Express => Rim, _ => Ink
                };
                Mould(edge, w, d, -.023f, .177f, .105f);
                Mould(Top, w - gap * 2, d - gap * 2, 0, .11f, Mathf.Min(.51f, cut + .08f));
            }
            switch (theme)
            {
                case CourseTheme.Candy:
                    Block(Ink, 0, -.2f, 0, w - .26f, d - .26f, .18f, .16f);
                    Block(Mark, 0, -.38f, 0, w - .18f, d - .18f, .23f, .16f);
                    Block(Rim, 0, -.61f, 0, w - .24f, d - .24f, .12f, .13f);
                    Block(Top, 0, -.73f, 0, w - .07f, d - .07f, .25f, .18f);
                    break;
                case CourseTheme.Clockwork:
                    Block(Ink, 0, -.2f, 0, w - .42f, d - .42f, .72f, .22f);
                    Block(Rim, 0, -.92f, 0, w - .3f, d - .3f, .072f, .23f);
                    break;
                case CourseTheme.Bubble:
                    Block(Ink, 0, -.2f, 0, w - .58f, d - .58f, .65f, .31f);
                    Block(Top, 0, -.85f, 0, w - .7f, d - .7f, .13f, .27f);
                    break;
                case CourseTheme.Midnight:
                    Block(Rim, 0, -.2f, 0, w - .025f, d - .025f, .07f, .06f);
                    Block(Ink, 0, -.27f, 0, w - .28f, d - .28f, .56f, .08f);
                    Block(Top, 0, -.83f, 0, w - .39f, d - .39f, .155f, .065f);
                    break;
                case CourseTheme.Express:
                    Block(Rim, 0, -.2f, 0, w - .13f, d - .13f, .45f, .15f);
                    Block(Mark, 0, -.65f, 0, w - .16f, d - .16f, .054f, .13f);
                    Block(Ink, 0, -.704f, 0, w - .54f, d - .54f, .169f, .13f);
                    break;
                case CourseTheme.Scrap:
                    Block(Ink, 0, -.2f, 0, w - .42f, d - .42f, .14f, .12f);
                    Block(Rim, 0, -.873f, 0, w - .065f, d - .065f, .116f, .065f);
                    break;
            }

            for (int sign = -1; sign <= 1; sign += 2)
            {
                Facade(theme, forward * sign, d, w);
                Facade(theme, right * sign, w, d);
            }
            if (!stairs && !tile.IsGate) DeckPrint(theme, tile.Kind, w, d);
            if (tile.Kind == TileKind.Step && w >= 3 && d >= 3)
            {
                // 어느 쪽에서 접근해도 착지 가능한 모서리를 읽을 수 있는 네 개의 꺾쇠.
                for (int s = -1; s <= 1; s += 2)
                for (int t = -1; t <= 1; t += 2)
                {
                    var p = up * .043f + right * (s * (w * .5f - .45f)) + forward * (t * (d * .5f - .45f));
                    Face(Ink, p, right * .39f, back * .39f);
                    var q = p + right * (s * .22f) + forward * (t * .22f) + up * .005f;
                    Face(Mark, q - right * (s * .21f), right * .296f, back * .086f);
                    Face(Mark, q - forward * (t * .296f), right * .086f, back * .21f);
                }
            }

            // 경사면 판정과 같은 식으로 모든 단면을 기울여 규격을 바꿔도 이음새가 맞는다.
            if (tile.IsIncline)
                for (int i = 0; i < points.Count; i++)
                {
                    var p = points[i];
                    p.y += tile.Rise * (.5f + p.z / d);
                    points[i] = p;
                }
            if (stairs)
            {
                const int steps = 10;
                for (int i = 0; i < steps; ++i)
                {
                    float run = d / steps, z = (i + .5f) * run - d * .5f;
                    float height = tile.Rise * (i + .5f) / steps;
                    Block(Top, 0, height, z, w, run, .29f, .05f);
                    Block(i % 2 == 0 ? Mark : Rim, 0, height + .012f, z - run * .36f,
                        w - .27f, .105f, .07f, .025f);
                }
            }

            // 광장 회전값은 다음 구간의 출구다. 체크포인트와 장치가 있는 중앙을 피해 화살표를 찍는다.
            if (tile.Kind == TileKind.Plaza && w >= 6 && d >= 8)
            {
                var at = forward * (d * .5f - 1.6f);
                Face(Ink, at + up * .044f, right * 1.42f, back * .92f);
                // 넓은 광장의 실제 출구 쪽만 강조한다. 점선이 좁아지며 출구 중앙으로 향한다.
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    var p = at + right * (sign * (w * .5f - .62f));
                    for (int i = 0; i < 3; ++i)
                    {
                        var light = p - right * (sign * i * .38f) + forward * (1.15f - i * .2f);
                        Face(Ink, light + up * .044f, right * .19f, back * .21f);
                        Face(i == 0 ? Rim : Mark, light + up * .049f, right * .13f, back * .16f);
                    }
                }
                for (int side = -1; side <= 1; side += 2)
                {
                    var edge = right * (side * 1.14f) + back * .54f;
                    var tip = at + up * .049f + forward * .53f;
                    var tail = tip + back * .52f;
                    if (side < 0) Quad(Mark, tail + edge, tip + edge, tip, tail);
                    else Quad(Mark, tail, tip, tip + edge, tail + edge);
                }
            }
            if (tile.Kind == TileKind.Piston) Piston();
            if (tile.Kind == TileKind.Truss) Truss(tile, true);
            if (tile.Kind == TileKind.Finish) Arch();
            if (tile.Kind == TileKind.Start)
            {
                Stripe(Ink, 0, 2.5f, w - .8f, .3f);
                for (int i = 0; i < 4; ++i)
                for (int j = 0; j < 4; ++j)
                    Stripe(Mark, 2 * i - 3, -.53f - 1.55f * j, 1.42f, .16f);
                for (int side = -1; side <= 1; side += 2)
                    Stripe(Rim, side * 4.33f, -1.4f, .2f, 9.5f);
            }
        }

        // 면 중심과 반폭 벡터 두 개로 돌출판과 무늬를 만든다. 두 벡터의 외적이 바깥 방향이다.
        private void Face(int paint, Vector3 p, Vector3 u, Vector3 v) =>
            Quad(paint, p - u - v, p + u - v, p + u + v, p - u + v);

        private void Rail(int paint, Vector3 p, Vector3 u, Vector3 v, float thickness)
        {
            var n = Cross(u, v).normalized * (thickness / 2);
            Face(paint, p + n, u, v);
            Face(paint, p - n, v, u);
            Face(paint, p + u, v, n);
            Face(paint, p - u, n, v);
            Face(paint, p + v, n, u);
            Face(paint, p - v, u, n);
        }

        // 축 방향에 상관없이 돌출된 원판이나 톱니를 그린다. 안쪽 뚜껑은 몸체에 묻힌다.
        private void Disc(int paint, Vector3 origin, Vector3 u, Vector3 v, float radius,
            int count = 10, float thickness = 0, bool gear = false)
        {
            var normal = Cross(u, v) * thickness;
            int center = points.Count;
            points.Add(origin);
            Vector3 last = origin + u * radius;
            for (int i = 1; i <= count; i++)
            {
                float a = i * (Mathf.PI * 2 / count);
                float r = gear && i % 4 >= 2 ? radius * .76f : radius;
                var next = origin + (u * Mathf.Cos(a) + v * Mathf.Sin(a)) * r;
                int index = points.Count;
                points.Add(last);
                points.Add(next);
                faces[paint].Add(center);
                faces[paint].Add(index);
                faces[paint].Add(index + 1);
                if (thickness > 0) Quad(paint, last, last - normal, next - normal, next);
                last = next;
            }
        }

        private void Facade(CourseTheme theme, Vector3 n, float depth, float width)
        {
            var x = Cross(up, n);
            Vector3 edge = n * (depth * .5f);
            int bays = Mathf.Clamp(Mathf.RoundToInt((width - .42f) / 1.4f), 1, 8);
            float pitch = (width - .42f) / bays;
            switch (theme)
            {
                case CourseTheme.Candy:
                    // 겹비스킷의 흘러내린 크림과 동그란 잼 알갱이
                    for (int i = 0; i < bays; i++)
                    {
                        var p = edge + x * ((i + .5f - bays * .5f) * pitch) - n * .024f - up * .4f;
                        Disc(Mark, p, x, up, .27f, 10, .13f);
                        Disc(Rim, p + n * .012f - up * .038f, x, up, .112f, 8);
                    }
                    break;
                case CourseTheme.Clockwork:
                    for (int i = 0; i < bays; i++)
                    {
                        var p = edge + x * ((i + .5f - bays * .5f) * pitch) - n * .037f - up * .593f;
                        float size = i % 2 == 0 ? .396f : .31f;
                        Disc(i % 2 == 0 ? Rim : Top, p, x, up, size, 24, .18f, true);
                        Disc(Ink, p + n * .012f, x, up, size * .53f, 10);
                        Disc(Mark, p + n * .023f, x, up, size * .19f, 6);
                    }
                    break;
                case CourseTheme.Bubble:
                    // 가로 튜브를 감싼 흰색 띠와 둥근 옆면
                    var center = edge - n * .366f - up * .54f;
                    int parts = Mathf.Min(7, bays * 2 + 1);
                    float length = (width - .75f) / parts;
                    for (int i = 0; i < parts; i++)
                    {
                        var start = center + x * (length * (i - parts * .5f));
                        for (int j = 0; j < 10; j++)
                        {
                            float a = j * Mathf.PI / 5;
                            float b = (j + 1) * Mathf.PI / 5;
                            var p = start + .35f * (n * Mathf.Cos(a) + up * Mathf.Sin(a));
                            var q = start + .35f * (n * Mathf.Cos(b) + up * Mathf.Sin(b));
                            Quad(i % 2 == 0 ? Rim : Mark, p, p + x * length, q + x * length, q);
                        }
                    }
                    for (int sign = -1; sign <= 1; sign += 2)
                        Disc(Rim, center + x * (sign * length * parts / 2), up, n * sign, .35f);
                    break;
                case CourseTheme.Midnight:
                    for (int i = 0; i < bays; i++)
                    {
                        var wall = edge + x * (pitch * (i + .5f - bays * .5f)) - n * .029f;
                        float h = .538f + (i % 3) * .091f;
                        Rail(Ink, wall - n * .09f - up * (.27f + h / 2), x * (pitch * .445f), up * (h / 2), .18f);
                        for (int j = 0; j < 3; ++j)
                        {
                            var pane = wall - up * (.365f + .16f * j) + n * .009f;
                            Face((i + j) % 3 == 0 ? Top : Mark, pane, x * (pitch * .335f), up * .042f);
                        }
                        Face(Rim, wall + n * .01f - up * .766f, x * (pitch * .35f), up * .018f);
                    }
                    break;
                case CourseTheme.Express:
                    Carriage(n, x, edge, width, bays, pitch);
                    break;
                case CourseTheme.Scrap:
                    for (int i = 0; i < bays; i++)
                    {
                        float dx = (i + .5f - bays * .5f) * pitch;
                        var hub = edge + x * dx - n * .1f - up * .549f;
                        var span = x * (pitch * .47f) + up * (i % 2 == 0 ? .323f : -.323f);
                        Rail(Rim, hub, span, Cross(n, span).normalized * .091f, .16f);
                        Rail(Ink, hub - n * .125f - x * (pitch * .47f), x * .088f, up * .355f, .22f);
                        Disc(Mark, hub + n * .09f, x, up, .074f, 6);
                    }
                    break;
            }
        }

        private void Carriage(Vector3 n, Vector3 x, Vector3 edge, float width, int bays, float pitch)
        {
            bool side = n.x != 0;
            int windows = side ? bays : 2;
            for (int i = 0; i < windows; i++)
            {
                float size = side ? pitch : (width - .42f) * .5f;
                var p = edge + x * (size * (i + .5f - windows * .5f)) - n * .023f - up * .399f;
                Rail(Ink, p - n * .025f, x * (size * .43f), up * .143f, .05f);
                Face(Top, p + n * .01f - x * (size * .13f) + up * .061f, x * (size * .196f), up * .026f);
                if (!side) Disc(Mark, p + n * .012f - up * .198f, x, up, .044f, 8);
            }
            if (!side) return;
            int axles = width >= 6 ? 4 : 2;
            for (int i = 0; i < axles; i++)
            {
                float z = (i % 2 == 0 ? -1 : 1) * (width * .5f - .48f - (i / 2) * .68f);
                var p = edge + x * z - n * .078f - up * .79f;
                Disc(Ink, p, x, up, .203f, 12, .21f);
                Disc(Top, p + n * .011f, x, up, .137f, 10);
                Disc(Rim, p + n * .02f, x, up, .058f, 8);
            }
        }

        private void DeckPrint(CourseTheme theme, TileKind kind, float w, float d)
        {
            var center = up * .018f;
            float r = Mathf.Min(w, d) * (kind == TileKind.Step ? .23f : kind == TileKind.Plaza ? .16f : .26f);
            switch (theme)
            {
                case CourseTheme.Candy:
                    // 쿠키 가장자리의 작은 압인과 설탕 막대
                    for (int side = -1; side <= 1; side += 2)
                    {
                        int count = Mathf.Clamp(Mathf.RoundToInt(d / .72f), 3, 12);
                        for (int i = 0; i < count; ++i)
                            Disc(Ink, center + right * (side * (w / 2 - .2f)) + forward * (d * ((i + .5f) / count - .5f)),
                                right, back, .081f, 6);
                    }
                    for (int i = -2; i <= 2; i++)
                        Stripe(i % 2 == 0 ? Rim : Mark, i * r * .44f, Mathf.Sin(i * 3.6f) * r * .67f,
                            r * .32f, r * .093f, i * 21 + 23);
                    break;
                case CourseTheme.Clockwork:
                    r *= 1.3f;
                    Disc(Rim, center, right, back, r, 48, .018f, true);
                    Disc(Ink, up * .027f, right, back, r * .68f, 24);
                    Disc(Mark, up * .036f, right, back, r * .52f, 24);
                    Face(Ink, up * .042f + forward * (r * .18f), right * (r * .042f), back * (r * .24f));
                    Face(Ink, up * .042f - right * (r * .171f), right * (r * .129f), back * (r * .042f));
                    break;
                case CourseTheme.Bubble:
                    r *= 1.22f;
                    for (int i = 0; i < 24; i++)
                    {
                        float a = i * Mathf.PI / 12, b = (i + 1) * Mathf.PI / 12;
                        var p = r * new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a));
                        var q = r * new Vector3(Mathf.Sin(b), 0, Mathf.Cos(b));
                        int paint = i % 6 < 3 ? Rim : Mark;
                        var crest = up * .039f;
                        Quad(paint, center + p * .61f, crest + p * .78f, crest + q * .78f, center + q * .61f);
                        Quad(paint, crest + p * .78f, center + p, center + q, crest + q * .78f);
                    }
                    for (int sign = -1; sign <= 1; sign += 2)
                        Disc(Ink, center + right * (r * .31f * sign), right, back, r * .12f, 10);
                    break;
                case CourseTheme.Midnight:
                    for (int i = -1; i <= 1; i += 2)
                    for (int j = -1; j <= 1; j += 2)
                    {
                        Stripe(Mark, i * (w * .34f), j * (d * .43f), w * .21f, .073f);
                        Stripe(Rim, i * (w * .43f), j * (d * .32f), .073f, d * .16f);
                    }
                    Disc(Ink, center, right, back, r * .73f, 8);
                    for (int i = -1; i <= 1; ++i)
                        Face(i == 0 ? Rim : Mark, up * .03f + right * (i * r * .25f), right * (r * .071f),
                            back * (r * (i == 0 ? .2f : .43f)));
                    break;
                case CourseTheme.Express:
                    for (int sign = -1; sign <= 1; sign += 2)
                    {
                        Stripe(Rim, sign * (w * .5f - .23f), 0, .175f, d - .22f);
                        Stripe(Ink, sign * (w * .5f - .4f), 0, .055f, d - .22f);
                    }
                    int vents = Mathf.Clamp(Mathf.RoundToInt(d * .7f), 2, 10);
                    for (int i = 0; i < vents; i++)
                        Stripe(i == vents - 1 ? Mark : Ink, 0, d * .84f * ((i + .5f) / vents - .5f),
                            Mathf.Min(1.4f, w * .33f), .084f);
                    break;
                case CourseTheme.Scrap:
                    for (int sign = -1; sign <= 1; sign += 2)
                    {
                        Stripe(Ink, 0, sign * (d * .5f - .22f), w - .21f, .238f);
                        for (int i = -2; i <= 2; ++i)
                            Face(Mark, up * .03f + right * (i * w * .15f) + forward * (sign * (d * .5f - .22f)),
                                right * (w * .042f), back * .118f + right * .06f);
                        Stripe(Rim, sign * (w * .5f - .22f), 0, .17f, d - .82f);
                        for (int k = -1; k <= 1; k += 2)
                            Disc(Ink, up * .028f + right * (sign * (w * .5f - .22f)) + forward * (k * (d * .5f - .55f)),
                                right, back, .068f, 6);
                    }
                    break;
            }
        }
    }
}
