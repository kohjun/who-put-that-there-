using UnityEngine;
using static UnityEngine.Vector3;
using Drive = WhoPutThatThere.ScenicWorks.Drive;

namespace WhoPutThatThere
{
    internal static partial class ScenicModels
    {
        private static Drive Reef(ToyMould m, ToyMould rotor)
        {
            m.Lathe(zero, 14, (-17, 0, 0), (-11, 3.2f, 1), (-8, 3, 3), (-6, 6, 2),
                (-4, 6.5f, 4), (-4, 0, 2));
            for (int i = -3; i <= 3; i++)
            {
                var shell = down * 3.7f + back * 1.5f;
                var tip = shell + At(20 * i) * (10.3f - Mathf.Abs(i));
                m.Spar(i % 2 == 0 ? 5 : 6, shell, tip, 2.03f);
                m.Oval(i % 2 == 0 ? 5 : 6, tip, one * 1.43f);
                m.Spar(4, shell + forward, tip + forward, .45f);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                var stem = new Vector3(4 * s, -6, 1);
                for (int i = 0; i < 3; i++)
                {
                    var tip = new Vector3((5 + 1.8f * i) * s, 3 - 2 * i, 1);
                    m.Pipe(7, .53f, stem, stem + up * 3, tip + down * 3, tip);
                    m.Oval(7, tip, one * .63f);
                    m.Oval(6, tip + up * 1.6f, one * (.75f - i * .12f));
                }
            }
            for (int i = 0; i < 5; i++)
            {
                var d = At(i * 72);
                rotor.Pipe(3, .95f, zero, d, d * 2.54f, d * 4 + At(i * 72 + 90));
                rotor.Oval(3, d * 4 + At(i * 72 + 90), one * .95f);
                rotor.Oval(1, d * 2.8f + forward * .9f, one * .32f);
            }
            rotor.Oval(6, forward, one * 1.68f);
            return Drive.Planet;
        }

        private static Drive Disco(ToyMould m, ToyMould rotor)
        {
            Deck(m, 7, -6);
            m.Box(1, zero, new Vector3(11, 10, 4.3f), rounded: true);
            m.Hoop(7, zero, 6.54f, .7f, 24, 0, 180);
            m.Hoop(4, forward * .55f, 6.56f, .23f, 24, 0, 180);
            for (int s = -1; s <= 1; s += 2)
            {
                m.Oval(3, right * 6.5f * s, new Vector3(2.2f, 3.22f, 2.7f));
                m.Box(4, new Vector3(s * 6.52f, 0, 2.56f), new Vector3(1.3f, 3.2f, .63f), rounded: true);
                for (int i = 0; i < 4; i++)
                    m.Box(i == 3 ? 7 : 4, new Vector3(s * 4.74f, -1.4f + i, 2.24f), new Vector3(.65f, .58f, .3f));
            }
            rotor.Ring(0, zero, 4.77f, 0, .78f, Face, 24);
            rotor.Hoop(3, forward * .42f, 4.11f, .16f, 28);
            rotor.Hoop(4, forward * .42f, 3.3f, .22f, 24, -30, 132);
            rotor.Hoop(4, forward * .42f, 3.3f, .22f, 24, 150, 132);
            rotor.Ring(7, forward * .49f, 2.37f, 0, .32f, Face);
            rotor.Oval(6, forward * .71f, one * .63f);
            return Drive.Dial;
        }

        private static void Truss(ToyMould m, int accent, Vector3 root, int bays)
        {
            for (int i = 0; i < bays; i++)
            {
                var a = root + up * (i * 3);
                for (int s = -1; s <= 1; s += 2)
                {
                    var v = right * (s * 1.55f);
                    m.Spar(accent, a + v, a + v + up * 3, .65f);
                    m.Spar(1, a + v, a - v + up * 3, .38f);
                }
            }
        }

        private static Drive Crane(ToyMould m, ToyMould rotor)
        {
            Truss(m, 3, new Vector3(-5.3f, -15, 0), 7);
            m.Box(1, new Vector3(-5.3f, -11, 0), new Vector3(5, 3.8f, 6), rounded: true);
            m.Box(4, new Vector3(0, 4.5f, .4f), new Vector3(17, 1.4f, 3.2f), rounded: true);
            m.Spar(0, new Vector3(-5, 8), new Vector3(8, 5), .49f);
            m.Box(7, new Vector3(-5, 5), new Vector3(5, 6, 5), rounded: true);
            m.Box(0, new Vector3(-5, 5.5f, 2.45f), new Vector3(3.5f, 2.78f, .33f), rounded: true);
            m.Box(5, new Vector3(-5.7f, 5.5f, 2.64f), new Vector3(1.22f, 2.24f, .2f));
            m.Box(3, new Vector3(0, 2, 2), new Vector3(1.47f, 5, 2.26f));
            m.Ring(1, forward * 2.48f, 1.45f, 0, 1.21f, Face);
            rotor.Spar(0, zero, down * 6, .48f);
            rotor.Oval(3, down * 6.4f, one * 2.56f, 14, 8);
            rotor.Ring(7, down * 6.4f, 2.57f, 0, 1.2f);
            rotor.Ring(4, down * 6.4f, 2.62f, 0, .45f);
            Pin(rotor, 7);
            return Drive.Swing;
        }

