using UnityEngine;
using static UnityEngine.Vector3;

namespace WhoPutThatThere
{
    // 출발 광장 양옆의 부력 장치. 표지의 단면은 출발선을 바라보는 카메라를 향한다.
    internal static class DockWings
    {
        private static readonly Vector3 Face = new Vector3(90, 0, 0);

        internal static Mesh Make(CourseTheme theme, CourseProfile profile, int sides = 3)
        {
            var m = new ToyMould { ShadeRecesses = true };
            Fill(m, theme, profile, sides);
            return m.Finish("DockWings");
        }

        internal static void Fill(ToyMould m, CourseTheme theme, CourseProfile profile, int sides = 3)
        {
            bool stock = theme == CourseTheme.Sky;
            bool transit = profile == CourseProfile.Transit;
            for (int sign = -1; sign <= 1; sign += 2)
            {
                if ((sides & (sign < 0 ? 1 : 2)) == 0) continue;
                var p = new Vector3((stock ? 13.1f : 9.95f) * sign, 0, 5.1f);
                var inside = left * sign;
                m.Bolster(0, p + inside * (stock ? 1.28f : .96f) + down * .85f,
                    new Vector3(stock ? 5.32f : 3.64f, .75f, 4.1f));
                m.Lathe(p, 16, (-2.92f, 0, 0), (-2.91f, .68f, 0), (-2.72f, 1, 4),
                    (-2.29f, 1.04f, 1), (-1.94f, 1.38f, 3), (-.66f, 1.54f, 2),
                    (-.47f, 1.78f, 0), (-.21f, 1.78f, 0), (.02f, 1.59f, 6), (.08f, 0, 3));
                switch (theme)
                {
                    case CourseTheme.Candy when profile == CourseProfile.Sprint:
                        // 터져 나오는 팝콘을 층별로 엇갈려 쌓는다.
                        m.Lathe(p, 16, (0, .96f, 0), (1.52f, 1.37f, 7), (1.63f, 1.46f, 6),
                            (1.8f, 1.46f, 6), (1.82f, 0, 4));
                        for (int i = 0; i < 8; ++i)
                        {
                            var axis = Quaternion.Euler(0, i * 45, 0) * forward;
                            m.Spar(6, p + axis, p + axis * 1.37f + up * 1.55f, .32f);
                            m.Oval((i & 1) == 0 ? 5 : 6, p + axis + up * (2 + .17f * (i % 3)), one * .62f);
                        }
                        m.Oval(6, p + up * 2.6f, one * .85f);
                        break;
                    case CourseTheme.Candy:
                        m.Ring(6, p + up, .25f, 0, 2);
                        var candy = p + up * 2.52f;
                        m.Ring(2, candy, 1.46f, 0, .8f, Face);
                        m.Hoop(4, candy, 1.39f, .26f, 24);
                        m.Hoop(6, candy + back * .37f, .98f, .21f, 20, 15, 265);
                        m.Hoop(6, candy + back * .37f + up * .2f, .58f, .21f, 16, 100, 253);
                        m.Oval(5, candy + back * .42f, one * .35f);
                        break;
                    case CourseTheme.Bubble:
                        Whale(m, p, inside);
                        break;
                    case CourseTheme.Midnight when transit:
                        for (int i = -1; i <= 1; i++)
                        {
                            float h = i == 0 ? 4 : i < 0 ? 3 : 2;
                            var pos = p + inside * i + back * (.34f * i);
                            m.Bolster(1, pos + up * (.5f * h), new Vector3(1.12f, h, 1.8f));
                            for (int k = 1; k <= h; k++)
                                m.Bolster(k == h ? 4 : 5, pos + up * (k - .42f) + back * .88f,
                                    new Vector3(.76f, .42f, .15f));
                        }
                        break;
                    case CourseTheme.Midnight:
                        m.Bolster(1, p + up * 1.97f, new Vector3(2.94f, 4, 1.63f), new Vector3(0, -9 * sign, 0));
                        foreach (float r in new[] { .96f, .5f })
                        {
                            var cone = p + up * (r > .6f ? 1.25f : 3.17f) + back * .95f;
                            m.Ring(0, cone, r, 0, .81f, Face);
                            m.Hoop(4, cone + back * .4f, r, .17f);
                            m.Oval(5, cone + back * .42f, one * (.6f * r));
                        }
                        break;
                    case CourseTheme.Clockwork when profile == CourseProfile.Ascent:
                        m.Lathe(p, 20, (0, .67f, 0), (.49f, .63f, 7), (.67f, 1.23f, 0), (1.78f, 1.25f, 3),
                            (1.99f, 1.26f, 4), (2.73f, 1.15f, 6), (2.9f, 1.11f, 0), (3.58f, .88f, 7),
                            (4.21f, .32f, 2), (4.32f, 0, 4));
                        m.Hoop(4, p + up * 1.68f + back * 1.24f, .53f, .14f);
                        m.Oval(5, p + up * 1.68f + back * 1.19f, new Vector3(.51f, .51f, .29f));
                        break;
                    case CourseTheme.Express when transit:
                        m.Bolster(1, p + up * 1.58f, new Vector3(3, 3.17f, 2.9f));
                        m.Bolster(2, p + up * 3.1f, new Vector3(3.38f, .48f, 3.42f));
                        m.Bolster(4, p + up * .65f + back * 1.34f, new Vector3(3.24f, .5f, .64f));
                        for (int j = -1; j <= 1; j += 2)
                        {
                            var front = p + right * (j * .72f) + back * 1.44f;
                            m.Bolster(3, front + up * 2.17f, new Vector3(1.21f, .99f, .25f));
                            m.Oval(6, front + up * 1.16f, one * .28f);
                        }
                        break;
                    case CourseTheme.Scrap when profile == CourseProfile.Descent:
                        m.Lathe(p, 12, (0, 1.44f, 0), (1.92f, 1.07f, 2), (2.02f, 1.41f, 0),
                            (2.43f, 1.41f, 0), (2.46f, 0, 5));
                        for (int j = -1; j <= 1; ++j)
                            m.Oval(j == 0 ? 5 : 4, p + right * (.74f * j) + up * 2.72f,
                                new Vector3(.57f, 1.34f - .55f * Mathf.Abs(j), .61f));
                        break;
                    case CourseTheme.Scrap:
                        m.Hoop(3, p + up * 1.86f, 1.12f, .51f, 16, 180, 180);
                        for (int j = -1; j <= 1; j += 2)
                        {
                            var coil = p + right * (j * 1.12f);
                            m.Ring(3, coil + up * 2.51f, .51f, 0, 1.32f);
                            m.Ring(6, coil + up * 3.49f, .54f, 0, .66f);
                        }
                        break;
                    default:
                        Turbine(m, p, sign, theme, transit);
                        break;
                }
            }
        }

