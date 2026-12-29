using System;
using System.Numerics;

namespace WhoPutThatThere
{
    // 저장 값이다. 이름을 바꾸거나 편집해도 배경은 그대로 유지한다.
    public enum CourseTheme : byte { Sky, Candy, Clockwork, Bubble, Midnight, Express, Scrap }

    public static class OfficialCourses
    {
        public const int Count = (int)CourseTheme.Scrap;
        private static readonly string[] Titles =
            { "Sky Factory", "사탕 조립소", "태엽 시계탑", "비눗방울 만", "한밤의 작업장", "구름 특급", "고철 산맥" };
        private static readonly string[] English =
            { "Sky Factory", "Candy Assembly", "Clockwork Tower", "Bubble Bay", "Midnight Workshop", "Cloud Express", "Scrap Mountain" };

        public static string Name(CourseTheme theme) => Titles[(int)theme];
        public static string EnglishName(CourseTheme theme) => English[(int)theme];

        public static CourseLayout Create(CourseTheme theme)
        {
            if (theme == CourseTheme.Sky) return new CourseLayout();
            if (theme > CourseTheme.Scrap) throw new ArgumentOutOfRangeException(nameof(theme));
            var map = CourseLayout.Empty();
            map.Theme = theme;
            map.Name = Name(theme);
            if (theme == CourseTheme.Clockwork) ClockTower(map);
            else if (theme == CourseTheme.Scrap) Switchbacks(map);
            else Assembly(map, theme);
            return map;
        }

        private static void Device(CourseLayout map, DeviceKind kind, int x, int y, int z, int turn = 0) =>
            map.Devices.Add(new PlacedDevice { Kind = kind, Position = new Vector3(x, y, z), Rotation = turn, Owner = -1 });

        // 갈림길 안팎은 16m 광장으로 잇는다. 안전한 길과 짧은 함정 길을 교차해 선택할 수 있다.
        private static void Assembly(CourseLayout map, CourseTheme theme)
        {
            var deck = map.Tiles;
            map.Tiles[0] = CourseTile.At(TileKind.Start, 0, -8);
            int z = 0;
            void Floor(int x, int center, int width, int depth, int color, TileKind kind = TileKind.Deck) =>
                deck.Add(CourseTile.At(kind, x, center, tint: color).Sized(width, depth));

            for (int section = 0; section < 4; ++section)
            {
                int side = section % 2 == 0 ? 1 : -1;
                int accent = theme switch { CourseTheme.Candy => 5, CourseTheme.Bubble => 1,
                    CourseTheme.Midnight => 6, _ => 2 };
                Floor(0, z + 5, 16, 10, accent, TileKind.Plaza);
                if (section > 0) deck.Add(CourseTile.At(TileKind.Checkpoint, 0, z + 5));
                deck.Add(CourseTile.At(section % 2 == 1 ? TileKind.Flag : TileKind.Pinwheel, 7 * side, z + 5));
                z += 10;
                switch (theme)
                {
                    case CourseTheme.Candy:
                        // 한쪽은 가속 벨트와 빙판, 다른 쪽은 계단식 아치.
                        Floor(4 * side, z + 6, 6, 12, 5);
                        Floor(4 * side, z + 18, 6, 12, 3);
                        Device(map, DeviceKind.Conveyor, 4 * side, 0, z + 5);
                        Device(map, DeviceKind.IceFloor, 4 * side, 0, z + 18);
                        deck.Add(CourseTile.At(TileKind.Ramp, -4 * side, z + 4, tint: 4).Sized(6, 8));
                        deck.Add(CourseTile.At(TileKind.Truss, -4 * side, z + 12, 2, 0, 5).Sized(6, 8));
                        deck.Add(CourseTile.At(TileKind.Stairs, -4 * side, z + 20, 0, 2, 4).Sized(6, 8));
                        break;
                    case CourseTheme.Bubble:
                        // 점핑 레인과 파도처럼 좌우로 어긋나는 징검다리.
                        Floor(5 * side, z + 4, 6, 8, 4);
                        Device(map, DeviceKind.JumpPad, 5 * side, 0, z + 5);
                        Floor(5 * side, z + 17, 6, 14, 2);
                        for (int step = 0; step < 4; ++step)
                            Floor((step % 2 == 0 ? -2 : -4) * side, z + 2 + step * 6, 6, 4, step % 2 + 1, TileKind.Step);
                        break;
                    case CourseTheme.Midnight:
                        for (int i = 0; i < 2; ++i)
                        {
                            int mid = z + 6 + i * 12;
                            Floor(0, mid, 14, 12, i == 0 ? 6 : 7);
                            deck.Add(CourseTile.At(TileKind.Wall, 0, mid, tint: 2).Sized(0, 8));
                            Device(map, i == 0 ? DeviceKind.ElectricFloor : DeviceKind.Laser,
                                i == 0 ? side * 4 : side * -4, 0, mid);
                        }
                        break;
                    case CourseTheme.Express:
                        // 중앙 보수용 다리와 양옆 열차 지붕. 지붕 사이에는 2m 간격이 있다.
                        Floor(0, z + 6, 2, 12, 7, TileKind.Truss);
                        Floor(0, z + 18, 2, 12, 7, TileKind.Truss);
                        for (int track = -1; track <= 1; track += 2)
                        {
                            Floor(track * 5, z + 5, 6, 10, track == side ? 3 : 2);
                            Floor(track * 5, z + 18, 6, 12, track == side ? 2 : 3);
                        }
                        Device(map, DeviceKind.SpeedPad, side * 5, 0, z + 4);
                        Device(map, DeviceKind.StickyFloor, -side * 5, 0, z + 16);
                        break;
                }
                z += 24;
            }
            map.Tiles[1] = CourseTile.At(TileKind.Finish, 0, z + 8);
        }

