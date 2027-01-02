using UnityEngine;
using static UnityEngine.Vector3;

namespace WhoPutThatThere
{
    // 입구마다 하나의 큰 형상만 남긴다. 문장, 지붕과 기둥 모두 코스 팔레트를 공유한다.
    internal static class PassageCrest
    {
        private static Vector3 Head(PassageSite site)
        {
            float h = site.Power switch
            {
                LandmarkPower.Rush => 3.68f,
                LandmarkPower.Pause or LandmarkPower.Spring or LandmarkPower.Bubble => 2.1f,
                LandmarkPower.Moon => 2.43f,
                _ => 1.35f
            };
            return new Vector3(0, site.Ceiling + h, -site.Length * .5f - .97f);
        }

        internal static void Crown(ToyMould m, PassageSite site, int shell, int trim, bool economy)
        {
            var p = Head(site);
            int segments = economy ? 14 : 28;
            float depth = site.Length * .5f;
            switch (site.Power)
            {
                case LandmarkPower.Wings:
                    // 격납고 지붕을 가로질러 기수와 두 날개가 이어진다.
                    m.Hoop(0, p, 2.62f, .72f, segments);
                    m.Hoop(trim, p + back * .4f, 2.68f, .46f, segments);
                    for (int i = -1; i <= 1; i += 2)
                        m.Bolster(6, p + right * (i * 8.45f) + up * .76f + forward * .52f,
                            new Vector3(12.78f, 2.02f, 3.85f), forward * (i * 10));
                    break;
                case LandmarkPower.Spring:
                    m.Hoop(5, p, 2.14f, 1.09f, segments);
                    m.Hoop(6, p + back * .45f, 2.14f, .91f, segments, -24, 228);
                    break;
                case LandmarkPower.Pause:
                    // 회중시계 전체를 지붕 안에 묻어 박공과 탑이 한 덩어리로 보인다.
                    m.Ring(0, p, 2.86f, 0, 1.42f, right * 90, segments);
                    m.Ring(6, p + back * .74f, 2.57f, 0, .24f, right * 90, segments);
                    m.Hoop(trim, p + back * .64f, 2.59f, .32f, segments);
                    m.Spar(0, p + back * .97f, p + new Vector3(-1.23f, .67f, -.97f), .3f);
                    break;
                case LandmarkPower.Bubble:
                    // 고래의 배가 실제 천장이다. 머리와 꼬리 사이로 이어지는 등은
                    // 지붕 전체를 덮고, 옆구리의 열린 공간은 섬으로 빠지는 출구가 된다.
                    var brow = p + forward * 4.64f;
                    m.Oval(shell, brow, new Vector3(10.94f, 3.72f, 5.84f), segments, 14);
                    m.Oval(6, brow - up * 2.05f, new Vector3(9.82f, 1.54f, 5.19f), segments, 10);
                    m.Oval(shell, brow + forward * 4.37f, new Vector3(9.36f, 3.15f, 5.12f), segments, 10);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        var eye = brow + new Vector3(side * 5.26f, 0, -5.04f);
                        m.Oval(0, eye, new Vector3(.73f, .93f, .5f), 14);
                        if (!economy)
                            m.Oval(6, eye + new Vector3(-.14f, .37f, -.4f), one * .17f, 8);
                        m.Bolster(shell, brow + new Vector3(side * 2.18f, 2.28f, 7.67f),
                            new Vector3(5.83f, 1.7f, 2.16f), forward * (side * 29));
                    }
                    break;
                case LandmarkPower.Comet:
                    // 스피커 박스와 한 덩어리인 방송실. 위로 손잡이의 빈 공간을 남긴다.
                    m.Bolster(shell, up * (p.y + .16f), new Vector3(17.83f, 5.32f, site.Length));
                    m.Hoop(trim, p + forward * 4.2f, 5.59f, .72f, segments, 0, 180);
                    m.Bolster(0, p + forward * .41f, new Vector3(7.64f, 4.2f, 2.14f));
                    m.Bolster(5, p + back * .53f, new Vector3(6.62f, 3.31f, .77f));
                    break;
                case LandmarkPower.Chute:
                    m.Bolster(6, p + forward * 1.1f, new Vector3(8.72f, 5.19f, 3.48f));
                    for (int side = -1; side <= 1; side += 2)
                        m.Cord(2, p + new Vector3(side * 3.87f, 1.91f, -.65f),
                            p + new Vector3(0, -.48f, -.65f), .39f);
                    break;
                case LandmarkPower.Magnet:
                    // 자석 양극 자체가 광산의 문기둥이 된다.
                    var magnet = p + down * 4.07f;
                    m.Hoop(shell, magnet, 6.19f, 1.64f, segments, 0, 180);
                    for (int side = -1; side <= 1; side += 2)
                        m.Bolster(6, magnet + right * (side * 6.19f), new Vector3(3.26f, 2.12f, 3.16f));
                    break;
                case LandmarkPower.Moon:
                    m.Oval(1, p + forward * 6.67f, new Vector3(6.47f, 3.56f, 6.48f), segments, 12);
                    m.Oval(5, p + forward * 1.63f, new Vector3(3.95f, 3.63f, 3.56f), segments, 10);
                    m.Hoop(0, p - forward * .19f, 3.59f, .33f, segments);
                    break;
                case LandmarkPower.Plunge:
                    // 가마솥의 완만한 아랫면이 양쪽 주물 지붕으로 이어진다.
                    m.Lathe(p + forward * (depth + .97f), segments, (-1.3f, 3.12f, 0),
                        (.26f, 5.96f, shell), (2.48f, 6.48f, shell), (3.1f, 6.79f, trim),
                        (3.69f, 6.18f, trim), (3.58f, 0, 5));
                    break;
                case LandmarkPower.Rush:
                    // 세 주행로와 바깥 리본을 한 번에 감싸는 대형 사탕 포장지.
                    for (int side = -1; side <= 1; side += 2)
                    {
                        var fold = p + right * (side * 12.32f) + forward * .46f;
                        m.Bolster(trim, fold + up * 1.44f, new Vector3(12.52f, 4.39f, 4.82f), forward * (side * 19));
                        m.Bolster(trim, fold - up * 1.44f, new Vector3(12.52f, 4.39f, 4.82f), forward * (side * -19));
                    }
                    break;
                case LandmarkPower.Brake:
                    m.Lathe(p + forward * 2.34f, segments, (-1.46f, 0, 0), (-1.38f, 3.54f, 0),
                        (-.78f, 3.83f, trim), (.16f, 2.95f, trim), (3.52f, 2.13f, 4), (4.09f, 0, 4));
                    m.Hoop(0, p + forward * 2.34f + up * 4.2f, 1.02f, .38f, segments);
                    break;
                case LandmarkPower.Depart:
                    // 붉은 객차 앞면과 양쪽 승강장이 같은 높이에서 연결된다.
                    m.Bolster(shell, p + up * .87f + forward * 3.72f, new Vector3(13.62f, 6.65f, 9.91f));
                    m.Bolster(0, p + up * 1.34f + back * 1.22f, new Vector3(11.47f, 3.35f, .76f));
                    m.Bolster(6, p + up * 1.34f + back * 1.54f, new Vector3(.38f, 3.3f, .38f));
                    break;
                case LandmarkPower.Brace:
                    m.Bolster(6, p + new Vector3(1.5f, 3.88f, .22f), new Vector3(site.Width * 1.24f, 1.18f, 1.43f));
                    m.Bolster(3, p + new Vector3(7.92f, 4.01f, .22f), new Vector3(3.53f, 3.17f, 3.21f));
                    break;
            }
        }

