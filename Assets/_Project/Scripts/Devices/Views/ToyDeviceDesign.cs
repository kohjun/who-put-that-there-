using UnityEngine;

namespace WhoPutThatThere
{
    // 원본 금형 크기 기준. 설치 크기는 Body에 한 번만 적용하고 망치·진자 등 독립된 타격축은 따로 둔다.
    internal static class ToyDeviceDesign
    {
        private const int Ink = 0, Milk = 1, Gold = 2, Red = 3, Mint = 4, Sky = 5, Orange = 6, Violet = 7;
        private static readonly Vector3 Front = new Vector3(90, 0, 0);
        private static readonly Vector3 Side = new Vector3(0, 0, 90);

        public static Mesh Cast(DeviceKind kind)
        {
            var m = new ToyMould { ShadeRecesses = true };
            switch (kind)
            {
                case DeviceKind.MovingPlatform:
                    // 바닥 중앙의 이동 표시를 가리지 않게 각 레일에 밝은 띠 세 개만 남긴다.
                    for (int side = -1; side <= 1; side += 2)
                    {
                        m.Box(Ink, new Vector3(side * .73f, .019f, 0), new Vector3(.061f, .009f, .98f));
                        for (int i = -1; i <= 1; i++)
                            m.Box(Milk, new Vector3(side * .73f, .025f, i * .33f), new Vector3(.104f, .019f, .157f), rounded: true, radius: .19f);
                        m.Box(Sky, new Vector3(0, -.14f, side * .87f), new Vector3(1.05f, .21f, .11f), rounded: true);
                        m.Box(Ink, new Vector3(0, -.14f, side * .92f), new Vector3(.78f, .1f, .04f));
                        // 왕복 썰매의 옆면. 방향 화살표는 기존 Travel 축에서만 뒤집힌다.
                        for (int wheel = -1; wheel <= 1; wheel += 2)
                        {
                            var axle = new Vector3(.856f * side, -.15f, wheel * .54f);
                            m.Bezel(Ink, axle, .121f, .055f, .06f, FacingSide(side), 12);
                            m.Bezel(Gold, axle, .056f, 0, .067f, FacingSide(side), 6);
                        }
                    }
                    break;

                case DeviceKind.RotatingHammer:
                    for (int s = -1; s <= 1; s += 2)
                    {
                        m.Ring(Ink, Vector3.right * (.45f * s), .369f, .274f, .064f, Side);
                        m.Bezel(Red, Vector3.right * (.44f * s), .302f, 0, .052f, FacingSide(s));
                        m.Bezel(Milk, Vector3.right * (.491f * s), .151f, .078f, .022f, FacingSide(s));
                        m.Ring(Ink, Vector3.right * (.256f * s), .382f, .35f, .052f, Side);
                    }
                    break;

                case DeviceKind.TeleportPortal:
                    // 포털의 색상 띠는 비워 두고 안쪽에 별도의 흰 가이드 라이트와 황동 다이얼을 조립한다.
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * 45f * Mathf.Deg2Rad;
                        m.Box(i % 2 == 0 ? Gold : Milk,
                            new Vector3(.63f * Mathf.Cos(a), 1.08f + .85f * Mathf.Sin(a), 0),
                            new Vector3(.078f, .247f, .094f), new Vector3(0, 0, i * 45f));
                    }
                    m.Ring(Ink, Vector3.up * 2.06f, .19f, 0, .32f, Front);
                    m.Ring(Gold, Vector3.up * 2.06f, .148f, .074f, .34f, Front);
                    // 타원 고리와 바닥을 잇는 양방향 황동 받침대.
                    for (int s = -1; s <= 1; s += 2)
                    {
                        m.Box(Ink, new Vector3(.48f * s, .16f, 0), new Vector3(.3f, .22f, .49f),
                            new Vector3(0, 0, -17 * s), true);
                        m.Ring(Gold, new Vector3(.48f * s, .164f, 0), .072f, 0, .536f, Front, 8);
                    }
                    break;

                case DeviceKind.FakeFloor:
                    // 멀리는 보통 데크로 보이되 가까이서는 봉합 흔적을 읽을 수 있다.
                    for (int i = -2; i <= 2; i++)
                    {
                        float x = .18f + (Mathf.Abs(i) == 2 ? 0 : i % 2 == 0 ? .05f : -.05f);
                        m.Box(i % 2 == 0 ? Gold : Ink, new Vector3(x, .012f, i * .28f),
                            new Vector3(.29f, .015f, .04f), new Vector3(0, 12 * (i % 2), 0));
                    }
                    for (int s = -1; s <= 1; s += 2)
                    {
                        m.Box(Ink, new Vector3(0, -.21f, s * .865f), new Vector3(.52f, .095f, .05f));
                        for (int pin = -1; pin <= 1; pin += 2)
                            m.Box(Gold, new Vector3(.16f * pin, -.185f, s * .884f), new Vector3(.07f, .15f, .04f));
                    }
                    break;

                case DeviceKind.JumpPad:
                    m.Bezel(Ink, Vector3.up * .05f, .807f, .68f, .031f, sides: 28);
                    Ticks(m, 8, .735f, .08f, .32f, .096f, Milk, Gold);
                    m.Bezel(Milk, Vector3.up * .073f, .632f, .58f, .023f, sides: 28);
                    break;

                case DeviceKind.IceFloor:
                    for (int i = 0; i < 4; i++)
                    {
                        var turn = Quaternion.Euler(0, i * 90, 0);
                        m.Box(Milk, turn * new Vector3(.595f, .065f, .595f),
                            new Vector3(.046f, .016f, .49f), new Vector3(0, 90 * i - 45, 0));
                        m.Box(Milk, turn * new Vector3(.681f, .065f, .681f),
                            new Vector3(.031f, .016f, .19f), new Vector3(0, 90 * i - 45, 0));
                    }
                    m.Bezel(Ink, Vector3.up * .06f, .19f, .115f, .037f, sides: 6);
                    m.Bezel(Sky, Vector3.up * .061f, .115f, 0, .051f, sides: 6);
                    break;

                case DeviceKind.Fan:
                    m.Ring(Mint, new Vector3(0, 1, -.2f), .972f, .91f, .34f, Front, 28);
                    m.Bezel(Gold, new Vector3(0, 1, -.052f), .977f, .882f, .08f, Front, 28);
                    m.Ring(Ink, new Vector3(0, 1, -.03f), .691f, .626f, .035f, Front, 28);
                    for (int i = 0; i < 6; i++)
                        m.Box(Ink, Vector3.up + Quaternion.Euler(0, 0, i * 60) * new Vector3(0, .55f, -.048f),
                            new Vector3(.045f, .715f, .032f), new Vector3(0, 0, i * 60));
                    break;

                case DeviceKind.Conveyor:
                    for (int s = -1; s <= 1; s += 2)
                        m.Ring(Ink, new Vector3(0, .028f, s * 1.576f), .064f, 0, 1.76f, Side, 12);
                    for (int i = -3; i <= 3; i++)
                    {
                        m.Box(Mint, new Vector3(0, .071f, .46f * i), new Vector3(1.47f, .009f, .028f));
                        for (int s = -1; s <= 1; s += 2)
                            m.Box(i % 2 == 0 ? Milk : Ink, new Vector3(.82f * s, .095f, .46f * i),
                                new Vector3(.12f, .014f, .236f), new Vector3(0, 10 * s, 0));
                    }
                    break;

                case DeviceKind.Cannon:
                    m.Ring(Ink, Vector3.forward * .862f, .445f, 0, .02f, Front);
                    m.Bezel(Red, Vector3.forward * .851f, .428f, .281f, .067f, Front, 24);
                    m.Ring(Red, Vector3.forward * .51f, .484f, .433f, .146f, Front);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        m.Ring(Gold, new Vector3(s * .68f, -.14f, -.22f), .225f, 0, .09f, Side, 12);
                        m.Ring(Ink, new Vector3(s * .72f, -.14f, -.22f), .127f, 0, .04f, Side, 6);
                    }
                    break;

