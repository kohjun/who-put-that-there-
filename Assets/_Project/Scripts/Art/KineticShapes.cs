using UnityEngine;

namespace WhoPutThatThere
{
    // 한 기계에서 같은 자세로 움직이는 부품을 한 메시로 합친다. +Z가 앞, 상판 중앙이 원점이다.
    internal static class KineticShapes
    {
        private const int Ink = 0, Steel = 1, Cobalt = 2, Glass = 3, Mint = 4, Pine = 5, Milk = 6,
            Brass = 7, Gold = 8, Orange = 9, Red = 10, Ruby = 11, Beam = 12, White = 13, Violet = 14, Lilac = 15;
        internal static readonly uint[] Colors =
        {
            0x182343, 0x415575, 0x1F68C6, 0x7DE3FF, 0x46E5CE, 0x087F8F, 0xFFF3D1, 0xAC5531,
            0xFFBD29, 0xFD7D27, 0xF13840, 0xAB203F, 0xFFF888, 0xF9FFFF, 0x514B97, 0xAFA0FF
        };
        // 광원 오브젝트를 늘리지 않고 전조등·유리창·표식에만 은은한 빛을 남긴다.
        internal static float Glow(int paint) => paint == Beam ? .87f :
            paint == Glass || paint == Mint ? .26f : paint == Red ? .12f : 0;

        private static readonly Vector3 Face = new Vector3(90, 0, 0);
        private static readonly Vector3 Side = new Vector3(0, 0, 90);

        // 가로로 감긴 태엽 열쇠 문양. 두 고리는 상판에 인쇄하고 구멍으로 도장 색을 드러낸다.
        private static void Key(ToyMould m, int color, float y, float scale)
        {
            Vector3 p = Vector3.up * y;
            for (int s = -1; s <= 1; s += 2)
                m.Ring(color, p + new Vector3(.49f * s, 0, .47f) * scale,
                    .54f * scale, .28f * scale, .012f, sides: 24);
            m.Box(color, p + Vector3.back * (.34f * scale), new Vector3(.31f * scale, .012f, 1.46f * scale));
            m.Box(color, p + new Vector3(.25f * scale, .001f, -.92f * scale),
                new Vector3(.52f * scale, .012f, .26f * scale));
        }

        private static void Teeth(ToyMould m, int color, int count, float radius, float y, Vector3 size)
        {
            for (int i = 0; i < count; i++)
            {
                var angles = new Vector3(0, i * 360f / count, 0);
                m.Box(color, Quaternion.Euler(angles) * new Vector3(0, y, radius), size, angles);
            }
        }

