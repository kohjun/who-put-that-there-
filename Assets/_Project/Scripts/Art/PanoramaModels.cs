using UnityEngine;

namespace WhoPutThatThere
{
    // 게임 플레이 조각과 다른 실루엣을 쓴다. 원경 가로 180m를 메시 하나로 합쳐 배치한다.
    internal static class PanoramaModels
    {
        private static readonly Vector3 Face = new Vector3(90, 0, 0);

        internal static Mesh City(CourseTheme theme)
        {
            var m = new ToyMould();
            bool night = theme == CourseTheme.Midnight;
            // 일정한 간격의 빌딩 숲 사이에 하늘이 보이는 틈을 둔다.
            for (int i = 0; i < 18; ++i)
            {
                if (i is 3 or 8 or 9 or 14) continue;
                int j = i + (int)theme;
                float x = i * 10 - 85, y = (j * 13 + j * j * 5) % 39 - 10, z = j * 7 % 23 - 11;
                float r = 2.8f + (i * 3 % 5) * .59f;
                var p = new Vector3(x, y, z);
                int paint = j % 3, light = night ? 4 + i % 4 : 3 + i % 3;
                // 긴 건물 열을 끊고 테마별 지붕선을 만든다. 바깥 두 그룹은 셋씩 모으고
                // 가운데는 트여 있어 다음 점프 지점 위로 지붕과 안테나가 솟지 않는다.
                bool feature = i is 0 or 2 or 5 or 7 or 11 or 13 or 16;
                if (feature)
                    Rooftop(m, theme, p, r, i);
                else if (theme == CourseTheme.Candy)
                {
                    // 원경에는 돔의 매끈한 곡면과 크림 띠가 보이는 아이스바 형태를 남긴다.
                    m.Lathe(p, 8, (-66, r, paint), (-4.7f, r, paint), (-3.3f, r + .15f, 6),
                        (-1, r, paint), (0, r + .6f, light), (2, r + .35f, light),
                        (3 + i % 3, .5f * r, light), (3.4f + i % 3, 0, light));
                }
                else if (theme == CourseTheme.Bubble)
                {
                    m.Ring(paint, p - Vector3.up * 33, r, 0, 66, default, 8);
                    m.Oval(light, p, new Vector3(r + .6f, 3 + i % 3, r + .6f), 8, 4);
                    m.Ring(6, p - Vector3.up * 4, r + .15f, 0, 1.4f, default, 8);
                }
                else if (!night)
                {
                    // 밑면과 창틀을 생략해 야경이 아닌 곳은 같은 예산으로 둥근 안테나 탑을 만든다.
                    m.Lathe(p, 8, (-66, r, paint), (-8, r, paint), (-6.8f, r, light),
                        (-1.9f, r, paint), (0, r * .86f, light), (2.6f, r * .56f, 1), (3, 0, 1));
                }
                else
                {
                    m.Box(paint, p - Vector3.up * 33, new Vector3(2*r, 66, 7));
                    m.Box(1, p + Vector3.up * 1.5f, new Vector3(r, 3, 5));
                    for (int row = 0; row < 7; row += 2)
                        m.Box(row % 3 == 0 ? light : 3, p + new Vector3(0, -2 - row * 2.7f, 3.51f),
                            new Vector3(1.5f * r, .86f, .18f));
                }
                if (!feature && j % 3 == 0)
                {
                    m.Box(0, p + Vector3.up * 6, new Vector3(.8f, 13, .8f));
                    m.Oval(7, p + Vector3.up * 12.5f, Vector3.one * 1.15f, 8, 4);
                }
                if (i % 4 == 0)
                {
                    var bank = new Vector3(x + 8, -21 + i, 16);
                    m.Oval(night ? 2 : 5, bank, new Vector3(22, 4, 7));
                    m.Oval(night ? 3 : 6, bank + Vector3.up * 3, new Vector3(13, 5, 7));
                }
            }
            return m.Finish("DistantDistrict");
        }