                case DeviceKind.Mine:
                    Ticks(m, 8, .494f, .052f, .218f, .092f, Red, Ink);
                    m.Bezel(Ink, Vector3.up * .1f, .432f, .382f, .032f, sides: 24);
                    // 네 모서리에서 버튼을 누르는 검은 클램프.
                    for (int i = 0; i < 4; i++)
                    {
                        var q = Quaternion.Euler(0, 90 * i, 0);
                        m.Box(Ink, q * new Vector3(.41f, .016f, .41f),
                            new Vector3(.18f, .071f, .13f), new Vector3(0, 45 + 90 * i, 0), true);
                        m.Bezel(Gold, q * new Vector3(.41f, .05f, .41f), .049f, 0, .018f, sides: 6);
                    }
                    break;

                case DeviceKind.Turntable:
                    m.Ring(Milk, Vector3.up * .081f, .65f, .598f, .032f);
                    m.Bezel(Ink, Vector3.up * .124f, .277f, .115f, .051f, sides: 8);
                    m.Bezel(Gold, Vector3.up * .127f, .103f, 0, .061f, sides: 6);
                    Ticks(m, 12, 1.623f, .08f, .48f, .152f, Milk, Gold);
                    break;

                case DeviceKind.Pendulum:
                    for (int s = -1; s <= 1; s += 2)
                    {
                        m.Ring(Ink, Vector3.up * (.22f * s), .716f, .66f, .074f);
                        m.Ring(Gold, Vector3.up * (.59f * s), .452f, .3f, .088f);
                        m.Bezel(Ink, Vector3.forward * (.648f * s), .32f, 0, .095f, FacingEnd(s));
                        m.Bezel(Milk, Vector3.forward * (.735f * s), .227f, .127f, .041f, FacingEnd(s));
                        m.Bezel(Red, Vector3.forward * (.735f * s), .098f, 0, .061f, FacingEnd(s));
                    }
                    break;