        internal static void Bridge(ToyMould m)
        {
            // 원판 반경 6, 폭 6짜리 양 날개 끝은 ±15. 수평으로 놓인 커다란 시곗바늘을 형상화했다.
            m.Ring(Ink, Vector3.down * .69f, 6, 0, 1.33f, sides: 64);
            m.Ring(Brass, Vector3.down * .62f, 6.01f, 5.9f, .74f, sides: 64);
            m.Ring(Gold, Vector3.down * .08f, 6.01f, 5.64f, .16f, sides: 64);
            m.Ring(Pine, Vector3.down * .07f, 5.5f, 0, .14f, sides: 64);
            m.Ring(Mint, Vector3.up * .002f, 5, 4.92f, .012f, sides: 56);
            for (int i = 0; i < 40; i++)
            {
                var r = Quaternion.Euler(0, 9 * i, 0);
                m.Box(i % 5 == 0 ? Gold : Milk, r * new Vector3(0, .006f, 5.24f),
                    new Vector3(i % 5 == 0 ? .23f : .087f, .012f, i % 5 == 0 ? .46f : .24f), r.eulerAngles);
                if (i % 4 == 0)
                    m.Ring(Milk, r * new Vector3(0, .006f, 4.4f), .107f, 0, .014f, sides: 6);
            }
            Teeth(m, Gold, 12, 3.38f, .006f, new Vector3(.81f, .015f, .87f));
            m.Ring(Gold, Vector3.up * .01f, 3.35f, 2.83f, .018f, sides: 48);
            m.Ring(Ink, Vector3.up * .006f, 2.71f, 0, .016f, sides: 48);
            m.Ring(Gold, Vector3.up * .018f, 2.56f, 2.48f, .012f, sides: 48);
            Key(m, Milk, .022f, 1.69f);

            for (int s = -1; s <= 1; s += 2)
            {
                m.Box(Ink, new Vector3(0, -.52f, s * 10), new Vector3(6, .978f, 10));
                m.Box(Gold, new Vector3(0, -.1f, s * 10.45f), new Vector3(5.98f, .192f, 9.05f));
                m.Box(Milk, new Vector3(0, -.05f, s * 10.55f), new Vector3(5, .1f, 8.78f));
                m.Box(Orange, new Vector3(0, -.6f, s * 14.73f), new Vector3(6.04f, .62f, .56f), rounded: true);
                for (int x = -1; x <= 1; x += 2)
                {
                    // 3개의 경간에 걸친 하부 트러스와 발판 옆으로 보이는 구동핀.
                    var start = new Vector3(x * 2.54f, -3.15f, s * 4.6f);
                    var end = new Vector3(x * 2.54f, -.88f, s * 14.5f);
                    m.Spar(Brass, start, end, .46f);
                    for (int i = 0; i < 3; ++i)
                    {
                        var upper = new Vector3(x * 2.54f, -.67f, s * (6.25f + 3.3f * i));
                        m.Spar(Gold, upper, Vector3.Lerp(start, end, i / 3f), .25f);
                        m.Spar(Gold, upper, Vector3.Lerp(start, end, (i + 1) / 3f), .25f);
                        m.Ring(Mint, upper + Vector3.right * (.45f * x), .23f, 0, .1f, Side, 12);
                    }

                    m.Box(Pine, new Vector3(x * 2.19f, .006f, s * 10.56f), new Vector3(.12f, .013f, 8.56f));
                    for (int i = 0; i < 3; i++)
                    {
                        var tip = new Vector3(0, .01f, s * (10.8f + i * 1.37f));
                        m.Stripe(i == 2 ? Orange : Pine, tip, tip + new Vector3(x * 1.43f, 0, -s * .79f), .44f, .018f);
                    }
                }
            }

            // 하단 지지축과 동심 원통. 기어 위아래를 비워 맞물린 톱니의 회전이 드러나게 한다.
            m.Ring(Steel, Vector3.down * 9.18f, 1.85f, 0, 16.64f, sides: 32);
            for (int i = 0; i < 6; ++i)
            {
                var r = Quaternion.Euler(0, i * 60, 0);
                m.Ring(Orange, r * new Vector3(0, -10, 2), .32f, 0, 13.2f);
                m.Ring(Brass, r * new Vector3(0, -11.9f, 2), .42f, 0, 4.2f);
            }
            m.Ring(Ink, Vector3.down * 2.15f, 4.83f, 0, 1.55f, sides: 40);
            m.Ring(Orange, Vector3.down * 2.27f, 4.86f, 4.72f, .42f, sides: 40);
            for (int i = 0; i < 3; i++)
            {
                float y = -6.3f - i * 5;
                m.Ring(Ink, Vector3.up * y, 2.74f, 0, 1.38f);
                m.Ring(i == 1 ? Gold : Mint, Vector3.up * y, 2.78f, 2.67f, .37f);
            }
            m.Ring(Brass, Vector3.down * 17, 3, 0, .98f);
        }

        // 양쪽 날개에 붙은 같은 금형을 한 번에 그린다. 중심선에서 자라는 민트 띠가
        // 90도 정렬을 알리지만 상판 가장자리나 탑승 판정은 늘어나지 않는다.
        internal static void BridgeMarks(ToyMould m)
        {
            DockBar(m, 14.53f, 4.73f);
            DockBar(m, -14.53f, 4.73f);
        }

