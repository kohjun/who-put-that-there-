using UnityEngine;

namespace WhoPutThatThere
{
    // 한 코스에 하나만 놓는 간판 조형물. 정면은 +Z, 중심 높이는 주요 도상의 중앙이다.
    // 색은 CourseSkyline의 테마별 8색을 그대로 써서 장식마다 재질을 만들지 않는다.
    internal static partial class LandmarkMesh
    {
        private static readonly Vector3 Front = Vector3.right * 90;

        internal static Mesh Create(CourseTheme theme, CourseProfile profile, LandmarkMotion rig)
        {
            var m = new ToyMould();
            switch (theme)
            {
                case CourseTheme.Candy when profile == CourseProfile.Sprint: Popcorn(m, rig); break;
                case CourseTheme.Candy: Shortcake(m, rig); break;
                case CourseTheme.Clockwork when profile == CourseProfile.Ascent: Hourglass(m, rig); break;
                case CourseTheme.Clockwork when profile == CourseProfile.Transit: FerrisWheel(m, rig); break;
                case CourseTheme.Clockwork: Alarm(m, rig); break;
                case CourseTheme.Bubble: Octopus(m, rig); break;
                case CourseTheme.Midnight when profile == CourseProfile.Transit: WreckingBall(m, rig); break;
                case CourseTheme.Midnight: Owl(m, rig); break;
                case CourseTheme.Express when profile == CourseProfile.Transit: Locomotive(m, rig); break;
                case CourseTheme.Express: Biplane(m, rig); break;
                case CourseTheme.Scrap when profile == CourseProfile.Descent: Volcano(m, rig); break;
                case CourseTheme.Scrap: Magnet(m, rig); break;
                default: Foreman(m, rig); break;
            }
            return m.Finish("Landmark_" + theme + "_" + profile);
        }

        private static Vector3 Radial(float degrees) =>
            new Vector3(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad), 0);

