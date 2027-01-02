using UnityEngine;
using static UnityEngine.Vector3;

namespace WhoPutThatThere
{
    // 건물 정면은 +Z다. 지붕, 창, 처마 밑은 고정 금형에 넣고 작은 작동부만
    // 자기 중심에서 회전시킨다. 대형 외벽의 정점은 방 시계가 바뀌어도 갱신하지 않는다.
    internal static partial class HallModel
    {
        private static readonly Vector3 Face = right * 90;

        internal readonly struct Joint
        {
            private readonly Vector3 pivot;
            private readonly float rotation, lift;

            internal Joint(Vector3 pivot, float rotation, float lift = 0)
            {
                this.pivot = pivot;
                this.rotation = rotation;
                this.lift = lift;
            }

            internal void Present(Transform target, in LandmarkSignal signal)
            {
                float wave = Mathf.Sin(signal.Seconds * 1.73f);
                float rise = lift * (.48f * wave + signal.Cheer);
                float angle = rotation * (signal.Seconds + .17f * signal.Cheer);
                target.SetLocalPositionAndRotation(pivot + up * rise, Quaternion.AngleAxis(angle, forward));
            }
        }

        internal static Joint Make(CourseTheme theme, CourseProfile style, ToyMould m, ToyMould rotor)
        {
            return (theme, style) switch
            {
                (CourseTheme.Candy, CourseProfile.Sprint) => Carousel(m, rotor),
                (CourseTheme.Candy, _) => CandyCourt(m, rotor),
                (CourseTheme.Clockwork, CourseProfile.Ascent) => Planetarium(m, rotor),
                (CourseTheme.Clockwork, CourseProfile.Transit) => WaterMill(m, rotor),
                (CourseTheme.Clockwork, _) => Chalet(m, rotor),
                (CourseTheme.Bubble, _) => ShellOpera(m, rotor),
                (CourseTheme.Midnight, CourseProfile.Transit) => Arcade(m, rotor),
                (CourseTheme.Midnight, _) => Mixtape(m, rotor),
                (CourseTheme.Express, CourseProfile.Transit) => Airliner(m, rotor),
                (CourseTheme.Express, _) => Concourse(m, rotor),
                (CourseTheme.Scrap, CourseProfile.Descent) => Volcano(m, rotor),
                (CourseTheme.Scrap, _) => BlastFurnace(m, rotor),
                _ => Zeppelin(m, rotor)
            };
        }

        // 창틀 안쪽은 한 층 뒤로 물려 정면과 비스듬한 각도에서 유리의 두께가 다르게 보인다.
        private static void Windows(ToyMould m, Vector3 center, int glass, int n, float step, float height)
        {
            m.Bolster(0, center, new Vector3((n + .25f) * step, height + .56f, .66f));
            for (int i = 0; i < n; ++i)
            {
                var p = center + right * ((i - (n - 1) * .5f) * step) + forward * .31f;
                m.Box(i % 3 == 1 ? 6 : glass, p, new Vector3(step * .69f, height, .12f));
            }
            m.Box(1, center + new Vector3(0, height * .5f + .29f, .11f),
                new Vector3((n + .55f) * step, .18f, 1));
        }

        private static void Wheel(ToyMould m, int trim, float size, int spokes)
        {
            m.Ring(0, zero, size, size * .78f, .8f, Face, 24);
            m.Hoop(trim, forward * .41f, size * .88f, size * .075f, 24);
            for (int i = 0; i < spokes; ++i)
            {
                var angle = forward * (i * 360f / spokes);
                var p = Quaternion.Euler(angle) * up;
                m.Box(i % 2 == 0 ? trim : 6, p * (size * .49f), new Vector3(.53f, size * .72f, .57f), angle);
            }
            m.Ring(0, zero, size * .29f, 0, 1.14f, Face, 14);
            m.Oval(trim, forward * .64f, one * (size * .22f));
        }

