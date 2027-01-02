using UnityEngine;
using static UnityEngine.Vector3;

namespace WhoPutThatThere
{
    // 주행 카메라 가까이서 보는 지붕, 열린 층과 경첩을 하나의 메시로 만든다.
    // 정면은 +Z다. 기계의 회전 범위까지 LaunchPavilion.Radius 안에 둔다.
    internal static class PavilionModel
    {
        internal static void Make(ToyMould m, LandmarkMotion rig, CourseTheme theme, CourseProfile style)
        {
            switch (theme)
            {
                case CourseTheme.Candy: Bakery(m, rig, style == CourseProfile.Sprint); break;
                case CourseTheme.Clockwork: Belfry(m, rig, style); break;
                case CourseTheme.Bubble: Diver(m, rig); break;
                case CourseTheme.Midnight: Stage(m, rig, style == CourseProfile.Transit); break;
                case CourseTheme.Express: Depot(m, rig, style == CourseProfile.Transit); break;
                case CourseTheme.Scrap: Crucible(m, rig, style == CourseProfile.Descent); break;
                default: Windmill(m, rig); break;
            }
        }

        // 완만한 개구부 사이에 긴 그림자 띠를 남겨 층이 겹쳐 보여도 위와 아래를 구별한다.
        private static void Gallery(ToyMould m, int color, float depth)
        {
            m.Lathe(zero, 16, (-depth, 0, 0), (-depth + 1, 1.26f, 1), (-6, 1.54f, 1),
                (-5, 2.6f, color), (-4.3f, 2.68f, 0), (-3.92f, 2.92f, 6),
                (-3, 2.8f, color), (-2.67f, 2.08f, color), (-2.67f, 0, 1));
            for (int side = -1; side <= 1; side += 2)
            {
                var p = right * (side * 1.65f);
                m.Cord(0, p + down * 3, p + up * .74f, .85f);
                m.Cord(color, p + down * 1.46f, p + up * .71f, .89f);
            }
        }

        private static void Pinwheel(ToyMould m, LandmarkMotion rig, Vector3 hub, int blades,
            int color, float length, int speed)
        {
            int start = m.VertexCount;
            for (int i = 0; i < blades; i++)
            {
                float a = 360f * i / blades;
                var arm = new Vector3(Mathf.Cos(a*Mathf.Deg2Rad), Mathf.Sin(a*Mathf.Deg2Rad), 0);
                m.Cord(0, hub, hub + arm * length, .28f);
                m.Bolster(i % 2 == 0 ? color : 6, hub + arm * (length * .7f),
                    new Vector3(length * .86f, .8f, .39f), forward * (a + 18f));
            }
            m.Oval(7, hub + forward*.21f, one*.59f);
            m.Oval(6, hub + new Vector3(-.14f, .21f, .68f), one*.16f, 8, 4);
            rig.Add(m, start, LandmarkJoint.Hand, hub, speed);
        }

        private static void Windmill(ToyMould m, LandmarkMotion rig)
        {
            Gallery(m, 3, 13);
            m.Lathe(zero, 16, (-.76f, 0, 0), (-.72f, 2.12f, 0), (0, 2.8f, 4),
                (.5f, 2.63f, 6), (1, 1.82f, 1), (3.9f, 1.31f, 2), (4, 2.1f, 1),
                (4.5f, 2.23f, 4), (6.1f, .84f, 7), (6.4f, 0, 7));
            m.Oval(4, up * 6.6f, one*.58f);
            Pinwheel(m, rig, new Vector3(0, 2.2f, 2.03f), 5, 4, 2.15f, 67);
        }

