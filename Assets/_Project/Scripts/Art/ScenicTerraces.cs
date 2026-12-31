using UnityEngine;
using static UnityEngine.Vector3;

namespace WhoPutThatThere
{
    // 작업장 앞은 +Z. 기계와 겹치지 않도록 높은 건물은 양쪽 언덕의 뒤쪽에 묶는다.
    internal static class ScenicTerraces
    {
        internal static void Make(CourseTheme theme, CourseProfile profile, ToyMould m)
        {
            int trim = theme switch
            {
                CourseTheme.Candy => 3,
                CourseTheme.Clockwork => 5,
                CourseTheme.Bubble => 3,
                CourseTheme.Express => 6,
                CourseTheme.Scrap => 7,
                _ => 4
            };
            bool liquid = theme is CourseTheme.Bubble or CourseTheme.Scrap;
            bool crane = theme == CourseTheme.Midnight && profile == CourseProfile.Transit;
            // 철거 추 최저점과 진자, 케이블카에 여유 공간을 남긴다.
            var origin = down * (crane ? 10.4f : liquid ? 7.1f : 8.6f);
            m.Bluff(origin, 5.6f, 5.4f, 10, trim, 12);
            for (int side = -1; side <= 1; side += 2)
            {
                var pier = origin + right * (13 * side);
                var suburb = pier + new Vector3(-.85f * side, side < 0 ? 2.3f : 1.3f, -3.4f);
                bool cliff = theme is CourseTheme.Express or CourseTheme.Scrap;
                float drop = profile switch
                {
                    CourseProfile.Ascent => 13.6f,
                    CourseProfile.Descent => 10.2f,
                    CourseProfile.Transit => 8.4f,
                    _ => side < 0 ? 7.1f : 8.5f
                };
                m.Bluff(pier, 4.4f, 4.5f, drop, trim, cliff ? 7 : 10);
                Shore(m, pier, theme, side);
                m.Bluff(suburb, 4, 3.7f, 9, 2, 9);
                var span = origin + right * (7.4f * side);
                m.Viaduct(span, trim);
                m.Box(0, span + down * .23f, new Vector3(6.9f, .55f, 3.7f));
                m.Box(trim, span + up * .15f, new Vector3(7, .31f, 3.9f));
                for (int j = -1; j <= 1; j += 2)
                {
                    var lamp = span + new Vector3(2.63f * j, .3f, 1.54f);
                    m.Box(0, lamp + up, new Vector3(.3f, 2.1f, .3f));
                    m.Oval(6, lamp + up * 2.17f, one * .55f, 6, 4);
                }
                m.Box(1, span + up + forward * 1.54f, new Vector3(5.4f, .32f, .31f));
                // 위층과 아래층이 서로 다른 높이와 윤곽으로 보이도록 지붕선을 엇갈린다.
                float height = side < 0 ? 8.1f : 5.4f;
                Tower(m, suburb, height, theme, profile);
                var gate = pier + new Vector3(.8f * side, 0, .9f);
                m.Lathe(gate, 9, (-.3f, 2, 0), (.8f, 1.9f, 1), (2.7f, 1.85f, 2),
                    (3, 2.22f, 0), (3.55f, 2.1f, trim), (4.3f, 0, 6));
                m.Box(0, gate + up * 1.21f + forward * 1.72f, new Vector3(1.56f, 2.52f, .48f));
                m.Box(4, gate + up * 1.76f + forward * 2, new Vector3(.96f, .72f, .15f));
            }
        }

        // 전면 절벽의 수직 리듬. 교대와 기계 바깥에 두어 움직이는 부품을 가리지 않는다.
        private static void Shore(ToyMould m, Vector3 pier, CourseTheme theme, int side)
        {
            var lip = pier + forward * 3.86f;
            for (int i = -1; i <= 1; i++)
            {
                var edge = lip + right * (1.56f * i) - forward * (.25f * Mathf.Abs(i));
                float length = 2.41f + (i == 0 ? 2.2f : i * .74f * side);
                switch (theme)
                {
                    case CourseTheme.Bubble:
                        m.Oval(i == 0 ? 7 : 5, edge + up * .51f, new Vector3(.86f, length * .5f, .85f), 8, 4);
                        break;
                    case CourseTheme.Candy:
                        m.Oval(3, edge + down * (length * .27f), new Vector3(1, length * .36f, .96f), 8, 4);
                        break;
                    case CourseTheme.Express:
                        m.Lathe(edge, 6, (-length * 1.61f, 0, 0), (-1, 1, 5), (.06f, .74f, 6), (.25f, 0, 6));
                        break;
                    case CourseTheme.Scrap:
                        m.Lathe(edge, 6, (-length * 1.52f, .41f, 0), (-2, .84f, 7), (0, .71f, 4), (0, 0, 5));
                        break;
                    case CourseTheme.Midnight:
                        m.Box(i == 0 ? 7 : 4, edge + down * (length * .5f),
                            new Vector3(.77f, length, 1.1f));
                        break;
                    default:
                        var bend = edge + down * length;
                        m.Pipe(theme == CourseTheme.Sky ? 5 : 3, .49f, edge, edge + forward * 2,
                            bend + forward * 2, bend + back * 2, 5);
                        break;
                }
            }
        }