        // 쌍발 기계에 연료를 나르는 비행 기지. 가로로 긴 기낭의 외피 위에 천 이음새를 두른다.
        private static Joint Zeppelin(ToyMould m, ToyMould rotor)
        {
            m.Oval(6, up * 1.4f, new Vector3(10, 5.1f, 5.1f), 28, 16);
            for (int i = -2; i <= 2; i++)
            {
                int tint = i == 0 ? 4 : Mathf.Abs(i) == 1 ? 2 : 7;
                m.Oval(tint, right * (i * 3.37f) + up * 1.4f,
                    new Vector3(1.21f, i == 0 ? 5.27f : Mathf.Abs(i) == 1 ? 5.06f : 4.15f,
                        i == 0 ? 5.27f : Mathf.Abs(i) == 1 ? 5.06f : 4.15f), 18, 14);
            }
            m.Bolster(1, down * 5, new Vector3(12.5f, 4, 5.5f));
            m.Bolster(4, down * 6.77f, new Vector3(11.5f, 1.2f, 4.9f));
            Windows(m, new Vector3(0, -4.8f, 2.59f), 5, 6, 1.58f, 1.15f);
            for (int s = -1; s <= 1; s += 2)
            {
                m.Bolster(1, new Vector3(-8.63f, 1.4f + 3.5f * s, 0),
                    new Vector3(4.45f, 3.83f, 1.3f), forward * (26 * s));
                m.Cord(0, new Vector3(s * 3.95f, -4, 2), new Vector3(s * 6, -.8f, 3.3f), .46f);
                m.Spar(4, new Vector3(s * 4, -3, 0), new Vector3(s * 9, -2, 0), 1.32f);
                m.Ring(7, new Vector3(s * 8.4f, -2, 0), 1.79f, 0, 3.88f, Face, 14);
                m.Ring(0, new Vector3(s * 8.4f, -2, 2), 1.51f, 0, .5f, Face, 14);
            }
            m.Ring(0, new Vector3(0, 1.3f, 5), 2.29f, 0, 1.64f, Face);
            for (int i = 0; i < 3; i++)
            {
                var a = forward * (i * 120);
                rotor.Bolster(4, Quaternion.Euler(a) * up * 1.9f, new Vector3(1.04f, 3.5f, .69f), a);
            }
            rotor.Oval(7, forward * .39f, one * .97f);
            return new Joint(new Vector3(0, 1.3f, 6.04f), -118);
        }

        // 옆에서 본 단면도 과자집처럼 읽히도록 아치형 지붕을 각기 다른 높이로 굽는다.
        private static Joint CandyCourt(ToyMould m, ToyMould rotor)
        {
            m.Bolster(1, down * 5.3f, new Vector3(20.5f, 3.7f, 8.8f));
            for (int i = -1; i <= 1; ++i)
            {
                float y = i == 0 ? 2.1f : -.35f;
                var basePoint = new Vector3(i * 6.45f, y, 0);
                m.Bolster(i == 0 ? 2 : 3, basePoint + down * (y * .5f + 2.2f),
                    new Vector3(6.48f, 4.63f + y, 7.55f));
                m.Vault(basePoint, 3.34f, 4.23f, 5, 7, 6);
                var door = basePoint + new Vector3(0, -.42f, 3.74f);
                m.Bolster(0, door, new Vector3(4.6f, 3.95f, .64f));
                m.Oval(4, door + forward * .31f, new Vector3(1.8f, 1.51f, .28f), 12, 6);
                m.Oval(6, door + new Vector3(.6f, .55f, .53f), one * .32f, 7, 4);
                if (i != 0)
                {
                    m.Oval(1, basePoint + up * 4.06f, one * 1.19f);
                    m.Cord(4, basePoint + up * 4.82f, basePoint + up * 6.35f + right * .67f, .42f);
                }
            }
            m.Bolster(6, down * 4.58f, new Vector3(21, 1.5f, 9.55f));
            for (int i = -4; i <= 4; i++)
                m.Oval(6, new Vector3(i * 2.25f, -4.68f, 4.6f),
                    new Vector3(1.1f, i % 2 == 0 ? 1.9f : 1.2f, .58f), 8, 5);
            m.Cord(6, new Vector3(0, 4, 0), new Vector3(0, 8, 0), .88f);
            rotor.Oval(2, zero, one * 2.27f, 14, 9);
            rotor.Hoop(6, forward * 1.5f, 1.4f, .41f);
            rotor.Bolster(6, forward * 2.17f, new Vector3(.82f, 3, .46f), forward * 33);
            return new Joint(up * 7.52f, 38);
        }