                case DeviceKind.Punch:
                    m.Ring(Ink, Vector3.back * .41f, .469f, .257f, .21f, Front);
                    m.Ring(Red, Vector3.back * .349f, .558f, .348f, .119f, Front);
                    m.Bezel(Milk, Vector3.forward * .411f, .337f, 0, .093f, Front, 20);
                    m.Box(Red, new Vector3(0, .053f, .51f), new Vector3(.126f, .209f, .028f), rounded: true, radius: .28f);
                    m.Box(Red, new Vector3(0, -.119f, .51f), new Vector3(.126f, .093f, .028f), rounded: true, radius: .32f);
                    break;

                case DeviceKind.Crusher:
                    m.Box(Ink, Vector3.down * .248f, new Vector3(1.75f, .104f, 1.75f), rounded: true);
                    m.Bezel(Red, Vector3.up * .247f, .64f, .436f, .082f, sides: 24);
                    m.Bezel(Ink, Vector3.up * .25f, .413f, 0, .047f, sides: 8);
                    m.Bezel(Gold, Vector3.up * .286f, .254f, 0, .056f, sides: 6);
                    // 압착면 가장자리와 윗면을 한 신호로 묶어 반대편 주자도 동작을 읽게 한다.
                    for (int s = -1; s <= 1; s += 2)
                    {
                        m.Box(Red, new Vector3(0, -.241f, s * .9f), new Vector3(1.48f, .112f, .097f));
                        m.Box(Red, new Vector3(s * .9f, -.241f, 0), new Vector3(.097f, .112f, 1.48f));
                    }
                    for (int s = -1; s <= 1; s += 2)
                    for (int i = -1; i <= 1; i++)
                        m.Box(Gold, new Vector3(s * .895f, 0, i * .48f), new Vector3(.048f, .406f, .202f),
                            new Vector3(s * 21, 0, 0));
                    break;

                case DeviceKind.ElectricFloor:
                    for (int s = -1; s <= 1; s += 2)
                    {
                        m.Box(Red, new Vector3(0, 0, s * .797f), new Vector3(1.634f, .08f, .136f), rounded: true, radius: .12f);
                        for (int i = -2; i <= 2; i++)
                            m.Bezel(Milk, new Vector3(.34f * i, .038f, s * .797f), .078f, .037f, .036f, sides: 6);
                    }
                    break;

