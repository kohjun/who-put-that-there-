using UnityEngine;

namespace WhoPutThatThere
{
    // 호위정 두 대 사이의 한 자리에만 코스별 장난감을 올린다. 날개와 운동축을
    // 한 메시 안에 묶고 원래 도색 팔레트를 써서 별도 그림자나 재질이 필요 없다.
    internal static partial class SkyParade
    {
        private static readonly Vector3 Face = new Vector3(90, 0, 0);
        internal static Mesh Model(CourseTheme theme, CourseProfile profile, LandmarkMotion rig)
        {
            var m = new ToyMould();
            switch (theme, profile)
            {
                case (CourseTheme.Candy, CourseProfile.Sprint): Taffy(m, rig); break;
                case (CourseTheme.Candy, _): Sundae(m, rig); break;
                case (CourseTheme.Bubble, _): Puffer(m, rig); break;
                case (CourseTheme.Clockwork, CourseProfile.Ascent): Moon(m, rig); break;
                case (CourseTheme.Clockwork, CourseProfile.Transit): Carousel(m, rig); break;
                case (CourseTheme.Clockwork, _): Cuckoo(m, rig); break;
                case (CourseTheme.Express, CourseProfile.Transit): Gondola(m, rig); break;
                case (CourseTheme.Express, _): Parcel(m, rig); break;
                case (CourseTheme.Midnight, CourseProfile.Transit): Bat(m, rig); break;
                case (CourseTheme.Midnight, _): Saucer(m, rig); break;
                case (CourseTheme.Scrap, CourseProfile.Descent): Cauldron(m, rig); break;
                case (CourseTheme.Scrap, _): Digger(m, rig); break;
                default: Aviator(m, rig); break;
            }
            return m.Finish("Parade_" + theme + "_" + profile);
        }