        private static void Wings(ToyMould m, float root, float y, LandmarkMotion rig)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                int first = m.VertexCount;
                for (int i = 0; i < 3; i++)
                {
                    var p = new Vector3((root + 3 - i) * side, y + 3 - i * 2, -1);
                    var turn = Vector3.forward * (side * 21);
                    m.Bolster(0, p, new Vector3(9 - i * 1.7f, 2.65f, 2), turn);
                    m.Bolster(i == 0 ? 6 : 4, p + Vector3.forward, new Vector3(8.3f - i * 1.7f, 1.83f, .55f), turn);
                }
                rig.Add(m, first, LandmarkJoint.Wing, new Vector3(root * side, y, -1), side);
            }
        }

        private static void Plinth(ToyMould m, float y, int accent)
        {
            var p = Vector3.up * y;
            // 쌓아 둔 원기둥의 안쪽 면을 걷어 내고 한 단면으로 회전시켜 윗테를 둥글게 잇는다.
            m.Lathe(p, 16, (-18.5f, 0, 0), (-18.5f, 4.4f, 0), (-4.67f, 4.4f, 0),
                (-4.3f, 4.6f, accent), (-3.7f, 4.6f, accent), (-3.3f, 4.4f, 0), (-2.3f, 4.4f, 0),
                (-1.67f, 6.7f, 1), (-1.38f, 7.55f, 1), (-.48f, 8.05f, 1), (.41f, 8.1f, 0),
                (1, 8.13f, 0), (1.78f, 7.55f, accent), (1.985f, 6.8f, accent), (1.985f, 0, accent));
        }

        private static void Foreman(ToyMould m, LandmarkMotion rig)
        {
            // 공장장이 커다란 안전모를 쓰고 두 굴뚝 사이에서 출하를 지켜본다.
            Plinth(m, -8, 4);
            m.Bolster(1, Vector3.down * 1.9f, new Vector3(16, 10.3f, 9));
            m.Bolster(6, Vector3.down * 1.3f, new Vector3(16.2f, 9.2f, 9.3f));
            m.Bolster(0, new Vector3(0, -1.3f, 4.1f), new Vector3(14.8f, 8.1f, 2.4f));
            m.Oval(7, Vector3.up * 2, new Vector3(8.7f, 5.2f, 6.4f), 20, 10);
            m.Oval(4, Vector3.up * 2.3f, new Vector3(1.15f, 5.2f, 6.5f), 14, 10);
            m.Bolster(7, new Vector3(0, 2.3f, 1.3f), new Vector3(18, 1.3f, 12));
            m.Oval(3, new Vector3(0, -2.35f, 5.4f), Vector3.one * .58f);
            for (int s = -1; s <= 1; s += 2)
            {
                m.Oval(3, new Vector3(s * 3, -.8f, 5.4f), new Vector3(.77f, 1.47f, .49f));
                m.Bolster(7, new Vector3(s * 4.8f, -2.8f, 5.4f), new Vector3(2, .68f, .42f));
                int first = m.VertexCount;
                m.Ring(4, new Vector3(s * 2, 9, 0), 2.42f, 1.3f, 1.65f, Front);
                rig.Add(m, first, LandmarkJoint.Winder);
                m.Ring(1, new Vector3(s * 9, -6, -2), 1.75f, 0, 15, sides: 12);
                m.Ring(4, new Vector3(s * 9, 0, -2), 1.93f, 0, 1.3f, sides: 12);
                m.Ring(0, new Vector3(s * 9, 2, -2), 2, 1.3f, 1.3f, sides: 12);
                first = m.VertexCount;
                m.Oval(6, new Vector3(s * 9, 4.5f, -2), Vector3.one * 1.3f);
                m.Oval(6, new Vector3(s * 9.65f, 7.8f, -2), Vector3.one * 1.8f);
                rig.Add(m, first, LandmarkJoint.Exhaust, id: s);
            }
        }

        private static void Shortcake(ToyMould m, LandmarkMotion rig)
        {
            // 시트 사이의 잼과 부채꼴로 흐르는 생크림, 겹겹이 쌓은 딸기 케이크.
            Plinth(m, -9, 4);
            for (int tier = 0; tier < 2; tier++)
            {
                float r = tier == 0 ? 10 : 6.5f;
                var p = Vector3.up * (tier * 6 - 4);
                m.Lathe(p, 24, (-3, 0, 5), (-3, r - .7f, 5), (-2.5f, r, 5), (-.9f, r, 5),
                    (-.5f, r + .13f, 1), (.56f, r + .13f, 1), (.86f, r + .2f, 3),
                    (1.19f, r, 3), (1.92f, r, 5), (2.63f, r + .45f, 6), (3.23f, r, 6),
                    (3.335f, r - .7f, 6), (3.335f, 0, 6));
                for (int i = 0; i < 16; i++)
                {
                    float a = i * Mathf.PI / 8;
                    var icing = p + new Vector3(r * Mathf.Cos(a), 2.3f, r * Mathf.Sin(a));
                    m.Oval(6, icing, new Vector3(1.31f, i % 2 == 0 ? 1.7f : .95f, 1.31f), 8, 4);
                    if (i % 2 == 1)
                        m.Oval(2, icing + Vector3.up * 1.45f, Vector3.one * 1.1f, 8, 6);
                }
            }
            int first = m.VertexCount;
            m.Oval(1, new Vector3(0, 7, 1), new Vector3(3.95f, 3.4f, 3.65f), 16, 10);
            m.Oval(6, new Vector3(1.4f, 8.4f, 3.9f), new Vector3(.7f, .6f, .48f));
            m.Spar(0, Vector3.up * 9, new Vector3(-2.7f, 13, 0), .72f);
            m.Oval(4, new Vector3(1.6f, 11.4f, .4f), new Vector3(3, 1.39f, 1.67f));
            rig.Add(m, first, LandmarkJoint.Strawberry, Vector3.up * 5);
            for (int s = -1; s <= 1; s += 2)
            {
                var basePoint = new Vector3(s * 6.2f, 0, -2);
                for (int i = 0; i < 7; i++)
                    m.Ring(i % 2 == 0 ? 1 : 6, basePoint + new Vector3(i * s * .55f, i * 1.56f, 0),
                        1.12f, 0, 1.67f, Vector3.forward * (-s * 19.4f), 10);
            }
        }

        private static void Popcorn(ToyMould m, LandmarkMotion rig)
        {
            // 폭죽처럼 튀어오르는 옥수수 알갱이와 줄무늬 종이컵.
            Plinth(m, -11, 5);
            m.Ring(1, Vector3.down * 3, 6.9f, 0, 12, sides: 16);
            m.Ring(3, Vector3.up * 2.55f, 8.35f, 0, 1.67f, sides: 16);
            for (int i = 0; i < 16; i++)
            {
                var r = Quaternion.Euler(0, i * 22.5f, 0);
                m.Box(i % 2 == 0 ? 1 : 6, r * new Vector3(0, -3.5f, 7),
                    new Vector3(3.24f, 11.65f, 1.2f), Vector3.up * (i * 22.5f));
            }
            m.Ring(1, Vector3.down * 9, 8, 0, 1.3f, sides: 16);
            m.Ring(0, new Vector3(0, -3.5f, 7.69f), 4.34f, 0, .66f, Front, 12);
            m.Ring(5, new Vector3(0, -3.5f, 8.08f), 3.8f, 0, .53f, Front, 12);
            for (int s = -1; s <= 1; s += 2)
                m.Oval(0, new Vector3(s * 1.38f, -3.3f, 8.37f), new Vector3(.55f, 1.41f, .32f));
            for (int i = 0; i < 18; i++)
            {
                var p = Quaternion.Euler(0, 100 * i, 0) * Vector3.forward * (i < 10 ? 6 : 2.8f);
                p.y = i < 10 ? 4 : 6.6f;
                if (i >= 15) p = new Vector3((i - 16) * 9.6f, i == 15 ? 9 : i == 16 ? 12 : 7, -1);
                int first = m.VertexCount;
                m.Oval(i % 3 == 0 ? 5 : 3, p, Vector3.one * 2.42f, 8, 5);
                m.Oval(6, p + new Vector3(1, .8f, 1.2f), Vector3.one * 1.74f, 8, 4);
                if (i >= 15) rig.Add(m, first, LandmarkJoint.Kernel, p, i);
            }
        }

        private static void Octopus(ToyMould m, LandmarkMotion rig)
        {
            // 비눗방울을 부는 문어 잠수정. 다리 끝이 양옆으로 말린다.
            m.Oval(5, Vector3.up * 1.5f, new Vector3(7.55f, 6.85f, 6), 22, 12);
            m.Oval(1, new Vector3(0, .5f, 3), new Vector3(7.13f, 4.1f, 4), 20, 8);
            for (int s = -1; s <= 1; s += 2)
            {
                m.Oval(0, new Vector3(s * 3.3f, 1, 6), Vector3.one * 1.85f, 12, 6);
                m.Oval(6, new Vector3(s * 3.3f, 1, 6.7f), Vector3.one * 1.62f, 12, 6);
                m.Oval(0, new Vector3(s * 3.1f, 1, 7.55f), new Vector3(.9f, 1.23f, 1.08f));
                for (int arm = 0; arm < 4; arm++)
                {
                    int first = m.VertexCount;
                    for (int i = 0; i < 7; i++)
                    {
                        var a = (i * 23 - 130) * Mathf.Deg2Rad;
                        var p = new Vector3(s * (4.3f + Mathf.Cos(a) * 7.5f), .65f + Mathf.Sin(a) * 6, 0);
                        p.x *= 1 - arm * .22f;
                        p.y -= arm * 1.24f;
                        p.z = arm * 2 - 3;
                        m.Oval(i == 6 ? 7 : 5, p, Vector3.one * (2.8f - i * .23f), 8, 5);
                    }
                    rig.Add(m, first, LandmarkJoint.Tentacle, new Vector3(s * 3.4f, -3, 0), (arm + 1) * s);
                }
                m.Oval(7, new Vector3(s * 7.05f, 1, 0), new Vector3(1.37f, 2.65f, 1.6f));
            }
            m.Ring(7, new Vector3(0, -2.21f, 7.31f), 2.12f, 0, 2.45f, Front);
            m.Ring(0, new Vector3(0, -2.21f, 8.64f), 1.21f, 0, .36f, Front);
            m.Ring(6, Vector3.up * 6.74f, 4.8f, 0, 1.52f);
            m.Ring(0, Vector3.up * 7.53f, 4.9f, 0, .86f);
            m.Oval(6, Vector3.up * 8, new Vector3(4.4f, 1.65f, 4));
            for (int i = 0; i < 5; i++)
            {
                var p = new Vector3(-10 + i * 4.9f, i % 2 == 0 ? 8 + i * .99f : 10, 3);
                int first = m.VertexCount;
                m.Oval(4, p, Vector3.one * (i % 2 == 0 ? 1.76f : .96f));
                m.Oval(6, p + new Vector3(.39f, .38f, 1.21f), Vector3.one * .53f);
                rig.Add(m, first, LandmarkJoint.Bubble, id: i);
            }
        }
    }
}
