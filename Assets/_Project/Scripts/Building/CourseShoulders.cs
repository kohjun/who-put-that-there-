using System.Collections.Generic;
using UnityEngine;

namespace WhoPutThatThere
{
    internal sealed partial class CourseTileMesh
    {
        // 판정 원본은 CurvedSurface에 둔다. 여기서는 같은 중심선·폭·단면 수로
        // 표시용 외피만 만든다. 표면 중앙 86%와 진입·진출 단면은 원래 높이다.
        internal Mesh MakeShell(CourseTile tile, CourseTheme theme, CourseProfile profile)
        {
            PreparePrint(tile, theme, 0);
            return Finish("Workshop" + theme + tile.Kind, ShellRows(tile, theme, profile));
        }

        private List<Vector2> ShellRows(CourseTile tile, CourseTheme theme, CourseProfile profile)
        {
            bool island = tile.Kind == TileKind.RoundIsland;
            int count = CurvedPath.Count(tile.Kind);
            int sides = island ? 1 : 2;
            int width = island ? 14 : 12;
            int stride = sides * width;
            int last = width - 1;
            var uv = new List<Vector2>((count + 1) * stride + 2);
            float distance = offsetZ;
            Vector3 previous = Vector3.zero;

            // 단면마다 정점을 공유해 각진 다각형을 늘리지 않고 연속적인 하이라이트를 얻는다.
            for (int i = 0; i < (island ? count : count + 1); ++i)
            {
                var center = island ? Vector3.zero : Track(tile, i, 0);
                if (i != 0) distance += Vector3.Distance(center, previous) * printZ;
                previous = center;
                float blend = island ? 1 : Mathf.Min(1, Mathf.Min(i, count - i) * .5f);
                float crest = .5f + .5f * Mathf.Cos(i * Mathf.PI / 8);
                float pulse = theme switch
                {
                    CourseTheme.Candy when profile == CourseProfile.Sprint => crest,
                    CourseTheme.Candy => .5f - .5f * Mathf.Cos(i * Mathf.PI / 4),
                    CourseTheme.Clockwork when profile == CourseProfile.Ascent => (i & 7) / 7f,
                    CourseTheme.Clockwork when profile == CourseProfile.Transit => (i & 15) < 7 ? 1 : 0,
                    CourseTheme.Clockwork => (i & 7) < 3 ? 1 : 0,
                    CourseTheme.Express when profile == CourseProfile.Transit => (i & 15) < 4 ? 0 : .96f,
                    CourseTheme.Express => (i & 15) / 15f,
                    CourseTheme.Midnight when profile == CourseProfile.Transit => (i & 7) < 6 ? .98f : .23f,
                    CourseTheme.Midnight => (i & 15) < 8 ? 1 : .1f,
                    CourseTheme.Scrap when profile == CourseProfile.Descent => 1 - crest,
                    CourseTheme.Scrap => Mathf.Abs((i & 7) - 4) * .25f,
                    _ => crest
                };
                // 안장 모양의 밑판은 나선의 다음 층까지 4m 이상의 공간을 남긴다.
                float thickness = .68f + blend * (.03f + .255f * pulse);
                float waist = theme switch
                {
                    CourseTheme.Bubble => .022f,
                    CourseTheme.Clockwork => .19f,
                    CourseTheme.Scrap => .24f,
                    CourseTheme.Express => .075f,
                    _ => .11f
                };
                for (int side = 0; side < sides; ++side)
                {
                    int sign = side == 0 ? -1 : 1;
                    var axis = island ? Track(tile, i, 1) : Track(tile, i, sign) - center;
                    // 원형 섬은 가장 넓은 설정에서도 외곽 띠를 70cm 안쪽에 둔다.
                    float span = axis.magnitude;
                    float trim = island ? Mathf.Min(.155f, .7f / span) : .14f;
                    float roll = blend * (theme == CourseTheme.Bubble ? .045f : .028f);
                    float inset = Mathf.Min(1, 3.6f / span) * blend;
                    void Add(float reach, float drop)
                    {
                        var p = center + axis * reach + Vector3.down * drop;
                        points.Add(p);
                        uv.Add(island
                            ? new Vector2(offsetX + p.x * printX, offsetZ + p.z * printZ)
                            : new Vector2(offsetX + sign * (span * reach + drop * .45f) * printX, distance));
                    }
                    // 둥근 섬의 중심은 아래에서 단일 부채꼴로 닫는다.
                    Add(island ? .52f : .04f, 0);
                    if (island)
                    {
                        // 섬 중앙은 하나의 평면으로 남기고 바깥 48%에 톱니와 물결,
                        // 사선 등 실제 단차가 있는 코스별 원형 인레이를 넣는다.
                        float radial = .58f + .12f * pulse;
                        Add(radial, 0);
                        Add(radial + .096f, .009f);
                    }
                    Add(1 - trim, 0);
                    Add(1 - trim * .62f, 0);
                    Add(1 - trim * .27f, -roll);
                    Add(1 - trim * .065f, -.34f * roll);
                    Add(1, .062f * blend);
                    Add(1 - inset * .036f * (1 - pulse), thickness * .29f);
                    Add(1 - inset * .023f, thickness * (.45f + .09f * pulse));
                    Add(1 - inset * waist, thickness * .67f);
                    Add(1 - inset * (theme == CourseTheme.Candy ? .047f : .11f), thickness * .86f);
                    Add(1 - inset * (.24f + .15f * (1 - pulse)), thickness);
                    // 아래층에서 보이는 넓은 판을 비스듬히 접어 중앙 용골로 모은다.
                    Add(.38f, .68f + blend * .307f);
                }
            }

            void Tri(int color, int a, int b, int c)
            {
                var f = faces[color];
                f.Add(a); f.Add(b); f.Add(c);
            }
            void Sheet(int color, int a, int b, int c, int d)
            {
                Tri(color, a, b, c);
                Tri(color, a, c, d);
            }
            int Center(Vector3 p)
            {
                int k = points.Count;
                points.Add(p);
                uv.Add(new Vector2(offsetX, offsetZ));
                return k;
            }
            int top = island ? Center(Vector3.zero) : -1;
            int bottom = island ? Center(Vector3.down * .99f) : -1;
            for (int i = 0; i < count; ++i)
            {
                int a = i * stride, b = island && i == count - 1 ? 0 : a + stride;
                bool rib = (i & 15) < (profile == CourseProfile.Transit ? 4 : 3);
                for (int side = 0; side < sides; ++side)
                {
                    int u = side == 0 ? a : b + width;
                    int v = side == 0 ? b : a + width;
                    for (int j = 0; j < last; ++j)
                    {
                        int paint = (island ? j - 2 : j) switch
                        {
                            -2 => Top,
                            -1 when theme == CourseTheme.Clockwork => (i & 7) < 4 ? Rim : Top,
                            -1 when theme == CourseTheme.Bubble => rib ? Top : Rim,
                            -1 when theme == CourseTheme.Express => (i & 15) < 8 ? Top : Rim,
                            -1 => rib ? Rim : Top,
                            0 => Top,
                            1 => Mark,
                            2 or 3 or 4 or 5 when theme == CourseTheme.Clockwork => (i & 7) < 2 ? Mark : Rim,
                            2 or 3 or 4 or 5 when theme == CourseTheme.Midnight => (i & 15) < 7 ? Rim : Ink,
                            2 or 3 or 4 or 5 => rib ? Mark : Rim,
                            6 => theme == CourseTheme.Midnight ? Ink : Rim,
                            7 => theme == CourseTheme.Candy || (rib && theme == CourseTheme.Midnight) ? Mark : Ink,
                            8 => theme == CourseTheme.Clockwork || theme == CourseTheme.Scrap ? Rim : Top,
                            10 when rib => Rim,
                            _ => Ink
                        };
                        // 나선의 네 모서리는 한 평면에 놓이지 않는다. 판정과 같은
                        // 대각선으로 나눠 경사 중앙에서도 바닥이 발을 가리지 않게 한다.
                        Sheet(paint, u + j + 1, v + j + 1, v + j, u + j);
                    }
                }
                if (island)
                {
                    Tri(Top, top, a, b);
                    Tri(Ink, bottom, b + last, a + last);
                }
                else
                {
                    bool lane = (theme == CourseTheme.Midnight || theme == CourseTheme.Express) && (i & 15) < 7;
                    Sheet(i < 2 || i >= count - 2 || lane ? Mark : Top, a, b, b + width, a + width);
                    Sheet(Ink, a + last, a + last + width, b + last + width, b + last);
                }
            }
            if (!island)
            {
                for (int i = 0; i <= count; i += count)
                {
                    int hub = Center(Track(tile, i, 0) + Vector3.down * .34f);
                    int a = i * stride + (i == 0 ? 0 : width);
                    int b = i * stride + (i == 0 ? width : 0);
                    for (int j = 0; j < last; ++j)
                    {
                        int ink = j < 7 ? Rim : Ink;
                        Tri(ink, hub, a + j + 1, a + j);
                        Tri(ink, hub, b + j, b + j + 1);
                    }
                    Tri(Rim, hub, a, b);
                    Tri(Ink, hub, b + last, a + last);
                }
            }
            return uv;
        }
    }
}
