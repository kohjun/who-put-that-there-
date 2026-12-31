using UnityEngine;

namespace WhoPutThatThere
{
    // 원경은 충돌체, 조명 컴포넌트나 물리 본 없이 고정 메시와 한 개의 운동축으로 만든다.
    internal static class DistrictModels
    {
        private static readonly Vector3 Face = new Vector3(90, 0, 0);

        public static void Fill(CourseTheme theme, ToyMould shell, ToyMould motion)
        {
            switch (theme)
            {
                case CourseTheme.Candy: SweetShop(shell, motion); break;
                case CourseTheme.Clockwork: Clock(shell, motion); break;
                case CourseTheme.Bubble: Reef(shell, motion); break;
                case CourseTheme.Midnight: Arcade(shell, motion); break;
                case CourseTheme.Express: Rail(shell, motion); break;
                case CourseTheme.Scrap: Smelter(shell, motion); break;
            }
        }

        private static void SweetShop(ToyMould shop, ToyMould mint)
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
                shop.Box(6, p, new Vector3(.72f, 2.5f, .72f), default, true);
            }
            for (int sign = -1; sign <= 1; sign += 2)
            {
                var p = new Vector3(sign * 4.5f, -4, -1);
                // 여섯 가게의 사탕 막대는 줄무늬 사이에 가려진 뚜껑 14장을 만들지 않는다.
                // 양 끝만 닫고 옆면에서만 색을 바꿔 줄 수와 높이를 그대로 유지한다.
                const float radius = .76f;
                shop.Lathe(p, 16, (-.5f, 0, 6), (-.5f, radius, 6),
                    (.5f, radius, 6), (1.5f, radius, 4), (2.5f, radius, 6), (3.5f, radius, 4),
                    (4.5f, radius, 6), (5.5f, radius, 4), (6.5f, radius, 6), (7.5f, radius, 4), (7.5f, 0, 4));
            }
            shop.Ring(6, Vector3.down * 3, .44f, 0, 6);
            mint.Ring(1, Vector3.zero, 4.25f, 0, 1.6f, Face, 32);
            mint.Ring(6, Vector3.forward * .85f, 3.9f, 0, .18f, Face, 32);
            for (int i = 0; i < 11; i++)
            for (int j = 0; j < 6; j++)
            {
                float a = i * 32.72727f + j * 14;
                var r = Quaternion.Euler(0, 0, a);
                mint.Box(2, r * new Vector3(0, .65f + j * .53f, .96f + .02f*j),
                    new Vector3(.45f + .14f*j, .84f, .14f), new Vector3(0, 0, a+35), true);
            }
            mint.Ring(7, Vector3.forward * 1.06f, .65f, 0, .3f, Face);
        }

        private static void Clock(ToyMould clock, ToyMould hands)
        {
            clock.Box(0, new Vector3(0,-11,-4), new Vector3(11,34,6), default, true);
            for (int i = -1; i <= 1; i += 2)
            {
                clock.Ring(2, new Vector3(i * 5, -10, -2), .89f, 0, 33);
                clock.Ring(4, new Vector3(i * 5, 6, -2), 1.12f, 0, 1.2f);
            }
            for (int i = 0; i < 4; i++)
            {
                clock.Box(3, new Vector3(0,6+i,-4), new Vector3(12-2*i,1,7), default, true);
                clock.Box(1, new Vector3(0,-8-5*i,-.8f), new Vector3(6,4,1), default, true);
                clock.Box(5, new Vector3(0,-8-5*i,-.2f), new Vector3(3.8f,2,.2f), default, true);
            }
            clock.Ring(3, Vector3.zero, 6.48f, 0, 1.85f, Face, 36);
            clock.Ring(6, Vector3.forward, 5.7f, 0, .32f, Face, 36);
            clock.Ring(4, Vector3.forward * 1.25f, 5.9f, 5.62f, .5f, Face, 36);
            for (int i = 0; i < 12; i++)
            {
                var a = new Vector3(0, 0, i * 30);
                clock.Box(0, Quaternion.Euler(a) * new Vector3(0, 4.8f, 1.36f),
                    new Vector3(i % 3 == 0 ? .64f : .32f, 1, .23f), a);
            }
            clock.Box(2, new Vector3(-1.1f, .83f, 1.55f), new Vector3(.6f,3.85f,.3f), new Vector3(0,0,53), true);
            hands.Box(0, new Vector3(0,1.58f,1.95f), new Vector3(.41f,5.67f,.29f), default, true);
            hands.Ring(7, Vector3.forward * 2.15f, .68f, 0, .62f, Face);
        }

        private static void Reef(ToyMould reef, ToyMould bubbles)
        {
            reef.Ring(0, Vector3.down * 10, 6, 0, 3);
            reef.Ring(1, Vector3.down * 8.5f, 6.6f, 0, 1.4f);
            reef.Ring(6, Vector3.down * 7.6f, 6.8f, 0, .5f);
            reef.Ring(2, Vector3.down * 7.35f, 6.4f, 0, .24f);
            for (int i = 0; i < 6; i++)
            {
                float a = Mathf.PI * i / 3;
                var p = new Vector3(4.6f * Mathf.Sin(a), -7, 4.6f * Mathf.Cos(a));
                int color = i % 2 == 0 ? 7 : 5;
                float h = (i*7)%4 + 1;
                reef.Ring(color, p + Vector3.up * h/2, .8f, .5f, h);
                reef.Ring(6, p + Vector3.up * h, 1, .5f, .45f);
                float r = .84f + i * .16f;
                var b = p + Vector3.up * (6 + i * 1.41f);
                bubbles.Ring(i % 2 == 0 ? 4 : 5, b, r, r-.22f, .4f, Face);
                bubbles.Ring(6, b + new Vector3(-.47f, .55f, .25f)*r, r*.19f, 0, .2f, Face, 10);
                bubbles.Ring(3, b + Vector3.up * (r+.97f), .48f, .31f, .24f, Face, 12);
            }
        }

        private static void Arcade(ToyMould block, ToyMould sign)
        {
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * 5.9f, top = i == 0 ? 6 : i == 1 ? -4 : 10;
                block.Box(i, new Vector3(x, top - 15, -1), new Vector3(5.84f, 30, 7), default, true);
                block.Box(4 + i, new Vector3(x, top, -1), new Vector3(5.2f,.45f,6.55f));
                block.Ring(0, new Vector3(x, top + 1.5f, -1), .12f, 0, 3);
                block.Ring(7, new Vector3(x, top + 3, -1), .31f, 0, .75f);
                for (int j = 0; j < 12; ++j)
                for (int k = 0; k < 3; ++k)
                {
                    if ((j*17+i*11+k*7)%5 < 2) continue;
                    block.Box(k == 1 ? 5 : 4, new Vector3(x + (k-1)*1.45f,top-1-j*2.3f,2.55f), new Vector3(1,1.36f,.3f));
                }
            }
            sign.Box(0, new Vector3(0,0,4), new Vector3(7,8,.8f), default, true);
            sign.Ring(7, new Vector3(0,.18f,4.55f), 3, 2.63f, .4f, Face, 26);
            for (int s = -1; s <= 1; s += 2)
                sign.Box(4, new Vector3(s * .96f,.24f,4.55f), new Vector3(.59f,2,.55f), default, true);
        }

        private static void Rail(ToyMould bridge, ToyMould train)
        {
            bridge.Box(0, Vector3.down * 1.4f, new Vector3(26, 1, 4.5f));
            for (int i = -1; i <= 1; i += 2)
            {
                bridge.Box(4, new Vector3(0,-.7f,i*1.75f), new Vector3(26,.4f,.48f));
                bridge.Box(1, new Vector3(i*8,-12,0), new Vector3(3,21,3));
                bridge.Box(2, new Vector3(i*8,-3,0), new Vector3(8,3,3), default, true);
            }
            for (int i = -1; i <= 1; i += 2)
            {
                var car = Vector3.right * (3.71f*i);
                train.Box(6, car + Vector3.up * 2, new Vector3(7.3f,4.15f,4), default, true);
                train.Box(2, car + Vector3.up * .76f, new Vector3(7.4f,.45f,4.1f));
                train.Box(7, car + Vector3.up * 4.18f, new Vector3(6.5f,.46f,3.5f), default, true);
                for (int j = -1; j <= 1; ++j)
                {
                    train.Box(1, car + new Vector3(j*2,2.43f,2), new Vector3(1.5f,1.71f,.3f), default, true);
                    train.Box(3, car + new Vector3(j*2,2.43f,2.16f), new Vector3(1.21f,1.47f,.18f), default, true);
                    train.Ring(0, car + new Vector3(j*2,0,1.76f), .71f, 0, .64f, Face);
                }
            }
        }

        private static void Smelter(ToyMould forge, ToyMould cog)
        {
            for (int i = 0; i < 6; ++i)
            {
                float size = 18 - i * 2;
                forge.Box(i % 3, new Vector3(0,-13+i*2.15f,-2), new Vector3(size,3.6f,size*.74f),
                    new Vector3(0,24*i,0), true);
            }
            for (int i = -1; i <= 1; i += 2)
            {
                forge.Ring(1, new Vector3(i*4,2,-4), 2.2f, 0, 17);
                for (int j = 0; j < 5; j++)
                    forge.Ring(j % 2 == 0 ? 3 : 7, new Vector3(i*4, j*2.24f,-4), 2.4f, 0, .81f);
                forge.Ring(4, new Vector3(i*4,10.7f,-4), 2.45f, 1.68f, .85f);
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