        private static void Bakery(ToyMould m, LandmarkMotion rig, bool sprint)
        {
            // 한쪽은 시럽을 감은 콘, 다른 쪽은 줄무늬 천막과 깃발이 달린 골인 매대.
            if (sprint)
            {
                Gallery(m, 4, 9);
                for (int i = -2; i <= 2; ++i)
                    m.Bolster(i % 2 == 0 ? 2 : 6, new Vector3(i, .23f, 0),
                        new Vector3(1.03f, .99f, 4.16f));
                m.Lathe(zero, 16, (.4f, 2.4f, 1), (1.3f, 2.13f, 4), (3.3f, .32f, 1), (3.3f, 0, 1));
                m.Cord(0, up * 3, up * 6, .33f);
                int first = m.VertexCount;
                m.Bolster(5, new Vector3(1, 5.18f, 0), new Vector3(2.35f, 1.42f, .4f));
                rig.Add(m, first, LandmarkJoint.Sway, up * 5.3f);
            }
            else
            {
                m.Lathe(zero, 14, (-11, 0, 5), (-2, 2.62f, 5), (-1.4f, 2.91f, 7),
                    (-.8f, 2.78f, 6), (0, 2.16f, 4), (1, 1.7f, 2), (3.9f, .6f, 3), (4, 0, 6));
                m.Helix(6, down * .54f, 1.74f, 4.3f, 2.32f, 1.13f, 42);
                m.Oval(3, up * 3.5f, new Vector3(2.16f, 1.72f, 2.16f), 14, 8);
                int first = m.VertexCount;
                m.Oval(1, up * 5.3f, one * 1.26f, 14, 8);
                m.Oval(6, new Vector3(-.51f, 5.81f, .97f), one * .28f);
                m.Cord(0, up * 6, new Vector3(.86f, 7.24f, 0), .3f);
                rig.Add(m, first, LandmarkJoint.Sway, up * 4.4f);
            }
        }

        private static void Belfry(ToyMould m, LandmarkMotion rig, CourseProfile profile)
        {
            Gallery(m, 3, profile == CourseProfile.Ascent ? 22 : 12);
            if (profile == CourseProfile.Transit)
            {
                m.Lathe(zero, 14, (-.16f, 0, 1), (-.16f, 2.6f, 1), (.36f, 2.58f, 4), (.64f, 0, 4));
                m.Cord(2, zero, up*4.17f, .86f);
                m.Hoop(1, up*2.85f, 2.81f, .45f, 22);
                Pinwheel(m, rig, new Vector3(0, 2.85f, .63f), 6, 5, 2.25f, -29);
            }
            else
            {
                m.Hoop(2, up * .5f, 2.16f, .5f, 18, 0, 180);
                int first = m.VertexCount;
                m.Cord(0, up*2.58f, down*.75f, .31f);
                m.Hoop(4, down*.75f, .92f, .24f, 16);
                m.Oval(5, down*.75f, one*.77f);
                rig.Add(m, first, LandmarkJoint.Pendulum, up*2.58f);
                if (profile == CourseProfile.Ascent)
                {
                    m.Hoop(4, up*4.81f, 2, .26f);
                    m.Oval(5, up*4.81f, one*1.46f);
                    m.Cord(4, up*2.42f, up*7.86f, .29f);
                }
                else m.Lathe(zero, 14, (2.2f, 0, 2), (2.4f, 2.8f, 2),
                    (3, 3.2f, 4), (4.55f, 2.38f, 5), (5.6f, .65f, 5), (6.4f, 0, 4));
            }
        }

        private static void Diver(ToyMould m, LandmarkMotion rig)
        {
            // 바다에 꽂힌 나선 잠망경과 압력계. 빨간색과 흰색을 번갈아 칠한 부표가 회전축이다.
            m.Lathe(zero, 18, (-19, 0, 1), (-17, 2.28f, 1), (-5, 1.46f, 2),
                (-4.42f, 1.64f, 6), (-3.35f, 2.52f, 7), (-2, 2.75f, 6),
                (-1, 2.54f, 7), (-.64f, 2.06f, 0), (-.32f, 1.64f, 6), (2, 1.55f, 3),
                (2.2f, 2.21f, 0), (3.4f, 2.1f, 6), (4.7f, .58f, 7), (4.7f, 0, 7));
            m.Helix(3, down*12, 1.61f, 8, 1.37f, .45f, 32);
            m.Hoop(0, forward*1.53f, 1.73f, .33f, 22);
            m.Oval(4, forward*1.54f, new Vector3(1.65f, 1.65f, .61f), 14, 8);
            m.Oval(6, new Vector3(-.65f, .51f, 2.07f), new Vector3(.47f, .24f, .2f));
            int first = m.VertexCount;
            m.Hoop(6, up*5.93f, 1.51f, .32f, 18);
            m.Oval(4, up*5.93f, one * 1.35f, 14, 8);
            m.Oval(6, new Vector3(-.55f, 6.5f, 1), one*.33f);
            rig.Add(m, first, LandmarkJoint.Bubble);
        }

