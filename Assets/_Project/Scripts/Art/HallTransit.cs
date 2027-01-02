using UnityEngine;
using static UnityEngine.Vector3;

namespace WhoPutThatThere
{
    internal static partial class HallModel
    {
        private static Joint Concourse(ToyMould m, ToyMould rotor)
        {
            // 가운데가 높은 유리 지붕 세 개와 둥근 개찰구를 받치는 맞은편 터미널.
            m.Bolster(0, down * 6.7f, new Vector3(21, 4.1f, 9.5f));
            m.Bolster(2, down * 5.14f, new Vector3(21.6f, 2.19f, 10.49f));
            for (int i = -1; i <= 1; ++i)
            {
                float h = i == 0 ? 2.6f : 1.2f;
                float radius = i == 0 ? 4.46f : 3;
                var p = new Vector3(i * 7.39f, h, 0);
                m.Vault(p, radius, 4.19f, 2, 3, 6);
                m.Bolster(1, new Vector3(p.x, (h - 5) * .5f, 0), new Vector3(radius * 2, h + 5, 7.1f));
                Windows(m, new Vector3(p.x, h - 1.93f, 3.48f), 5, i == 0 ? 5 : 3, 1.46f, 2.11f);
                m.Bolster(4, p, new Vector3(radius * 2, .94f, 9.28f));
                if (i == 0) continue;
                m.Cord(6, p + up * 3.1f, p + up * 6.5f, .4f);
                m.Bolster(7, p + new Vector3(1, 5.6f, 0), new Vector3(2.44f, 1.47f, .28f));
            }
            for (int i = -1; i <= 1; i += 2)
                m.Lathe(right * (4.37f * i) + forward * 4.28f, 12,
                    (-6, 0, 0), (-6, .82f, 0), (-4, .95f, 4), (-3.84f, .68f, 1),
                    (2, .68f, 6), (2.4f, .82f, 1), (2.4f, 0, 2));
            Wheel(rotor, 4, 2.16f, 6);
            return new Joint(new Vector3(0, 3.5f, 4.92f), 37);
        }

        private static Joint Airliner(ToyMould m, ToyMould fan)
        {
            // 정면에서 양쪽 날개와 중앙 프로펠러로 읽히는 여객기 격납고.
            m.Bolster(0, down * 6.41f, new Vector3(19.72f, 3.1f, 9.65f));
            m.Bolster(1, down * 3.3f, new Vector3(13.51f, 5.37f, 7.25f));
            m.Vault(down * 1.14f, 7.09f, 4.25f, 2, 0, 4);
            for (int i = -1; i <= 1; i += 2)
            {
                var twist = forward * (i * 15);
                m.Bolster(6, new Vector3(6.41f * i, 1.18f, 3.83f), new Vector3(8.55f, 1.41f, 3.89f), twist);
                m.Bolster(7, new Vector3(9.68f * i, 2.18f, 3.78f), new Vector3(1.66f, 1.58f, 3.87f), twist);
                var engine = new Vector3(6.7f * i, -.17f, 4.2f);
                m.Ring(2, engine, 1.55f, 0, 4.4f, Face, 14);
                m.Ring(1, engine + forward * 2.32f, 1.29f, 0, .55f, Face, 14);
                m.Oval(5, engine + forward * 2.68f, one * .6f);
                m.Cord(4, engine + down, new Vector3(7 * i, -5, 3.79f), .73f);
            }
            m.Oval(6, new Vector3(0, .22f, 3.28f), new Vector3(3.7f, 3.34f, 5.47f), 20, 12);
            m.Oval(3, new Vector3(0, 2.59f, 4.65f), new Vector3(2.64f, 1.4f, 1.95f), 16, 8);
            m.Cord(1, new Vector3(0, 2.11f, 6.53f), new Vector3(0, 4, 4.95f), .45f);
            m.Bolster(7, new Vector3(0, 5.5f, -2.23f), new Vector3(1.3f, 7.41f, 3.74f));
            for (int i = 0; i < 3; ++i)
            {
                var a = forward * (120 * i);
                fan.Bolster(4, Quaternion.Euler(a) * up * 2, new Vector3(1.27f, 3.8f, .77f), a);
            }
            fan.Oval(7, forward * .47f, one * 1.05f);
            return new Joint(new Vector3(0, .23f, 8.89f), -184);
        }