        private static void Rooftop(ToyMould m, CourseTheme theme, Vector3 p, float r, int id)
        {
            // 실루엣이 읽히는 외곽선에 정점을 쓰고 멀리서 보이지 않는 면은 열어 둔다.
            switch (theme)
            {
                case CourseTheme.Candy:
                    // 과자 가게를 내려다보는 리본 모양 지붕과 체리.
                    m.Lathe(p, 9, (-64, r, 0), (-8, r, 2), (-5, r + 2, 3), (-4, r + 2, 1),
                        (-3, r + 1.6f, 6), (0, r + 1, 6), (3, r * .41f, 3), (4, 0, 3));
                    m.Oval(1, p + Vector3.up * 4.24f, Vector3.one * 1.94f, 8, 5);
                    m.Spar(0, p + Vector3.up * 5, p + new Vector3(id % 2 == 0 ? 2 : -2, 8, 0), .64f);
                    break;
                case CourseTheme.Clockwork:
                    // 청록빛 구리 돔과 천체 관측 고리.
                    m.Lathe(p, 10, (-61, r, 0), (-8, r, 1), (-7, r + 1, 2), (-6, r + 1, 4),
                        (-2, r + 1, 2), (-1, r + 2, 4), (2, r + 1, 5), (5, r * .4f, 5), (8, 0, 4));
                    m.Hoop(3, p + Vector3.up * 9, 2.12f, .68f, 12);
                    m.Box(4, p + new Vector3(0, -19, r), new Vector3(1.2f, 18, .5f));
                    break;
                case CourseTheme.Bubble:
                    // 수면에서 둥글게 솟은 버섯 산호와 그 위의 방울.
                    m.Lathe(p, 10, (-53, r, 0), (-12, r * .65f, 1), (-5, r * .68f, 2),
                        (-3, r + 2, 3), (-2, r + 2, 6), (1, r + 1.2f, 5), (3, 0, 5));
                    m.Oval(4, p + Vector3.up * 8, Vector3.one * 2.58f);
                    m.Oval(6, p + new Vector3(-1, 9, 1.62f), Vector3.one, 8, 4);
                    break;
                case CourseTheme.Midnight when id % 2 == 0:
                    // 각진 전광판 사이의 원형 공연장. 네온 띠는 무대의 실루엣에만 남긴다.
                    float w = r * 1.3f;
                    m.Lathe(p, 8, (-65, r, 0), (-14, r, 0), (-13, w, 1), (-12, w, 7),
                        (-8, w, 1), (-7, w, 4), (-3, w, 1), (-2, w, 7), (1.5f, w, 1),
                        (3, w, 4), (4.75f, r, 1), (5.48f, 0, 1));
                    m.Hoop(7, p + Vector3.up * 8, 2.39f, .65f, 10);
                    break;
                case CourseTheme.Midnight:
                    // 번갈아 밀린 층과 사각 네온 간판이 밤의 작업장을 감싼다.
                    m.Box(0, p - Vector3.up * 34, new Vector3(r * 2, 62, 7));
                    for (int k = 0; k < 4; k++)
                    {
                        var deck = p + new Vector3(k % 2 == 0 ? -1 : 1, 3 - 5 * k, 0);
                        m.Box(1, deck, new Vector3(r * 2.5f, 4.97f, 8));
                        m.Box((id + k) % 2 == 1 ? 4 : 7, deck, new Vector3(r * 2.56f, .48f, 8.1f));
                    }
                    m.Box(7, p + Vector3.up * 8, new Vector3(5, 5, 1.2f), Vector3.forward * 45);
                    m.Box(0, p + Vector3.up * 8, new Vector3(3, 3, 1.5f), Vector3.forward * 45);
                    break;
                case CourseTheme.Scrap:
                    // 용광로 굴뚝의 좁은 허리와 그 위의 연기.
                    m.Lathe(p, 9, (-62, 2 * r, 0), (-24, r + 2, 1), (-11, r, 2), (-8, r, 7),
                        (-4, r + 1, 1), (-3, r + 1, 4), (-1, r + 1.4f, 0), (0, r - .45f, 4));
                    for (int i = 0; i < 3; i++)
                        m.Oval(i == 0 ? 3 : 1, p + new Vector3(i * i, 4 + 4 * i, 0), Vector3.one * (i + 2.49f), 8, 4);
                    break;
                case CourseTheme.Express:
                    // 공항 관제탑과 방향 지시등.
                    m.Lathe(p, 10, (-62, r, 0), (-9, r, 1), (-7, r + 2, 6), (-6, r + 2, 7),
                        (-2, r + 3, 2), (-1, r + 3, 0), (0, r + 2, 6), (.22f, 0, 6));
                    m.Spar(1, p, p + Vector3.up * 7, .71f);
                    m.Oval(7, p + Vector3.up * 7, Vector3.one * 1.47f, 8, 4);
                    break;
                default:
                    // 공장의 급수 탑과 감속기.
                    m.Lathe(p, 10, (-64, r, 0), (-17, r, 0), (-14, r + 2, 1), (-8, r + 2, 2),
                        (-7, r + 2, 6), (-4, r + 2, 2), (-2, r + 1, 6), (-1, 0, 6));
                    m.Hoop(4, p + Vector3.up * 2, 3.28f, 1.19f, 12);
                    break;
            }
        }

