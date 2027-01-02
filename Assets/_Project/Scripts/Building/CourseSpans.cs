using UnityEngine;
using static UnityEngine.Vector3;

namespace WhoPutThatThere
{
    internal sealed partial class CourseTileMesh
    {
        // 기존 복귀 게이트 바로 위를 아치로 닫는다. 정면의 테마 문양으로 달려갈 지점을 알린다.
        private void CheckpointCrown(CourseTheme theme, CourseProfile profile)
        {
            Vector3 ArchPoint(int i, float dy)
            {
                float x = i / 8f;
                float amount = theme switch
                {
                    CourseTheme.Bubble => Mathf.Sqrt(Mathf.Max(0, 1 - x * x)),
                    CourseTheme.Clockwork => 1 - Mathf.Abs(x),
                    CourseTheme.Midnight => Mathf.Min(1, 2 * (1 - Mathf.Abs(x))),
                    CourseTheme.Candy => 1 - x * x + .085f * Mathf.Sin(i * 1.57f),
                    _ => 1 - x * x
                };
                return new Vector3(x * 1.84f, 3.08f + .41f * amount + dy, 0);
            }
            for (int i = -8; i < 8; ++i)
            {
                Vector3 a = ArchPoint(i, 0), b = ArchPoint(i + 1, 0);
                Rail((i & 3) < 2 ? Top : Rim, (a + b) * .5f, (b - a) * .5f, up * .117f, .255f);
                var c = ArchPoint(i, -.11f) + back * .14f;
                var d = ArchPoint(i + 1, -.11f) + back * .14f;
                Face(Mark, (c + d) * .5f, (d - c) * .5f, down * .032f);
            }
            var p = up * 3.5f + back * .19f;
            Disc(Mark, p, right, down, .46f, 24, .34f);
            Disc(Ink, p + back * .02f, right, down, .41f, 24, .023f);
            Badge(theme, profile, p + back * .02f, right, down, .38f);
        }

