using UnityEngine;
using static UnityEngine.Vector3;
using Drive = WhoPutThatThere.ScenicWorks.Drive;

namespace WhoPutThatThere
{
    // 큰 실루엣은 지붕, 중간 띠는 작동부, 가장 아랫단은 주행로 아래로 떨어지는 받침이다.
    // 쇼윈도 정면은 +Z. 움직이는 부품의 축은 건물 두께에 맞춰 정면으로 돌출한다.
    internal static partial class ScenicModels
    {
        private static readonly Vector3 Face = right * 90;

        internal static Drive Make(CourseTheme theme, CourseProfile style, ToyMould m, ToyMould rotor)
        {
            switch (theme)
            {
                case CourseTheme.Candy when style == CourseProfile.Sprint: return FinishTent(m, rotor);
                case CourseTheme.Candy: return Sundae(m, rotor);
                case CourseTheme.Clockwork when style == CourseProfile.Ascent: return Observatory(m, rotor);
                case CourseTheme.Clockwork when style == CourseProfile.Transit: return Carousel(m, rotor);
                case CourseTheme.Clockwork: return Pendulum(m, rotor);
                case CourseTheme.Bubble: return Reef(m, rotor);
                case CourseTheme.Midnight when style == CourseProfile.Transit: return Crane(m, rotor);
                case CourseTheme.Midnight: return Disco(m, rotor);
                case CourseTheme.Express when style == CourseProfile.Transit: return CableCar(m, rotor);
                case CourseTheme.Express: return Lighthouse(m, rotor);
                case CourseTheme.Scrap when style == CourseProfile.Descent: return Kiln(m, rotor);
                case CourseTheme.Scrap: return Digger(m, rotor);
                default: return WindWorks(m, rotor);
            }
        }

        private static Vector3 At(float angle) => Quaternion.AngleAxis(angle, forward) * up;

        private static void Deck(ToyMould m, int accent, float y)
        {
            m.Lathe(up * y, 16, (-11, 0, 0), (-10, 2, 1), (-8, 2.4f, accent), (-7, 3, 0),
                (-4, 3.3f, 1), (-2, 5, 0), (-1, 5.5f, 2), (-.35f, 5.4f, accent), (0, 4.8f, 6), (0, 0, 1));
            for (int i = 0; i < 12; i++)
            {
                var angle = up * (30 * i);
                var p = Quaternion.Euler(angle) * new Vector3(0, y - 5.25f, 3.19f);
                m.Box(i % 3 == 1 ? 0 : accent, p, new Vector3(.67f, 1.6f, .25f), angle);
            }
        }

        private static void Pin(ToyMould m, int accent)
        {
            m.Ring(0, zero, 1.4f, 0, 1, Face, 14);
            m.Oval(accent, forward * .56f, new Vector3(1.1f, 1.1f, .63f));
            m.Oval(6, new Vector3(.36f, .35f, 1.1f), one * .25f, 7, 4);
        }

        private static Drive WindWorks(ToyMould m, ToyMould rotor)
        {
            Deck(m, 4, -6);
            m.Lathe(zero, 16, (-6, 4, 0), (-4, 4.3f, 2), (-3, 3, 6), (2, 2.6f, 2),
                (3, 4, 1), (4, 3.9f, 4), (6, 2.5f, 7), (7.5f, 0, 4));
            m.Ring(1, forward * 3.7f, 1.5f, 0, 2.95f, Face);
            for (int s = -1; s <= 1; s += 2)
            {
                var p = right * (5.25f * s);
                m.Pipe(4, .83f, p + up * 3, p + down * 3, p + down * 8, down * 7);
                m.Lathe(p, 12, (1, 1, 0), (3, 1, 7), (3.3f, 1.5f, 6), (4.5f, 1.5f, 7), (4.5f, 0, 0));
                for (int i = 0; i < 3; i++)
                    m.Oval(6, p + up * (5.3f + i * 1.15f) + right * (s * i * .58f), one * (1.15f - i * .23f));
            }
            for (int i = 0; i < 5; i++)
            {
                var angle = forward * (72 * i);
                var axis = At(angle.z);
                rotor.Box(1, axis * 3, new Vector3(.72f, 5, .67f), angle);
                rotor.Box(i % 2 == 0 ? 6 : 3, axis * 4, new Vector3(2.22f, 4.9f, .54f), angle, true);
                rotor.Box(7, axis * 5.4f + forward * .3f, new Vector3(2.23f, .73f, .2f), angle);
            }
            Pin(rotor, 4);
            return Drive.Windmill;
        }

        private static Drive Sundae(ToyMould m, ToyMould rotor)
        {
            m.Lathe(zero, 16, (-16, 0, 0), (-6, 4, 5), (-5, 4.6f, 1), (-4, 4.8f, 2),
                (-3, 4.9f, 3), (-2, 4.8f, 4), (0, 2, 3), (4, 1, 6), (6, 0, 6));
            for (int i = 0; i < 12; i++)
            {
                float a = 30 * i;
                var rot = Quaternion.Euler(0, a, 0);
                m.Spar(3, down * 15, rot * new Vector3(0, -6, 4), .29f);
                m.Oval(i % 2 == 0 ? 3 : 6, rot * new Vector3(0, -2, 4.2f), new Vector3(1.5f, 1.55f, 1.43f));
            }
            m.Helix(2, down * 1.25f, 3.1f, 6, 2.4f, 1.32f, 48);
            m.Oval(3, up * 4, new Vector3(3.6f, 2.1f, 3.6f));
            m.Oval(1, up * 7, one * 1.64f);
            m.Pipe(0, .21f, up * 8, up * 10, new Vector3(1, 10), new Vector3(2, 10), 6);
            rotor.Ring(1, zero, 4.66f, 0, .91f, Face, 24);
            rotor.Hoop(6, forward * .36f, 4.46f, .43f, 24);
            for (int i = 0; i < 6; i++)
            {
                var d = At(i * 60);
                var e = At(i * 60 + 90);
                var p = forward * .54f;
                rotor.Pipe(i % 2 == 0 ? 4 : 3, .63f, p, p + d * 3, p + e * 3 + d * 3, p + e * 4, 10);
            }
            Pin(rotor, 2);
            return Drive.Dial;
        }

