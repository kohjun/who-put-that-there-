using UnityEngine;
using static UnityEngine.Vector3;

namespace WhoPutThatThere
{
    // 설치 코인 장치와 구분되는 작은 장난감 표식. 모든 색과 무늬를 각 가동부의 한 메시로 만든다.
    internal static class MapTrapShapes
    {
        private const int Ink = 0, Pearl = 1, Coral = 2, Gold = 3, Mint = 4, Grape = 5, Ice = 6, Mango = 7;
        private static readonly Vector3 Front = new(90, 0, 0);

        internal static Texture2D Palette()
        {
            var sheet = new Texture2D(8, 1, TextureFormat.RGBA32, false)
            {
                name = "TrapInks", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, anisoLevel = 0
            };
            sheet.SetPixels32(new[]
            {
                new Color32(29, 31, 78, 255), new Color32(255, 255, 245, 255),
                new Color32(255, 47, 82, 255), new Color32(255, 219, 48, 255),
                new Color32(25, 232, 189, 255), new Color32(137, 63, 226, 255),
                new Color32(98, 207, 255, 255), new Color32(255, 116, 18, 255)
            });
            sheet.Apply(false, true);
            return sheet;
        }

        // 외곽 반경은 1로 제작하고 각 판정 반경에 맞게 인스턴스에서 조절한다.
        internal static Mesh Border(MapTrapModel.Lamp state)
        {
            var m = new ToyMould();
            bool hot = state == MapTrapModel.Lamp.Active;
            bool idle = state == MapTrapModel.Lamp.Rest;
            if (!idle)
            {
                m.Ring(Ink, Vector3.zero, 1, .869f, .038f, sides: 36);
                m.Ring(hot ? Coral : Mango, up * .021f, .988f, .887f, .024f, sides: 36);
            }
            for (int i = 0; i < 12; i++)
            {
                var r = Quaternion.Euler(0, i * 30, 0);
                if (idle)
                {
                    m.Box(Mint, r * forward * .957f, new Vector3(.25f, .04f, .061f), r.eulerAngles);
                }
                else if (hot)
                {
                    for (int side = -1; side <= 1; side += 2)
                        m.Spar(Pearl, r * new Vector3(.085f * side, .045f, .93f),
                            r * new Vector3(0, .045f, .826f), .043f);
                }
                else if (i % 2 == 0)
                {
                    // 경고등 여섯 곳에 느낌표가 선다.
                    m.Box(Gold, r * new Vector3(0, .067f, .93f), new Vector3(.07f, .07f, .08f), r.eulerAngles);
                    m.Box(Gold, r * new Vector3(0, .224f, .93f), new Vector3(.082f, .164f, .086f), r.eulerAngles);
                }
            }
            return m.Finish("Trap" + state);
        }

        internal static Mesh Head(TileKind kind)
        {
            var m = new ToyMould();
            switch (kind)
            {
                case TileKind.Taffy: Candy(m); break;
                case TileKind.ClockLock: Clock(m); break;
                case TileKind.Bubble: Bubbles(m); break;
                case TileKind.Neon: Lightning(m); break;
                case TileKind.Jet: Turbine(m); break;
                case TileKind.Magnet: Horseshoe(m); break;
                case TileKind.Downdraft: Down(m); break;
                case TileKind.Geyser: Lava(m); break;
                case TileKind.Popcorn: Corn(m); break;
                case TileKind.Vortex: Pinwheel(m); break;
                case TileKind.Switch: Points(m); break;
                case TileKind.Wreck: Ball(m); break;
                default: throw new System.ArgumentOutOfRangeException(nameof(kind));
            }
            return m.Finish("Trap" + kind);
        }

        private static void Candy(ToyMould m)
        {
            m.Oval(Pearl, zero, new Vector3(.42f, .29f, .29f), 16, 8);
            for (int i = -1; i <= 1; i++)
            {
                float r = i == 0 ? .3f : .26f;
                m.Ring(Coral, right * (i * .216f), r, 0, .095f, new Vector3(0, 0, 72), 14);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                m.Box(Coral, right * (.49f * side), new Vector3(.22f, .25f, .22f), new Vector3(45, 0, 0));
                m.Box(Gold, right * (.61f * side), new Vector3(.13f, .41f, .35f), new Vector3(45, 0, 0));
            }
        }