        internal static Mesh Basin(CourseTheme theme)
        {
            var m = new ToyMould();
            if (theme == CourseTheme.Bubble || theme == CourseTheme.Scrap)
            {
                // 수면·용광로 위로 4~5미터만 내민다. 낙하 판정이나 회귀 발판 앞을 가리지 않는다.
                bool reef = theme == CourseTheme.Bubble;
                for (int i = 0; i < 7; ++i)
                {
                    var p = new Vector3(i * 17 - 51, 16, i * 11 % 39 - 20);
                    if (reef)
                    {
                        m.Oval(2, p, new Vector3(6, 2.5f, 4));
                        for (int j = -1; j <= 1; ++j)
                        {
                            var stalk = p + new Vector3(j * 2.2f, 2.5f, -1);
                            m.Spar(7, stalk - Vector3.up * 2, stalk + new Vector3(j, 1, 0), .65f);
                            m.Oval(j == 0 ? 5 : 7, stalk + new Vector3(j, 1, 0), new Vector3(.95f, 1.43f, 1), 8, 4);
                        }
                    }
                    else
                    {
                        m.Ring(0, p, 4.8f, 0, 4.1f, default, 7);
                        m.Ring(2, p + Vector3.up * 2, 4.3f, 0, 1.2f, default, 7);
                        m.Ring(0, p + Vector3.up * 3.4f, 2.1f, 1.56f, 3.5f, default, 8);
                        m.Ring(4, p + Vector3.up * 4.68f, 2.22f, 1.43f, .48f, default, 8);
                    }
                }
                return m.Finish("LowerCloudPort");
            }
            bool dusk = theme == CourseTheme.Midnight || theme == CourseTheme.Clockwork;
            for (int i = 0; i < 15; i++)
            {
                var p = new Vector3(i % 5 * 23 - 46, i * 13 % 17 - 10, i / 5 * 23 - 23 + (i * 5 % 9));
                if (i % 4 == 1)
                {
                    // 구름 아래로 보이는 보일러와 배관.
                    m.Ring(0, p, 7, 0, 15, default, 10);
                    m.Ring(2, p + Vector3.up * 7, 7.7f, 5.7f, 2, default, 10);
                    m.Ring(4, p + Vector3.up * 7.5f, 5.2f, 4.1f, 1.23f, default, 10);
                    for (int k = 0; k < 3; ++k)
                        m.Box(1, p + new Vector3(k * 2.3f - 2.3f, -2, -22), new Vector3(2, 2, 41));
                }
                else
                {
                    m.Oval(dusk ? 1 : 5, p, new Vector3(17, 4, 12), 10, 4);
                    m.Oval(dusk ? 2 : 6, p + new Vector3(5, 2, -3), new Vector3(10, 4, 7), 10, 4);
                    m.Oval(dusk ? 3 : 6, p + new Vector3(-4, 2, 1), new Vector3(8, i % 5 + 3, 7));
                }
            }
            return m.Finish("LowerCloudPort");
        }

