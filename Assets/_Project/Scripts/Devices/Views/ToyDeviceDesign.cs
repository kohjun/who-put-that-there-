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
            var m = new ToyMould();
            switch (kind)
            {
                case DeviceKind.MovingPlatform:
                    // 양쪽 구동 레일과 두 줄의 견인 고리
                    for (int side = -1; side <= 1; side += 2)
                    {
                        m.Box(Ink, new Vector3(side * .73f, .019f, 0), new Vector3(.061f, .009f, .98f));
                        for (int i = -2; i <= 2; i++)
                            m.Box(Milk, new Vector3(side * .73f, .025f, i * .2f), new Vector3(.084f, .012f, .074f));
                        m.Box(Sky, new Vector3(0, -.14f, side * .87f), new Vector3(1.05f, .21f, .11f), rounded: true);
                        m.Box(Ink, new Vector3(0, -.14f, side * .92f), new Vector3(.78f, .1f, .04f));
                    }
                    break;

                case DeviceKind.RotatingHammer:
                    for (int s = -1; s <= 1; s += 2)
                    {
                        m.Ring(Ink, Vector3.right * (.45f * s), .36f, .26f, .07f, Side);
                        m.Ring(Red, Vector3.right * (.46f * s), .215f, 0, .055f, Side);
                        m.Ring(Milk, Vector3.right * (.49f * s), .11f, 0, .025f, Side, 6);
                        m.Ring(Ink, Vector3.right * (.256f * s), .382f, .35f, .052f, Side);
                    }
                    break;

                case DeviceKind.TeleportPortal:
                    // 포털의 색상 띠는 비워 두고 안쪽에 별도의 흰 가이드 라이트와 황동 다이얼을 조립한다.
                    for (int i = 0; i < 20; i++)
                    {
                        float a = i * 18f * Mathf.Deg2Rad;
                        m.Box(i % 5 == 0 ? Gold : Milk,
                            new Vector3(.63f * Mathf.Cos(a), 1.08f + .85f * Mathf.Sin(a), 0),
                            new Vector3(.053f, .17f, .09f), new Vector3(0, 0, i * 18f));
                    }
                    m.Ring(Ink, Vector3.up * 2.06f, .19f, 0, .32f, Front);
                    m.Ring(Gold, Vector3.up * 2.06f, .148f, .074f, .34f, Front);
                    break;

                case DeviceKind.FakeFloor:
                    // 멀리는 보통 데크로 보이되 가까이서는 봉합 흔적을 읽을 수 있다.
                    for (int i = -3; i <= 3; i++)
                    {
                        float x = .18f + (Mathf.Abs(i) == 2 ? 0 : i % 2 == 0 ? .05f : -.05f);
                        m.Box(i % 2 == 0 ? Gold : Ink, new Vector3(x, .012f, i * .21f),
                            new Vector3(.29f, .015f, .04f), new Vector3(0, 12 * (i % 2), 0));
                    }
                    for (int s = -1; s <= 1; s += 2)
                        m.Box(Ink, new Vector3(0, -.21f, s * .865f), new Vector3(.52f, .095f, .05f));
                    break;

                case DeviceKind.JumpPad:
                    m.Ring(Ink, Vector3.up * .057f, .795f, .68f, .037f);
                    Ticks(m, 12, .735f, .08f, .25f, .09f, Milk, Orange);
                    m.Ring(Milk, Vector3.up * .078f, .62f, .583f, .015f);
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
                    m.Ring(Mint, Vector3.up * .071f, .147f, .08f, .025f, sides: 6);
                    break;

                case DeviceKind.Fan:
                    m.Ring(Mint, new Vector3(0, 1, -.2f), .972f, .91f, .34f, Front, 28);
                    m.Ring(Gold, new Vector3(0, 1, -.03f), .96f, .891f, .066f, Front, 28);
                    m.Ring(Ink, new Vector3(0, 1, -.03f), .69f, .653f, .035f, Front, 28);
                    for (int i = 0; i < 6; i++)
                        m.Box(Ink, Vector3.up + Quaternion.Euler(0, 0, i * 60) * new Vector3(0, .55f, -.048f),
                            new Vector3(.045f, .715f, .032f), new Vector3(0, 0, i * 60));
                    break;

                case DeviceKind.Conveyor:
                    for (int i = -5; i <= 5; i++)
                    {
                        m.Box(Mint, new Vector3(0, .071f, .29f * i), new Vector3(1.47f, .009f, .021f));
                        for (int s = -1; s <= 1; s += 2)
                            m.Box(i % 2 == 0 ? Milk : Ink, new Vector3(.82f * s, .095f, .29f * i),
                                new Vector3(.11f, .014f, .117f), new Vector3(0, 10 * s, 0));
                    }
                    break;

                case DeviceKind.Cannon:
                    m.Ring(Ink, Vector3.forward * .862f, .445f, 0, .02f, Front);
                    m.Ring(Red, Vector3.forward * .877f, .352f, .293f, .022f, Front);
                    m.Ring(Orange, Vector3.forward * .51f, .482f, .433f, .1f, Front);
                    for (int s = -1; s <= 1; s += 2)
                    {
                        m.Ring(Gold, new Vector3(s * .68f, -.14f, -.22f), .225f, 0, .09f, Side, 12);
                        m.Ring(Ink, new Vector3(s * .72f, -.14f, -.22f), .127f, 0, .04f, Side, 6);
                    }
                    break;

                case DeviceKind.Mine:
                    Ticks(m, 16, .494f, .052f, .115f, .092f, Red, Ink);
                    m.Ring(Ink, Vector3.up * .108f, .421f, .385f, .032f);
                    break;

                case DeviceKind.Turntable:
                    m.Ring(Milk, Vector3.up * .081f, .65f, .598f, .032f);
                    m.Ring(Ink, Vector3.up * .135f, .222f, .123f, .033f, sides: 8);
                    Ticks(m, 24, 1.625f, .08f, .29f, .135f, Milk, Gold);
                    break;

                case DeviceKind.Pendulum:
                    for (int s = -1; s <= 1; s += 2)
                    {
                        m.Ring(Ink, Vector3.up * (.22f * s), .716f, .66f, .074f);
                        m.Ring(Gold, Vector3.up * (.59f * s), .452f, .3f, .088f);
                        m.Ring(Ink, Vector3.forward * (.702f * s), .28f, 0, .09f, Front);
                        m.Ring(Milk, Vector3.forward * (.74f * s), .188f, .111f, .048f, Front, 8);
                    }
                    break;

                case DeviceKind.Punch:
                    m.Ring(Ink, Vector3.back * .41f, .469f, .257f, .21f, Front);
                    m.Ring(Gold, Vector3.back * .349f, .485f, .348f, .076f, Front);
                    m.Ring(Milk, Vector3.forward * .469f, .255f, 0, .082f, Front);
                    m.Box(Red, new Vector3(0, .053f, .51f), new Vector3(.087f, .2f, .028f));
                    m.Box(Red, new Vector3(0, -.119f, .51f), new Vector3(.087f, .084f, .028f));
                    break;

                case DeviceKind.Crusher:
                    m.Box(Ink, Vector3.down * .248f, new Vector3(1.75f, .104f, 1.75f), rounded: true);
                    m.Ring(Gold, Vector3.up * .26f, .61f, .46f, .077f);
                    for (int s = -1; s <= 1; s += 2)
                    for (int i = -1; i <= 1; i++)
                        m.Box(Gold, new Vector3(s * .895f, 0, i * .48f), new Vector3(.048f, .406f, .202f),
                            new Vector3(s * 21, 0, 0));
                    break;

                case DeviceKind.ElectricFloor:
                    for (int s = -1; s <= 1; s += 2)
                    {
                        m.Box(Orange, new Vector3(0, 0, s * .797f), new Vector3(1.634f, .08f, .136f));
                        for (int i = -2; i <= 2; i++)
                            m.Ring(Milk, new Vector3(.34f * i, .04f, s * .797f), .076f, .04f, .04f, sides: 6);
                    }
                    break;

                case DeviceKind.SpeedPad:
                    for (int s = -1; s <= 1; s += 2)
                    {
                        m.Box(Ink, new Vector3(s * .732f, .069f, 0), new Vector3(.217f, .074f, 1.675f), rounded: true);
                        for (int i = -3; i <= 3; i++)
                            m.Box(i > 1 ? Gold : Sky, new Vector3(s * .732f, .11f, i * .213f),
                                new Vector3(.177f, .055f, .108f), new Vector3(0, s * -16, 0));
                    }
                    break;

                case DeviceKind.Banana:
                    Ticks(m, 12, .538f, .041f, .139f, .051f, Ink, Gold);
                    for (int i = 0; i < 3; i++)
                    {
                        var twist = Quaternion.Euler(15, i * 120, 0);
                        m.Box(Milk, Vector3.up * .14f + twist * new Vector3(0, .075f, .28f),
                            new Vector3(.078f, .04f, .327f), new Vector3(15, i * 120, 0));
                    }
                    m.Ring(Orange, Vector3.up * .48f, .121f, .083f, .044f);
                    break;

                case DeviceKind.BlackHole:
                    // 세 개의 곡선을 별이 도는 축에 고정해 끌어당기는 방향을 보여 준다.
                    for (int i = 0; i < 3; i++)
                    for (int j = 0; j < 8; j++)
                    {
                        float angle = i * 120 + j * 13;
                        float distance = .315f + j * .059f;
                        var point = Quaternion.Euler(0, angle, 0) * Vector3.forward * distance;
                        point.y = .109f - j * .017f;
                        m.Box(j > 5 ? Sky : Violet, point, new Vector3(.103f + .014f * j, .059f, .078f),
                            new Vector3(0, angle - 24, 0));
                    }
                    break;

                case DeviceKind.Lava:
                    for (int i = -1; i <= 1; i++)
                    {
                        var last = new Vector3(i * .54f, .088f, -.837f);
                        for (int j = 1; j <= 5; j++)
                        {
                            var next = new Vector3(i * .54f + (j % 2 == 0 ? -.126f : .132f), .088f, -.837f + .33f * j);
                            m.Stripe(j % 2 == 0 ? Gold : Orange, last, next, .116f, .035f);
                            last = next;
                        }
                    }
                    break;

                case DeviceKind.BlinkPlatform:
                    Ticks(m, 16, .756f, .007f, .194f, .088f, Milk, Sky);
                    m.Box(Milk, new Vector3(0, .007f, .26f), new Vector3(.07f, .015f, .267f));
                    m.Box(Sky, new Vector3(.112f, .007f, -.119f), new Vector3(.062f, .014f, .317f), new Vector3(0, -45, 0));
                    break;

                case DeviceKind.Laser:
                    m.Ring(Ink, new Vector3(0, .55f, .026f), .326f, .155f, .135f, Front);
                    m.Ring(Gold, new Vector3(0, .55f, .095f), .242f, .164f, .045f, Front);
                    for (int i = -2; i <= 2; i++)
                        m.Box(Ink, new Vector3(0, .769f, -.382f + i * .117f), new Vector3(.906f, .389f, .062f));
                    break;

                case DeviceKind.Saw:
                    m.Ring(Gold, Vector3.up * .395f, .192f, 0, .047f, sides: 6);
                    m.Ring(Ink, Vector3.up * .417f, .092f, 0, .029f, sides: 6);
                    for (int i = 0; i < 8; i++)
                        m.Box(i % 2 == 0 ? Milk : Red, Quaternion.Euler(0, i * 45, 0) * new Vector3(0, .299f, .542f),
                            new Vector3(.13f, .031f, .33f), new Vector3(0, i * 45 + 32, 0));
                    break;

                case DeviceKind.StickyFloor:
                    for (int i = -1; i <= 1; i++)
                    {
                        m.Ring(Gold, new Vector3(i * .538f, .09f, 0), .283f, .224f, .052f, sides: 6);
                        for (int s = -1; s <= 1; s += 2)
                            m.Box(Milk, new Vector3(i * .55f, .152f, s * .31f), new Vector3(.156f, .085f, .074f),
                                new Vector3(0, -32, 0));
                    }
                    break;

                case DeviceKind.Bumper:
                    for (int s = -1; s <= 1; s += 2)
                    {
                        m.Ring(Ink, new Vector3(0, .768f, s * .365f), .443f, 0, .104f, Front);
                        m.Ring(Milk, new Vector3(0, .768f, s * .415f), .364f, 0, .056f, Front);
                        m.Ring(Red, new Vector3(0, .768f, s * .45f), .291f, .174f, .047f, Front);
                        m.Ring(Red, new Vector3(0, .768f, s * .45f), .084f, 0, .047f, Front);
                    }
                    break;

                case DeviceKind.MovingWall:
                    for (int s = -1; s <= 1; s += 2)
                    {
                        m.Box(Ink, new Vector3(0, .75f, s * .329f), new Vector3(.73f, 1.105f, .072f), rounded: true);
                        for (int i = -1; i <= 1; i++)
                        for (int wing = -1; wing <= 1; wing += 2)
                            m.Box(i == 1 ? Red : Gold, new Vector3(.14f * wing, .75f + .303f * i, s * .367f),
                                new Vector3(.367f, .142f, .048f), new Vector3(0, 0, -31 * wing));
                    }
                    break;

                default: throw new System.ArgumentOutOfRangeException(nameof(kind));
            }
            return m.Finish("Factory_" + kind);
        }

        private static void Ticks(ToyMould mould, int count, float radius, float height,
            float width, float depth, int first, int second)
        {
            for (int i = 0; i < count; i++)
            {
                var direction = new Vector3(0, i * (360f / count), 0);
                mould.Box(i % 2 == 0 ? first : second,
                    Quaternion.Euler(direction) * new Vector3(0, height, radius),
                    new Vector3(width, .03f, depth), direction);
            }
        }
    }
}
