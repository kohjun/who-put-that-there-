using UnityEngine;
using static UnityEngine.Vector3;

namespace WhoPutThatThere
{
    internal sealed partial class CourseTileMesh
    {
        // 벽 상단(2.8m)과 지붕(6m) 사이에 채광창과 입구 차양을 끼운다.
        // 주행 판정은 편집 가능한 바닥·벽·옥상이 담당한다. 보와 문양은 옥상 메시의 일부다.
        private void GalleryFrame(CourseTile roof, CourseTheme theme)
        {
            float edge = roof.Breadth / 2f - 1;
            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * edge;
                Block(Ink, x, -.08f, 0, .36f, 12, 1.14f, .07f);
                Block(Mark, x, -1.18f, 0, .39f, 12, .1f, .05f);
                for (int i = -3; i <= 3; ++i)
                {
                    float z = i * 1.92f;
                    Block(Rim, x, -1.24f, z, .35f, .34f, 1.98f, .078f);
                    Block(Ink, x, -2.96f, z, .4f, .46f, .24f, .066f);
                    if (theme == CourseTheme.Midnight && i < 3)
                        Rail(Mark, new Vector3(x, -2.14f, z + .96f), forward * .84f + up * (i % 2 == 0 ? .9f : -.9f),
                            forward * .093f, .19f);
                }

                float end = 5.77f * side;
                Block(Ink, 0, -.1f, end, 2 * edge + .42f, .43f, 1.18f, .08f);
                Block(Rim, 0, -.36f, end, 2 * edge + .57f, .51f, .52f, .09f);
                if (theme == CourseTheme.Candy)
                {
                    // 번갈아 늘어진 둥근 크림 차양
                    for (int i = 0; i < edge * 2; ++i)
                    {
                        var p = new Vector3(i + .5f - edge, -.96f, side * 6.06f);
                        Disc(i % 2 == 0 ? Mark : Rim, p, right * side, up, .5f, 16, .32f);
                    }
                }
                else if (theme == CourseTheme.Express)
                {
                    // 시계 문자판과 양쪽 날개
                    var p = new Vector3(0, -1.03f, side * 6.09f);
                    Block(Mark, 0, -.94f, end, 5.8f, .57f, .18f, .048f);
                    Block(Rim, 0, -1.16f, end, 3.8f, .54f, .19f, .048f);
                    Disc(Ink, p, right * side, up, .84f, 20, .41f);
                    Disc(Mark, p + forward * (.03f * side), right * side, up, .67f, 20, .026f);
                    Block(Ink, 0, -.53f, side * 6.15f, .085f, .08f, .55f, .019f);
                    Block(Ink, side * .16f, -.98f, side * 6.15f, .36f, .08f, .106f, .016f);
                }
                else
                {
                    for (int i = -2; i <= 2; ++i)
                        Block(Mark, i * 1.48f, -.91f, end, 1.1f, .56f, .22f, .035f);
                }
            }
        }
    }
}
