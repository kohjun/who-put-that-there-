using UnityEngine;
using static UnityEngine.Vector3;

namespace WhoPutThatThere
{
    internal sealed partial class CourseTileMesh
    {
        // 단면을 한 줄씩 연결한다. 층마다 보이지 않는 뚜껑과 밑판을 중복해 넣지 않는다.
        // 경사판에 달면 모든 꼭짓점이 주행면과 함께 기울어진다. 일반 조각의 하부 한도는 1m다.
        private void Chassis(CourseTheme theme, CourseProfile profile, float w, float d)
        {
            var upper = new Vector3[8];
            var lower = new Vector3[8];
            bool hasUpper = false;
            // 모퉁이를 깎은 한 바퀴를 위에서 보았을 때 시계 방향으로 돈다.
            void Section(int color, float depth, float inset, float corner)
            {
                float x = w * .5f - inset, z = d * .5f - inset;
                float r = Mathf.Min(corner, Mathf.Min(x, z) * .72f);
                lower[0] = new Vector3(r - x, -depth, -z);
                lower[1] = new Vector3(-x, -depth, r - z);
                lower[2] = new Vector3(-x, -depth, z - r);
                lower[3] = new Vector3(r - x, -depth, z);
                lower[4] = new Vector3(x - r, -depth, z);
                lower[5] = new Vector3(x, -depth, z - r);
                lower[6] = new Vector3(x, -depth, r - z);
                lower[7] = new Vector3(x - r, -depth, -z);
                // 각 단면에 독립 법선을 주어 어깨와 굴곡의 경계가 먼 거리에서도 보인다.
                if (hasUpper)
                {
                    for (int i = 0; i < 8; i++)
                    {
                        int j = (i + 1) % 8;
                        Quad(color, upper[i], lower[i], lower[j], upper[j]);
                    }
                }
                (upper, lower) = (lower, upper);
                hasUpper = true;
            }

            Section(Ink, .18f, .092f, .16f);
            switch (theme)
            {
                case CourseTheme.Candy:
                    // 구운 비스킷, 두꺼운 크림, 잼, 아랫면의 비스킷 순으로 볼록하게 굽는다.
                    Section(Rim, .24f, .044f, .22f);
                    Section(Ink, .355f, .15f, .24f);
                    Section(Mark, .42f, .092f, .21f);
                    Section(Mark, .55f, .085f, .2f);
                    Section(Rim, .63f, .17f, .22f);
                    Section(Rim, .717f, .14f, .18f);
                    Section(Top, .756f, .046f, .22f);
                    Section(Top, .9f, .036f, .2f);
                    Section(Ink, .98f, .158f, .21f);
                    break;
                case CourseTheme.Clockwork:
                    // 안으로 들어간 하우징과 바깥 톱니 사이에 밝은 베어링 띠가 비친다.
                    Section(Rim, .226f, .114f, .2f);
                    Section(Ink, .32f, .26f, .12f);
                    Section(Ink, .51f, .27f, .12f);
                    Section(Mark, .534f, .252f, .13f);
                    Section(Rim, .59f, .252f, .13f);
                    Section(Ink, .648f, .27f, .12f);
                    Section(Ink, .83f, .27f, .12f);
                    Section(Rim, .928f, .15f, .21f);
                    Section(Ink, .99f, .23f, .23f);
                    break;
                case CourseTheme.Bubble:
                    // 부표 옆의 튜브 아래로 둥글게 걷어 올린 배의 용골.
                    Section(Mark, .287f, .26f, .35f);
                    Section(Ink, .388f, .307f, .31f);
                    Section(Ink, .744f, .304f, .315f);
                    Section(Mark, .854f, .358f, .315f);
                    Section(Top, .894f, .411f, .26f);
                    Section(Ink, .978f, .593f, .18f);
                    break;
                case CourseTheme.Midnight:
                    Section(Rim, .242f, .015f, .105f);
                    Section(Rim, .295f, .015f, .105f);
                    Section(Ink, .35f, .184f, .103f);
                    Section(Ink, .78f, .184f, .11f);
                    Section(Mark, .832f, .198f, .104f);
                    Section(Ink, .9f, .24f, .139f);
                    Section(Top, .977f, .401f, .203f);
                    break;
                case CourseTheme.Express:
                    Section(Top, .257f, .084f, .18f);
                    Section(Rim, .555f, .076f, .158f);
                    Section(Mark, .622f, .077f, .158f);
                    Section(Rim, .7f, .132f, .13f);
                    Section(Ink, .787f, .245f, .087f);
                    Section(Ink, .854f, .278f, .12f);
                    Section(Mark, .901f, .38f, .16f);
                    break;
                case CourseTheme.Scrap:
                    // 트러스 너머가 보이는 노출 철골. 급강하 코스에는 중앙에 빛나는 용광로 심지를 넣는다.
                    Section(Rim, .245f, .062f, .08f);
                    Section(Ink, .34f, .211f, .12f);
                    if (profile == CourseProfile.Descent)
                    {
                        Section(Ink, .415f, .392f, .196f);
                        Section(Rim, .543f, .437f, .202f);
                        Section(Mark, .6f, .427f, .199f);
                        Section(Ink, .886f, .346f, .12f);
                    }
                    Block(Rim, 0, -.873f, 0, w - .065f, d - .065f, .116f, .065f);
                    break;
            }
            // 바닥은 마지막 띠의 단면을 복제해 평평한 법선을 쓴다.
            int cap = points.Count;
            points.AddRange(upper);
            for (int i = 2; i < 8; ++i)
            {
                faces[Ink].Add(cap);
                faces[Ink].Add(cap + i);
                faces[Ink].Add(cap + i - 1);
            }
        }

