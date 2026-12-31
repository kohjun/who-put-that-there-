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
        }

        // 화물장 끝에서 승강장 옆을 따라 선회한다. 두 구간 사이의 끊긴 레일을 뛰어넘는다.
        internal static void FreightTurn(CourseLayout m)
        {
            Floor(m, 14, 146, 0, 6, 6, 3, TileKind.Ramp);
            Bend(m, 14, 157, 2, 7);
            Floor(m, 14, 172, 2, 4, 10, 2, TileKind.Truss);
            Floor(m, 10, 174, 2, 4, 4, 1, TileKind.Step);
        }
    }
}