                case DeviceKind.SpeedPad:
                    for (int s = -1; s <= 1; s += 2)
                    {
                        m.Box(Ink, new Vector3(s * .732f, .069f, 0), new Vector3(.217f, .074f, 1.675f), rounded: true);
                        // 가속 레일의 배기구는 진행 반대쪽만 향한다.
                        m.Bezel(Mint, new Vector3(s * .732f, .079f, -.791f), .108f, .066f, .087f, FacingEnd(-1), 12);
                        for (int i = -1; i <= 1; i++)
                            m.Box(i == 1 ? Gold : Sky, new Vector3(s * .732f, .11f, i * .478f),
                                new Vector3(.175f, .055f, .258f), new Vector3(0, s * -16, 0), true, .21f);
                    }
                    break;

                case DeviceKind.Banana:
                    Ticks(m, 6, .525f, .041f, .267f, .082f, Ink, Gold);
                    for (int i = 0; i < 3; i++)
                    {
                        var twist = Quaternion.Euler(15, i * 120, 0);
                        m.Box(Milk, Vector3.up * .14f + twist * new Vector3(0, .075f, .28f),
                            new Vector3(.078f, .04f, .327f), new Vector3(15, i * 120, 0), true, .18f);
                    }
                    m.Bezel(Orange, Vector3.up * .451f, .135f, .083f, .069f);
                    m.Bezel(Gold, Vector3.up * .034f, .58f, .513f, .025f, sides: 24);
                    break;

                case DeviceKind.BlackHole:
                    m.Bezel(Violet, Vector3.up * .069f, .293f, .148f, .087f);
                    m.Bezel(Ink, Vector3.up * .071f, .143f, 0, .064f);
                    // 세 개의 곡선을 별이 도는 축에 고정해 끌어당기는 방향을 보여 준다.
                    for (int i = 0; i < 3; i++)
                    for (int j = 0; j < 8; j++)
                    {
                        float angle = i * 120 + j * 13;
                        float distance = .315f + j * .059f;
                        var point = Quaternion.Euler(0, angle, 0) * Vector3.forward * distance;
                        point.y = .109f - j * .017f;
                        m.Box(j < 3 ? Milk : Violet, point, new Vector3(.124f + .012f * j, .059f, .092f),
                            new Vector3(0, angle - 24, 0));
                    }
                    break;

                case DeviceKind.Lava:
                    // 굳은 가장자리 사이로 흐르는 띠. 위험 영역의 외곽은 그대로 비워 둔다.
                    for (int s = -1; s <= 1; s += 2)
                    for (int i = -1; i <= 1; i++)
                        m.Box(Ink, new Vector3(s * .817f, .068f, i * .546f), new Vector3(.127f, .096f, .459f),
                            new Vector3(0, 6 * s * i, 0), true);
                    for (int i = -1; i <= 1; i++)
                    {
                        var last = new Vector3(i * .54f, .088f, -.837f);
                        for (int j = 1; j <= 3; j++)
                        {
                            var next = new Vector3(i * .54f + (j % 2 == 0 ? -.126f : .132f), .088f, -.837f + .552f * j);
                            m.Stripe(j % 2 == 0 ? Gold : Orange, last, next, .144f, .035f);
                            last = next;
                        }
                    }
                    break;

                case DeviceKind.BlinkPlatform:
                    m.Bezel(Ink, Vector3.down * .008f, .683f, .628f, .025f, sides: 28);
                    m.Bezel(Gold, Vector3.up * .009f, .089f, 0, .031f, sides: 8);
                    Ticks(m, 12, .756f, .007f, .228f, .118f, Milk, Sky);
                    m.Box(Milk, new Vector3(0, .007f, .26f), new Vector3(.07f, .015f, .267f));
                    m.Box(Sky, new Vector3(.112f, .007f, -.119f), new Vector3(.062f, .014f, .317f), new Vector3(0, -45, 0));
                    break;

                case DeviceKind.Laser:
                    m.Ring(Ink, new Vector3(0, .55f, .026f), .326f, .155f, .135f, Front);
                    m.Bezel(Red, new Vector3(0, .55f, .081f), .283f, .162f, .071f, Front, 24);
                    m.Box(Red, new Vector3(0, .947f, -.4f), new Vector3(.639f, .12f, .153f), rounded: true);
                    for (int i = -2; i <= 2; i++)
                        m.Box(Ink, new Vector3(0, .769f, -.382f + i * .117f), new Vector3(.906f, .389f, .062f), rounded: true, radius: .12f);
                    break;

