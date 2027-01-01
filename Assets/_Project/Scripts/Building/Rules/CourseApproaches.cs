namespace WhoPutThatThere
{
    // 결승 광장의 측면으로 진입하는 길이다. 기존 장치와 복귀점의 순서는 유지한다.
    internal static partial class CourseAttractions
    {
        // 주황색 리본 밖으로 빠지면 둥근 과자 위에서 마지막으로 한 번 더 뛴다.
        internal static void SugarLoop(CourseLayout m)
        {
            Floor(m, -44, 96, 16, 6, 6, 2, TileKind.Ramp, 3);
            Floor(m, -51, 96, 18, 8, 8, 1);
            Bend(m, -51, 108, 18, 6);
            Float(m, -51, 122, 18, 2);
            Floor(m, -48, 132, 18, 6, 6, 7, TileKind.Step);

            // 과자 가마. 리본 밖의 갈림길에서 가마 통로나 왼쪽 층계를 고른다.
            Floor(m, -63, 96, 18, 16, 8, 1);
            Gallery(m, -62, 106, 18, 10, -1, 5, 2);
            Floor(m, -62, 115, 18, 10, 6, 2);
            Floor(m, -63, 122, 18, 16, 8, 1);
            m.Tiles.Add(CourseTile.At(TileKind.Pinwheel, -65, 102, 24));
            m.Tiles.Add(CourseTile.At(TileKind.Pinwheel, -59, 102, 24));
        }

        // 전기 바닥 오른쪽의 옥상. 계단을 한 번 더 오르면 좁은 들보를 타고 지상으로 뛰어내린다.
        internal static void NeonCatwalk(CourseLayout m)
        {
            Floor(m, 9, 116, 0, 6, 6, 6, TileKind.Stairs, 1);
            Floor(m, 16, 116, 2, 8, 8, 5);
            Floor(m, 16, 123, 2, 6, 6, 7, TileKind.Ramp);
            Floor(m, 16, 132, 4, 2, 12, 6, TileKind.Truss);
            Floor(m, 16, 142, 4, 8, 8, 2);
            Floor(m, 10, 142, 2, 4, 4, 3, TileKind.Step);

            // 변전소. 실내는 칸막이 사이로 달리고 옥상에서는 난간을 따라 하역장으로 뛴다.
            Floor(m, 28, 116, 2, 16, 8, 5);
            Gallery(m, 26, 126, 2, 12, 1, 6, 7);
            m.Tiles.Add(CourseTile.At(TileKind.Wall, 23, 124, 2, 1, 2).Sized(0, 4));
            m.Tiles.Add(CourseTile.At(TileKind.Wall, 29, 129, 2, 1, 5).Sized(0, 4));
            m.Tiles.Add(CourseTile.At(TileKind.Railing, 20, 126, 8, 0, 6).Sized(0, 12));
            Floor(m, 26, 135, 3, 12, 6, 5, TileKind.Step);
            Floor(m, 24, 142, 4, 8, 8, 2, TileKind.Step);
        }

        // 화물장 끝에서 승강장 옆을 따라 선회한다. 두 구간 사이의 끊긴 레일을 뛰어넘는다.
        internal static void FreightTurn(CourseLayout m)
        {
            Floor(m, 14, 146, 0, 6, 6, 3, TileKind.Ramp);
            Bend(m, 14, 157, 2, 7);
            Floor(m, 14, 172, 2, 4, 10, 2, TileKind.Truss);
            Floor(m, 10, 174, 2, 4, 4, 1, TileKind.Step);

            // 우편물 분류역. 양쪽 승강장 사이의 선로를 따라 끝에서 왼쪽으로 돌아 나간다.
            Floor(m, 30, 143, 0, 16, 8, 3);
            Gallery(m, 29, 153, 0, 10, 1, 3, 1);
            foreach (int x in new[] { 26, 32 })
                m.Tiles.Add(CourseTile.At(TileKind.Railing, x, 153, 0, 0, 7).Sized(0, 8));
            Floor(m, 29, 165, 0, 10, 12, 3, TileKind.Bridge);
            Floor(m, 29, 174, 0, 10, 6, 1);
            Floor(m, 20, 174, 0, 8, 4, 3, TileKind.Ramp, 3);
        }

        // 상하층과 계단 모두 편집·전송하는 일반 조각이다. 실내와 옥상이 출구를 공유하며
        // 계단의 높은 끝에서 바로 옥상으로 옮겨 탈 수 있도록 뒤쪽 6m를 비운다.
        private static void Gallery(CourseLayout m, int x, int z, int y, int width, int side, int wall, int roof)
        {
            Floor(m, x, z, y, width, 12, wall);
            Floor(m, x, z, y + 6, width, 12, roof);
            Floor(m, x, z + 9, y + 6, width, 6, roof, TileKind.Bridge);
            int stair = x + side * (width / 2 + 2);
            // 계단과 옥상 쪽에 각각 4m씩 닿는 참을 두어 점프 없이 돌아설 수 있게 한다.
            Floor(m, stair - side * 2, z + 14, y + 6, 8, 4, roof, TileKind.Step);
            for (int i = 0; i < 3; ++i)
                Floor(m, stair, z - 3 + 6 * i, y + 2 * i, 4, 6, i == 1 ? roof : wall,
                    m.Theme == CourseTheme.Express ? TileKind.Ramp : TileKind.Stairs);
            for (int sign = -1; sign <= 1; sign += 2)
                m.Tiles.Add(CourseTile.At(TileKind.Wall, x + sign * (width / 2 - 1), z, y, 0, wall).Sized(0, 12));
        }
    }
}