        internal static void Tower(ToyMould m, PassageSite s, int side, Vector3 p, int shell, int trim, bool economy)
        {
            int count = economy ? 12 : 20;
            var outward = right * side;
            var front = back * (s.Length * .5f);
            switch (s.Power)
            {
                case LandmarkPower.Wings:
                    m.Lathe(p, count, (-1.2f, 1.86f, 0), (3.96f, 2.14f, shell),
                        (4.35f, 2.55f, trim), (5.41f, 2.36f, trim), (5.23f, 0, 0));
                    break;
                case LandmarkPower.Spring:
                    var gum = p + front * .62f;
                    m.Oval(side == -1 ? 4 : 5, gum + up * 2.62f, new Vector3(2.68f, 4.81f, 3.5f), count, 12);
                    break;
                case LandmarkPower.Pause:
                    var castle = p + front * .72f;
                    m.Lathe(castle, count, (-1.56f, 0, 0), (-1.48f, 2.65f, trim),
                        (4.81f, 2.5f, 6), (5.04f, 2.91f, trim), (5.59f, 2.88f, trim), (9.84f, 0, shell));
                    m.Oval(trim, castle + up * 9.67f, one * .64f);
                    break;
                case LandmarkPower.Bubble:
                    // 통통한 지느러미는 하늘 쪽으로 뻗어 옆 섬을 가리지 않는다.
                    m.Oval(shell, p - outward * .56f + front * .43f + up * 3.42f,
                        new Vector3(2.16f, 2.21f, 3.52f), count, 10);
                    m.Bolster(3, p + outward * .43f + front * .43f + up * 2.86f,
                        new Vector3(6.88f, 2.23f, 5.56f), forward * (side * 39));
                    break;
                case LandmarkPower.Comet:
                    var speaker = p + front + up * 2.23f + back * .61f;
                    m.Bolster(1, p + up * 1.88f, new Vector3(5.68f, 7.2f, s.Length + .86f));
                    m.Ring(0, speaker, 2.78f, 0, 1.46f, right * 90, count);
                    m.Hoop(trim, speaker + back * .68f, 2.48f, .32f, count);
                    m.Oval(shell, speaker + back * .68f, new Vector3(1.78f, 1.78f, .82f), count, 8);
                    break;
                case LandmarkPower.Chute:
                    m.Bolster(6, p + up * 2.32f + outward * .34f,
                        new Vector3(6.08f, 1.86f, 5.37f), forward * (side * 41));
                    break;
                case LandmarkPower.Magnet:
                    m.Bolster(0, p + up * 1.23f, new Vector3(4.42f, 5.17f, 6.83f), forward * (side * 16));
                    break;
                case LandmarkPower.Moon:
                    m.Lathe(p, count, (-1.17f, 1.72f, 0), (2.44f, 2.13f, 1), (2.74f, 2.6f, trim), (3.31f, 2.51f, trim));
                    m.Oval(5, p + up * 3, new Vector3(2.45f, 2.37f, 2.45f), count, 8);
                    break;
                case LandmarkPower.Plunge:
                    float h = side == -1 ? 6.44f : 4.22f;
                    var kiln = p + front * .41f;
                    m.Lathe(kiln, count, (-1.22f, 1.97f, 0), (h - 1.25f, 1.48f, shell),
                        (h - .54f, 2.23f, trim), (h + .38f, 2.15f, trim), (h + .31f, 0, 0));
                    break;
                case LandmarkPower.Rush:
                    m.Bolster(trim, p + up * 3.61f + outward * .55f,
                        new Vector3(4.26f, 10.31f, 7.31f), forward * (side * -11));
                    break;
                case LandmarkPower.Brake:
                    m.Lathe(p, count, (-1.52f, 0, 0), (-1.45f, 2.21f, trim),
                        (2.76f, 2.26f, 1), (3.25f, 2.57f, trim), (4.61f, 2.53f, trim), (4.61f, 0, 4));
                    break;
                case LandmarkPower.Depart:
                    m.Bolster(4, p + up * .56f, new Vector3(3.84f, 3.76f, s.Length + 1.83f));
                    break;
                case LandmarkPower.Brace:
                    if (side == 1)
                        m.Bolster(6, p + up * 2.59f + front, new Vector3(1.92f, 6.29f, 1.78f));
                    else
                    {
                        m.Bolster(0, p + up * 1.73f, new Vector3(5.43f, 6.22f, s.Length + .77f));
                        m.Bolster(2, p + up * 5.94f, new Vector3(4.37f, 3.31f, s.Length - 1.42f));
                    }
                    break;
            }
        }