        // 시계방향으로 두 바퀴 반 상승. 모서리마다 12m 쉼터와 돌아가는 원판을 둔다.
        private static void ClockTower(CourseLayout map)
        {
            int x = 0, z = 0, h = 0;
            map.Tiles[0] = CourseTile.At(TileKind.Start, 0, -2);
            for (int i = 0; i < 10; ++i)
            {
                int turn = i % 4, dx = turn == 1 ? 1 : turn == 3 ? -1 : 0;
                int dz = turn == 0 ? 1 : turn == 2 ? -1 : 0;
                for (int j = 0; j < 3; ++j)
                {
                    int d = 9 + j * 6;
                    map.Tiles.Add(CourseTile.At(j == 1 ? TileKind.Stairs : TileKind.Ramp,
                        x + dx*d, z + dz*d, h, turn, j == 1 ? 3 : 7).Sized(8, 6));
                    h += 2;
                }
                x += 30*dx;
                z += 30*dz;
                if (i == 9)
                {
                    map.Tiles[1] = CourseTile.At(TileKind.Finish, x + dx*2, z + dz*2, h, turn);
                    break;
                }
                int next = (turn + 1) % 4;
                map.Tiles.Add(CourseTile.At(TileKind.Plaza, x, z, h, next, 3).Sized(12, 12));
                if (i % 2 == 1)
                    map.Tiles.Add(CourseTile.At(TileKind.Checkpoint, x, z, h, next));
                else Device(map, DeviceKind.Turntable, x, h, z);
                map.Tiles.Add(CourseTile.At(TileKind.Railing, x + dx*6, z + dz*6, h, next).Sized(0, 10));
            }
        }

        private static void Switchbacks(CourseLayout map)
        {
            map.Tiles[0] = CourseTile.At(TileKind.Start, 0, -8, 36);
            int x = 0, z = 0, h = 36;
            for (int row = 0; row < 6; ++row)
            {
                int sign = row % 2 == 0 ? 1 : -1;
                for (int n = 0; n < 3; ++n)
                {
                    h -= 2;
                    map.Tiles.Add(CourseTile.At(n == 1 ? TileKind.Stairs : TileKind.Ramp,
                        x, z + 4, h, 2, n == 1 ? 7 : 4).Sized(8, 8));
                    z += 8;
                }
                // 좌우 레인을 번갈아 바꾸는 철골 환승장.
                map.Tiles.Add(CourseTile.At(TileKind.Truss, x + sign*4, z + 6, h, 0, 7).Sized(16, 12));
                Device(map, DeviceKind.Mine, x + sign*3, h, z + 4);
                x += sign * 8;
                if (row == 1 || row == 3) map.Tiles.Add(CourseTile.At(TileKind.Checkpoint, x, z + 9, h));
                z += 12;
            }
            map.Tiles[1] = CourseTile.At(TileKind.Finish, x, z + 8);
        }
    }
}