        internal static void CoachMark(ToyMould m) => DockBar(m, 0, 5.24f);

        private static void DockBar(ToyMould m, float end, float width)
        {
            m.Box(Ink, new Vector3(0, .014f, end), new Vector3(width, .026f, .56f));
            m.Box(Mint, new Vector3(0, .028f, end), new Vector3(width - .21f, .018f, .35f));
        }

        internal static void Flywheel(ToyMould m)
        {
            m.Ring(Brass, Vector3.down * 4.18f, 5.54f, 4.41f, 1.88f, sides: 48);
            m.Ring(Gold, Vector3.down * 4.18f, 5.63f, 4.6f, 1.48f, sides: 48);
            Teeth(m, Orange, 24, 5.86f, -4.18f, new Vector3(.81f, 1.47f, .96f));
            for (int i = 0; i < 8; ++i)
            {
                var r = Quaternion.Euler(0, i * 45, 0);
                m.Box(Gold, r * new Vector3(0, -4.18f, 3.22f), new Vector3(.86f, .83f, 2.88f), r.eulerAngles);
                m.Ring(Ink, r * new Vector3(0, -4.25f, 4.94f), .26f, 0, 2, sides: 6);
            }
        }

        internal const float WheelRadius = 1.5f, AxleY = -5.5f, AxleSpacing = 3.62f, PinRadius = .87f;
        internal const float StackX = 3.55f, StackZ = 5.74f;
        private const float Gauge = 2.85f, PinX = 3.48f;