        internal static Mesh MovingPart(PassageSite s)
        {
            var m = new ToyMould();
            switch (s.Power)
            {
                case LandmarkPower.Wings:
                    for (int i = 0; i < 3; ++i)
                    {
                        float a = 120f * i;
                        m.Bolster(6, Quaternion.Euler(0, 0, a) * right * 1.05f,
                            new Vector3(1.81f, .84f, .55f), forward * (a + 14));
                    }
                    m.Oval(7, zero, one * .53f);
                    break;
                case LandmarkPower.Spring:
                    m.Oval(2, up * 1.6f, one * 1.18f, 14, 8);
                    m.Bolster(4, new Vector3(.61f, 2.83f, 0), new Vector3(1.87f, .76f, .7f), forward * 28);
                    break;
                case LandmarkPower.Pause:
                case LandmarkPower.Comet:
                    m.Cord(0, zero, up * (s.Power == LandmarkPower.Pause ? 2.12f : 1.45f), .31f);
                    m.Oval(7, zero, one * .37f);
                    break;
                case LandmarkPower.Bubble:
                    for (int side = -1; side <= 1; side += 2)
                    {
                        var end = right * (side * 1.35f) + up * 1.35f;
                        m.Pipe(3, .32f, zero, up * 2.2f, end + up, end);
                        m.Oval(4, end, one * .56f);
                    }
                    break;
                case LandmarkPower.Moon:
                    m.Hoop(4, zero, 3.52f, .32f, 24);
                    m.Oval(6, up * 3.52f, one * .9f, 12, 8);
                    break;
                case LandmarkPower.Rush:
                    m.Oval(6, zero, new Vector3(8.74f, 4.96f, 3.56f), 20, 10);
                    break;
                case LandmarkPower.Brace:
                    m.Cord(0, zero, down * 1.86f, .26f);
                    m.Bolster(7, down * 2.67f, one * 2.63f);
                    break;
                case LandmarkPower.Depart:
                    m.Bolster(6, zero, new Vector3(4.2f, .7f, .46f));
                    break;
                default:
                    m.Oval(s.Power is LandmarkPower.Chute or LandmarkPower.Brake ? 7 : 5, zero, one * .79f, 12, 8);
                    break;
            }
            return m.Finish("PassageSign_" + s.Power);
        }

