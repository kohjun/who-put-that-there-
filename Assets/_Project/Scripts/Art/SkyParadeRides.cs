using UnityEngine;

namespace WhoPutThatThere
{
    internal static partial class SkyParade
    {
        // 벽시계에서 황금 뻐꾸기가 고개를 내밀고 추는 축에 매달려 좌우로 움직인다.
        private static void Cuckoo(ToyMould m, LandmarkMotion rig)
        {
            m.Box(2, new Vector3(0, .1f, -.31f), new Vector3(6.39f, 6, 4), default, true);
            m.Box(1, Vector3.forward * 1.79f, new Vector3(5.74f, 5.41f, .75f), default, true);
            m.Box(2, new Vector3(0, 2.35f, -.21f), new Vector3(4.43f, 4.43f, 4), Vector3.forward * 45);
            for (int s = -1; s <= 1; s += 2)
                m.Box(5, new Vector3(s * 2.21f, 3.91f, 0), new Vector3(6.14f, 1.31f, 5.58f), Vector3.forward * (-s * 33), true);
            m.Ring(0, Vector3.forward * 2.21f, 2.12f, 0, .3f, Face);
            m.Hoop(4, Vector3.forward * 2.31f, 2.12f, .35f);
            int index = m.VertexCount;
            m.Oval(4, new Vector3(0, .04f, 2.82f), Vector3.one * 1.55f);
            Eyes(m, new Vector3(0, .2f, 4.09f), .75f, .63f);
            m.Oval(7, new Vector3(0, -.47f, 4.41f), new Vector3(.81f, .39f, .74f));
            rig.Add(m, index, LandmarkJoint.Cuckoo);
            index = m.VertexCount;
            m.Spar(2, Vector3.down * 2, Vector3.down * 5, .4f);
            m.Ring(4, Vector3.down * 5.33f, 1.52f, 0, .61f, Face, 14);
            m.Ring(3, new Vector3(0, -5.33f, .37f), 1.13f, 0, .37f, Face, 14);
            rig.Add(m, index, LandmarkJoint.Sway, Vector3.down * 2);
        }

        private static void Moon(ToyMould m, LandmarkMotion rig)
        {
            m.Hoop(4, Vector3.zero, 4.23f, 1.42f, 24, 67, 252);
            for (int i = 0; i < 2; i++)
            {
                float a = (67 + 252 * i) * Mathf.Deg2Rad;
                m.Oval(4, new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0) * 4.23f, Vector3.one * 1.42f);
            }
            for (int i = -1; i <= 1; i++)
            {
                var p = new Vector3(i * 2, 4.17f - i * i * .61f, 0);
                int first = m.VertexCount;
                m.Spar(3, p, p + Vector3.down * (4 - i), .17f);
                m.Box(i == 0 ? 7 : 5, p + Vector3.down * (4 - i), Vector3.one * (i == 0 ? 1.83f : 1.21f),
                    Vector3.forward * 45, true);
                rig.Add(m, first, LandmarkJoint.Sway, p, i);
            }
            Flippers(m, rig, 4.15f, 6, 4, -1.15f);
        }

        private static void Carousel(ToyMould m, LandmarkMotion rig)
        {
            m.Ring(2, Vector3.zero, .72f, 0, 8, sides: 10);
            m.Lathe(Vector3.zero, 20, (-4.53f, 0, 0), (-4.25f, 3.98f, 0), (-3.54f, 4.7f, 4),
                (-2.96f, 4.55f, 5), (-2.89f, 0, 3));
            m.Lathe(Vector3.zero, 20, (1.92f, 0, 0), (2, 5.27f, 2), (2.64f, 5.27f, 4),
                (3.35f, 3.74f, 7), (4.24f, 2.15f, 6), (5.47f, .62f, 7), (5.67f, 0, 4));
            m.Oval(4, Vector3.up * 5.62f, Vector3.one * .83f);
            int begin = m.VertexCount;
            for (int i = 0; i < 6; i++)
            {
                var p = Quaternion.Euler(0, i * 60, 0) * Vector3.forward * 3.29f;
                var next = Quaternion.Euler(0, 90, 0) * p * .29f;
                m.Spar(4, p + Vector3.up * 2, p + Vector3.down * 3, .25f);
                p.y = i % 2 == 0 ? 0 : -1.07f;
                m.Oval(i % 2 == 0 ? 6 : 5, p, Vector3.one * .96f, 8, 6);
                m.Oval(i % 2 == 0 ? 6 : 5, p + next + Vector3.up * .61f, Vector3.one * .74f, 8, 6);
            }
            rig.Add(m, begin, LandmarkJoint.Procession);
        }