                case DeviceKind.Saw:
                    m.Bezel(Gold, Vector3.up * .377f, .217f, 0, .041f, sides: 6);
                    m.Bezel(Ink, Vector3.up * .289f, .414f, .331f, .037f, sides: 24);
                    m.Ring(Ink, Vector3.up * .417f, .092f, 0, .029f, sides: 6);
                    for (int i = 0; i < 8; i++)
                        m.Box(i % 2 == 0 ? Milk : Red, Quaternion.Euler(0, i * 45, 0) * new Vector3(0, .299f, .542f),
                            new Vector3(.193f, .031f, .33f), new Vector3(0, i * 45 + 32, 0), true, .13f);
                    break;

                case DeviceKind.StickyFloor:
                    for (int i = -1; i <= 1; i++)
                    {
                        m.Bezel(Gold, new Vector3(i * .538f, .065f, 0), .283f, .194f, .055f, sides: 6);
                        m.Bezel(Mint, new Vector3(i * .538f, .067f, 0), .177f, 0, .046f, sides: 6);
                        for (int s = -1; s <= 1; s += 2)
                            m.Box(Milk, new Vector3(i * .55f, .152f, s * .31f), new Vector3(.156f, .085f, .074f),
                                new Vector3(0, -32, 0));
                    }
                    break;

                case DeviceKind.Bumper:
                    for (int s = -1; s <= 1; s += 2)
                    {
                        m.Bezel(Ink, new Vector3(0, .768f, s * .292f), .46f, 0, .128f, FacingEnd(s), 24);
                        m.Bezel(Milk, new Vector3(0, .768f, s * .411f), .383f, 0, .041f, FacingEnd(s), 24);
                        m.Bezel(Red, new Vector3(0, .768f, s * .45f), .291f, .174f, .029f, FacingEnd(s), 24);
                        m.Bezel(Red, new Vector3(0, .768f, s * .45f), .119f, 0, .054f, FacingEnd(s));
                        // 옆에서도 튕기는 완충벽이다. 좁은 면에 두 겹의 충격 패드를 단다.
                        m.Ring(Ink, new Vector3(.874f * s, .768f, 0), .245f, 0, .105f, Side, 12);
                        m.Ring(Red, new Vector3(.932f * s, .768f, 0), .191f, .085f, .032f, Side, 12);
                    }
                    break;

                case DeviceKind.MovingWall:
                    for (int s = -1; s <= 1; s += 2)
                    {
                        m.Box(Ink, new Vector3(0, .75f, s * .36f), new Vector3(.75f, 1.105f, .106f), rounded: true);
                        for (int wheel = -1; wheel <= 1; wheel += 2)
                            m.Bezel(Gold, new Vector3(.89f * s, .205f, .172f * wheel), .124f, .053f, .049f,
                                FacingSide(s), 12);
                        for (int i = -1; i <= 1; i++)
                        for (int wing = -1; wing <= 1; wing += 2)
                            m.Box(i == 1 ? Red : Gold, new Vector3(.14f * wing, .75f + .303f * i, s * .426f),
                                new Vector3(.367f, .142f, .048f), new Vector3(0, 0, -31 * wing));
                    }
                    break;

                default: throw new System.ArgumentOutOfRangeException(nameof(kind));
            }
            return m.Finish("Factory_" + kind);
        }

        private static Vector3 FacingSide(int sign) => Side * -sign;
        private static Vector3 FacingEnd(int sign) => Front * sign;

        private static void Ticks(ToyMould mould, int count, float radius, float height,
            float width, float depth, int first, int second)
        {
            for (int i = 0; i < count; i++)
            {
                var direction = new Vector3(0, i * (360f / count), 0);
                mould.Box(i % 2 == 0 ? first : second,
                    Quaternion.Euler(direction) * new Vector3(0, height, radius),
                    new Vector3(width, .042f, depth), direction, true, .21f);
            }
        }
    }
}
