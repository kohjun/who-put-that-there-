using UnityEngine;

namespace WhoPutThatThere
{
    // 원경은 충돌체, 조명 컴포넌트나 물리 본 없이 고정 메시와 한 개의 운동축으로 만든다.
    internal static class DistrictModels
    {
        private static readonly Vector3 Face = new Vector3(90, 0, 0);

        public static void Fill(CourseTheme theme, ToyMould shell, ToyMould motion, CourseProfile profile)
        {
            switch (theme)
            {
                case CourseTheme.Candy: SweetShop(shell, motion, profile); break;
                case CourseTheme.Clockwork: Clock(shell, motion, profile); break;
                case CourseTheme.Bubble: Reef(shell, motion); break;
                case CourseTheme.Midnight: Arcade(shell, motion, profile); break;
                case CourseTheme.Express: Rail(shell, motion, profile); break;
                case CourseTheme.Scrap: Smelter(shell, motion, profile); break;
            }
        }

        private static void SweetShop(ToyMould shop, ToyMould mint, CourseProfile profile)
        {
            // 마카롱 단면과 휘핑 크림, 회전하는 사탕 간판.
            for (int i = 0; i < 5; ++i)
            {
                int color = i == 2 ? 6 : i % 2 == 0 ? 2 : 1;
                shop.Ring(color, Vector3.down * (12 - i), i == 2 ? 6.7f : 7, 0, 1);
            }
            shop.Ring(3, Vector3.down * 7, 6.65f, 0, 1.25f);
            shop.Ring(6, Vector3.down * 6.26f, 6.95f, 0, .55f);
            for (int i = 0; i < 18; i++)
            {
                float a = i * Mathf.PI / 9;
                var p = new Vector3(6.55f * Mathf.Cos(a), -6.74f - .45f * Mathf.Sin(3*a), 6.55f * Mathf.Sin(a));
                shop.Oval(6, p, new Vector3(.6f, 1.48f, .6f), 8, 5);
            }
            for (int sign = -1; sign <= 1; sign += 2)
            {
                var p = new Vector3(sign * 4.5f, -4, -1);
                // 여섯 가게의 사탕 막대는 줄무늬 사이에 가려진 뚜껑 14장을 만들지 않는다.
                // 양 끝만 닫고 옆면에서만 색을 바꿔 줄 수와 높이를 그대로 유지한다.
                const float radius = .76f;
                shop.Lathe(p, 16, (-2.2f, 0, 6), (-2.2f, radius, 6),
                    (.5f, radius, 6), (1.5f, radius, 4), (2.5f, radius, 6), (3.5f, radius, 4),
                    (4.5f, radius, 6), (5.5f, radius, 4), (6.5f, radius, 6), (7.5f, radius, 4), (7.5f, 0, 4));
            }
            // 직선 경주에는 사탕을 감싼 양쪽 포장지, 본선은 원뿔 모양 과자와 체리 두 알.
            if (profile == CourseProfile.Sprint)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    var knot = new Vector3(4.66f * side, 0, -1.1f);
                    for (int f = -1; f <= 1; ++f)
                        shop.Bolster(f == 0 ? 6 : 5, knot + new Vector3(side * 2, f * 1.24f, 0),
                            new Vector3(5.1f, 2.1f, 1.4f), new Vector3(0, 0, side * f * 29));
                    shop.Oval(1, knot, Vector3.one * 1.3f);
                }
            }
            else
            {
                shop.Lathe(Vector3.zero, 16, (-20, 0, 1), (-13, 6.35f, 5), (-12.2f, 6.5f, 7));
                for (int side = -1; side <= 1; side += 2)
                {
                    var cherry = new Vector3(side*4.5f, 4, -1);
                    shop.Oval(1, cherry, Vector3.one*1.72f);
                    shop.Cord(0, cherry, cherry + new Vector3(-side*2, 3, 0), .46f);
                }
            }
            shop.Ring(6, Vector3.down * 3, .44f, 0, 6);
            mint.Ring(1, Vector3.zero, 4.25f, 0, 1.6f, Face, 32);
            mint.Ring(6, Vector3.forward * .85f, 3.9f, 0, .18f, Face, 32);
            for (int i = 0; i < 11; i++)
            for (int j = 0; j < 6; j++)
            {
                float a = i * 32.72727f + j * 14;
                var r = Quaternion.Euler(0, 0, a);
                mint.Bolster(2, r * new Vector3(0, .65f + j * .53f, .96f + .02f*j),
                    new Vector3(.45f + .14f*j, .84f, .14f), new Vector3(0, 0, a+35));
            }
            mint.Ring(7, Vector3.forward * 1.06f, .65f, 0, .3f, Face);
        }

        private static void Clock(ToyMould clock, ToyMould hands, CourseProfile profile)
        {
            clock.Bolster(0, new Vector3(0,-11,-4), new Vector3(11,34,6));
            for (int i = -1; i <= 1; i += 2)
            {
                clock.Ring(2, new Vector3(i * 5, -10, -2), .89f, 0, 33, sides: 12);
                clock.Ring(4, new Vector3(i * 5, 6, -2), 1.12f, 0, 1.2f, sides: 10);
            }
            for (int i = 0; i < 4; i++)
            {
                clock.Bolster(3, new Vector3(0,6+i,-4), new Vector3(12-2*i,1,7));
                clock.Box(1, new Vector3(0,-8-5*i,-.8f), new Vector3(6,4,1));
                clock.Bolster(5, new Vector3(0,-8-5*i,-.2f), new Vector3(3.8f,2,.2f));
            }
            // 상승 코스의 천문대는 높은 궤도 고리, 회전교는 계단식 지붕 위 양쪽 제동기.
            var roof = new Vector3(0, 9, -4);
            if (profile == CourseProfile.Ascent)
            {
                clock.Hoop(4, roof + Vector3.up * 3.3f, 3.5f, .46f, 20);
                clock.Oval(5, roof + Vector3.up * 3.3f, Vector3.one * 1.9f);
                clock.Cord(3, roof, roof + Vector3.up * 6.8f, .6f);
            }
            else if (profile == CourseProfile.Transit)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    clock.Cord(2, roof + Vector3.down, roof + new Vector3(6*side, 3, 0), 2);
                    clock.Oval(4, roof + new Vector3(6*side, 3, 0), Vector3.one*1.6f);
                }
            }
            else clock.Lathe(roof, 12, (-1, 3.2f, 2), (0, 3.2f, 4), (3, 2, 5), (5, 0, 5));
            clock.Ring(3, Vector3.zero, 6.48f, 0, 1.85f, Face, 36);
            clock.Ring(6, Vector3.forward, 5.7f, 0, .32f, Face, 36);
            clock.Ring(4, Vector3.forward * 1.25f, 5.9f, 5.62f, .5f, Face, 36);
            for (int i = 0; i < 12; i++)
            {
                var a = new Vector3(0, 0, i * 30);
                clock.Box(0, Quaternion.Euler(a) * new Vector3(0, 4.8f, 1.36f),
                    new Vector3(i % 3 == 0 ? .64f : .32f, 1, .23f), a);
            }
            clock.Bolster(2, new Vector3(-1.1f, .83f, 1.55f), new Vector3(.6f,3.85f,.3f), new Vector3(0,0,53));
            hands.Bolster(0, new Vector3(0,1.58f,1.95f), new Vector3(.41f,5.67f,.29f));
            hands.Ring(7, Vector3.forward * 2.15f, .68f, 0, .62f, Face);
        }

        private static void Reef(ToyMould reef, ToyMould bubbles)
        {
            // 산호초 뿌리와 Y자로 갈라지는 산호. 방울이 올라오는 중앙은 비워 둔다.
            reef.Lathe(Vector3.zero, 16, (-20, 0, 0), (-16, 3, 1), (-13, 3.6f, 2), (-10, 6, 0), (-8, 6, 0));
            for (int side = -1; side <= 1; side += 2)
            {
                var root = new Vector3(side * 4, -10, -2);
                var fork = new Vector3(side * 7, -5, -2);
                reef.Cord(7, root, fork, 2);
                reef.Cord(7, fork, fork + new Vector3(side * .45f, 6, 0), 1.58f);
                reef.Cord(7, fork, fork + new Vector3(side * 2.5f, 2, 0), 1.34f);
                reef.Cord(7, fork + new Vector3(side * 2.5f, 2, 0), fork + new Vector3(side * 2.5f, 4.5f, 0), 1.34f);
                reef.Oval(6, fork + new Vector3(side * .45f, 6, 0), Vector3.one, 8, 5);
            }
            reef.Ring(1, Vector3.down * 8.5f, 6.6f, 0, 1.4f);
            reef.Ring(6, Vector3.down * 7.6f, 6.8f, 0, .5f);
            reef.Ring(2, Vector3.down * 7.35f, 6.4f, 0, .24f);
            for (int i = 0; i < 6; i++)
            {
                float a = Mathf.PI * i / 3;
                var p = new Vector3(4.6f * Mathf.Sin(a), -7.26f, 4.6f * Mathf.Cos(a));
                int color = i % 2 == 0 ? 7 : 5;
                float h = (i*7)%4 + 1;
                reef.Ring(color, p + Vector3.up * h/2, .8f, .5f, h, sides: 12);
                reef.Ring(6, p + Vector3.up * h, 1, .5f, .45f, sides: 12);
                float r = .84f + i * .16f;
                var b = p + Vector3.up * (6 + i * 1.41f);
                bubbles.Ring(i % 2 == 0 ? 4 : 5, b, r, r-.22f, .4f, Face);
                bubbles.Ring(6, b + new Vector3(-.47f, .55f, .25f)*r, r*.19f, 0, .2f, Face, 10);
                bubbles.Ring(3, b + Vector3.up * (r+.97f), .48f, .31f, .24f, Face, 12);
            }
        }

        private static void Arcade(ToyMould block, ToyMould sign, CourseProfile profile)
        {
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * 5.9f, top = profile == CourseProfile.Transit
                    ? (i == 1 ? 11 : -2) : (i == 0 ? 6 : i == 1 ? -4 : 10);
                block.Bolster(i, new Vector3(x, top - 15, -1), new Vector3(5.84f, 30, 7));
                block.Box(4 + i, new Vector3(x, top, -1), new Vector3(5.2f,.45f,6.55f));
                block.Ring(0, new Vector3(x, top + 1.5f, -1), .12f, 0, 3, sides: 8);
                block.Ring(7, new Vector3(x, top + 3, -1), .31f, 0, .75f, sides: 8);
                for (int j = 0; j < 12; ++j)
                for (int k = 0; k < 3; ++k)
                {
                    if ((j*17+i*11+k*7)%5 < 2) continue;
                    block.Box(k == 1 ? 5 : 4, new Vector3(x + (k-1)*1.45f,top-1-j*2.3f,2.55f), new Vector3(1,1.36f,.3f));
                }
            }
            if (profile == CourseProfile.Transit)
            {
                for (int s = -1; s <= 1; s += 2)
                    block.Cord(7, new Vector3(8*s, -3, -1), new Vector3(s, 8, -1), 1.12f);
            }
            else block.Hoop(4, new Vector3(0, 3, -1), 6, .6f, 18, 0, 180);
            block.Box(0, new Vector3(0, -2, 3), new Vector3(1.45f, 6, 2));
            sign.Bolster(0, new Vector3(0,0,4), new Vector3(7,8,.8f));
            sign.Ring(7, new Vector3(0,.18f,4.55f), 3, 2.63f, .4f, Face, 26);
            for (int s = -1; s <= 1; s += 2)
                sign.Bolster(4, new Vector3(s * .96f,.24f,4.55f), new Vector3(.59f,2,.55f));
        }

        private static void Rail(ToyMould bridge, ToyMould train, CourseProfile profile)
        {
            if (profile == CourseProfile.Transit)
            {
                bridge.Hoop(7, new Vector3(0, -1, -3.1f), 11.5f, .93f, 18, 0, 180);
                for (int side = -1; side <= 1; side += 2)
                    bridge.Box(1, new Vector3(11.5f * side, -1.2f, -2.36f), new Vector3(2.2f, 1.3f, 3.52f));
                for (int i = -2; i <= 2; ++i)
                    bridge.Spar(6, new Vector3(i*4, -1, -2), new Vector3(i*4, Mathf.Sqrt(11.5f * 11.5f - i * i * 16) - 1, -3.1f), .58f);
            }
            else
            {
                bridge.Hoop(3, new Vector3(0, -10, 0), 8, 1.48f, 16, 0, 180);
                for (int s = -1; s <= 1; s += 2)
                    bridge.Spar(2, new Vector3(8*s, -7, 0), new Vector3(12*s, -1, 0), 1.2f);
            }
            bridge.Box(0, Vector3.down * 1.4f, new Vector3(26, 1, 4.5f));
            for (int i = -1; i <= 1; i += 2)
            {
                bridge.Box(4, new Vector3(0,-.7f,i*1.75f), new Vector3(26,.4f,.48f));
                bridge.Box(1, new Vector3(i*8,-12,0), new Vector3(3,21,3));
                bridge.Bolster(2, new Vector3(i*8,-3,0), new Vector3(8,3,3));
            }
            for (int i = -1; i <= 1; i += 2)
            {
                var car = Vector3.right * (3.71f*i);
                train.Bolster(6, car + Vector3.up * 2, new Vector3(7.3f,4.15f,4));
                train.Box(2, car + Vector3.up * .76f, new Vector3(7.4f,.45f,4.1f));
                train.Bolster(7, car + Vector3.up * 4.18f, new Vector3(6.5f,.46f,3.5f));
                for (int j = -1; j <= 1; ++j)
                {
                    train.Box(1, car + new Vector3(j*2,2.43f,2), new Vector3(1.5f,1.71f,.3f));
                    train.Bolster(3, car + new Vector3(j*2,2.43f,2.16f), new Vector3(1.21f,1.47f,.18f));
                    train.Ring(0, car + new Vector3(j*2,0,1.76f), .71f, 0, .64f, Face);
                }
            }
        }

        private static void Smelter(ToyMould forge, ToyMould cog, CourseProfile profile)
        {
            for (int i = 0; i < 6; ++i)
            {
                float size = 18 - i * 2;
                forge.Bolster(i % 3, new Vector3(0,-13+i*2.15f,-2), new Vector3(size,3.6f,size*.74f),
                    new Vector3(0,24*i,0));
            }
            for (int i = -1; i <= 1; i += 2)
            {
                float top = profile == CourseProfile.Descent ? 4 : 10 + i * 2;
                forge.Lathe(new Vector3(i*4, 0, -4), 16, (-6, 2.4f, 0), (-2, 2.84f, 1),
                    (0, 2.45f, 7), (top*.5f, 1.75f, 1), (top*.74f, 1.98f, 3),
                    (top-.5f, 2.3f, 1), (top, 2.52f, 4), (top+.12f, 1.72f, 5), (top-2, 0, 0));
                if (profile == CourseProfile.Descent)
                {
                    var root = new Vector3(4*i, -4, -6);
                    forge.Cord(1, root, root + new Vector3(4*i, 14, 0), 2);
                    forge.Cord(4, root + new Vector3(4*i, 14, 0), root + new Vector3(-4*i, 10, 0), 1.34f);
                }
            }
            forge.Ring(0, Vector3.zero, 4.09f, 0, 4, Face);
            cog.Ring(4, Vector3.forward * 3, 4.95f, 3.76f, 1.67f, Face);
            cog.Ring(1, Vector3.forward * 3, 1.65f, 0, 1.8f, Face);
            for (int i = 0; i < 12; ++i)
            {
                var a = new Vector3(0,0,30*i);
                var rot = Quaternion.Euler(a);
                cog.Box(4, rot * new Vector3(0,5.2f,3), new Vector3(1.47f,1.6f,1.65f), a);
                if (i % 2 == 0) cog.Box(3, rot * new Vector3(0,2.7f,3), new Vector3(.61f,3,1.53f), a);
            }
        }
    }
}
