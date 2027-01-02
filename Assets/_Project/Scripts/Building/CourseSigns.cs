using UnityEngine;
using static UnityEngine.Vector3;

namespace WhoPutThatThere
{
    internal sealed partial class CourseTileMesh
    {
        // 결승선의 큰 표장을 출발선 양옆에도 새긴다. 본체와 같은 메시여서 단독 렌더러가 생기지 않는다.
        private void FinishCrest(CourseTheme theme, CourseProfile profile)
        {
            var origin = up * 5.79f + back * .71f;
            for (int s = -1; s <= 1; s += 2)
            {
                // 연단을 가리지 않도록 체크판 위 빈 공간에서만 날개가 펼쳐진다.
                for (int row = 0; row < 3; ++row)
                {
                    float length = 5.63f - row * .87f;
                    var p = origin + right * (s * (.69f + length * .5f)) + up * (.44f - row * .25f) + forward * .32f;
                    Rail(row == 1 ? Ink : Mark, p, right * (length * .5f) + up * (.12f * s), down * .087f, .28f);
                }
                for (int j = 0; j < 3; ++j)
                {
                    var lamp = right * (s * 8.35f) + up * (1.3f + 1.33f * j) + back * .49f;
                    Disc(Ink, lamp, right, down, .33f, 12, .1f);
                    Disc(j == 1 ? Rim : Mark, lamp + back * .04f, right, down, .214f, 12, .046f);
                }
            }
            Disc(Rim, origin + forward * .1f, right, down, 1.15f, 32, .67f);
            Disc(Mark, origin + forward * .05f, right, down, 1.08f, 32, .055f);
            Disc(Ink, origin, right, down, .98f, 32, .055f);
            Badge(theme, profile, origin, right, down, .92f);
        }

        // 16명 출발선의 크기와 간격은 고정하고 실루엣만 각 공장의 제품을 따라간다.
        private void GridMarks(CourseTheme theme, CourseProfile profile)
        {
            for (int i = 0; i < 4; ++i)
            for (int j = 0; j < 4; ++j)
            {
                var p = right * (2 * i - 3) + back * (.53f + 1.55f * j);
                var baseLine = p + up * .014f;
                var edge = p + up * .024f;
                if (theme == CourseTheme.Bubble || theme == CourseTheme.Candy && profile != CourseProfile.Sprint)
                {
                    // 두께가 다른 타원 두 겹으로 물방울과 젤리를 찍는다.
                    Disc(Rim, baseLine, right, back * .36f, .66f, 18);
                    Disc(Mark, edge, right, back * .28f, .51f, 18);
                }
                else if (theme == CourseTheme.Express || theme == CourseTheme.Midnight)
                {
                    for (int s = -1; s <= 1; s += 2)
                    {
                        var wing = right * .33f + back * (s * .14f);
                        Face(Ink, baseLine + wing * s, wing, back * .16f);
                        Face(Mark, edge + wing * (.85f * s), wing * .85f, back * .085f);
                    }
                }
                else
                {
                    Face(Rim, baseLine, right * .65f, back * .177f);
                    Face(Mark, edge, right * .47f, back * .081f);
                    if (theme == CourseTheme.Clockwork)
                        for (int s = -1; s <= 1; s += 2)
                            Face(Rim, baseLine + forward * (.216f * s), right * .14f, back * .039f);
                }
            }
        }

        private void LaunchDeck(CourseTheme theme, CourseProfile profile)
        {
            for (int sign = -1; sign <= 1; sign += 2)
            {
                var p = right * (6f * sign) + forward * 1.51f;
                Disc(Mark, p + up * .015f, right, back, .96f, 24);
                Disc(Ink, p + up * .022f, right, back, .85f, 24);
                Badge(theme, profile, p + up * .022f, right, back, .79f);
                // 화살표의 하단만 어둡게 눌러 발밑과 출구 중앙을 비운다.
                var stripe = right * (sign * 3.5f) + forward * 4.65f;
                var u = right * 1.5f + back * (sign * .58f);
                Face(Ink, stripe + up * .014f + back * .105f, u, back * .29f);
                Face(Mark, stripe + up * .023f, u, back * .31f);
            }
        }