        internal static Mesh Courier()
        {
            var m = new ToyMould();
            m.Oval(6, Vector3.zero, new Vector3(2.1f, 2.2f, 4.8f), 12, 8);
            for (int s = -1; s <= 1; s += 2)
            {
                var p = Vector3.forward * (s * 1.48f);
                m.Ring(2, p, 2.16f, 1.84f, .48f, Face, 14);
                m.Spar(0, p, new Vector3(0, -3, s), .19f);
                m.Box(7, new Vector3(s * 1.58f, 0, -4), new Vector3(2.4f, .28f, 1.6f), Vector3.up * (18 * s));
            }
            m.Box(4, new Vector3(0, 1, -4), new Vector3(.32f, 2.66f, 1.6f), Vector3.right * -25);
            m.Box(0, Vector3.down * 3, new Vector3(1.76f, 1.53f, 3.2f), default, true);
            m.Box(4, Vector3.down * 2.9f, new Vector3(1.84f, .49f, 3.26f));
            m.Oval(7, Vector3.forward * 4.7f, Vector3.one * .58f);
            return m.Finish("ParcelAirship");
        }

        internal static Mesh Monument(CourseTheme theme)
        {
            var m = new ToyMould();
            switch (theme)
            {
                case CourseTheme.Candy:
                    // 회전목마 위에 얹은 초콜릿과 두꺼운 딸기 설탕 고리.
                    m.Ring(0, Vector3.zero, 10, 4, 4.6f, Face, 32);
                    m.Ring(2, Vector3.forward * 2, 10.2f, 3.8f, 2.1f, Face, 32);
                    for (int i = 0; i < 23; i++)
                    {
                        float a = i * Mathf.PI * 2 / 23, r = 5.3f + i * 7 % 4;
                        m.Box(3 + i % 5, new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 3.13f),
                            new Vector3(1.8f, .59f, .57f), Vector3.forward * (i * 52));
                    }
                    m.Oval(1, new Vector3(-2, 10, 0), Vector3.one * 2.7f);
                    m.Spar(0, new Vector3(-2, 11, 0), new Vector3(-.3f, 15, 0), .53f);
                    break;
                case CourseTheme.Clockwork:
                    // 황동 천구의와 별자리 눈금.
                    m.Oval(5, Vector3.zero, Vector3.one * 4.3f, 16, 10);
                    for (int i = 0; i < 3; ++i)
                        m.Ring(i + 2, Vector3.zero, 7 + i * 2, 6.1f + i * 2, .83f,
                            new Vector3(20 + i * 35, 0, 34 - 14 * i), 32);
                    for (int i = 0; i < 12; i++)
                    {
                        float a = i * Mathf.PI / 6;
                        m.Oval(i % 3 == 0 ? 6 : 4, new Vector3(11 * Mathf.Cos(a), 11 * Mathf.Sin(a), 0),
                            Vector3.one * (i % 3 == 0 ? 1.4f : .68f), 8, 4);
                    }
                    break;
                case CourseTheme.Bubble:
                    Whale(m);
                    return m.Finish("CloudWhale");
                case CourseTheme.Midnight:
                    // 불이 들어온 고양이 네온 간판.
                    m.Bolster(0, Vector3.zero, new Vector3(18, 13, 6));
                    m.Bolster(1, Vector3.forward * 2, new Vector3(16, 11, 3));
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var ear = new Vector3(s * 6, 6, 0);
                        m.Box(0, ear, new Vector3(6, 6, 4), Vector3.forward * 45);
                        m.Box(7, ear + Vector3.forward * 2, new Vector3(4, 4, 1), Vector3.forward * 45);
                        m.Ring(4, new Vector3(s * 3.6f, 1, 3.5f), 1.6f, .84f, 1, Face);
                        for (int i = 0; i < 2; i++)
                            m.Box(5, new Vector3(s * 8.3f, -1 - 1.7f * i, 3.5f), new Vector3(6, .45f, .6f), Vector3.forward * (s * (10 - i * 20)));
                        m.Spar(7, new Vector3(s * 2, -3, 3.6f), new Vector3(0, -2, 3.6f), .55f);
                    }
                    break;
                case CourseTheme.Express:
                    m.Ring(0, Vector3.zero, 9, 7.1f, 2.6f, Face, 28);
                    m.Ring(4, Vector3.forward, 8.7f, 7.4f, 1.28f, Face, 28);
                    for (int s = -1; s <= 1; s += 2)
                        for (int i = 0; i < 3; i++)
                            m.Box(i == 0 ? 6 : 3, new Vector3(s * (11 - i), 3 - 1.9f * i, 0),
                                new Vector3(13 - i * 2, 1.48f, 2), Vector3.forward * (13 * s));
                    m.Box(7, Vector3.zero, new Vector3(5, 5, 3), Vector3.forward * 45);
                    m.Box(4, Vector3.zero, new Vector3(1, 15, 1));
                    break;
                case CourseTheme.Scrap:
                    Crane(m);
                    break;
                default:
                    // 스카이 팩토리의 출하용 장난감 로켓.
                    m.Oval(6, Vector3.zero, new Vector3(5, 13, 5), 16, 12);
                    m.Oval(7, Vector3.up * 9, new Vector3(3.8f, 5.5f, 3.8f), 12, 8);
                    m.Ring(1, Vector3.up * 5, 4.71f, 3.4f, 1.3f);
                    m.Ring(0, new Vector3(0, 0, 4.9f), 2.75f, 0, 1.2f, Face);
                    m.Ring(3, new Vector3(0, 0, 5.45f), 2, 0, .6f, Face);
                    for (int s = -1; s <= 1; s += 2)
                        m.Bolster(7, new Vector3(s * 4.7f, -7, 0), new Vector3(3.5f, 9, 3), Vector3.forward * (25 * s));
                    break;
            }
            m.Ring(0, Vector3.down * 27, 4.7f, 0, 34, default, 10);
            m.Ring(1, Vector3.down * 12, 8.8f, 0, 4);
            m.Ring(4, Vector3.down * 10, 9.1f, 0, .89f);
            for (int i = 0; i < 3; ++i)
                m.Ring(2, Vector3.down * (18 + i * 8), 5.7f - i * .2f, 0, 1.9f, default, 10);
            return m.Finish("DistrictLandmark");
        }

        private static void Whale(ToyMould m)
        {
            m.Oval(1, Vector3.zero, new Vector3(11, 6.3f, 6), 16, 10);
            m.Oval(6, new Vector3(-2, -2, 0), new Vector3(8.9f, 5, 5.8f), 16, 10);
            for (int s = -1; s <= 1; s += 2)
            {
                m.Oval(0, new Vector3(-6, .5f, s * 4.85f), Vector3.one * .98f);
                m.Oval(6, new Vector3(-6, .75f, s * 5.67f), Vector3.one * .39f);
                m.Oval(2, new Vector3(1, -3.6f, s * 6), new Vector3(4.9f, 1.3f, 2.6f));
                m.Oval(3, new Vector3(13, 3.8f, s * 2.5f), new Vector3(3, .9f, 3.7f));
            }
            m.Spar(1, Vector3.right * 8, new Vector3(13, 4, 0), 3.2f);
            for (int i = 0; i < 6; i++)
                m.Oval(i % 2 == 0 ? 3 : 5, new Vector3(-4 + Mathf.Sin(i * 1.7f) * i, 8 + i * 1.6f, 0), Vector3.one * (1.9f - i * .2f));
        }

        private static void Crane(ToyMould m)
        {
            m.Box(2, new Vector3(-4, 0, 0), new Vector3(4, 25, 4));
            for (int i = 0; i < 7; i++)
                m.Box(4, new Vector3(-4, i * 3 - 8, 2), new Vector3(4, .88f, .9f), Vector3.forward * (i % 2 == 0 ? -35 : 35));
            m.Box(4, new Vector3(1, 11, 0), new Vector3(26, 3, 3));
            m.Box(0, new Vector3(-10, 11, 0), new Vector3(5, 6, 6));
            m.Box(0, new Vector3(10, 6, 0), new Vector3(.63f, 10, .63f));
            m.Ring(7, new Vector3(10, -1, 0), 4, 2, 3, Face);
            m.Box(1, new Vector3(10, -7, 0), new Vector3(7, 5, 6), Vector3.forward * -8);
            m.Box(4, new Vector3(10, -7, 0), new Vector3(1, 5.2f, 6.15f), Vector3.forward * -8);
        }
    }
}