        private static void Stage(ToyMould m, LandmarkMotion rig, bool transit)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                var p = right * (s*1.75f);
                float h = transit ? s*2 : 0;
                m.Bolster(1, p + up*(h - 5), new Vector3(2.3f, 20, 3));
                m.Bolster(7, p + up*(h + 5), new Vector3(2.49f, .71f, 3.24f));
                for (int i = 0; i < 4; i++)
                    m.Box(i % 2 == 0 ? 4 : 3, p + new Vector3(0, h + 3 - i*4, 1.54f),
                        new Vector3(1.38f, 1.22f, .11f));
            }
            if (transit)
            {
                m.Cord(7, new Vector3(-2, 3, 0), new Vector3(2, 7, 0), .77f);
                var pivot = new Vector3(0, 5, 1.89f);
                m.Cord(0, up*5, pivot, .54f);
                int first = m.VertexCount;
                m.Cord(4, pivot, pivot + down*4, .31f);
                m.Oval(6, pivot + down*4, one*1.04f);
                rig.Add(m, first, LandmarkJoint.Pendulum, pivot);
            }
            else
            {
                m.Hoop(4, new Vector3(0, 4.6f, 0), 2.13f, .36f, 18, 0, 180);
                Pinwheel(m, rig, forward * 1.94f, 4, 7, 2.15f, -42);
            }
        }

        private static void Depot(ToyMould m, LandmarkMotion rig, bool transit)
        {
            Gallery(m, 2, 16);
            if (transit)
            {
                m.Bolster(1, up * 2, new Vector3(5.7f, 3.83f, 3.63f));
                m.Bolster(7, up * 4, new Vector3(6.2f, .9f, 3.75f));
                for (int i = -1; i <= 1; ++i)
                    m.Bolster(3, new Vector3(i*1.62f, 2, 1.87f), new Vector3(1.34f, 1.93f, .26f));
                int first = m.VertexCount;
                m.Cord(1, up*4.3f, up*6.7f, .29f);
                m.Cord(4, new Vector3(-1.45f, 6, 0), new Vector3(1.45f, 6, 0), .51f);
                rig.Add(m, first, LandmarkJoint.Winder);
            }
            else
            {
                m.Lathe(zero, 12, (-.45f, 0, 1), (-.24f, 2.37f, 1), (.33f, 2.37f, 4),
                    (2.4f, 1.72f, 2), (2.81f, 0, 6));
                Pinwheel(m, rig, new Vector3(0, 1.72f, 2.19f), 3, 4, 2.23f, 113);
            }
        }

        private static void Crucible(ToyMould m, LandmarkMotion rig, bool descent)
        {
            m.Lathe(zero, 12, (-20, 0, 0), (-18, 2.24f, 1), (-4, 1.81f, 2), (-3, 2.55f, 4),
                (-2, 2.76f, 0), (0, 3.24f, 1), (.65f, 3.44f, 3), (1, 2.1f, 4),
                (.65f, 1.76f, 5), (-.4f, 0, 6));
            if (descent)
            {
                for (int i = -1; i <= 1; ++i)
                {
                    Vector3 p = right * i * 1.62f;
                    int first = m.VertexCount;
                    m.Cord(4, p, p + up * (i == 0 ? 4.9f : 2.9f), .9f);
                    m.Oval(5, p + up * (i == 0 ? 5.6f : 3.6f), one*.89f);
                    rig.Add(m, first, LandmarkJoint.Lava, id: i);
                }
            }
            else
            {
                m.Hoop(2, up*.92f, 2.51f, .73f, 22, 0, 180);
                m.Cord(1, up*2.33f, up*5.2f, .62f);
                Pinwheel(m, rig, new Vector3(0, 4, .92f), 5, 4, 2.44f, 21);
            }
        }
    }
}
