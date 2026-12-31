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

        // 두께가 다른 기둥은 안쪽으로 접어 하단이 넓은 판처럼 보이지 않게 한다.
        // 충돌이 없는 하부여서 상판의 기존 사각형 판정과 그림자 패스를 유지한다.
        private void Plinth(CourseTheme theme, CourseProfile profile)
        {
            const int count = 16;
            bool gear = theme == CourseTheme.Clockwork;
            bool towers = profile == CourseProfile.Transit;
            Vector3 Point(int i, float r, float depth)
            {
                float a = i * (Mathf.PI * 2f / count);
                float x = Mathf.Sin(a), z = Mathf.Cos(a);
                if (theme is CourseTheme.Midnight or CourseTheme.Express)
                    r *= .78f / Mathf.Max(Mathf.Abs(x), Mathf.Abs(z));
                if (gear && i % 4 >= 2) r *= .87f;
                return new Vector3(x * r, -depth, z * r);
            }

            float width = 3.31f, drop = .78f;
            void Ring(int paint, float next, float depth, bool lights = false)
            {
                for (int i = 0; i < count; ++i)
                {
                    int j = (i + 1) % count;
                    int color = lights && (i + (towers ? 1 : 0)) % 3 != 0 ? Mark : paint;
                    Quad(color, Point(i, width, drop), Point(i, next, depth),
                        Point(j, next, depth), Point(j, width, drop));
                }
                width = next;
                drop = depth;
            }

            Ring(Ink, 3.29f, 1.09f);
            Ring(Rim, 3.18f, 1.28f);
            switch (theme)
            {
                case CourseTheme.Candy:
                    // 크림을 받치는 콘. 짧은 맛과 교차전의 긴 줄무늬를 구분한다.
                    Ring(Mark, 2.88f, 1.46f);
                    Ring(Top, 2.54f, 1.77f);
                    Ring(Rim, 2.46f, 1.95f);
                    Ring(Top, 1.65f, 3.3f, profile == CourseProfile.Sprint);
                    Ring(Mark, 1.55f, 3.54f);
                    Ring(Rim, .36f, 5.51f);
                    break;
                case CourseTheme.Clockwork:
                    Ring(Top, 2.4f, 1.49f);
                    Ring(Ink, 1.52f, 1.64f);
                    Ring(Rim, 1.52f, 3.24f, towers);
                    Ring(Ink, 2.10f, 3.38f);
                    Ring(Rim, 2.10f, 3.94f);
                    Ring(Mark, 1.91f, 4.12f);
                    Ring(Ink, 1.46f, 4.28f);
                    Ring(Top, .86f, 5.89f);
                    break;
                case CourseTheme.Bubble:
                    // 부표의 물속 둥근 공기통과 밸브
                    Ring(Mark, 3.35f, 1.88f);
                    Ring(Top, 3.24f, 2.50f);
                    Ring(Top, 2.92f, 3.03f);
                    Ring(Top, 2.28f, 3.56f);
                    Ring(Mark, 1.23f, 4.05f);
                    Ring(Ink, 1.04f, 4.17f);
                    Ring(Rim, 1.03f, 4.62f);
                    break;
                case CourseTheme.Midnight:
                case CourseTheme.Express:
                    Ring(Ink, 2.97f, 1.58f);
                    for (int floor = 0; floor < (towers ? 4 : 3); ++floor)
                    {
                        Ring(Ink, width, drop + .47f, true);
                        Ring(Rim, width + .08f, drop + .15f);
                        Ring(Ink, width - .24f, drop + .22f);
                    }
                    Ring(Rim, .82f, 5.64f);
                    break;
                default:
                    Ring(Ink, 2.84f, 1.58f);
                    Ring(Rim, 2.37f, 2.11f);
                    Ring(Ink, 2.1f, 3.98f, profile == CourseProfile.Descent);
                    Ring(Mark, 1.97f, 4.21f);
                    Ring(Rim, 1.92f, 4.54f);
                    Ring(Ink, 1.32f, 5.2f);
                    break;
            }
            for (int i = 0; i < count; ++i)
                FanFace(Ink, down * drop, Point(i + 1, width, drop), Point(i, width, drop));
        }
    }
}