        internal static void Engine(ToyMould m)
        {
            // 객실과 증기보일러 위에 엽서처럼 길쭉한 지붕을 얹는다. 굴뚝은 모서리의 함몰된 환기구다.
            m.Box(Ruby, new Vector3(0, -.43f, 0), new Vector3(7.93f, .82f, 17.93f), rounded: true);
            m.Box(Gold, new Vector3(0, -.23f, 0), new Vector3(7.98f, .24f, 17.98f));
            m.Box(Red, new Vector3(0, -.088f, 0), new Vector3(8, .166f, 18));
            m.Box(Milk, new Vector3(0, -.038f, 0), new Vector3(6.03f, .076f, 17.48f), rounded: true);
            m.Box(Cobalt, new Vector3(0, -.012f, 0), new Vector3(5.5f, .034f, 17.12f));
            for (int i = -1; i <= 1; i += 2)
            {
                m.Box(Glass, new Vector3(i * 2.43f, .01f, 0), new Vector3(.11f, .012f, 16.94f));
                for (int j = 0; j < 8; j++)
                {
                    float z = -7.55f + j * 2.04f;
                    m.Box(Ruby, new Vector3(i * 3.47f, -.004f, z), new Vector3(.72f, .016f, .14f));
                    if (j != 6 && j != 7)
                        m.Ring(Gold, new Vector3(i * 3.47f, -.004f, z + .83f), .117f, 0, .028f, sides: 8);
                }
                for (int j = 0; j < 3; j++)
                {
                    float z = i * (4.34f + j * 1.36f);
                    m.Stripe(j == 2 ? Gold : Milk, new Vector3(-1.52f, .012f, z),
                        new Vector3(0, .012f, z + .84f), .39f, .012f);
                    m.Stripe(j == 2 ? Gold : Milk, new Vector3(1.52f, .012f, z),
                        new Vector3(0, .012f, z + .84f), .39f, .012f);
                }
            }
            m.Ring(Gold, Vector3.up * .012f, 2.07f, 1.88f, .013f, sides: 36);
            m.Ring(Ink, Vector3.up * .012f, 1.82f, 0, .014f, sides: 36);
            Key(m, Milk, .028f, 1.32f);

            // 객실 뒤쪽의 큰 창과 양쪽의 차창. 차축 간격보다 짧은 보일러 죔쇠로 주행 속도를 읽게 한다.
            m.Box(Ink, new Vector3(0, -4.02f, 0), new Vector3(6.88f, .71f, 17.15f), rounded: true);
            m.Box(Red, new Vector3(0, -2.07f, -5.61f), new Vector3(6.72f, 3.48f, 6.25f), rounded: true);
            m.Ring(Cobalt, new Vector3(0, -2.49f, 2.55f), 2.01f, 0, 10.9f, Face, 32);
            for (int i = 0; i < 5; i++)
                m.Ring(i == 4 ? Gold : Ink, new Vector3(0, -2.49f, -1.64f + 2.26f * i),
                    2.055f, 1.93f, .19f, Face, 32);
            m.Box(Gold, new Vector3(0, -2.34f, -8.7f), new Vector3(5.94f, 2.25f, .24f), rounded: true);
            for (int s = -1; s <= 1; s += 2)
            {
                m.Box(Ink, new Vector3(1.4f * s, -2.25f, -8.84f), new Vector3(2.61f, 1.69f, .15f), rounded: true);
                m.Box(Glass, new Vector3(1.4f * s, -2.25f, -8.94f), new Vector3(2.24f, 1.39f, .09f), rounded: true);
                m.Box(White, new Vector3(1.4f * s, -2.25f, -8.992f), new Vector3(.17f, 1.4f, .01f),
                    new Vector3(0, 0, 28));
                for (int j = 0; j < 3; j++)
                {
                    float z = -7.37f + 1.79f * j;
                    m.Box(Milk, new Vector3(3.37f * s, -2, z), new Vector3(.19f, 2.06f, 1.59f), rounded: true);
                    m.Box(Ink, new Vector3(3.48f * s, -2, z), new Vector3(.09f, 1.83f, 1.33f), rounded: true);
                    m.Box(Glass, new Vector3(3.55f * s, -2, z), new Vector3(.08f, 1.68f, 1.14f), rounded: true);
                    m.Box(White, new Vector3(3.6f * s, -2, z), new Vector3(.026f, 1.63f, .16f),
                        new Vector3(-28, 0, 0));
                }
                m.Box(Gold, new Vector3(s * 3.36f, -3.35f, -5.58f), new Vector3(.18f, .22f, 5.68f));
                // 노출된 밸브와 배관에서 양쪽 연통으로 증기를 올린다.
                m.Ring(Brass, new Vector3(s * 2.56f, -3.16f, 2.21f), .31f, 0, 9.43f, Face, 12);
                m.Ring(Gold, new Vector3(s * 2.51f, -1.38f, 2.62f), .16f, 0, 9.89f, Face, 12);
                for (int j = 0; j < 4; j++)
                {
                    float z = -1.47f + j * 2.61f;
                    m.Ring(Orange, new Vector3(s * 2.56f, -3.16f, z), .44f, .28f, .24f, Face, 12);
                    m.Box(Ruby, new Vector3(s * 2.54f, -1.93f, z), new Vector3(.29f, 2.43f, .3f));
                }
                m.Spar(Gold, new Vector3(s * 2.58f, -3.17f, StackZ), new Vector3(s * StackX, -2.56f, StackZ), .45f);
                m.Ring(Ink, new Vector3(s * StackX, -1.6f, StackZ), .34f, 0, 2.46f);
                m.Ring(Gold, new Vector3(s * StackX, -1.21f, StackZ), .42f, .33f, .46f);
                m.Ring(Brass, new Vector3(s * StackX, -.03f, StackZ), .447f, 0, .09f);
                m.Ring(Ink, new Vector3(s * StackX, .014f, StackZ), .35f, 0, .014f);

                // 범퍼, 후미등과 앞쪽 보조 전조등.
                for (int end = -1; end <= 1; end += 2)
                {
                    var bumper = new Vector3(s * 2.55f, -4.17f, 8.54f * end);
                    m.Ring(Ruby, bumper, .55f, 0, .75f, Face);
                    m.Ring(end > 0 ? Beam : Red, bumper + Vector3.forward * (.38f * end), .37f, 0, .09f, Face);
                }
            }

            // 정면의 동심원 전조등과 방사형 리벳, 뾰족한 파일럿 그릴.
            m.Ring(Ink, new Vector3(0, -2.49f, 8), 2.06f, 0, .43f, Face, 36);
            m.Ring(Gold, new Vector3(0, -2.49f, 8.22f), 1.93f, 1.73f, .14f, Face, 36);
            for (int i = 0; i < 12; i++)
            {
                var point = new Vector3(0, -2.49f, 8.24f) + Quaternion.Euler(0, 0, i * 30) * (Vector3.up * 1.48f);
                m.Ring(Milk, point, .095f, 0, .08f, Face, 8);
            }
            m.Ring(Brass, new Vector3(0, -2.49f, 8.41f), 1.27f, 0, .42f, Face);
            m.Ring(Gold, new Vector3(0, -2.49f, 8.65f), 1.14f, 0, .17f, Face);
            m.Oval(Beam, new Vector3(0, -2.49f, 8.72f), new Vector3(.97f, .97f, .24f), 20, 10);
            m.Oval(White, new Vector3(-.27f, -2.25f, 8.89f), new Vector3(.44f, .42f, .1f));
            m.Box(Red, new Vector3(0, -4.64f, 7.78f), new Vector3(6.93f, .61f, 1.07f), rounded: true);
            for (int i = -6; i <= 6; ++i)
            {
                var top = new Vector3(i * .5f, -4.76f, 7.47f);
                m.Spar(i % 2 == 0 ? Red : Gold, top, new Vector3(i * .54f, -6.6f, 8.84f - Mathf.Abs(i) * .16f), .32f);
            }
            for (int i = -1; i <= 1; i += 2)
                m.Spar(Ruby, new Vector3(3.36f * i, -6.58f, 7.86f), new Vector3(0, -6.58f, 8.81f), .36f);
        }