        private static void Eyes(ToyMould m, Vector3 center, float span, float scale)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                var p = center + Vector3.right * (span * s);
                m.Oval(0, p, new Vector3(.46f, .68f, .41f) * scale);
                m.Oval(6, p + new Vector3(-.1f, .21f, .35f) * scale, Vector3.one * (.18f * scale), 8, 4);
            }
        }

        private static void Flippers(ToyMould m, LandmarkMotion rig, float span, int color, int band, float y)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                var p = new Vector3(span * s, y, 0);
                int begin = m.VertexCount;
                m.Oval(color, p + Vector3.right * s * 1.2f, new Vector3(2.16f, .6f, 1.67f));
                m.Oval(band, p + Vector3.right * s * 2.55f, new Vector3(.6f, .54f, 1.21f));
                rig.Add(m, begin, LandmarkJoint.Wing, p, s);
            }
        }

        // 스카이 팩토리의 고글 쓴 오리 조종사.
        private static void Aviator(ToyMould m, LandmarkMotion rig)
        {
            m.Oval(4, Vector3.down * 1.85f, new Vector3(3.9f, 2.71f, 4.21f), 18, 10);
            m.Oval(4, Vector3.up * 1.65f, new Vector3(3.43f, 3.1f, 3.4f), 18, 10);
            m.Oval(1, Vector3.up * 3.24f, new Vector3(3.4f, 2.36f, 3.64f), 16, 10);
            m.Oval(7, new Vector3(0, .23f, 3.15f), new Vector3(2.17f, .61f, 1.9f), 14, 8);
            m.Oval(6, new Vector3(0, -1.77f, 2.12f), new Vector3(3.33f, 2.35f, 2.45f), 14, 8);
            for (int s = -1; s <= 1; s += 2)
            {
                var p = new Vector3(s * 1.5f, 2.27f, 2.94f);
                m.Hoop(0, p, 1.22f, .39f);
                m.Ring(3, p, 1.1f, 0, .41f, Face);
            }
            Eyes(m, new Vector3(0, 2.14f, 3.31f), 1.5f, 1);
            Flippers(m, rig, 3.1f, 4, 7, -1.1f);
        }

        private static void Sundae(ToyMould m, LandmarkMotion rig)
        {
            m.Lathe(Vector3.zero, 16, (-6, 0, 0), (-5.78f, .47f, 0), (-1.2f, 2.72f, 5),
                (-.68f, 3.23f, 0), (-.22f, 3.26f, 5), (.12f, 3, 3));
            for (int i = 0; i < 3; i++)
            {
                float r = 3.75f - i * .68f;
                m.Oval(i == 0 ? 4 : i == 1 ? 2 : 6, new Vector3((i - 1) * -.3f, i * 1.63f + .65f, 0),
                    new Vector3(r, 1.95f, r), 16, 8);
            }
            Eyes(m, new Vector3(-.04f, .86f, 3.43f), 1.23f, .87f);
            int first = m.VertexCount;
            m.Oval(1, new Vector3(.74f, 5.15f, 0), Vector3.one * 1.39f);
            m.Spar(0, new Vector3(.74f, 5.37f, 0), new Vector3(.18f, 7.23f, 0), .25f);
            m.Oval(4, new Vector3(-.52f, 6.16f, 0), new Vector3(1.2f, .48f, .64f));
            rig.Add(m, first, LandmarkJoint.Sway, Vector3.up * 4);
        }

        private static void Taffy(ToyMould m, LandmarkMotion rig)
        {
            m.Oval(1, Vector3.zero, Vector3.one * 3.41f, 18, 10);
            m.Hoop(6, Vector3.forward * 1.36f, 2.75f, .52f);
            for (int i = 0; i < 8; i++)
            {
                var axis = Quaternion.Euler(0, 0, i * 45) * Vector3.up;
                m.Spar(i % 2 == 0 ? 6 : 3, Vector3.forward * 3.4f, axis * 2.72f + Vector3.forward * 2.2f, .63f);
            }
            m.Oval(4, Vector3.forward * 3, new Vector3(1.81f, 1.6f, .87f));
            Eyes(m, Vector3.forward * 3.76f, .75f, .63f);
            for (int s = -1; s <= 1; s += 2)
            {
                int begin = m.VertexCount;
                var p = Vector3.right * (3.33f * s);
                for (int i = -1; i <= 1; i++)
                    m.Spar(i == 0 ? 4 : 2, p, p + new Vector3(s * 3.57f, i * 1.88f, 0), 1.58f);
                rig.Add(m, begin, LandmarkJoint.Wing, p, s);
            }
        }

        private static void Puffer(ToyMould m, LandmarkMotion rig)
        {
            m.Oval(7, Vector3.zero, new Vector3(4.1f, 4, 4), 18, 10);
            m.Oval(6, new Vector3(0, -1.66f, 1.05f), new Vector3(3.67f, 2.91f, 3.27f), 18, 10);
            Eyes(m, new Vector3(0, .91f, 3.37f), 1.87f, 1.33f);
            m.Hoop(5, new Vector3(0, -.74f, 4.12f), .82f, .31f);
            m.Ring(0, new Vector3(0, -.74f, 4.09f), .74f, 0, .23f, Face, 12);
            for (int i = -3; i <= 3; i++)
            {
                float a = i * .43f;
                var p = new Vector3(Mathf.Sin(a), Mathf.Cos(a), 0);
                m.Oval(i % 2 == 0 ? 7 : 5, p * 4.07f, new Vector3(.62f, .86f, .8f), 8, 4);
            }
            Flippers(m, rig, 3.4f, 5, 6, -.64f);
        }

        private static void Saucer(ToyMould m, LandmarkMotion rig)
        {
            m.Lathe(Vector3.zero, 18, (-2.93f, 0, 0), (-2.82f, 2.41f, 4), (-1.75f, 3.15f, 0),
                (-1.29f, 5.6f, 2), (-.78f, 6.37f, 7), (0, 6.22f, 0), (.68f, 4.36f, 5), (.72f, 0, 1));
            m.Oval(3, Vector3.up * 1.02f, new Vector3(3.85f, 3.41f, 3.71f), 16, 8);
            m.Oval(0, new Vector3(0, 1.8f, 2.35f), new Vector3(3.1f, 1.81f, 1.61f), 16, 8);
            for (int s = -1; s <= 1; s += 2)
            {
                m.Box(0, new Vector3(s * 2, 3.16f, 2.31f), new Vector3(2.54f, 2.54f, 1.14f), Vector3.forward * 45);
                m.Oval(4, new Vector3(s * 1.13f, 1.8f, 3.91f), new Vector3(.33f, .77f, .21f));
            }
            int first = m.VertexCount;
            for (int i = 0; i < 12; ++i)
                m.Oval(i % 2 == 0 ? 4 : 6, Quaternion.Euler(0, i * 30, 0) * new Vector3(0, -.38f, 6.32f),
                    Vector3.one * .39f, 8, 4);
            rig.Add(m, first, LandmarkJoint.Procession);
        }

        private static void Bat(ToyMould m, LandmarkMotion rig)
        {
            m.Oval(1, Vector3.zero, Vector3.one * 3.23f, 16, 10);
            m.Hoop(7, Vector3.forward * 1.87f, 2.57f, .34f);
            m.Box(0, Vector3.forward * 2.67f, new Vector3(4, 2.32f, 1.67f), default, true);
            for (int s = -1; s <= 1; s += 2)
            {
                m.Box(4, new Vector3(s * .88f, .25f, 3.53f), new Vector3(1.15f, .54f, .3f), Vector3.forward * (s * 17));
                m.Box(7, new Vector3(s * 2, 2.62f, 0), new Vector3(1.43f, 3.01f, 2), Vector3.forward * (s * -23));
                var p = Vector3.right * s * 2.76f;
                int begin = m.VertexCount;
                for (int j = 0; j < 3; j++)
                    m.Box(j == 0 ? 7 : 3, p + new Vector3(s * (1.73f - j * .43f), 1.41f - j, 0),
                        new Vector3(4.72f - j, 1.39f, 1.41f), Vector3.forward * (s * 27), true);
                rig.Add(m, begin, LandmarkJoint.Wing, p, s);
            }
            int mark = m.VertexCount;
            m.Spar(0, Vector3.down * 2, Vector3.down * 5, .42f);
            m.Oval(2, Vector3.down * 5.46f, Vector3.one * 1.28f);
            rig.Add(m, mark, LandmarkJoint.Sway, Vector3.down * 2);
        }
    }
}