        private static Joint BlastFurnace(ToyMould m, ToyMould gear)
        {
            // 두 굴뚝 사이를 관통하는 가로 배관과 안전 난간이 달린 제련 공장.
            m.Bolster(0, down * 5, new Vector3(20.8f, 8.9f, 8.2f));
            m.Bolster(3, down * 2.69f, new Vector3(21.19f, 2.86f, 8.62f));
            m.Bolster(4, down * .86f, new Vector3(21.77f, 1.31f, 8.68f));
            for (int s = -1; s <= 1; s += 2)
            {
                var p = new Vector3(s * 6.35f, 0, -1.22f);
                m.Lathe(p, 16, (-1, 0, 0), (-1, 3.35f, 0), (.92f, 3.35f, 1),
                    (1.48f, 2.73f, 0), (3, 2.48f, 2), (4.25f, 2.18f, 6),
                    (5.65f, 1.95f, 3), (6.42f, 1.78f, 0), (6.7f, 2.56f, 3),
                    (7.93f, 2.74f, 4), (8.15f, 1.75f, 5), (7.58f, 0, 0));
                m.Hoop(3, right * (s * 3.16f) + up * 2.42f, 3.15f, .82f, 16, 0, 180);
                Windows(m, new Vector3(s * 7.21f, -5.63f, 4.11f), 5, 3, 1.3f, 2.74f);
                m.Bolster(1, new Vector3(s * 4.5f, -2.99f, 3.99f), new Vector3(1.41f, 10, 1.6f), forward * (-s * 14));
            }
            m.Cord(1, down * .25f, up * 2.47f, 1.55f);
            m.Oval(4, up * 2.42f, one * .93f);
            m.Ring(1, new Vector3(0, -1.27f, 4.22f), 4.45f, 0, .94f, Face);
            Wheel(gear, 4, 3.53f, 8);
            for (int i = 0; i < 12; ++i)
            {
                var angle = forward * (i * 30);
                gear.Box(5, Quaternion.Euler(angle) * up * 3.92f, new Vector3(1, 1.12f, .97f), angle);
            }
            return new Joint(new Vector3(0, -1.27f, 5.37f), -28);
        }

        private static Joint Volcano(ToyMould m, ToyMould lava)
        {
            // 12각 용광로의 경사를 따라 용암이 흘러내리며 상부의 금속 구체가 들썩인다.
            m.Lathe(zero, 12, (-15, 0, 0), (-12, 4, 1), (-7.5f, 9.5f, 0),
                (-5, 10.75f, 1), (-4, 10.42f, 2), (-.6f, 6.14f, 0),
                (3.45f, 4.2f, 1), (3.92f, 4.93f, 3), (4.8f, 5.18f, 4),
                (5.45f, 4.49f, 5), (5.42f, 0, 3));
            for (int i = 0; i < 12; ++i)
            {
                var r = Quaternion.Euler(up * (i * 30)) * forward;
                var a = up * 4.19f + r * 4.4f;
                var b = down * .37f + r * 6.03f;
                m.Cord(3, a, b, 1.38f);
                if (i % 2 == 0) m.Cord(4, b, r * 10.41f - up * 4.37f, 1.07f);
                else m.Oval(5, b, one * .76f);
            }
            m.Hoop(0, new Vector3(0, 1.36f, -5), 8.6f, 1, 24, 0, 180);
            m.Hoop(4, new Vector3(0, 1.36f, -4.39f), 8.6f, .57f, 24, 0, 180);
            for (int s = -1; s <= 1; s += 2)
                m.Cord(0, new Vector3(s * 8.6f, 1.4f, -5), new Vector3(s * 8.6f, -5, -4), 1.95f);
            lava.Oval(4, zero, one * 2.12f, 14, 8);
            lava.Oval(6, new Vector3(.69f, .68f, 1.82f), one * .48f);
            lava.Oval(5, new Vector3(2.69f, -.27f, .94f), one * .78f);
            lava.Oval(3, new Vector3(-2.75f, 1.92f, .39f), one * 1.17f);
            return new Joint(up * 6.41f, 0, 2.5f);
        }
    }
}
