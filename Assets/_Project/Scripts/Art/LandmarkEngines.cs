using UnityEngine;

namespace WhoPutThatThere
{
    internal static partial class LandmarkMesh
    {
        private static void Biplane(ToyMould m, LandmarkMotion rig)
        {
            // 구름 사이에 떠 있는 우편 복엽기. 착륙 바퀴와 두 겹의 날개로 열차와 구별한다.
            int first = m.VertexCount;
            m.Oval(4, Vector3.zero, new Vector3(4.1f, 4.1f, 8.36f), 20, 10);
            m.Oval(0, new Vector3(0, 3.33f, -1), new Vector3(3, 2.7f, 4));
            m.Oval(3, new Vector3(0, 3.35f, -.5f), new Vector3(2.78f, 2.53f, 4.11f));
            m.Bolster(7, new Vector3(0, 4, -7.2f), new Vector3(1.56f, 10, 4), Vector3.right * -24);
            m.Bolster(4, new Vector3(0, 1, -7.46f), new Vector3(13, 1.35f, 4));
            for (int s = -1; s <= 1; s += 2)
            {
                var wing = Vector3.up * (s * 3.63f);
                m.Bolster(7, wing, new Vector3(25, 1.12f, 5.96f));
                m.Bolster(6, wing + Vector3.forward * 1.15f, new Vector3(24.3f, 1.31f, 1.79f));
                for (int k = -1; k <= 1; k += 2)
                {
                    var p = new Vector3(9 * k, 0, 1);
                    m.Spar(0, p + Vector3.right * s * 2.24f - Vector3.up * 3.6f,
                        p - Vector3.right * s * 2.24f + Vector3.up * 3.6f, .67f);
                }
                m.Spar(1, Vector3.zero, new Vector3(s * 3.2f, -6, 0), 1);
                m.Ring(0, new Vector3(s * 3.28f, -6, 0), 2.25f, 0, 1.62f, Vector3.forward * 90);
                m.Ring(4, new Vector3(s * 3.28f, -6, 0), 1.41f, 0, 1.85f, Vector3.forward * 90);
            }
            m.Ring(1, Vector3.forward * 5.45f, 4.57f, 0, 4, Front);
            m.Ring(2, Vector3.forward * 7.29f, 4.72f, 0, 1.12f, Front);
            rig.Add(m, first, LandmarkJoint.Fuselage);
            first = m.VertexCount;
            for (int i = 0; i < 3; i++)
            {
                float a = i * 120 - 26;
                m.Bolster(0, Radial(a) * 4.33f + Vector3.forward * 8.7f,
                    new Vector3(8.15f, 2.27f, 1.48f), Vector3.forward * a);
                m.Bolster(4, Radial(a) * 7.37f + Vector3.forward * 8.7f,
                    new Vector3(1.07f, 2.36f, 1.52f), Vector3.forward * a);
            }
            m.Oval(7, Vector3.forward * 9.12f, new Vector3(1.88f, 1.88f, 2.62f));
            rig.Add(m, first, LandmarkJoint.Propeller);
        }

        private static void Locomotive(ToyMould m, LandmarkMotion rig)
        {
            // 하늘 환승역 입구의 기관차. 뒤로 갈수록 넓어지는 연기로 방향을 표시한다.
            Plinth(m, -11, 4);
            m.Bolster(1, new Vector3(0, -4, 0), new Vector3(15, 3.65f, 18));
            m.Bolster(2, new Vector3(0, .48f, -4), new Vector3(14, 10.42f, 7));
            m.Bolster(7, new Vector3(0, 5.96f, -4), new Vector3(16, 2.11f, 9));
            m.Ring(0, Vector3.forward * 3, 5.15f, 0, 11, Front);
            m.Ring(7, Vector3.forward * 7.47f, 5.52f, 0, 1.67f, Front);
            m.Ring(4, Vector3.forward * 8.5f, 4.46f, 0, .82f, Front);
            m.Ring(6, Vector3.forward * 9, 3.34f, 0, .65f, Front);
            m.Box(7, Vector3.forward * 9.4f, new Vector3(3.66f, 3.66f, .69f), Vector3.forward * 45);
            for (int s = -1; s <= 1; s += 2)
            {
                m.Box(3, new Vector3(4.9f * s, 2, -.38f), new Vector3(3, 4.2f, .84f));
                m.Oval(4, new Vector3(6.36f * s, -3.7f, 9), Vector3.one * 1.36f);
                for (int i = 0; i < 3; i++)
                {
                    var wheel = new Vector3(s * 7, -5, (i - 1) * 6);
                    m.Ring(0, wheel, 3, 0, 1.51f, Vector3.forward * 90);
                    m.Ring(7, wheel, 2.25f, 0, 1.88f, Vector3.forward * 90);
                }
            }
            for (int i = -3; i <= 3; i++)
                m.Box(i % 2 == 0 ? 7 : 0, new Vector3(i * 1.53f, -6, 9.67f),
                    new Vector3(1.52f, 4.62f, 1.15f), Vector3.right * -23);
            m.Lathe(Vector3.forward * 4, 16, (3.6f, 1.86f, 0), (6.4f, 1.86f, 0), (6.9f, 2.41f, 0),
                (7.35f, 2.65f, 7), (7.9f, 2.38f, 7), (8.08f, 1.65f, 7), (7.88f, 1.38f, 7),
                (7, 1.27f, 0), (6.8f, 0, 0));
            for (int i = 0; i < 3; i++)
            {
                int first = m.VertexCount;
                m.Oval(6, new Vector3(-i * 3, 10 + i * 1.13f, 4 - i), Vector3.one * (1.45f + i * .56f));
                rig.Add(m, first, LandmarkJoint.Steam, id: i);
            }
        }