        private void SkyFrame(float w, float d, CourseProfile profile, bool incline = false)
        {
            float depth = incline ? .414f : .341f;
            int count = Mathf.Clamp(Mathf.RoundToInt(d * .47f), 1, 6);
            float interval = (d - .4f) / count;
            for (int side = -1; side <= 1; side += 2)
            {
                var outside = right * side;
                var edge = outside * (w * .5f - .012f) + down * depth;
                // 테두리 안에 매립한 방열구와 공구 리벳. 오르막과 내리막은 핀의 방향이 다르다.
                for (int i = 0; i < count; ++i)
                {
                    var p = edge + forward * ((i + .5f - count * .5f) * interval);
                    var along = back * side;
                    Rail(Ink, p, along * (interval * .401f), up * .123f, .014f);
                    var basePoint = p + outside * .01f;
                    for (int j = -1; j <= 1; j++)
                    {
                        float lean = profile == CourseProfile.Descent ? -.046f : profile == CourseProfile.Ascent ? .046f : 0;
                        Face(j == 0 ? Mark : Rim, basePoint + along * (j * interval * .216f),
                            along * (interval * .058f), up * .084f + along * lean);
                    }
                }
                for (int end = -1; end <= 1; end += 2)
                {
                    var center = forward * (end * (d * .5f - .002f)) +
                        right * (side * (w * .5f - .442f)) - up * depth;
                    Disc(Ink, center - forward * (end * .005f), right * end, up, .125f, 8, .043f);
                    Disc(Mark, center, right * end, up, .075f, 6);
                }
            }
        }

        private void DistrictTrim(CourseTile tile, CourseTheme theme, CourseProfile profile)
        {
            if (tile.Kind == TileKind.Start) LaunchDeck(theme, profile);
            float w = tile.Breadth, d = tile.Length;
            if (tile.Kind == TileKind.Step || w < 4 || d < 4) return;
            // 넓은 조각의 양옆에만 한 줄로 배열한다. 표식과 함정을 놓을 중앙은 비운다.
            bool station = profile == CourseProfile.Transit;
            int segments = Mathf.Clamp(Mathf.RoundToInt(d * .64f), 2, 9);
            float pitch = (d - 1.44f) / segments;
            for (int sign = -1; sign <= 1; sign += 2)
            {
                Vector3 edge = right * (sign * (w * .5f - .64f)) + up * .011f;
                for (int i = 0; i < segments; ++i)
                {
                    var p = edge + forward * (pitch * (i + .5f - segments * .5f));
                    switch (theme)
                    {
                        case CourseTheme.Candy:
                            if (profile == CourseProfile.Sprint)
                            {
                                Face(i % 2 == 0 ? Mark : Rim, p, right * .193f, back * (pitch * .413f) + right * .091f);
                                break;
                            }
                            // 두 가지 크기의 딸기잼을 번갈아 얹는다.
                            var glaze = p + right * (sign * .217f);
                            Disc(Mark, glaze, right, back, .332f, 12);
                            Disc(Rim, glaze + up * .016f, right, back, i % 2 == 0 ? .166f : .105f, 10);
                            break;
                        case CourseTheme.Clockwork:
                            Face(Ink, p, right * .158f, back * (pitch * .44f));
                            for (int j = -1; j <= 1; ++j)
                            {
                                var q = p + up * .014f + back * (j * pitch * .25f);
                                Face(j == 0 ? Mark : Rim, q, right * (j == 0 ? .13f : .065f), back * .045f);
                            }
                            if (station) Disc(Mark, p - right * (sign * .348f), right, back, .091f, 8);
                            else if (profile == CourseProfile.Ascent)
                                Face(Rim, p - right * (sign * .351f), right * .083f, back * .306f + right * (sign * .063f));
                            break;
                        case CourseTheme.Bubble:
                            // 바깥으로 말리는 파도의 얕은 곡선과 물거품.
                            for (int j = 0; j < 8; ++j)
                            {
                                Vector3 Wake(int k) => p + forward * (pitch * (k / 8f - .5f)) +
                                    right * (sign * .187f * Mathf.Cos(Mathf.PI * k / 4));
                                var a = Wake(j);
                                var b = Wake(j + 1);
                                Quad(Mark, a - right * .099f, b - right * .099f, b + right * .099f, a + right * .099f);
                            }
                            Disc(Mark, p + right * (sign * .188f), right, back, .095f, 10);
                            Disc(Ink, p + right * (sign * .188f) + up * .014f, right, back, .054f, 8);
                            break;
                        case CourseTheme.Midnight:
                            // 도심 옥상은 균일한 등, 야시장 길은 불규칙한 음악 막대.
                            var size = right * (station ? .131f : .063f + .033f * ((i * 3 + 2) % 5));
                            Face(Ink, p, size + right * .052f, back * (pitch * .458f));
                            Face(station || i % 3 != 0 ? Mark : Rim, p + up * .013f, size, back * (pitch * .384f));
                            break;
                        case CourseTheme.Express:
                            if (station)
                            {
                                for (int j = -1; j <= 1; ++j)
                                    Disc(Mark, p + forward * (j * pitch * .3f), right, back, .084f, 8);
                            }
                            else Face(Rim, p, right * .072f, back * (pitch * .36f));
                            break;
                        case CourseTheme.Scrap:
                            if (i % 2 == 1) break;
                            Disc(Ink, p, right, back, .142f, 6);
                            Disc(profile == CourseProfile.Descent ? Rim : Mark, p + up * .014f, right, back, .084f, 6);
                            break;
                        case CourseTheme.Sky:
                            if (i % 2 == 0)
                            {
                                Face(Ink, p, right * .093f, back * (pitch * .36f));
                                Face(Mark, p + up * .014f, right * .054f, back * (pitch * .27f));
                            }
                            break;
                    }
                }
            }
        }
    }
}