        internal static void Wheelset(ToyMould m)
        {
            m.Ring(Steel, Vector3.zero, .29f, 0, Gauge * 2, Side, 12);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 at = Vector3.right * (Gauge * s);
                m.Ring(Ink, at, WheelRadius, 1.24f, .79f, Side, 28);
                m.Ring(Red, at, 1.32f, 1.04f, .88f, Side, 28);
                m.Ring(Milk, at + Vector3.right * (.446f * s), 1.28f, 1.18f, .041f, Side, 28);
                for (int j = 0; j < 5; ++j)
                    m.Box(Red, at, new Vector3(.6f, .19f, 2.36f), new Vector3(j * 36, 0, 0));
                m.Ring(Brass, at, .49f, 0, .87f, Side, 12);
                m.Ring(Gold, at + Vector3.right * (.49f * s), .34f, 0, .12f, Side, 8);
                m.Ring(Orange, at + new Vector3(.46f * s, PinRadius, 0), .22f, 0, .52f, Side, 12);
            }
        }

        internal static void Crank(ToyMould m)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                m.Box(Gold, Vector3.right * (s * PinX), new Vector3(.29f, .35f, AxleSpacing * 3), rounded: true);
                for (int i = 0; i < 4; ++i)
                {
                    var at = new Vector3(s * PinX, 0, (i - 1.5f) * AxleSpacing);
                    m.Ring(Brass, at, .34f, 0, .38f, Side, 12);
                    m.Ring(Milk, at, .22f, 0, .51f, Side, 6);
                }
            }
        }

        internal static void Steam(ToyMould m)
        {
            m.Oval(White, Vector3.zero, new Vector3(.81f, .87f, .87f));
            m.Oval(White, new Vector3(.25f, -.25f, -.72f), Vector3.one * .54f);
            m.Oval(White, new Vector3(-.53f, -.25f, .45f), Vector3.one * .63f);
        }

        internal static void Dust(ToyMould m)
        {
            m.Oval(Milk, Vector3.zero, new Vector3(.93f, .79f, .64f));
            m.Oval(White, new Vector3(-.89f, -.06f, -.06f), new Vector3(.74f, .51f, .61f));
            m.Oval(Milk, new Vector3(.82f, -.16f, .08f), new Vector3(.81f, .52f, .69f));
            m.Oval(White, new Vector3(.47f, .32f, .22f), new Vector3(.48f, .53f, .36f));
        }

        internal static void Shard(ToyMould m)
        {
            // 외벽 도장, 창유리와 황동 테두리가 함께 튄다. 컬러와 재질은 모체와 공유한다.
            m.Box(Violet, Vector3.zero, new Vector3(.68f, .28f, .53f), rounded: true);
            m.Box(Glass, new Vector3(0, .15f, 0), new Vector3(.59f, .1f, .45f));
            m.Box(Gold, new Vector3(.42f, -.21f, .51f), new Vector3(.11f, .12f, .42f), new Vector3(17, 21, 49));
            m.Box(Lilac, new Vector3(-.4f, .28f, -.46f), new Vector3(.2f, .18f, .22f), new Vector3(4, 64, 13));
        }

        internal static void Skyscraper(ToyMould m)
        {
            // 아르데코 양식의 네 귀퉁이와 내부 철골은 남고 유리 베이만 층째로 떨어져 나간다.
            m.Box(Ink, Vector3.down * 6, new Vector3(7.49f, 9.98f, 7.49f));
            m.Box(Violet, Vector3.down * 11.1f, new Vector3(9.8f, .89f, 9.8f), rounded: true);
            m.Box(Brass, Vector3.down * 11.52f, new Vector3(9.32f, .21f, 9.32f));
            m.Box(Ink, Vector3.down * 12, new Vector3(8.98f, 1, 8.98f));
            for (int i = 0; i < 4; ++i)
            {
                var r = Quaternion.Euler(0, i * 90, 0);
                for (int j = 0; j < 3; j++)
                {
                    float y = -11.09f + (9.98f - .49f * j) * .5f;
                    float x = 4.05f + j * .22f;
                    m.Box(j == 0 ? Violet : j == 1 ? Gold : Ink, r * new Vector3(x, y, x),
                        new Vector3(.66f, 9.98f - .49f * j, .66f));
                }
                for (int j = 0; j < 3; ++j)
                {
                    var a = r * new Vector3(3.7f, -10.74f + j * 3.17f, 3.81f);
                    var b = r * new Vector3(-3.7f, -10.74f + j * 3.17f, 3.81f);
                    m.Spar(Brass, a, b + Vector3.up * 3.16f, .24f);
                    m.Spar(Brass, b, a + Vector3.up * 3.16f, .24f);
                }
                m.Box(Mint, r * new Vector3(0, -10.62f, 4.39f), new Vector3(7.83f, .17f, .4f), r.eulerAngles);
            }
        }

        internal static void Windows(ToyMould m)
        {
            m.Box(Violet, Vector3.zero, new Vector3(3.9f, 9.47f, .51f));
            m.Box(Ink, Vector3.forward * .29f, new Vector3(3.69f, 9.23f, .12f));
            for (int row = 0; row < 5; ++row)
            {
                float y = 3.6f - 1.8f * row;
                for (int col = 0; col < 3; ++col)
                {
                    int paint = (row * 3 + col * 5) % 7;
                    m.Box(paint < 2 ? Steel : paint < 4 ? Glass : paint == 4 ? Lilac : Beam,
                        new Vector3((col - 1) * 1.17f, y, .39f), new Vector3(.83f, 1.24f, .12f));
                }
                m.Box(Violet, new Vector3(0, y - .75f, .38f), new Vector3(3.69f, .16f, .42f));
            }
            m.Box(Gold, new Vector3(0, 4.54f, .37f), new Vector3(.17f, .3f, .26f));
        }

        internal static void Quarter(ToyMould m)
        {
            // 4개의 독립된 옥상 조각이 맞물린다. 접합선을 따라 경고 균열이 나타난다.
            m.Box(Ink, Vector3.down * .6f, new Vector3(5, 1.17f, 5));
            m.Box(Violet, Vector3.down * .18f, new Vector3(4.96f, .346f, 4.96f));
            m.Box(Lilac, new Vector3(-.26f, -.12f, -.26f), new Vector3(4.29f, .24f, 4.29f));
            for (int i = 0; i < 2; i++)
            {
                bool alongX = i == 0;
                var side = alongX ? Vector3.forward : Vector3.right;
                var span = alongX ? Vector3.right : Vector3.forward;
                Vector3 yaw = Vector3.up * (i * 90);
                m.Box(Mint, side * 2.43f - Vector3.up * .49f, new Vector3(4.98f, .24f, .18f), yaw);
                m.Box(Milk, side * 2.09f + Vector3.up * .003f,
                    new Vector3(3.81f, .017f, .14f), yaw);
                for (int j = 0; j < 3; j++)
                    m.Box(Ink, side * 1.34f + span * (-1.9f + j * .42f) + Vector3.up * .004f,
                        new Vector3(.21f, .015f, .39f), yaw + Vector3.up * 28);
            }
            m.Ring(Gold, new Vector3(2.04f, .001f, 2.04f), .29f, 0, .031f, sides: 8);
            m.Stripe(Pine, new Vector3(1.48f, .006f, 1.01f), new Vector3(.53f, .006f, .06f), .31f, .016f);
            m.Stripe(Pine, new Vector3(1.01f, .006f, 1.48f), new Vector3(.06f, .006f, .53f), .31f, .016f);
        }

        internal static void CountdownDial(ToyMould m)
        {
            m.Ring(Ink, Vector3.up * .01f, 2.32f, 0, .014f, sides: 36);
            m.Ring(Milk, Vector3.up * .018f, 2.28f, 2.14f, .014f, sides: 36);
            for (int i = 0; i < 24; i++)
            {
                var r = Quaternion.Euler(0, i * 15, 0);
                m.Box(i >= 19 ? Red : i >= 15 ? Gold : Mint, r * new Vector3(0, .023f, 1.81f),
                    new Vector3(.29f, .012f, .39f), r.eulerAngles);
            }
        }

        internal static void DialHand(ToyMould m)
        {
            m.Box(Milk, new Vector3(0, .034f, .65f), new Vector3(.25f, .012f, 1.67f));
            m.Ring(Gold, Vector3.up * .038f, .38f, 0, .017f, sides: 8);
        }

        internal static void Fracture(ToyMould m)
        {
            m.Ring(Red, Vector3.up * .022f, 2.32f, 0, .014f, sides: 36);
            m.Ring(Gold, Vector3.up * .033f, 2.19f, 2.05f, .014f, sides: 36);
            m.Box(White, new Vector3(0, .035f, .49f), new Vector3(.65f, .011f, 1.83f));
            m.Ring(White, new Vector3(0, .035f, -.99f), .39f, 0, .012f, sides: 10);
            for (int i = 0; i < 4; ++i)
            {
                var r = Quaternion.Euler(0, i * 90, 0);
                var a = r * new Vector3(0, .018f, 2.14f);
                var b = r * new Vector3(.54f, .018f, 3.16f);
                var c = r * new Vector3(-.15f, .018f, 3.52f);
                var d = r * new Vector3(.26f, .018f, 4.8f);
                m.Stripe(Ink, a, b, .24f, .017f);
                m.Stripe(Ink, b, c, .21f, .017f);
                m.Stripe(Ink, c, d, .14f, .017f);
                m.Stripe(Ink, b, r * new Vector3(1.36f, .018f, 3.71f), .11f, .017f);
                m.Box(Red, r * new Vector3(0, .022f, 4.6f), new Vector3(8.47f, .019f, .44f), r.eulerAngles);
            }
        }
    }
}