        private static void Clock(ToyMould m)
        {
            m.Ring(Ink, zero, .459f, 0, .17f, Front);
            m.Ring(Gold, back * .083f, .443f, .361f, .121f, Front);
            m.Ring(Pearl, back * .091f, .37f, 0, .026f, Front);
            for (int i = 0; i < 12; i++)
            {
                var r = Quaternion.Euler(0, 0, i * 30);
                m.Box(Ink, r * new Vector3(0, .316f, -.117f), new Vector3(.03f, .072f, .028f), r.eulerAngles);
            }
            m.Box(Coral, new Vector3(0, .105f, -.143f), new Vector3(.054f, .255f, .038f));
            m.Box(Ink, new Vector3(.082f, 0, -.132f), new Vector3(.212f, .058f, .036f));
            m.Oval(Gold, back * .155f, one * .067f);
        }

        private static void Bubbles(ToyMould m)
        {
            // 속이 빈 비눗방울 고리와 작은 거품은 위에서 봐도 겹치지 않게 배치한다.
            m.Ring(Mint, zero, .405f, .324f, .08f, new Vector3(-64, 0, 0), 24);
            m.Ring(Ice, back * .025f, .356f, .314f, .064f, new Vector3(-64, 0, 0), 24);
            foreach (var p in new[] { new Vector3(-.31f, .33f, .1f), new Vector3(.27f, .17f, -.25f),
                new Vector3(.05f, -.13f, .35f) })
            {
                m.Oval(Ice, p, one * .158f);
                m.Oval(Pearl, p + new Vector3(-.06f, .076f, -.114f), one * .044f);
            }
            m.Box(Pearl, new Vector3(-.23f, .21f, .03f), new Vector3(.16f, .048f, .08f), new Vector3(0, 0, 38));
        }

        private static void Lightning(ToyMould m)
        {
            for (int i = 0; i < 2; i++)
            {
                int paint = i == 0 ? Grape : Gold;
                float size = i == 0 ? .19f : .114f;
                var o = back * (i * .07f);
                m.Spar(paint, o + new Vector3(.18f, .43f, 0), o + left * .21f, size);
                m.Spar(paint, o + left * .23f, o + right * .23f, size);
                m.Spar(paint, o + right * .21f, o + new Vector3(-.18f, -.39f, 0), size);
            }
            for (int side = -1; side <= 1; side += 2)
                m.Box(Mint, right * (.445f * side), one * .12f, new Vector3(45, 45, 0));
        }

        private static void Turbine(ToyMould m)
        {
            m.Ring(Ink, zero, .424f, .33f, .43f, Front);
            m.Ring(Ice, back * .21f, .45f, .343f, .087f, Front);
            m.Ring(Mango, forward * .24f, .392f, .3f, .07f, Front);
            m.Oval(Gold, back * .136f, one * .123f);
            for (int i = 0; i < 6; i++)
            {
                var r = Quaternion.Euler(0, 0, 60 * i);
                m.Box(Pearl, r * new Vector3(0, .2f, -.125f), new Vector3(.089f, .245f, .09f), r.eulerAngles);
                m.Box(Mint, r * new Vector3(0, .242f, .451f), new Vector3(.04f, .04f, .33f));
            }
        }

