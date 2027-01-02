using UnityEngine;
using static UnityEngine.Vector3;

namespace WhoPutThatThere
{
    // 입구마다 하나의 큰 형상만 남긴다. 문장, 지붕과 기둥 모두 코스 팔레트를 공유한다.
    internal static class PassageCrest
    {
        private static Vector3 Head(PassageSite site) =>
            new Vector3(0, site.Ceiling + 1.35f, -site.Length * .5f - .52f);

        internal static void Crown(ToyMould m, PassageSite site, int shell, int trim, bool economy)
        {
            var p = Head(site);
            int segments = economy ? 12 : 24;
            switch (site.Power)
            {
                case LandmarkPower.Wings:
                    // 화물 분류장 정면에 날개가 달린 터빈이 걸린다.
                    m.Hoop(0, p, 2.28f, .52f, segments);
                    m.Hoop(trim, p + back * .32f, 2.35f, .32f, segments);
                    for (int i = -1; i <= 1; i += 2)
                        m.Bolster(6, p + right * (i * 5.52f) + up * .32f,
                            new Vector3(7.4f, 1.46f, .88f), forward * (i * 11));
                    break;
                case LandmarkPower.Spring:
                    // 윗면은 두툼한 크림, 아랫면은 둥근 도넛이다.
                    m.Hoop(5, p, 1.73f, .94f, segments);
                    m.Hoop(6, p + back * .4f, 1.73f, .74f, segments, -24, 228);
                    break;
                case LandmarkPower.Pause:
                    m.Ring(0, p, 2.22f, 0, .81f, right * 90, segments);
                    m.Ring(6, p + back * .46f, 1.96f, 0, .21f, right * 90, segments);
                    m.Hoop(trim, p + back * .48f, 2.05f, .24f, segments);
                    m.Spar(0, p + back * .66f, p + new Vector3(-.86f, .47f, -.66f), .24f);
                    break;
                case LandmarkPower.Bubble:
                    // 고래의 이마와 지붕이 이어지고 지느러미 사이로 바깥길이 열린다.
                    var brow = p + forward * 1.93f + up * .38f;
                    m.Oval(shell, brow, new Vector3(7.18f, 2.34f, 3.31f), segments, 12);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        var eye = p + new Vector3(side * 3.64f, .27f, -.86f);
                        m.Oval(0, eye, new Vector3(.58f, .77f, .41f), 12);
                        if (!economy)
                            m.Oval(6, eye + new Vector3(-.12f, .32f, -.33f), one * .15f, 8);
                    }
                    break;
                case LandmarkPower.Comet:
                    // 손잡이와 하나의 음량 표시창으로 읽히는 라디오.
                    m.Hoop(trim, p + forward * 1.46f - up, 3.54f, .45f, segments, 0, 180);
                    m.Bolster(0, p - up * .29f, new Vector3(6.8f, 3.47f, 1.26f));
                    m.Bolster(5, p - up * .29f + back * .5f, new Vector3(6.02f, 2.8f, .61f));
                    break;
                case LandmarkPower.Chute:
                    m.Bolster(6, p, new Vector3(5.8f, 3.44f, .94f));
                    for (int side = -1; side <= 1; side += 2)
                        m.Cord(2, p + new Vector3(side * 2.61f, 1.28f, -.49f),
                            p + new Vector3(0, -.4f, -.49f), .21f);
                    break;
                case LandmarkPower.Magnet:
                    m.Hoop(0, p, 1.86f, .72f, segments, 0, 180);
                    m.Hoop(3, p + back * .21f, 1.86f, .62f, segments, 0, 180);
                    for (int side = -1; side <= 1; side += 2)
                        m.Bolster(6, p + new Vector3(side * 1.86f, -.62f, 0), one * 1.37f);
                    break;
                case LandmarkPower.Moon:
                    m.Oval(5, p + forward * 1.51f, new Vector3(2.93f, 2.87f, 2.7f), segments, 10);
                    m.Hoop(0, p - forward * .19f, 2.59f, .19f, segments);
                    break;
                case LandmarkPower.Plunge:
                    m.Lathe(p + forward * 2, segments, (-1.23f, 1.56f, 0), (0, 2.55f, 0),
                        (1, 2.66f, shell), (1.38f, 2.31f, trim), (1.38f, 0, 5));
                    break;
                case LandmarkPower.Rush:
                    for (int side = -1; side <= 1; side += 2)
                    {
                        var fold = p + right * (side * 3.34f);
                        m.Bolster(trim, fold + up * .69f, new Vector3(3.35f, 1.81f, 1.54f), forward * (side * 32));
                        m.Bolster(trim, fold - up * .69f, new Vector3(3.35f, 1.81f, 1.54f), forward * (side * -32));
                    }
                    break;
                case LandmarkPower.Brake:
                    m.Lathe(p + forward * .83f, segments, (-1.12f, 2.15f, 0), (-.68f, 2.42f, trim),
                        (.12f, 1.85f, trim), (2.44f, 1.27f, 4), (2.77f, 0, 4));
                    m.Hoop(0, p + forward * .83f + up * 2.85f, .69f, .24f, segments);
                    break;
                case LandmarkPower.Depart:
                    m.Bolster(shell, p + up * .76f + forward * 1.16f, new Vector3(8.75f, 5.7f, 5.5f));
                    m.Bolster(0, p + up * 1.15f + back * 1.46f, new Vector3(7.21f, 2.61f, .76f));
                    m.Bolster(6, p + up * 1.15f + back * 1.77f, new Vector3(.26f, 2.6f, .32f));
                    break;
                case LandmarkPower.Brace:
                    // 인양 중인 블록을 지탱하는 좌우가 다른 크레인.
                    m.Bolster(6, p + new Vector3(2, 2.82f, .22f), new Vector3(site.Width * .93f, .82f, 1));
                    m.Bolster(3, p + new Vector3(6.73f, 2.93f, .22f), new Vector3(2.7f, 2.25f, 2.21f));
                    break;
            }
        }