        // 주행 시간의 절대값으로 계산한다. 룸에서는 호스트가 보낸 틱을 그대로 쓴다.
        internal static void Pose(PassageSite site, LandmarkSignal signal, out Vector3 pivot, out float angle)
        {
            float t = signal.Seconds;
            float sway = Mathf.Sin(t * 2.1f) * (1 + signal.Cheer * .3f);
            pivot = Head(site) + back * 1.04f;
            angle = 0;
            switch (site.Power)
            {
                case LandmarkPower.Wings: angle = t * 88; break;
                case LandmarkPower.Spring: angle = sway * 8; break;
                case LandmarkPower.Pause: pivot.z -= .24f; angle = -6 * Mathf.Floor(t) - 6 * Mathf.SmoothStep(0, 1, Mathf.Repeat(t, 1) * 6); break;
                case LandmarkPower.Bubble: pivot += forward * 5.61f + up * (3.37f + .32f * sway); break;
                case LandmarkPower.Comet: pivot -= up; angle = 43 * sway; break;
                case LandmarkPower.Chute: pivot.y -= .36f; pivot.z -= .15f * sway; break;
                case LandmarkPower.Magnet: pivot.y -= .59f + .33f * sway; break;
                case LandmarkPower.Moon: pivot.z -= .37f; angle = t * 32; break;
                case LandmarkPower.Plunge: pivot += forward * (site.Length * .5f + 2.01f) + up * (4.51f + .91f * sway); break;
                case LandmarkPower.Rush: angle = sway * 9; break;
                case LandmarkPower.Brake: pivot += forward * 3.38f - up * 1.75f; pivot.x = .73f * sway; break;
                case LandmarkPower.Depart: pivot += down * .63f + back * .57f; pivot.x = .42f * sway; break;
                case LandmarkPower.Brace: pivot += up * 3.85f + forward * 1.25f; angle = 14 * sway; break;
            }
        }
    }
}
