namespace WhoPutThatThere
{
    // 본선의 장치, 복귀점과 조각 순번을 먼저 정한 뒤 외곽의 선택 경로만 붙인다.
    // 형식 8 조각으로 조립해 외곽 길을 직접 편집하거나 통째로 지울 수도 있다.
    internal static partial class CourseAttractions
    {
        private static void Bend(CourseLayout m, int x, int z, int y, int tint, int turn = 0) =>
            m.Tiles.Add(CourseTile.At(TileKind.Curve, x, z, y, turn, tint));

        private static void Float(CourseLayout m, int x, int z, int y, int tint) =>
            m.Tiles.Add(CourseTile.At(TileKind.RoundIsland, x, z, y, 0, tint));

        // 사탕 조립소. 8m 높이의 리본 아래로 굽이치다가 엿가락 뒤로 합류한다.
        internal static void Twist(CourseLayout m)
        {
            Floor(m, -9, 6, 0, 8, 6, 6, TileKind.Ramp, 3);
            Floor(m, -17, 6, 2, 8, 8, 1);
            Bend(m, -17, 18, 2, 5);
            Float(m, -17, 30, 2, 6);
            Floor(m, -11, 36, 1, 6, 4, 7, TileKind.Step, 1);
        }

        // 태엽 시계탑. 나선만큼 높이 올라가되 기어 사이를 뛰어서 통과한다.
        internal static void ClockTeeth(CourseLayout m)
        {
            for (int i = 0; i < 3; i++)
                Floor(m, -9, 3 + 6 * i, 2 * i, 6 - 2 * i, 6, 3 + i * 2,
                    i == 1 ? TileKind.Stairs : TileKind.Ramp);
        }

        // 비눗방울 만. 오른쪽 발사대를 타지 않고도 왼쪽 물결을 따라 세 번째 섬으로 닿는다.
        internal static void Breaker(CourseLayout m)
        {
            Floor(m, -13, 10, 8, 6, 6, 2, TileKind.Ramp, 3);
            Floor(m, -20, 10, 10, 8, 8, 7);
            Bend(m, -23, 22, 10, 1);
            Float(m, -23, 34, 10, 6);
        }

        // 한밤의 작업장. 노면의 첫 S자를 비켜서 옥상 난간 두 개를 밟고 안쪽으로 떨어진다.
        internal static void Marquee(CourseLayout m)
        {
            Floor(m, -11, 2, 0, 6, 8, 2, TileKind.Ramp, 3);
            Floor(m, -18, 2, 2, 8, 8, 7);
            Floor(m, -18, 9, 2, 6, 6, 5, TileKind.Stairs);
            Floor(m, -18, 15, 4, 4, 6, 6, TileKind.Ramp);
            Bend(m, -18, 26, 6, 2);
            Float(m, -18, 38, 6, 7);
        }

        // 구름 특급. 침목에 올라 S자 선로를 타면 첫 역 정차 없이 화물칸 지붕에 닿는다.
        internal static void Siding(CourseLayout m)
        {
            Floor(m, -8, 4, 0, 8, 6, 2, TileKind.Stairs, 3);
            Floor(m, -15, 4, 2, 6, 8, 1);
            Bend(m, -14, 16, 2, 3);
        }

        // 고철 산맥. 높이가 낮아지는 세 개의 폐드럼에서 광차 진입로로 떨어진다.
        internal static void Chute(CourseLayout m)
        {
            Float(m, 9, 5, 34, 7);
            Float(m, 13, 15, 31, 3);
            Float(m, 9, 25, 28, 4);
            Floor(m, 9, 32, 26, 6, 4, 7, TileKind.Step);
        }

        // 천공 도약탑. 나선 바깥에서 높이를 얻어 폭이 좁아지는 톱니 두 개를 넘는다.
        internal static void Flywheel(CourseLayout m)
        {
            for (int i = 0; i < 2; i++)
                Floor(m, -8, 3 + 6 * i, 2 * i, 8, 6, 3 + 4 * i, TileKind.Ramp);
            Float(m, -8, 17, 5, 7);
            Floor(m, -10, 24, 6, 4, 4, 1, TileKind.Step);
            Floor(m, -9, 30, 7, 4, 4, 3, TileKind.Step);
        }

        // 용광로 급강하. 파이프 위쪽에서 구부러진 수로를 보고 오른쪽으로 두 번 착지한다.
        internal static void Crucible(CourseLayout m)
        {
            Floor(m, -12, 4, 94, 8, 6, 3, TileKind.Ramp, 1);
            Float(m, -20, 4, 94, 7);
            Bend(m, -23, 17, 87, 4);
            Float(m, -23, 30, 80, 3);
            Float(m, -14, 37, 76, 1);
            Float(m, -8, 45, 73, 7);
        }

        // 사탕 교차전. 왼쪽에서 사탕 대포를 향해 올라가 첫 공중 횡단로와 합류한다.
        internal static void CandyFloss(CourseLayout m)
        {
            for (int i = 0; i < 2; i++)
                Floor(m, -25 - 6 * i, 6, 2 * i, 6, 6, 5 + i, TileKind.Ramp, 3);
            Floor(m, -36, 6, 4, 4, 8, 7);
            Floor(m, -36, 13, 4, 4, 6, 6, TileKind.Stairs);
            Floor(m, -36, 19, 6, 4, 6, 5, TileKind.Ramp);
            Float(m, -36, 27, 8, 1);
            Float(m, -36, 36, 8, 6);
        }

        // 태엽 대회전. 첫 회전교 바깥쪽의 태엽을 감듯 반 바퀴 돌아 고가 열차로 건너간다.
        internal static void OuterDial(CourseLayout m)
        {
            Floor(m, -9, 4, 0, 6, 6, 3, TileKind.Stairs, 3);
            Floor(m, -15, 4, 2, 6, 6, 7, TileKind.Ramp, 3);
            Floor(m, -22, 4, 4, 8, 8, 1);
            Bend(m, -22, 16, 4, 2);
            Floor(m, -22, 28, 4, 6, 8, 7, TileKind.Ramp);
            Float(m, -22, 37, 6, 2);
            Floor(m, -16, 44, 6, 12, 4, 3, TileKind.Truss, 1);
        }

        // 하늘 환승역. 부표 둘에서 수하물 리프트로 갈아탄 뒤 세 번째 화물칸 옆으로 뛰어내린다.
        internal static void BaggageLift(CourseLayout m)
        {
            Floor(m, -17, 5, 0, 6, 6, 3, TileKind.Ramp, 3);
            Floor(m, -24, 5, 2, 8, 8, 7);
            Floor(m, -24, 13, 2, 6, 8, 1, TileKind.Stairs);
            Bend(m, -24, 25, 4, 2);
            Float(m, -22, 37, 4, 7);
        }

        // 와르르 빌딩숲. 맞은편 옥상은 스프링 대신 사라지지 않는 폭 2m의 들보로 잇는다.
        internal static void FireEscape(CourseLayout m)
        {
            Floor(m, 10, 4, 0, 8, 6, 2, TileKind.Ramp, 1);
            Floor(m, 18, 4, 2, 8, 8, 7);
            Floor(m, 18, 11, 2, 6, 6, 6, TileKind.Stairs);
            Bend(m, 18, 22, 4, 1);
            Floor(m, 18, 34, 4, 2, 8, 5, TileKind.Truss);
            Floor(m, 12, 37, 2, 6, 4, 3, TileKind.Step, 3);
        }
    }
}