        private static void Magnet(ToyMould m, LandmarkMotion rig)
        {
            // 자석 아래로 볼트와 고철이 냉각탑 위에 매달린다.
            Plinth(m, -12, 4);
            // 자석의 위쪽과 양쪽 극을 같은 굵기로 이어 반원 실루엣이 끊기지 않게 한다.
            m.Hoop(7, Vector3.up * 2.3f, 6.23f, 2.445f, 24, 0, 180);
            for (int s = -1; s <= 1; s += 2)
            {
                var post = Vector3.right * (s * 6.23f);
                m.Lathe(post, 8, (-4.86f, 0, 4), (-4.86f, 2.45f, 4), (-4.54f, 2.81f, 4),
                    (-4.19f, 2.73f, 4), (-2.12f, 2.73f, 0), (-1.61f, 2.5f, 0), (0, 2.5f, 6),
                    (2.3f, 2.445f, 7));
                m.Spar(0, new Vector3(s * 3.8f, 6, -5), new Vector3(s * 4.82f, -11, -5), 2.64f);
                for (int j = 0; j < 3; j++)
                {
                    var p = new Vector3(s * (3.1f + j * 2.9f), -7.21f - j * .46f, 1);
                    int first = m.VertexCount;
                    m.Ring(j == 1 ? 5 : 1, p, 1.74f, .86f, 1.86f, new Vector3(75, 10 * s, j * 20), 6);
                    rig.Add(m, first, LandmarkJoint.Nut, p, (j + 1) * s);
                    first = m.VertexCount;
                    m.Box(4, new Vector3(s * (10 + j), 6 - j * 3, 0),
                        new Vector3(3, .94f, 1), Vector3.forward * s * (25 - j * 18));
                    rig.Add(m, first, LandmarkJoint.Spark, id: s);
                }
            }
            m.Ring(0, Vector3.up * 7.5f + Vector3.forward * 2.85f, 3.63f, 0, 1.3f, Front);
            m.Ring(4, Vector3.up * 7.5f + Vector3.forward * 3.54f, 2.61f, 1.28f, 1.35f, Front, 6);
        }

        private static void Volcano(ToyMould m, LandmarkMotion rig)
        {
            // 불덩이가 솟는 용광로의 층마다 지름과 틈을 달리한다.
            var p = Vector3.up * 2;
            for (int i = 0; i < 7; i++)
            {
                float r = 6.25f + i * 1.29f;
                var layer = p - Vector3.up * (2.92f * i);
                m.Ring(i % 2 == 0 ? 0 : 1, layer, r, 0, 3, sides: 11);
                m.Ring(i < 3 ? 7 : 2, layer + Vector3.up * 1.4f, r + .18f, 0, .65f, sides: 11);
            }
            m.Ring(4, Vector3.up * 4.1f, 6.65f, 0, 1.82f, sides: 11);
            m.Ring(6, Vector3.up * 4.24f, 6.84f, 0, .88f, sides: 11);
            for (int s = -1; s <= 1; s += 2)
            {
                var eye = new Vector3(4.65f * s, -2, 8.56f);
                m.Bolster(7, eye, new Vector3(7.3f, 4, 2), Vector3.forward * (s * 30));
                m.Box(5, eye + Vector3.forward, new Vector3(5.3f, 1.83f, 1.24f), Vector3.forward * (s * 30));
                m.Spar(0, new Vector3(s * 5, 0, 0), new Vector3(s * 11, 8, 0), 4);
                m.Spar(4, new Vector3(s * 10, 6.83f, 0), new Vector3(s * 12.45f, 9, 0), 3.38f);
            }
            for (int i = -2; i <= 2; i++)
            {
                var root = new Vector3(i * 2, 4.5f, 0);
                var top = new Vector3(i * 3.39f, 11 - Mathf.Abs(i) * 1.6f, 0);
                m.Spar(i % 2 == 0 ? 4 : 7, root, top, 2);
                int first = m.VertexCount;
                m.Oval(i == 0 ? 6 : 5, top + Vector3.up * 1.81f, Vector3.one * 1.25f, 8, 4);
                rig.Add(m, first, LandmarkJoint.Lava, id: i);
            }
        }
    }
}