        // 상판은 X/-Z, 아치는 X/-Y. 레이어를 카메라 쪽으로 조금씩 띄워 겹친 표식의 깜박임을 막는다.
        private void Badge(CourseTheme theme, CourseProfile profile, Vector3 center, Vector3 x, Vector3 y, float r)
        {
            var axis = Cross(x, y) * (y.y == 0 ? .0036f : .025f);
            Vector3 At(float a, float b, int layer) => center + axis * layer + (x * a + y * b) * r;
            void Dot(int color, float a, float b, float radius, int layer = 1, int sides = 16) =>
                Disc(color, At(a, b, layer), x, y, r * radius, sides);
            void Stroke(int color, float a, float b, float c, float d, float half, int layer = 1)
            {
                var u = (x * (c - a) + y * (d - b)) * (.5f * r);
                Face(color, At((a + c) * .5f, (b + d) * .5f, layer), u, Cross(axis, u).normalized * (half * r));
            }
            bool station = profile == CourseProfile.Transit;
            switch (theme)
            {
                case CourseTheme.Candy when profile == CourseProfile.Sprint:
                    for (int i = -1; i <= 1; i++)
                        Dot(Mark, .39f * i, i == 0 ? -.39f : -.21f, .31f, i == 0 ? 2 : 1);
                    Quad(Rim, At(-.58f, -.11f, 3), At(.58f, -.11f, 3), At(.43f, .62f, 3), At(-.43f, .62f, 3));
                    for (int i = -1; i <= 1; i++)
                        Stroke(Mark, i * .34f, -.11f, i * .255f, .62f, .07f, 4);
                    break;
                case CourseTheme.Candy:
                    Dot(Rim, 0, 0, .78f, 1, 24);
                    Dot(Ink, 0, 0, .32f, 2);
                    for (int j = 0; j < 7; j++)
                    {
                        float a = j * Mathf.PI * 2 / 7;
                        float u = .54f * Mathf.Sin(a), v = .54f * Mathf.Cos(a);
                        float s = (j & 1) == 0 ? .076f : -.076f;
                        Stroke(Mark, u - .089f, v - s, u + .089f, v + s, .054f, 3);
                    }
                    break;
                case CourseTheme.Clockwork:
                    Disc(Rim, center + axis, x, y, .87f * r, 32, 0, true);
                    Dot(Ink, 0, 0, .56f, 2);
                    if (station)
                    {
                        for (int i = 0; i < 4; ++i)
                            Dot(Mark, i == 0 ? -.28f : i == 1 ? .28f : 0, i == 2 ? -.28f : i == 3 ? .28f : 0, .15f, 3);
                    }
                    else if (profile == CourseProfile.Ascent)
                    {
                        Stroke(Mark, -.35f, .08f, 0, -.31f, .11f, 3);
                        Stroke(Mark, 0, -.31f, .35f, .08f, .11f, 4);
                        Dot(Mark, 0, .21f, .126f, 3);
                    }
                    else
                    {
                        Stroke(Mark, 0, .06f, 0, -.42f, .071f, 3);
                        Stroke(Mark, -.06f, 0, .31f, .18f, .074f, 4);
                        Dot(Mark, 0, 0, .118f, 5);
                    }
                    break;
                case CourseTheme.Bubble:
                    // 물을 뿜는 고래
                    Dot(Mark, -.18f, .11f, .52f, 1, 20);
                    Stroke(Mark, .18f, .35f, .65f, -.1f, .133f, 2);
                    Dot(Mark, .65f, -.16f, .165f, 3);
                    Dot(Ink, -.35f, .066f, .069f, 2);
                    Dot(Rim, -.41f, .24f, .087f, 3);
                    Dot(Mark, -.14f, -.69f, .116f);
                    Dot(Mark, .138f, -.575f, .077f);
                    break;
                case CourseTheme.Midnight:
                    if (station)
                    {
                        for (int i = -1; i <= 1; ++i)
                        {
                            float h = i == 0 ? -.72f : -.187f + .13f * i;
                            Stroke(i == 0 ? Mark : Rim, i * .365f, .5f, i * .365f, h, .137f);
                            Stroke(Ink, i * .365f, h + .115f, i * .365f, h + .214f, .077f, 2);
                        }
                        break;
                    }
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Stroke(Rim, .39f * s, -.18f, .52f * s, -.61f, .175f);
                        Stroke(Ink, .23f * s, .026f, .23f * s, .296f, .079f, 3);
                    }
                    Dot(Mark, 0, .09f, .58f, 2);
                    break;
                case CourseTheme.Express:
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Stroke(Mark, s * .1f, -.1f, s * .78f, -.31f, .113f);
                        Stroke(Mark, s * .1f, .19f, s * .62f, .042f, .069f);
                    }
                    Dot(Rim, 0, 0, .39f, 2);
                    if (station) Stroke(Mark, -.19f, .19f, .19f, -.19f, .084f, 3);
                    else Dot(Mark, 0, 0, .226f, 3);
                    break;
                case CourseTheme.Scrap:
                    if (profile == CourseProfile.Descent)
                    {
                        Dot(Rim, 0, .122f, .55f);
                        Stroke(Rim, 0, -.06f, -.19f, -.66f, .16f, 2);
                        Stroke(Rim, .18f, -.023f, .41f, -.39f, .087f, 3);
                        Dot(Mark, 0, .29f, .268f, 4);
                    }
                    else
                    {
                        Dot(Mark, 0, 0, .79f, 1, 6);
                        Dot(Ink, 0, 0, .49f, 2, 6);
                        Stroke(Rim, -.209f, .22f, .209f, -.22f, .098f, 3);
                    }
                    break;
                default:
                    Dot(Mark, -.03f, -.01f, .5f);
                    Dot(Mark, -.47f, .16f, .30f, 2);
                    Dot(Mark, .42f, .12f, .348f, 2);
                    for (int s = -1; s <= 1; s += 2)
                        Stroke(Ink, s * .17f, -.09f, s * .17f, .16f, .068f, 3);
                    break;
            }
        }
    }
}