        // 리본 모양으로 갈라진 지붕의 항공 택배와 선로를 관찰하는 열기구 객차.
        private static void Canopy(ToyMould m, bool balloon)
        {
            if (balloon)
            {
                m.Lathe(Vector3.zero, 16, (-1.2f, 0, 0), (-.81f, 1.21f, 0), (1.4f, 3.56f, 2),
                    (2.36f, 4.1f, 6), (3.6f, 4.15f, 7), (4.91f, 3.65f, 6), (5.9f, 2.52f, 2), (6.56f, 0, 2));
            }
            else
            {
                for (int i = -2; i <= 2; ++i)
                    m.Oval(i % 2 == 0 ? 7 : 6, new Vector3(i * 2.12f, 3.66f - i * i * .39f, 0),
                        new Vector3(1.64f, 2.14f, 3.45f), 12, 8);
            }
            for (int i = -1; i <= 1; i += 2)
            for (int j = -1; j <= 1; j += 2)
                m.Spar(0, new Vector3(i * (balloon ? 2.33f : 4.15f), balloon ? 1 : 2, j * 1.4f),
                    new Vector3(i * 1.22f, -2.1f, j * .81f), .19f);
        }

        private static void Gondola(ToyMould m, LandmarkMotion rig)
        {
            Canopy(m, true);
            int first = m.VertexCount;
            m.Box(7, Vector3.down * 3.91f, new Vector3(5, 4.07f, 3.57f), default, true);
            m.Box(0, Vector3.down * 3.39f, new Vector3(5.13f, 1.87f, 3.63f), default, true);
            m.Box(4, Vector3.down * 1.97f, new Vector3(5.42f, .64f, 4), default, true);
            for (int i = -1; i <= 1; i++)
                m.Box(3, new Vector3(i * 1.48f, -3.39f, 1.86f), new Vector3(1.14f, 1.38f, .23f), default, true);
            m.Oval(6, new Vector3(0, -5.1f, 1.76f), Vector3.one * .44f);
            rig.Add(m, first, LandmarkJoint.Sway, Vector3.down * 1.96f);
        }

        private static void Parcel(ToyMould m, LandmarkMotion rig)
        {
            Canopy(m, false);
            int first = m.VertexCount;
            m.Box(4, Vector3.down * 3.58f, new Vector3(5.43f, 4.11f, 4.1f), default, true);
            m.Box(7, Vector3.down * 3.58f, new Vector3(1.1f, 4.18f, 4.14f));
            m.Box(7, Vector3.down * 2.48f, new Vector3(5.49f, .76f, 4.2f));
            Eyes(m, new Vector3(0, -3.91f, 2.1f), 1.3f, 1);
            rig.Add(m, first, LandmarkJoint.Sway, Vector3.down * 1.61f);
        }

        private static void Cauldron(ToyMould m, LandmarkMotion rig)
        {
            m.Lathe(Vector3.zero, 16, (-5.62f, 0, 0), (-5.17f, 2.14f, 1), (-3.55f, 4.28f, 0),
                (-2, 4.69f, 2), (-1.46f, 4.76f, 4), (-.36f, 4.41f, 0), (.31f, 4.73f, 1), (.6f, 0, 7));
            for (int s = -1; s <= 1; s += 2)
            {
                m.Hoop(3, new Vector3(4.53f * s, -1.4f, 0), 1.59f, .52f);
                m.Box(5, new Vector3(1.5f * s, -2.41f, 4.38f), new Vector3(1.9f, .71f, .51f),
                    Vector3.forward * (s * 19), true);
                m.Oval(7, new Vector3(s * 2.99f, .57f, 0), Vector3.one * 1.32f);
            }
            for (int j = 0; j < 5; j++)
            {
                int first = m.VertexCount;
                m.Oval(j % 2 == 0 ? 4 : 5, new Vector3((j - 2) * 1.54f, j == 2 ? 2.78f : 1.69f, 0),
                    Vector3.one * (j == 2 ? 1.77f : 1.12f), 12, 8);
                rig.Add(m, first, LandmarkJoint.Boil, id: j);
            }
        }

        private static void Digger(ToyMould m, LandmarkMotion rig)
        {
            m.Oval(3, Vector3.up, new Vector3(4.07f, 3.67f, 4.18f), 16, 10);
            m.Box(0, new Vector3(0, .47f, 3.38f), new Vector3(5.98f, 2.56f, 1.98f), default, true);
            m.Lathe(Vector3.zero, 14, (1.84f, 0, 0), (1.97f, 4.61f, 0), (2.43f, 4.64f, 4),
                (2.68f, 3.86f, 4), (4.31f, 3.14f, 4), (5.06f, 1.76f, 4), (5.24f, 0, 4));
            m.Ring(0, new Vector3(0, 3.16f, 3.89f), 1.1f, 0, 1.21f, Face, 12);
            m.Ring(6, new Vector3(0, 3.16f, 4.53f), .87f, 0, .21f, Face, 12);
            for (int s = -1; s <= 1; s += 2)
                m.Oval(6, new Vector3(s * 1.13f, .46f, 4.4f), new Vector3(.41f, .78f, .21f));
            int first = m.VertexCount;
            for (int j = 0; j < 4; ++j)
                m.Ring(j % 2 == 0 ? 1 : 2, Vector3.down * (2.11f + j), 3.32f - .84f * j, 0,
                    1.29f, new Vector3(0, j * 22.5f, -8), 8);
            rig.Add(m, first, LandmarkJoint.Procession);
        }
    }
}
