using UnityEngine;

namespace WhoPutThatThere
{
    internal static partial class LandmarkMesh
    {
        private static void Alarm(ToyMould m, LandmarkMotion rig)
        {
            Plinth(m, -12, 4);
            m.Ring(1, Vector3.zero, 9.2f, 0, 6.9f, Front, 36);
            m.Ring(4, Vector3.forward * 3.27f, 9.55f, 0, 2, Front, 36);
            m.Ring(0, Vector3.forward * 4.31f, 8.51f, 0, .66f, Front, 36);
            m.Ring(6, Vector3.forward * 4.53f, 7.74f, 0, .58f, Front, 36);
            for (int i = 0; i < 12; i++)
            {
                float a = i * 30;
                var p = Radial(a) * 6.42f + Vector3.forward * 4.95f;
                m.Box(i % 3 == 0 ? 7 : 0, p, new Vector3(i % 3 == 0 ? 2.2f : 1.63f, .84f, .48f), Vector3.forward * a);
            }
            var pivot = Vector3.forward * 5.31f;
            int first = m.VertexCount;
            m.Spar(1, pivot, pivot + Radial(150) * 4.73f, 1.21f);
            rig.Add(m, first, LandmarkJoint.Hand, pivot, 1);
            first = m.VertexCount;
            m.Spar(1, pivot, pivot + Radial(45) * 5.82f, .92f);
            rig.Add(m, first, LandmarkJoint.Hand, pivot, 6);
            first = m.VertexCount;
            m.Spar(7, pivot, pivot + Radial(275) * 5.91f, .63f);
            rig.Add(m, first, LandmarkJoint.Hand, pivot, 60);
            m.Ring(7, pivot, 1.16f, 0, 1.72f, Front);
            for (int s = -1; s <= 1; s += 2)
            {
                var bell = new Vector3(7 * s, 8, 0);
                m.Spar(0, bell, bell * .63f, 1.2f);
                m.Spar(2, new Vector3(6 * s, -11, 0), new Vector3(3 * s, -6, 0), 2);
                first = m.VertexCount;
                m.Oval(7, bell, new Vector3(4, 3, 3.6f), 16, 8);
                m.Ring(0, bell + new Vector3(-.62f * s, -.83f, 0), 4.44f, 0, .92f, Vector3.forward * (-s * 37));
                m.Oval(4, new Vector3(9 * s, 10.67f, 0), Vector3.one);
                rig.Add(m, first, LandmarkJoint.Bell, bell * .63f, s);
            }
            m.Spar(0, Vector3.up * 7, Vector3.up * 11.3f, .88f);
            m.Box(4, Vector3.up * 11.6f, new Vector3(4.2f, 1.71f, 1.7f), default, true);
        }

        private static void Hourglass(ToyMould m, LandmarkMotion rig)
        {
            // 도약탑은 열린 프레임을 가로지르는 모래줄기와 날개로 높이감을 읽는다.
            Wings(m, 6, 0, rig);
            m.Ring(4, Vector3.zero, .51f, 0, 13, sides: 8);
            for (int s = -1; s <= 1; s += 2)
            {
                var end = Vector3.up * (s * 8);
                m.Ring(1, end, 7.43f, 0, 2.29f);
                m.Ring(4, end + Vector3.up * s * 1.21f, 7.75f, 0, .86f);
                m.Ring(0, end - Vector3.up * s * 1.25f, 7.5f, 0, .86f);
                for (int j = 0; j < 7; j++)
                {
                    float radius = s < 0 ? 4.8f - j * .63f : 2.75f - j * .34f;
                    var p = Vector3.up * (s * (6.3f - j * (s > 0 ? .84f : .59f)));
                    m.Ring(j == 0 ? 6 : 4, p, radius, 0, .9f, sides: 12);
                }
                for (int side = -1; side <= 1; side += 2)
                    m.Spar(6, Vector3.right * side * .97f, end * .835f + Vector3.right * side * 5.5f, .61f);
                var rail = Vector3.right * s * 6.7f;
                m.Ring(2, rail, .64f, 0, 16, sides: 8);
                m.Ring(4, rail, 1.14f, 0, 2.2f, sides: 8);
                m.Oval(5, rail, Vector3.one * 1.18f);
                m.Ring(4, new Vector3(s * 1.69f, 10.67f, 0), 2, 1, 1.27f, Front);
            }
            int first = m.VertexCount;
            m.Ring(5, Vector3.zero, 1.64f, 0, 1.1f);
            rig.Add(m, first, LandmarkJoint.Sand);
            Plinth(m, -11.5f, 5);
        }