        private static void Tower(ToyMould m, Vector3 basePoint, float h, CourseTheme theme, CourseProfile style)
        {
            var roof = basePoint + up * h;
            bool transit = style == CourseProfile.Transit;
            // 공통 창띠는 다각 기둥 전체를 감싸므로 코스 반대편에서 보아도 끊기지 않는다.
            int sides = theme is CourseTheme.Scrap or CourseTheme.Midnight ? 5 : 10;
            m.Lathe(roof, sides, (-h - .35f, 2.7f, 0), (-3.5f, 2.43f, 1),
                (-3.3f, 2.73f, 4), (-2.77f, 2.75f, 2), (-2.6f, 2.4f, 0),
                (-.89f, 2.41f, 5), (-.7f, 2.85f, 0), (0, 2.86f, 6));
            for (int i = -1; i <= 1; i++)
            {
                var rot = up * (45 * i);
                m.Box(0, roof + Quaternion.Euler(rot) * new Vector3(0, -1.7f, 2.33f),
                    new Vector3(.42f, 2.12f, .5f), rot);
            }
            switch (theme)
            {
                case CourseTheme.Candy:
                    if (style == CourseProfile.Sprint)
                    {
                        m.Lathe(roof, 10, (0, 2.86f, 0), (1, 3.4f, 1), (2.5f, 2, 3), (4, 0, 2));
                        Flag(m, roof + 3.5f * up, 4);
                    }
                    else
                    {
                        m.Oval(3, roof, new Vector3(3.1f, 3.2f, 3.1f));
                        m.Oval(1, roof + up * 3.28f, one * 1.11f);
                        m.Spar(4, roof + up * 2, roof + new Vector3(2.28f, 5), .71f);
                    }
                    break;
                case CourseTheme.Clockwork:
                    if (style == CourseProfile.Ascent)
                    {
                        m.Oval(5, roof, one * 2.94f);
                        m.Ring(3, roof + up * 1.8f, .89f, 0, 4.6f, new Vector3(0, 0, -55), 8);
                        m.Ring(4, roof + new Vector3(1.85f, 3.1f), 1.2f, 0, .7f, new Vector3(0, 0, -55), 8);
                    }
                    else
                    {
                        m.Lathe(roof, 10, (0, 2.86f, 0), (1.5f, 3.02f, 2), (1.9f, 3.32f, 3),
                            (transit ? 3 : 6.5f, .36f, transit ? 7 : 5), (transit ? 4 : 7, 0, 4));
                        if (transit) Flag(m, roof + up * 3, 6);
                        else m.Oval(4, roof + up * 6.95f, one * .82f, 8, 4);
                    }
                    break;
                case CourseTheme.Bubble:
                    m.Oval(5, roof, new Vector3(3.15f, 2.6f, 3.15f));
                    for (int i = -1; i <= 1; i++)
                    {
                        var tip = roof + new Vector3(i * 2.25f, i == 0 ? 5.3f : 3.4f);
                        m.Spar(7, roof, tip, .91f);
                        m.Oval(3, tip, one * 1.28f, 9, 6);
                        m.Oval(6, tip + new Vector3(.42f, .5f, .92f), one * .38f, 6, 4);
                    }
                    break;
                case CourseTheme.Midnight:
                    m.Lathe(roof, 5, (0, 2.86f, 0), (1.1f, 2.86f, 3), (1.28f, 2.05f, 4),
                        (2.6f, 2.04f, 1), (2.96f, 2.04f, 7), (3, 0, 2));
                    if (transit) Flag(m, roof + 3 * up, 7);
                    else
                    {
                        m.Hoop(4, roof + up * 5, 2.3f, .4f, 16);
                        m.Oval(7, roof + up * 5, one * 1.3f);
                    }
                    break;
                case CourseTheme.Express:
                    m.Lathe(roof, 10, (0, 2.86f, 0), (.6f, 3.36f, 7), (2.3f, 1.76f, 6),
                        (2.64f, 1.84f, 2), (3.64f, 0, 6));
                    if (transit) Flag(m, roof + up * 3, 7);
                    else
                    {
                        m.Spar(1, roof + 3 * up, roof + 6 * up, .51f);
                        m.Box(4, roof + 5.6f * up, new Vector3(3.46f, .79f, 1.13f));
                    }
                    break;
                default:
                    bool hot = style == CourseProfile.Descent;
                    m.Lathe(roof, 10, (0, 2.86f, 0), (1.2f, 1.68f, 2), (3.4f, 1.3f, 7),
                        (4.65f, 1.2f, 6), (5, 1.62f, 7), (5.6f, 1.62f, 4), (5.6f, 0, 0));
                    if (hot) m.Lathe(roof, 8, (5.6f, 1, 0), (7.4f, 1.3f, 4), (10, 0, 5));
                    else if (theme == CourseTheme.Sky)
                        for (int i = 0; i < 3; i++)
                            m.Oval(6, roof + new Vector3(i * .76f, 6.3f + i * 1.27f), one * (1.24f - i * .21f), 8, 4);
                    break;
            }
        }

        private static void Flag(ToyMould m, Vector3 foot, int paint)
        {
            m.Spar(0, foot, foot + up * 3.2f, .28f);
            m.Box(paint, foot + new Vector3(1.09f, 2.29f), new Vector3(2.14f, 1.51f, .41f));
        }
    }
}