        private static void Whale(ToyMould m, Vector3 p, Vector3 inside)
        {
            var snout = p + up * 1.28f;
            m.Oval(2, snout, new Vector3(1.51f, 1.4f, 1.6f), 18, 10);
            m.Oval(6, snout + down * .6f + back * .41f, new Vector3(1.31f, .69f, 1.32f), 16, 8);
            for (int j = -1; j <= 1; j += 2)
            {
                var eye = snout + up * .21f + right * (j * .72f) + back * 1.35f;
                m.Oval(0, eye, new Vector3(.21f, .3f, .13f));
                m.Oval(6, eye + up * .12f + back * .09f, one * .074f, 6, 4);
                m.Oval(3, snout + right * (j * 1.37f), new Vector3(.44f, .3f, .77f));
            }
            m.Oval(3, snout + up * 1.72f, new Vector3(.29f, .62f, .33f));
            m.Oval(4, snout + up * 2.63f + inside * .34f, one * .38f);
            m.Oval(5, snout + up * 2.26f - inside * .63f, one * .24f);
        }

        private static void Turbine(ToyMould m, Vector3 p, int sign, CourseTheme theme, bool transit)
        {
            bool dial = theme == CourseTheme.Clockwork && !transit;
            var hub = p + up * 1.54f;
            m.Ring(1, hub, 1.52f, 0, 1.72f, Face);
            var front = hub + back * .88f;
            m.Ring(dial ? 6 : 0, front, 1.43f, 0, .19f, Face);
            m.Hoop(4, front, 1.44f, .2f, 24);
            int count = dial ? 12 : transit ? 8 : theme == CourseTheme.Sky ? 3 : 5;
            for (int i = 0; i < count; ++i)
            {
                float angle = sign * (360f / count * i + 12);
                var pos = front + Quaternion.Euler(0, 0, angle) * up * (dial ? 1.05f : .75f);
                m.Bolster(dial ? 0 : (i & 1) + 2, pos + back * .16f,
                    dial ? new Vector3(.13f, .35f, .19f) : new Vector3(.38f, 1, .29f),
                    new Vector3(0, 0, angle + (dial ? 0 : 21 * sign)));
            }
            if (dial)
            {
                m.Spar(7, front + back * .23f, front + back * .23f + up * .69f, .17f);
                m.Spar(0, front + back * .23f, front + back * .23f - right * .54f, .17f);
            }
            m.Oval(dial ? 7 : 6, front + back * .3f, one * (dial ? .22f : .46f));
        }
    }
}
