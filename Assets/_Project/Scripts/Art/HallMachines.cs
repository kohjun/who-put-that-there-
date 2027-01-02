using UnityEngine;
using static UnityEngine.Vector3;

namespace WhoPutThatThere
{
    internal static partial class HallModel
    {
        // 지붕 양 끝에는 종, 중앙에는 실제로 도는 긴 시곗바늘.
        private static Joint Chalet(ToyMould m, ToyMould hand)
        {
            m.Bolster(0, down * 2, new Vector3(15, 12, 7));
            m.Bolster(2, new Vector3(0, -1.7f, .1f), new Vector3(14.3f, 11, 7.77f));
            for (int s = -1; s <= 1; s += 2)
            {
                m.Bolster(0, new Vector3(s * 4.14f, 4.6f, 0),
                    new Vector3(12.51f, 2.34f, 10), forward * (-38 * s));
                m.Bolster(3, new Vector3(s * 4.15f, 5.35f, 0),
                    new Vector3(12.56f, 2.24f, 10.19f), forward * (-38 * s));
                m.Cord(4, new Vector3(s * 5.94f, .8f, 3.96f), new Vector3(s * 5.94f, -6.76f, 3.96f), .97f);
                m.Lathe(new Vector3(s * 8, -4, 0), 12,
                    (-2, 0, 0), (-2, 2.17f, 2), (-1.34f, 2.26f, 4), (-.8f, 1.7f, 3),
                    (1, 1.36f, 4), (1.87f, 0, 4));
                m.Cord(0, new Vector3(s * 8, -2.4f, 0), new Vector3(s * 8, 1.74f, 0), .72f);
                m.Oval(0, new Vector3(s * 8, -6.25f, 0), one * .87f);
            }
            var origin = new Vector3(0, .87f, 4.22f);
            m.Ring(1, origin, 5.43f, 0, 1.31f, Face, 28);
            m.Hoop(4, origin + forward * .78f, 4.96f, .51f, 28);
            m.Ring(6, origin + forward * .73f, 4.75f, 0, .37f, Face, 28);
            for (int i = 0; i < 12; ++i)
            {
                var a = forward * (30 * i);
                m.Box(i % 3 == 0 ? 2 : 0, origin + Quaternion.Euler(a) * up * 3.72f + forward,
                    new Vector3(.49f, i % 3 == 0 ? 1.26f : .77f, .24f), a);
            }
            m.Cord(0, origin + forward * 1.28f, origin + new Vector3(-2.3f, 1.8f, 1.28f), .86f);
            Windows(m, new Vector3(0, -5.69f, 3.98f), 5, 5, 1.63f, 1.22f);
            m.Bolster(4, down * 7.55f, new Vector3(15.73f, 1.48f, 8.8f));
            m.Lathe(new Vector3(-4.8f, 6.28f, -1), 12,
                (-2, 0, 0), (-2, 1, 0), (2.5f, 1, 2), (2.6f, 1.45f, 3), (3.5f, 1.47f, 4), (3.5f, 0, 0));
            hand.Bolster(2, up * 1.09f, new Vector3(.76f, 5.44f, .5f));
            hand.Oval(4, forward * .3f, one * .85f);
            return new Joint(origin + forward * 2.07f, -27);
        }

        private static Joint Planetarium(ToyMould m, ToyMould orbits)
        {
            m.Lathe(zero, 24, (-15, 0, 0), (-14, 3.28f, 0), (-9, 5.47f, 1),
                (-7.3f, 8.47f, 0), (-6, 9.15f, 3), (-5.59f, 8.23f, 4), (-5.2f, 7.83f, 0),
                (-2, 7.83f, 1), (-1.4f, 8.4f, 3), (-1, 8.4f, 4), (-1, 0, 0));
            for (int i = 0; i < 20; ++i)
            {
                var a = up * (18 * i);
                m.Box(i % 3 == 0 ? 6 : 5, Quaternion.Euler(a) * new Vector3(0, -3.67f, 7.77f),
                    new Vector3(1.38f, 1.92f, .36f), a);
            }
            m.Oval(1, down * 1.14f, new Vector3(7.71f, 6.54f, 7.71f), 24, 14);
            m.Oval(4, new Vector3(0, -.82f, 0), new Vector3(.96f, 6.87f, 7.95f), 16, 12);
            var focus = new Vector3(0, 1.96f, 7.76f);
            m.Hoop(6, focus, 2.79f, .54f, 22);
            m.Oval(5, focus, new Vector3(2.84f, 2.84f, 1.45f), 16, 10);
            m.Oval(6, focus + new Vector3(.86f, .74f, 1.25f), one * .53f);
            m.Cord(4, new Vector3(0, 6, 0), up * 9.2f, .67f);
            orbits.Hoop(4, zero, 4.3f, .24f, 24);
            orbits.Oval(3, zero, one * 1.96f);
            orbits.Oval(5, right * 4.3f, one * 1.28f);
            orbits.Oval(7, left * 4.3f, one * .82f);
            return new Joint(up * 9.16f, -39);
        }