        private static void Horseshoe(ToyMould m)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                int color = side == 1 ? Ice : Coral;
                m.Box(color, new Vector3(.318f * side, .054f, 0), new Vector3(.215f, .46f, .229f));
                m.Box(Pearl, new Vector3(.318f * side, .326f, 0), new Vector3(.22f, .158f, .235f));
                var p = right * (.318f * side) + down * .166f;
                for (int i = 1; i <= 6; ++i)
                {
                    var q = Quaternion.Euler(0, 0, -i * 15 * side) * right * (.318f * side) + down * .166f;
                    m.Spar(color, p, q, .215f);
                    p = q;
                }
                m.Box(Gold, right * (.115f * side) + up * .36f, one * .104f, new Vector3(0, 0, 45));
            }
        }

        private static void Down(ToyMould m)
        {
            for (int i = 0; i < 3; i++)
            for (int j = 0; j < 4; j++)
            {
                var r = Quaternion.Euler(0, j * 90, 0);
                var o = r * new Vector3(0, i * .32f - .33f, .31f);
                for (int side = -1; side <= 1; side += 2)
                    m.Spar(i == 1 ? Pearl : Mint, o, o + r * new Vector3(side * .218f, .176f, 0), .077f);
            }
        }

        private static void Lava(ToyMould m)
        {
            m.Oval(Coral, down * .08f, new Vector3(.29f, .31f, .29f));
            m.Oval(Mango, up * .024f, new Vector3(.217f, .388f, .217f));
            m.Oval(Gold, back * .166f + up * .061f, new Vector3(.13f, .21f, .12f));
            for (int i = 0; i < 5; i++)
            {
                var r = Quaternion.Euler(0, i * 72, 0);
                m.Oval(i % 2 == 0 ? Mango : Gold, r * new Vector3(0, .179f * (i % 3) - .138f, .422f), one * .094f);
            }
        }

        private static void Corn(ToyMould m)
        {
            m.Ring(Coral, down * .118f, .295f, 0, .48f, sides: 12);
            for (int i = 0; i < 6; ++i)
            {
                var r = Quaternion.Euler(0, i * 60 + 15, 0);
                m.Box(Pearl, r * new Vector3(0, -.118f, .288f), new Vector3(.14f, .46f, .021f), r.eulerAngles);
                m.Oval(i % 2 == 0 ? Gold : Pearl, r * new Vector3(0, .165f, .193f), one * .151f);
            }
            m.Ring(Gold, up * .114f, .322f, .277f, .068f);
            m.Oval(Pearl, up * .29f, one * .164f);
            m.Oval(Gold, up * .382f + left * .125f, one * .123f);
        }

        private static void Pinwheel(ToyMould m)
        {
            for (int arm = 0; arm < 3; ++arm)
            {
                Vector3 Spoke(int i) => Quaternion.Euler(0, arm * 120 + i * 19, 0) *
                    new Vector3(0, i * .045f - .23f, .09f + i * .046f);
                for (int i = 0; i < 10; ++i)
                    m.Spar(arm == 0 ? Gold : arm == 1 ? Mint : Grape, Spoke(i), Spoke(i + 1), .109f);
                m.Oval(Pearl, Spoke(10), one * .095f);
            }
        }

        private static void Points(ToyMould m)
        {
            m.Box(Gold, zero, new Vector3(.63f, .61f, .149f), new Vector3(0, 0, 45), true);
            m.Box(Ink, back * .091f, new Vector3(.486f, .486f, .061f), new Vector3(0, 0, 45));
            m.Box(Pearl, back * .129f, new Vector3(.064f, .42f, .028f));
            m.Spar(Pearl, new Vector3(0, -.07f, -.126f), new Vector3(.196f, .14f, -.126f), .067f);
            m.Oval(Coral, up * .363f, one * .095f);
        }

        private static void Ball(ToyMould m)
        {
            m.Oval(Ink, zero, one * .356f, 14, 8);
            m.Ring(Gold, zero, .362f, .315f, .103f, sides: 16);
            for (int i = 0; i < 3; ++i)
                m.Ring(i == 0 ? Mango : Pearl, up * (.43f + i * .136f), .114f, .068f,
                    .047f, new Vector3(90, i % 2 * 90, 0), 10);
            for (int side = -1; side <= 1; side += 2)
                m.Box(Coral, new Vector3(.126f * side, .135f, -.305f),
                    new Vector3(.159f, .056f, .061f), new Vector3(0, 0, side * 24));
        }
    }
}
