namespace WhoPutThatThere
{
    // 세 코스 모두 편집 가능한 조각으로 조립한다. 출발과 결승 높이도 저장된 코스를 따른다.
    public static class CourseRoutes
    {
        public const string ClimbName = "구름 오르막", DescentName = "별빛 내리막", StraightName = "직선 조립장";
        public static CourseLayout Climb() => Make(1);
        public static CourseLayout Descent() => Make(-1);
        public static CourseLayout Straight() => Make(0);

        private static CourseLayout Make(int direction)
        {
            var map = CourseLayout.Empty();
            map.Name = direction > 0 ? ClimbName : direction < 0 ? DescentName : StraightName;
            int height = direction < 0 ? 14 : 0;
            map.Tiles[0] = CourseTile.At(TileKind.Start, 0, CourseLayout.StartZ, height);
            int z = (int)BuildField.NearZ;
            for (int i = 0; i < 7; i++)
            {
                var path = direction == 0 ? TileKind.Truss : i % 2 == 0 ? TileKind.Ramp : TileKind.Stairs;
                int next = height + 2 * direction;
                map.Tiles.Add(CourseTile.At(path, 0, z + 3, System.Math.Min(height, next),
                    direction < 0 ? 2 : 0).Sized(direction == 0 ? 8 : 6, 6));
                height = next;
                z += 6;

                int span = i == 6 ? 4 : 8;
                int center = z + span / 2;
                map.Tiles.Add(CourseTile.At(TileKind.Deck, 0, center, height).Sized(8, span));
                if (i == 1 || i == 4)
                {
                    map.Tiles.Add(CourseTile.At(TileKind.Checkpoint, 0, center, height));
                    map.Tiles.Add(CourseTile.At(TileKind.Railing, -4, center, height));
                    map.Tiles.Add(CourseTile.At(TileKind.Railing, 4, center, height));
                }
                if (i == 3) map.Tiles.Add(CourseTile.At(TileKind.Wall, 3, center, height).Sized(0, 4));
                z += span;
                if (i == 2) ++z; // 50~51 m 사이 한 칸은 점프하거나 장치로 건넌다.
            }
            map.Tiles[1] = CourseTile.At(TileKind.Finish, 0, CourseLayout.FinishZ, height);
            return map;
        }
    }
}