        // CourseSeams가 아래 길이 없는 8m 이상 광장에만 허용한 공간이다.
        // 최대 6m 아래까지, 양쪽 4m 안에서 하나의 메시와 네 색을 그대로 쓴다.
        private void Plinth(CourseTheme theme, CourseProfile profile)
        {
            bool transit = profile == CourseProfile.Transit;
            bool sprint = profile == CourseProfile.Sprint;
            bool foundry = profile == CourseProfile.Descent;
            bool paired = theme == CourseTheme.Express || (theme == CourseTheme.Midnight && transit)
                || (theme == CourseTheme.Scrap && !foundry);
            bool station = theme == CourseTheme.Express && transit;
            int count = paired || theme == CourseTheme.Midnight ? 16 : 24;
            var contour = new Vector3[count];
            for (int i = 0; i < count; ++i)
            {
                float angle = i * (Mathf.PI * 2 / count);
                float x = Mathf.Sin(angle), z = Mathf.Cos(angle);
                float radius = theme switch
                {
                    CourseTheme.Candy => .94f + .06f * Mathf.Cos(6 * angle),
                    CourseTheme.Clockwork when i % 4 >= 2 => .81f,
                    CourseTheme.Midnight => .86f / Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)),
                    CourseTheme.Express when station => .90f / Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)),
                    CourseTheme.Scrap => Polygon(angle, paired ? 8 : 6),
                    _ => 1
                };
                contour[i] = new Vector3(x * radius, 0, z * radius);
            }

            // 위·아래 단의 정점을 공유한다. 평행한 두 엔진이나 탑 사이로 하늘이 보인다.
            int previous = -1;
            float drop = 0;
            Vector3 axis = zero;
            void Ring(int paint, float radius, float depth, float stretch = 1, int panel = -1)
            {
                int ring = points.Count;
                for (int i = 0; i < count; ++i)
                {
                    var p = contour[i] * radius;
                    p.z *= stretch;
                    points.Add(axis + p + down * depth);
                    if (previous < 0) continue;
                    int j = (i + 1) % count;
                    var f = faces[panel >= 0 && (i / 2 & 1) != 0 ? panel : paint];
                    f.Add(previous + i); f.Add(ring + i); f.Add(ring + j);
                    f.Add(previous + i); f.Add(ring + j); f.Add(previous + j);
                }
                previous = ring;
                drop = depth;
            }

            void Cap(bool bottom)
            {
                int center = points.Count;
                points.Add(axis + down * drop);
                for (int i = 0; i < count; ++i)
                {
                    int a = previous + i, b = previous + (i + 1) % count;
                    faces[Ink].Add(center);
                    faces[Ink].Add(bottom ? b : a);
                    faces[Ink].Add(bottom ? a : b);
                }
            }

            for (int side = paired ? -1 : 0; side <= 1; side += 2)
            {
                previous = -1;
                axis = right * (side * 1.95f);
                // 작은 광장에서도 기둥 끝은 상판에 묻힌다. 양 끝을 막아 아래 시점의 틈을 없앤다.
                Ring(Ink, paired ? .53f : 1.8f, .41f);
                Cap(false);
                switch (theme)
                {
                    case CourseTheme.Candy:
                        // 주름진 크림이 둥근 볼을 감싸고 아래로 모여드는 콘.
                        Ring(Ink, 2.58f, .61f);
                        Ring(Ink, 2.86f, 1.11f);
                        Ring(Rim, 3.22f, 1.35f);
                        Ring(Mark, 3.38f, 1.72f);
                        Ring(Mark, 3.14f, 2.08f);
                        Ring(Top, 2.45f, 2.33f);
                        Ring(Ink, 2.27f, 2.45f);
                        Ring(Rim, 2.34f, 2.62f);
                        Ring(Top, sprint ? 1.58f : .64f, 5.03f, panel: sprint ? Rim : -1);
                        Ring(Mark, sprint ? 1.52f : .55f, 5.26f);
                        Ring(Rim, .24f, 5.77f);
                        break;
                    case CourseTheme.Clockwork:
                        // 상부 톱니와 추 사이의 축을 드러낸다. 대회전은 아래쪽 관성륜이 더 크다.
                        Ring(Ink, 2.68f, .62f);
                        Ring(Ink, 2.86f, 1.12f);
                        Ring(Rim, 3.43f, 1.31f);
                        Ring(Rim, 3.43f, 1.95f, panel: Top);
                        Ring(Mark, 3.15f, 2.12f);
                        Ring(Ink, 1.03f, 2.34f);
                        if (profile == CourseProfile.Ascent)
                        {
                            // 도약탑에서는 솟아오르는 원뿔 추를 본뜬 길쭉한 첨탑을 쓴다.
                            Ring(Rim, .78f, 3.26f);
                            Ring(Mark, 1.06f, 3.49f);
                            Ring(Top, 1.04f, 3.76f);
                            Ring(Rim, .59f, 4.16f);
                            Ring(Ink, .53f, 4.8f);
                            Ring(Mark, .45f, 5.06f);
                            Ring(Rim, .16f, 5.92f);
                            break;
                        }
                        Ring(Rim, 1.04f, 3.89f);
                        Ring(Ink, 1.2f, 3.98f);
                        Ring(Rim, transit ? 3.08f : 1.86f, 4.18f);
                        Ring(Top, transit ? 3.08f : 1.86f, 4.88f, panel: Rim);
                        Ring(Mark, 1.68f, 5.18f);
                        Ring(Ink, .93f, 5.44f);
                        Ring(Rim, .73f, 5.9f);
                        break;
                    case CourseTheme.Bubble:
                        // 부표의 목, 배가 부른 압력통, 구명환 띠와 공기 밸브.
                        Ring(Ink, 2.11f, .64f);
                        Ring(Ink, 2.06f, 1.24f);
                        Ring(Mark, 2.54f, 1.38f);
                        Ring(Top, 3.07f, 1.77f);
                        Ring(Top, 3.43f, 2.33f);
                        Ring(Mark, 3.55f, 2.76f);
                        Ring(Rim, 3.55f, 3.05f, panel: Mark);
                        Ring(Top, 3.37f, 3.56f);
                        Ring(Top, 2.83f, 4.05f);
                        Ring(Top, 2.08f, 4.36f);
                        Ring(Mark, 1.03f, 4.54f);
                        Ring(Ink, .89f, 4.7f);
                        Ring(Rim, .91f, 5.01f);
                        Ring(Ink, .72f, 5.12f);
                        break;
                    case CourseTheme.Midnight:
                        // 한밤의 층층 등탑과 빌딩숲의 높이가 다른 쌍둥이 탑.
                        float width = paired ? 1.84f : 3.69f;
                        int floors = paired && side < 0 ? 2 : 4;
                        Ring(Ink, width, .63f);
                        Ring(Ink, width, 1.14f);
                        for (int floor = 0; floor < floors; ++floor)
                        {
                            Ring(Rim, width, drop + .16f);
                            Ring(Ink, width * .91f, drop + .14f);
                            Ring(Ink, width * .91f, drop + .51f, panel: Mark);
                            width *= .87f;
                            Ring(Top, width, drop + .16f);
                        }
                        Ring(Ink, .56f, drop + .57f);
                        break;
                    case CourseTheme.Express:
                        // 환승역은 긴 창과 하부 대차가 있는 두 객차를 매단다.
                        if (station)
                        {
                            Ring(Ink, 1.09f, .67f, 1.75f);
                            Ring(Ink, 1.26f, 1.44f, 1.75f);
                            Ring(Rim, 1.79f, 1.87f, 1.88f);
                            Ring(Top, 1.88f, 2.25f, 1.88f);
                            Ring(Ink, 1.88f, 3.22f, 1.88f, Mark);
                            Ring(Top, 1.88f, 3.68f, 1.88f);
                            Ring(Rim, 1.72f, 4.05f, 1.88f);
                            Ring(Ink, 1.12f, 4.32f, 2.08f);
                            Ring(Rim, 1.12f, 4.98f, 2.08f);
                            Ring(Ink, .79f, 5.19f, 2.06f);
                            break;
                        }
                        // 구름 특급은 나란한 두 추진기의 흡기 후드와 뒤로 벌어지는 벨.
                        const float length = 1.86f;
                        Ring(Ink, 1.48f, .66f, length);
                        Ring(Ink, 1.52f, 1.21f, length);
                        Ring(Rim, 1.73f, 1.49f, length);
                        Ring(Top, 1.8f, 1.9f, length);
                        Ring(Top, 1.72f, 2.67f, length);
                        Ring(Mark, 1.51f, 2.98f, length);
                        Ring(Rim, 1.23f, 3.32f, length);
                        Ring(Ink, .89f, 3.65f);
                        Ring(Top, .89f, 4.06f);
                        Ring(Rim, 1.5f, 4.81f);
                        Ring(Mark, 1.53f, 5.07f);
                        Ring(Ink, 1.26f, 5.13f);
                        break;
                    default:
                        // 고철 산맥은 전자석 두 극, 급강하는 열이 새는 육각 용광로.
                        float size = foundry ? 3.48f : 1.75f;
                        Ring(Ink, size, .61f);
                        Ring(Ink, size, 1.25f);
                        Ring(Rim, size, 1.58f);
                        Ring(Ink, size * .8f, 2.02f);
                        Ring(foundry ? Rim : Ink, size * .8f, 3.72f, panel: foundry ? Mark : Top);
                        Ring(Ink, size * .92f, 3.99f);
                        Ring(Rim, size, 4.23f);
                        Ring(Rim, size, 4.76f);
                        Ring(Mark, size * .96f, 4.92f);
                        Ring(Ink, size * (foundry ? .42f : .9f), 5.38f);
                        break;
                }

                Cap(true);
            }
        }
    }
}