        private static Drive Lighthouse(ToyMould m, ToyMould rotor)
        {
            m.Lathe(back, 16, (-16, 0, 0), (-15, 4.8f, 0), (-10, 4.66f, 2), (-6, 4, 6),
                (-3, 3.55f, 7), (2, 3, 6), (2.5f, 4.27f, 1), (3.3f, 4.2f, 2),
                (3.6f, 2.82f, 1), (6, 2.73f, 4), (6.95f, 3.52f, 1), (9, 0, 7));
            for (int i = 0; i < 8; i++)
            {
                var p = Quaternion.Euler(0, 45 * i, 0) * forward * 2.84f + back;
                m.Spar(0, p + up * 3, p + up * 7, .36f);
            }
            m.Ring(1, forward * 2.75f, 1.37f, 0, 2.1f, Face);
            m.Hoop(4, forward * 2.79f, 6.15f, .27f, 32);
            for (int i = 0; i < 3; i++)
            {
                var d = At(120 * i);
                rotor.Box(2, d * 3.2f, new Vector3(1.36f, 5.52f, .59f), forward * (120 * i), true);
                rotor.Oval(7, d * 5.14f, one * .69f);
                rotor.Oval(6, d * 4.14f, one * .69f);
            }
            Pin(rotor, 4);
            return Drive.Windmill;
        }

        private static Drive CableCar(ToyMould m, ToyMould rotor)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                var p = right * (s * 7);
                Truss(m, 2, p + down * 13, 6);
                m.Lathe(p, 12, (4, 1.86f, 0), (5, 2.13f, 2), (6, 2, 6), (8.2f, 0, 7));
                m.Spar(2, p + up * 4.3f, p + up * 4.3f + forward * 4, .84f);
                m.Ring(4, p + up * 4.3f + forward * 4, .81f, 0, .48f, Face, 10);
                m.Pipe(6, .24f, p + up * 5, p + down * 2, p * .5f + down * 4, down * 4);
            }
            m.Box(0, new Vector3(0, 4.3f, 3.5f), new Vector3(15, .5f, .56f));
            rotor.Box(1, up * 2, new Vector3(.63f, 4.5f, .5f));
            rotor.Box(7, zero, new Vector3(5.6f, 4.66f, 3), rounded: true);
            rotor.Box(6, up * 1.97f, new Vector3(5.7f, .66f, 3.26f), rounded: true);
            for (int i = -1; i <= 1; i++)
            {
                rotor.Box(0, new Vector3(i * 1.6f, .42f, 1.46f), new Vector3(1.34f, 1.93f, .49f), rounded: true);
                rotor.Oval(3, new Vector3(i * 1.6f - .25f, .78f, 1.71f), new Vector3(.16f, .42f, .1f), 6, 4);
            }
            rotor.Box(4, new Vector3(0, -1.15f, 1.52f), new Vector3(5.5f, .43f, .28f));
            return Drive.Shuttle;
        }

        private static Drive Kiln(ToyMould m, ToyMould rotor)
        {
            Deck(m, 7, -7);
            m.Lathe(back * 2, 16, (-8, 3, 0), (-5, 5, 2), (1, 4.3f, 1),
                (2, 5, 0), (3, 5, 3), (3, 0, 7));
            m.Helix(4, new Vector3(0, -5, -2), 4.9f, 6.3f, 2.2f, .42f, 54);
            for (int s = -1; s <= 1; s += 2)
            {
                var p = right * (s * 6.24f) + back;
                m.Pipe(3, .75f, p + down * 6, p + up * 4, p + up * 7, p * .5f + up * 5.5f);
                m.Oval(7, p * .5f + up * 5.5f, one * .98f);
                m.Oval(5, p * .5f + up * 4, one * .55f);
                rotor.Oval(5, new Vector3(s * 2.2f, 4, 0), one * .44f);
            }
            rotor.Lathe(zero, 12, (-2, 0, 0), (0, 2.5f, 7), (2, 2, 4), (5.32f, 0, 5));
            rotor.Oval(6, new Vector3(0, 0, 1.62f), new Vector3(1.5f, 1.82f, .94f));
            return Drive.Lift;
        }

        private static Drive Digger(ToyMould m, ToyMould rotor)
        {
            Deck(m, 4, -6);
            m.Box(4, down * 2.4f, new Vector3(12, 6, 5), rounded: true);
            m.Box(0, new Vector3(-3, 3, -1), new Vector3(6, 7, 5), rounded: true);
            m.Box(3, new Vector3(-3, 3.62f, 1.63f), new Vector3(4.83f, 4.5f, .54f), rounded: true);
            m.Box(4, new Vector3(-3, 7, -1), new Vector3(7, 1.26f, 6), rounded: true);
            m.Pipe(1, .84f, right * 5, new Vector3(6, 6), new Vector3(6, 6), new Vector3(2, 6));
            m.Oval(7, new Vector3(2, 6), one * 1.25f);
            rotor.Hoop(1, zero, 4.81f, .73f, 28);
            for (int i = 0; i < 8; i++)
            {
                var d = At(i * 45);
                rotor.Spar(3, zero, d * 4.8f, .87f);
                rotor.Box(i % 2 == 0 ? 5 : 7, d * 5.41f, new Vector3(2.12f, 1.98f, 1.44f),
                    forward * (45 * i + 18), true);
            }
            Pin(rotor, 4);
            return Drive.Dial;
        }
    }
}