        private static void FerrisWheel(ToyMould m, LandmarkMotion rig)
        {
            Plinth(m, -14, 5);
            m.Ring(0, Vector3.zero, 9.65f, 8.15f, 1.74f, Front, 36);
            m.Ring(4, Vector3.forward, 9.34f, 8.69f, .76f, Front, 36);
            m.Ring(5, Vector3.forward * .3f, 6.62f, 5.95f, 1, Front, 36);
            for (int i = 0; i < 10; i++)
            {
                float a = i * 36 + 18;
                var p = Radial(a) * 9;
                int first = m.VertexCount;
                m.Spar(2, Vector3.zero, p, .69f);
                m.Ring(4, p, .94f, 0, 4.5f, Front, 10);
                rig.Add(m, first, LandmarkJoint.Spoke);
                p += Vector3.forward * 2.7f;
                first = m.VertexCount;
                m.Box(0, p, new Vector3(3.75f, 3.12f, 3.6f), default, true);
                m.Box(6, p + Vector3.up * .26f, new Vector3(3.84f, 1.5f, 3.69f), default, true);
                int color = i % 2 == 0 ? 7 : 5;
                m.Box(color, p + Vector3.down * .96f, new Vector3(4, 1.51f, 4), default, true);
                m.Box(color, p + Vector3.up * 1.43f, new Vector3(4, .76f, 3.94f), default, true);
                rig.Add(m, first, LandmarkJoint.Cabin, p, i);
            }
            for (int s = -1; s <= 1; s += 2)
                m.Spar(1, Vector3.back * 1.54f, new Vector3(s * 6, -13, -1.54f), 2.18f);
            m.Ring(0, Vector3.forward, 3.45f, 0, 4.35f, Front);
            m.Ring(4, Vector3.forward * 3.22f, 3.11f, 0, .8f, Front);
            m.Box(7, Vector3.forward * 3.68f, new Vector3(3, 3, .71f), Vector3.forward * 45);
        }

        private static void Owl(ToyMould m, LandmarkMotion rig)
        {
            // 야간 교대조를 지키는 전광 부엉이. 귀와 양 날개의 안쪽을 비워 실루엣을 읽힌다.
            Plinth(m, -11, 7);
            m.Oval(1, Vector3.down * 3.4f, new Vector3(6.14f, 6.7f, 5.23f), 16, 8);
            m.Oval(3, new Vector3(0, -4.7f, 2.83f), new Vector3(4.7f, 4, 3.32f));
            m.Box(0, Vector3.up * 2, new Vector3(18, 10.64f, 8), default, true);
            m.Box(6, new Vector3(0, -.74f, 5.53f), new Vector3(2.7f, 2.7f, 2), Vector3.forward * 45);
            for (int s = -1; s <= 1; s += 2)
            {
                m.Box(0, new Vector3(s * 6, 7.23f, 0), new Vector3(5.7f, 5.7f, 4), Vector3.forward * 45);
                m.Box(7, new Vector3(s * 6, 7.04f, 2.14f), new Vector3(3.52f, 3.52f, 1), Vector3.forward * 45);
                var eye = new Vector3(s * 4.23f, 2.27f, 4.08f);
                m.Ring(5, eye, 4.22f, 0, 1, Front);
                m.Ring(4, eye + Vector3.forward * .67f, 3.73f, 0, .82f, Front);
                int first = m.VertexCount;
                m.Ring(0, eye + Vector3.forward, 2.84f, 0, 1.26f, Front);
                m.Oval(6, eye + new Vector3(-.48f, .4f, 1.77f), Vector3.one * 1.18f);
                rig.Add(m, first, LandmarkJoint.Gaze);
                first = m.VertexCount;
                for (int i = 0; i < 3; i++)
                {
                    var p = new Vector3(s * (9 - i * 1.42f), -3.5f - i * 1.15f, 0);
                    m.Box(1, p, new Vector3(2.63f, 8, 3), Vector3.forward * (s * 37), true);
                    m.Box(i == 0 ? 7 : 4, p + Vector3.forward * 1.5f,
                        new Vector3(1.13f, 6, .6f), Vector3.forward * (s * 37));
                }
                rig.Add(m, first, LandmarkJoint.Feather, new Vector3(s * 6.5f, 0, 0), s);
                m.Oval(6, new Vector3(2.6f * s, -8.58f, 3), new Vector3(2, 1, 2));
                m.Ring(7, new Vector3(1.91f * s, 8.6f, 0), 2.16f, 1.21f, 1.63f, Front);
            }
        }