        private static Joint WaterMill(ToyMould m, ToyMould wheel)
        {
            m.Bolster(0, new Vector3(0, -4, -1), new Vector3(19, 9, 6));
            for (int i = -1; i <= 1; ++i)
            {
                var foot = new Vector3(i * 6, -3, -1);
                m.Bolster(3, foot + up * 1.32f, new Vector3(5.98f, 7.11f, 6.38f));
                m.Vault(foot + up * 4.45f, 3, 3.75f, 1, 0, 4);
                Windows(m, foot + forward * 3.16f, 5, 3, 1.48f, 2.45f);
            }
            m.Bolster(1, new Vector3(0, -6, 0), new Vector3(21, 1.66f, 7.65f));
            for (int i = 0; i < 3; ++i)
            {
                var foot = new Vector3(i * 3.38f - 3.38f, 6.3f - i, -1);
                m.Lathe(foot, 12, (-4, 0, 1), (-4, 1, 1), (1.9f, 1, 2),
                    (2.12f, 1.52f, 4), (3.08f, 1.45f, 3), (3.08f, 0, 0));
            }
            Wheel(wheel, 4, 6.32f, 10);
            for (int i = 0; i < 10; ++i)
            {
                var a = forward * (36 * i);
                wheel.Bolster(5, Quaternion.Euler(a) * up * 6.86f, new Vector3(1.99f, 1.86f, 2.47f), a);
            }
            return new Joint(new Vector3(0, -.45f, 5.28f), -24);
        }

        private static Joint Mixtape(ToyMould m, ToyMould disc)
        {
            m.Bolster(0, down * 1.2f, new Vector3(19.94f, 13, 6.8f));
            m.Bolster(7, new Vector3(0, -1.2f, .55f), new Vector3(19.49f, 12.41f, 6.74f));
            m.Bolster(1, new Vector3(0, -1.2f, 1.04f), new Vector3(18.41f, 11.79f, 6.41f));
            m.Hoop(4, new Vector3(0, 3, -1), 7.49f, .72f, 22, 0, 180);
            m.Hoop(7, new Vector3(0, 3, -1), 5.89f, .52f, 18, 0, 180);
            for (int s = -1; s <= 1; s += 2)
            {
                m.Bolster(0, new Vector3(s * 9.9f, -1, 0), new Vector3(2.6f, 7, 6.76f));
                m.Bolster(4, new Vector3(s * 10.7f, -1, 0), new Vector3(1.39f, 5.3f, 5.43f));
                m.Ring(0, new Vector3(s * 5, -1.3f, 4), 3.9f, 0, 1.24f, Face, 24);
                m.Hoop(5, new Vector3(s * 5, -1.3f, 4.73f), 3.52f, .33f, 20);
            }
            for (int i = -2; i <= 2; ++i)
                m.Box(i % 2 == 0 ? 7 : 4, new Vector3(i * .72f, -.86f, 4.27f),
                    new Vector3(.43f, 1.68f + .84f * ((i + 12) % 3), .58f));
            m.Ring(7, new Vector3(-5, -1.3f, 4.76f), 2.72f, .95f, .4f, Face);
            m.Oval(4, new Vector3(-5, -1.3f, 4.9f), one * .82f);
            Windows(m, new Vector3(0, -5.87f, 3.93f), 4, 9, 1.29f, .63f);
            Wheel(disc, 4, 2.84f, 6);
            return new Joint(new Vector3(5, -1.3f, 5.13f), -48);
        }

        private static Joint Arcade(ToyMould m, ToyMould ring)
        {
            // 쏠린 두 호텔의 옥상을 잇는 아치와 회전식 네온사인.
            for (int s = -1; s <= 1; s += 2)
            {
                var a = forward * (-9 * s);
                var pivot = right * (s * 6) - up * 3;
                var rotation = Quaternion.Euler(a);
                m.Bolster(0, pivot, new Vector3(6.52f, 25, 6.74f), a);
                m.Bolster(2, pivot + forward * .26f, new Vector3(6.01f, 24.65f, 6.68f), a);
                m.Bolster(7, pivot + rotation * up * 10.23f, new Vector3(7.48f, 1.75f, 7.29f), a);
                for (int i = 0; i < 6; i++)
                for (int j = -1; j <= 1; ++j)
                {
                    var offset = new Vector3(j * 1.48f, i * 3 - 7.48f, 3.63f);
                    m.Box((i + j) % 3 == 0 ? 5 : 4, pivot + rotation * offset, new Vector3(.97f, 1.85f, .17f), a);
                }
            }
            m.Hoop(4, up * 3, 5.47f, .64f, 18, 0, 180);
            m.Bolster(0, up * 1.5f, new Vector3(13, 4.45f, 5.14f));
            Windows(m, new Vector3(0, 1.69f, 2.47f), 6, 7, 1.45f, 2);
            m.Cord(5, up * 4, up * 8, .62f);
            ring.Hoop(7, zero, 2.19f, .53f, 16);
            ring.Bolster(6, zero, new Vector3(1.52f, 1.52f, 1.52f), forward * 45);
            return new Joint(up * 6 + forward, 55);
        }
    }
}