        internal static void Tower(ToyMould m, PassageSite s, int side, Vector3 p, int shell, int trim, bool economy)
        {
            int count = economy ? 10 : 16;
            var outward = right * side;
            var front = back * (s.Length * .5f);
            switch (s.Power)
            {
                case LandmarkPower.Wings:
                case LandmarkPower.Plunge:
                    float h = side == -1 ? 5 : 3.5f;
                    m.Lathe(p, count, (0, 1.1f, 0), (h - .58f, 1.24f, shell), (h, 1.6f, trim),
                        (h + .53f, 1.4f, trim), (h + .45f, 0, 0));
                    break;
                case LandmarkPower.Spring:
                    m.Oval(side == -1 ? 4 : 5, p + up, new Vector3(1.59f, 2.8f, 1.82f), count, 8);
                    break;
                case LandmarkPower.Pause:
                case LandmarkPower.Moon:
                    m.Lathe(p, count, (0, 1, 0), (2.64f, 1.07f, 6), (2.76f, 1.95f, trim),
                        (3.11f, 1.98f, trim), (6.17f, 0, shell));
                    m.Oval(trim, p + up * 6, one * .45f);
                    break;
                case LandmarkPower.Bubble:
                case LandmarkPower.Chute:
                case LandmarkPower.Rush:
                    m.Bolster(trim, p + outward * .98f + up * 1.12f,
                        new Vector3(4.14f, 1.48f, 3.74f), new Vector3(0, 0, side * 31));
                    break;
                case LandmarkPower.Comet:
                case LandmarkPower.Brake:
                    var speaker = p + front + up * 1.31f;
                    m.Ring(0, speaker, 1.81f, 0, 1.14f, right * 90, count);
                    m.Hoop(trim, speaker + back * .52f, 1.61f, .21f, count);
                    m.Oval(shell, speaker + back * .52f, new Vector3(.94f, .94f, .52f), count, 6);
                    break;
                case LandmarkPower.Magnet:
                    m.Bolster(0, p + up * 1.42f, new Vector3(2, 4.77f, 2), forward * (side * 23));
                    m.Cord(trim, p + up * 3.4f - outward * .82f, p + up * 4.33f - outward * 2.87f, 1.28f);
                    break;
                case LandmarkPower.Depart:
                    m.Bolster(4, p + up * .78f, new Vector3(1.15f, 1.66f, s.Length + 1.62f));
                    break;
                case LandmarkPower.Brace:
                    if (side == 1)
                        m.Bolster(6, p + up * 2.35f + front, new Vector3(1.28f, 5, 1.42f));
                    else m.Bolster(0, p + up, new Vector3(1.73f, 4.52f, 1.94f));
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
                        m.Bolster(6, Quaternion.Euler(0, 0, a) * right * .93f,
                            new Vector3(1.58f, .67f, .49f), forward * (a + 14));
                    }
                    m.Oval(7, zero, one * .53f);
                    break;
                case LandmarkPower.Spring:
                    m.Oval(2, up * 1.6f, one * 1.18f, 14, 8);
                    m.Bolster(4, new Vector3(.61f, 2.83f, 0), new Vector3(1.87f, .76f, .7f), forward * 28);
                    break;
                case LandmarkPower.Pause:
                case LandmarkPower.Comet:
                    m.Cord(0, zero, up * 1.45f, .31f);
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
                    m.Hoop(4, zero, 2.65f, .21f, 24);
                    m.Oval(6, up * 2.65f, one * .72f, 12, 8);
                    break;
                case LandmarkPower.Rush:
                    m.Oval(6, zero, new Vector3(2.91f, 1.96f, 1.58f), 20, 10);
                    break;
                case LandmarkPower.Brace:
                    m.Cord(0, zero, down * 1.31f, .16f);
                    m.Bolster(7, down * 1.93f, one * 1.68f);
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
                case LandmarkPower.Pause: angle = -6 * Mathf.Floor(t) - 6 * Mathf.SmoothStep(0, 1, Mathf.Repeat(t, 1) * 6); break;
                case LandmarkPower.Bubble: pivot += forward * 2.77f + up * (2.42f + .32f * sway); break;
                case LandmarkPower.Comet: pivot -= up; angle = 43 * sway; break;
                case LandmarkPower.Chute: pivot.y -= .36f; pivot.z -= .15f * sway; break;
                case LandmarkPower.Magnet: pivot.y -= .59f + .33f * sway; break;
                case LandmarkPower.Moon: pivot.z -= .73f; angle = t * 32; break;
                case LandmarkPower.Plunge: pivot += forward * 3.04f + up * (2.52f + 1.04f * sway); break;
                case LandmarkPower.Rush: angle = sway * 9; break;
                case LandmarkPower.Brake: pivot += forward * 1.76f - up * 1.42f; pivot.x = .73f * sway; break;
                case LandmarkPower.Depart: pivot += down * .63f + back * .57f; pivot.x = .42f * sway; break;
                case LandmarkPower.Brace: pivot += up * 2.61f + forward * 1.25f; angle = 14 * sway; break;
            }
        }
    }
}