        private static void WreckingBall(ToyMould m, LandmarkMotion rig)
        {
            // 종이처럼 찢어진 골조에 걸린 철거 추. 분홍 X는 붕괴 경고와 같은 색을 쓴다.
            var b = new Vector3(1, -2, 2);
            var hook = new Vector3(1, 11, 2);
            int first = m.VertexCount;
            m.Oval(0, b, Vector3.one * 6.8f, 20, 12);
            m.Ring(7, b, 6.96f, 6.43f, 1.08f, Front, 24);
            m.Ring(3, b + Vector3.forward, 6.86f, 6.44f, .59f, Front, 24);
            m.Ring(4, b + Vector3.up * 6.86f, 2.29f, 1, 1.66f, Front);
            for (int i = 0; i < 3; i++)
                m.Ring(i == 0 ? 6 : 5, b + Vector3.up * (9 + i * 1.83f), 1.78f, .84f, 1.08f,
                    new Vector3(90, i % 2 == 0 ? 50 : 0, 0), 12);
            rig.Add(m, first, LandmarkJoint.Pendulum, hook);
            for (int s = -1; s <= 1; s += 2)
            {
                first = m.VertexCount;
                var eye = b + new Vector3(s * 2.64f, 1, 6.32f);
                for (int i = -1; i <= 1; i += 2)
                    m.Box(7, eye, new Vector3(1.01f, 3.95f, 1.04f), Vector3.forward * (i * 45));
                rig.Add(m, first, LandmarkJoint.Pendulum, hook);
                for (int j = 0; j < 5; j++)
                {
                    var beam = new Vector3((9.5f - j * 1.23f) * s, -7 - j * 1.34f, .11f * j);
                    m.Box(j % 2 == 0 ? 3 : 4, beam, new Vector3(2.2f, 15, 4), Vector3.forward * (-s * (17 + j * 8)), true);
                }
            }
            first = m.VertexCount;
            m.Box(6, b + new Vector3(0, -2.4f, 6.28f), new Vector3(4.65f, 1.25f, 1), Vector3.forward * 8);
            rig.Add(m, first, LandmarkJoint.Pendulum, hook);
            m.Box(0, new Vector3(-10, -6, -4), new Vector3(4, 36, 6));
            m.Box(5, new Vector3(-10, 11, -4), new Vector3(5, 3, 7));
            m.Box(7, new Vector3(-3, 11, 0), new Vector3(19, 2.05f, 5));
            for (int i = 0; i < 6; i++)
                m.Box(0, new Vector3(-9 + i * 2.28f, 11, 2.5f), new Vector3(.94f, 2.31f, .61f), Vector3.forward * -25);
        }
    }
}