        private static Drive FinishTent(ToyMould m, ToyMould rotor)
        {
            Deck(m, 4, -5);
            m.Box(1, down * .45f, new Vector3(12, 8.4f, 5), rounded: true);
            for (int i = -4; i <= 4; i++)
            {
                m.Box(i % 2 == 0 ? 2 : 6, new Vector3(i * 1.5f, 4.8f, 0), new Vector3(1.51f, 1.6f, 7), rounded: true);
                for (int j = 0; j < 4; j++)
                    m.Box((i + j) % 2 == 0 ? 0 : 6, new Vector3(i * 1.22f, j * 1.22f - 1.83f, 2.5f), new Vector3(1.22f, 1.22f, .27f));
            }
            for (int i = 0; i < 4; i++)
            {
                float a = 90 * i;
                var d = At(a);
                rotor.Spar(0, zero, d * 5.5f, .56f);
                rotor.Box(i % 2 == 0 ? 4 : 7, d * 3.6f + At(a - 90) * 1.1f,
                    new Vector3(2.4f, 3.7f, .6f), forward * (a + 9), true);
            }
            Pin(rotor, 6);
            return Drive.Windmill;
        }

        private static Drive Pendulum(ToyMould m, ToyMould rotor)
        {
            Deck(m, 3, -9);
            m.Hoop(3, zero, 5, .79f, 20, 0, 180);
            m.Hoop(5, forward, 5, .29f, 20, 0, 180);
            m.Ring(1, forward, 3.67f, 0, 2.3f, Face);
            for (int i = 0; i < 12; i++)
                m.Box(4, At(30 * i) * 3 + forward * 2.2f, new Vector3(.36f, 1, .42f), forward * (30 * i));
            for (int s = -1; s <= 1; s += 2)
            {
                m.Lathe(right * (s * 5), 10, (-10, 0, 0), (-8, 1.42f, 3), (-7, 1, 4), (.3f, 1, 2), (1, 0, 3));
                m.Oval(5, right * (s * 5), one * 1.52f);
            }
            rotor.Box(6, up * 1.32f, new Vector3(.54f, 3, .56f));
            rotor.Box(3, down * 3, new Vector3(.58f, 6, .52f));
            rotor.Hoop(4, down * 6, 1.99f, .43f);
            rotor.Oval(5, down * 6, one * 1.74f);
            Pin(rotor, 4);
            return Drive.Swing;
        }

        private static Drive Observatory(ToyMould m, ToyMould rotor)
        {
            Deck(m, 5, -6);
            m.Lathe(zero, 16, (-7, 4, 0), (-5, 5, 3), (-4, 4.9f, 4), (-1, 2.7f, 1),
                (2, 2, 5), (3, 0, 3));
            m.Hoop(3, zero, 6.23f, .65f, 32);
            m.Hoop(4, forward, 6.23f, .28f, 32);
            m.Oval(4, up * 6.4f, one * 1.15f);
            m.Oval(3, up * 7.72f, one * .55f);
            rotor.Oval(5, zero, one * 2.85f, 14, 8);
            rotor.Hoop(6, zero, 4.6f, .24f, 24);
            rotor.Oval(7, up * 4.6f, one * 1.19f);
            rotor.Oval(4, down * 4.6f, one * .7f);
            rotor.Ring(3, zero, 3.8f, 2.5f, .5f, new Vector3(16, 0, -34));
            return Drive.Planet;
        }

        private static Drive Carousel(ToyMould m, ToyMould rotor)
        {
            Deck(m, 4, -5);
            m.Lathe(zero, 20, (-5, 2.36f, 0), (3, 2, 2), (4, 6, 0),
                (5, 6.4f, 4), (7, 2, 7), (9, 0, 4));
            for (int i = 0; i < 10; i++)
            {
                var p = Quaternion.Euler(0, i * 36, 0) * forward * 5;
                m.Oval(i % 2 == 0 ? 6 : 7, p + up * 4.5f, new Vector3(1.98f, 1.26f, 1.98f));
                if (p.z <= 2) m.Spar(3, p + down * 5, p + up * 4, .47f);
            }
            rotor.Box(3, zero, new Vector3(.42f, 10, .45f));
            rotor.Oval(6, zero, new Vector3(2.7f, 1.6f, 1.33f));
            rotor.Oval(6, new Vector3(2, 1.53f), new Vector3(1.35f, 1.05f, .96f));
            rotor.Oval(0, new Vector3(2.25f, 1.8f, .9f), one * .24f);
            rotor.Pipe(7, .46f, left * 2, new Vector3(-3.5f, .4f), new Vector3(-3.5f, -1), new Vector3(-4, -2));
            for (int s = -1; s <= 1; s += 2)
                rotor.Spar(6, right * s, new Vector3(s * 2, -2, 0), .75f);
            return Drive.Bellows;
        }
    }
}