        private static Joint Carousel(ToyMould m, ToyMould rotor)
        {
            m.Lathe(zero, 22, (-9, 0, 0), (-8, 6, 0), (-6.2f, 8.5f, 1), (-5.7f, 9, 4),
                (-5.2f, 8.95f, 6), (-4, 8, 2), (-4, 0, 3));
            m.Lathe(zero, 24, (1.4f, 0, 0), (1.4f, 9.6f, 0), (2.5f, 9.85f, 5),
                (3.4f, 9.33f, 6), (4, 7.55f, 3), (5, 5, 2), (8, 1.5f, 2), (8, 0, 3));
            for (int i = 0; i < 14; ++i)
            {
                var r = Quaternion.Euler(up * (i * 360f / 14)) * forward;
                var p = r * 7;
                m.Cord(5, p - up * 4.23f, p + up * 2, .64f);
                m.Oval(i % 2 == 0 ? 6 : 2, r * 9 + up * 1.87f, new Vector3(2, 1.47f, 2), 8, 5);
                if (i % 2 == 0)
                {
                    m.Cord(6, r * 7.82f + up * 3.7f, r * 4.51f + up * 5.32f, .66f);
                    m.Cord(6, r * 4.51f + up * 5.32f, r * 1.32f + up * 8.1f, .66f);
                }
            }
            m.Oval(5, up * 8.65f, one * 1.69f);
            // 중앙의 왕관은 천막 안쪽에 달려 주자들의 점프에 맞춰 튀어 오른다.
            rotor.Oval(4, zero, new Vector3(4.61f, 1.36f, 3.35f), 14, 7);
            for (int i = -1; i <= 1; ++i)
                rotor.Bolster(6, new Vector3(1.9f * i, 1.11f, .32f),
                    new Vector3(1.5f, 2.45f, 2.15f), forward * (-29 * i));
            return new Joint(down * 1.65f, 0, .66f);
        }

        // 진주를 둘러싼 일곱 갈비가 서로 다른 길이로 솟는 조개 극장.
        private static Joint ShellOpera(ToyMould m, ToyMould pearl)
        {
            m.Oval(1, new Vector3(0, -4, .3f), new Vector3(10.9f, 3.28f, 5.45f), 22, 10);
            m.Oval(7, new Vector3(0, -3.38f, .43f), new Vector3(11, 2.25f, 5.57f), 22, 10);
            m.Oval(6, new Vector3(0, -2.83f, .6f), new Vector3(10.57f, 1.93f, 5.36f), 22, 10);
            for (int i = -3; i <= 3; i++)
            {
                var direction = Quaternion.Euler(forward * (i * -19)) * up;
                var start = new Vector3(0, -4, -1);
                var tip = start + direction * (12.27f - Mathf.Abs(i) * .57f);
                var angle = forward * (-19 * i);
                m.Bolster(i % 2 == 0 ? 5 : 3, (start + tip) * .5f,
                    new Vector3(4.72f, (tip - start).magnitude, 3.96f), angle);
                m.Oval(i % 2 == 0 ? 5 : 3, tip - direction * .62f,
                    new Vector3(2.19f, 2.28f, 1.97f), 12, 8);
                m.Cord(6, start + forward * 1.89f, tip - direction + forward * 1.87f, .51f);
                if (i != 0) m.Oval(4, tip + up * (i % 2 == 0 ? 3.9f : 3.3f),
                    one * (i % 2 == 0 ? .95f : .57f));
            }
            m.Hoop(4, new Vector3(0, 1, 2.08f), 4.67f, .61f, 24, 0, 180);
            pearl.Oval(6, zero, one * 3.45f, 22, 14);
            pearl.Oval(5, forward * 2.98f, new Vector3(2.26f, 1.97f, .53f), 12, 7);
            pearl.Oval(6, new Vector3(.75f, .67f, 3.42f), one * .48f);
            return new Joint(new Vector3(0, 1.35f, 3.97f), 0, 1.1f);
        }
    }
}
