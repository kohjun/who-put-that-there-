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
            switch (theme)
            {
                case CourseTheme.Candy: Ribbon(map); CourseAttractions.SugarRamp(map); CourseAttractions.Twist(map);
                    CourseAttractions.SugarLoop(map); break;
                case CourseTheme.Clockwork: TwinClocks(map); CourseAttractions.Escapement(map); CourseAttractions.ClockTeeth(map); break;
                case CourseTheme.Bubble: Archipelago(map); CourseAttractions.BubbleJets(map); CourseAttractions.Breaker(map); break;
                case CourseTheme.Midnight: NightShift(map); CourseAttractions.LaserTunnel(map); CourseAttractions.Marquee(map);
                    CourseAttractions.NeonCatwalk(map); break;
                case CourseTheme.Express: Railway(map); CourseAttractions.FreightLine(map); CourseAttractions.Siding(map);
                    CourseAttractions.FreightTurn(map); break;
                case CourseTheme.Scrap: Quarry(map); CourseAttractions.MagnetYard(map); CourseAttractions.Chute(map); break;
            }
            return map;
        }

        private static void Device(CourseLayout map, DeviceKind kind, int x, int y, int z, int turn = 0,
            Vector3 exit = default) => map.Devices.Add(new PlacedDevice
            {
                Kind = kind, Position = new Vector3(x, y, z), Rotation = turn, Owner = -1, Exit = exit
            });

        private static void Tile(CourseLayout map, TileKind kind, int x, int z, int height, int tint,
            int width, int depth, int rotation = 0) =>
            map.Tiles.Add(CourseTile.At(kind, x, z, height, rotation, tint).Sized(width, depth));

        private static void Checkpoint(CourseLayout map, int x, int z, int height, int turn = 0) =>
            map.Tiles.Add(CourseTile.At(TileKind.Checkpoint, x, z, height, turn));

        // 광장 중심을 순서대로 잇는다. 조각은 달리는 방향으로 회전하고 내리막만 낮은 곳에서 역방향으로 놓는다.
        // 각 지점의 폭과 색은 그 지점으로 들어오는 길에 적용한다. 지름길과 복귀용 지형은 따로 놓는다.
        private static void Route(CourseLayout map, params (int x, int z, int height, int width, int tint)[] path)
        {
            for (int i = 0; i < path.Length - 1; i++)
            {
                var a = path[i];
                var b = path[i + 1];
                int dx = Math.Sign(b.x - a.x), dz = Math.Sign(b.z - a.z);
                int turn = dx > 0 ? 1 : dx < 0 ? 3 : dz < 0 ? 2 : 0;
                bool end = i == path.Length - 2;
                if (i == 0) map.Tiles[0] = CourseTile.At(TileKind.Start, a.x, a.z, a.height, turn);
                else Tile(map, TileKind.Plaza, a.x, a.z, a.height, a.tint, 12, 12, turn);
                if (end) map.Tiles[1] = CourseTile.At(TileKind.Finish, b.x, b.z, b.height, turn);

                int at = i == 0 ? 8 : 6;
                int limit = Math.Abs(b.x - a.x) + Math.Abs(b.z - a.z) - (end ? 8 : 6);
                int height = a.height, difference = b.height - a.height, rise = Math.Sign(difference);
                if (dx * dz != 0 || (difference & 1) != 0 || limit - at < Math.Abs(difference) * 3 ||
                    (limit - at) % 2 != 0)
                    throw new InvalidOperationException($"공식 코스 {map.Name}의 {i + 1}구간 치수를 확인하세요.");
                // 시계탑은 바깥을 돌아 올라가고 고철 산맥은 같은 나선을 거꾸로 내려간다.
                if (i == 0 && map.Theme is CourseTheme.Clockwork or CourseTheme.Scrap)
                {
                    int lower = height + Math.Min(0, rise * 6);
                    map.Tiles.Add(CourseTile.At(TileKind.Spiral, rise * 5, 8, lower, rise > 0 ? 0 : 2, b.tint));
                    height += rise * 6;
                    at += 16;
                }
                while (height != b.height)
                {
                    int d = at + 3;
                    var kind = (height / 2 + i) % 3 == 1 ? TileKind.Stairs : TileKind.Ramp;
                    Tile(map, kind, a.x + d * dx, a.z + d * dz, Math.Min(height, height + rise * 2),
                        b.tint, b.width, 6, rise < 0 ? (turn + 2) % 4 : turn);
                    height += rise * 2;
                    at += 6;
                }
                while (at < limit)
                {
                    int length = Math.Min(16, limit - at), d = at + length / 2;
                    var kind = b.width <= 4 ? TileKind.Truss : TileKind.Deck;
                    int x = a.x + d * dx, z = a.z + d * dz;
                    bool bend = length == 16 && (map.Theme == CourseTheme.Midnight && i == 0 ||
                        map.Theme == CourseTheme.Candy && x == -36 && z == 112 ||
                        map.Theme == CourseTheme.Express && x == 14 && z == 66);
                    if (bend) map.Tiles.Add(CourseTile.At(TileKind.Curve, x, z, height, turn, b.tint));
                    else Tile(map, kind, x, z, height, b.tint, b.width, length, turn);
                    at += length;
                }
            }
        }

        // 세 겹의 리본. 첫 교차로에서 왼쪽 계단을 돌거나 오른쪽의 설탕 조각을 뛰어 오른다.
        private static void Ribbon(CourseLayout map)
        {
            Route(map, (0, -8, 0, 0, 0), (0, 66, 0, 10, 5), (-36, 66, 8, 8, 7),
                (-36, 26, 8, 8, 5), (36, 26, 8, 6, 7), (36, 102, 8, 8, 5),
                (0, 102, 16, 6, 7), (0, 66, 16, 8, 5), (-36, 66, 16, 6, 7), (-36, 132, 16, 10, 5));
            Checkpoint(map, 0, 66, 0, 3);
            Checkpoint(map, 36, 102, 8, 3);
            Checkpoint(map, -36, 66, 16);
            for (int step = 1; step <= 7; ++step)
                Tile(map, TileKind.Step, 3 + step * 4, 66 + step % 2, step, step % 2 == 0 ? 3 : 6, 6, 2, 1);
            map.Tiles.Add(CourseTile.At(TileKind.Pinwheel, 5, 70, 0));
            map.Tiles.Add(CourseTile.At(TileKind.Flag, -40, 62, 8, 2));
            map.Tiles.Add(CourseTile.At(TileKind.Pinwheel, 39, 66, 8));
            Device(map, DeviceKind.Conveyor, 2, 0, 9);
            Device(map, DeviceKind.IceFloor, 0, 0, 38);
            Device(map, DeviceKind.Conveyor, -36, 8, 52, 2);
            Device(map, DeviceKind.IceFloor, -22, 8, 26, 1);
            Device(map, DeviceKind.Conveyor, 10, 8, 26, 1);
            Device(map, DeviceKind.IceFloor, 36, 8, 56);
            Device(map, DeviceKind.Conveyor, 0, 16, 88, 2);
            Device(map, DeviceKind.IceFloor, -14, 16, 66, 3);
            Device(map, DeviceKind.SpeedPad, -36, 16, 80);
        }

        // 두 시계탑의 회전 방향이 서로 다르다. 탑을 잇는 외줄 아래에는 포털이 있는 구조 선반을 둔다.
        private static void TwinClocks(CourseLayout map)
        {
            Route(map, (0, -8, 0, 0, 0), (0, 26, 6, 8, 3), (-30, 26, 12, 6, 7),
                (-30, -4, 18, 6, 3), (0, -4, 24, 8, 7), (0, 26, 30, 6, 3),
                (30, 26, 30, 2, 7), (30, -4, 36, 8, 3), (60, -4, 42, 6, 7),
                (60, 26, 48, 6, 3), (30, 26, 54, 6, 7), (30, -6, 60, 8, 3));
            Checkpoint(map, -30, -4, 18, 1);
            Checkpoint(map, 0, 26, 30, 1);
            Checkpoint(map, 30, -4, 36, 1);
            Checkpoint(map, 60, 26, 48, 3);
            Tile(map, TileKind.Deck, 11, 26, 22, 1, 10, 16);
            Tile(map, TileKind.Deck, 20, 26, 22, 1, 8, 16);
            Device(map, DeviceKind.TeleportPortal, 12, 22, 26, 2, new Vector3(30, 30, 26));
            Device(map, DeviceKind.Turntable, 0, 6, 26);
            Device(map, DeviceKind.Turntable, -30, 12, 26);
            Device(map, DeviceKind.Turntable, 0, 24, -4);
            Device(map, DeviceKind.Turntable, 60, 42, -4);
            Device(map, DeviceKind.Turntable, 30, 54, 26);
            Tile(map, TileKind.Railing, -36, 26, 12, 3, 0, 10);
            Tile(map, TileKind.Railing, 66, -4, 42, 3, 0, 10);
            map.Tiles.Add(CourseTile.At(TileKind.Balloon, -15, 11, 11));
            map.Tiles.Add(CourseTile.At(TileKind.Balloon, 45, 11, 39));
        }

        // 섬 가장자리에서 옆으로 뛰어 다음 섬에 닿는다. 사이로 빠지면 아래 산호 길에서 복귀 포털을 찾는다.
        private static void Archipelago(CourseLayout map)
        {
            map.Tiles[0] = CourseTile.At(TileKind.Start, 0, -8, 8);
            map.Tiles[1] = CourseTile.At(TileKind.Finish, 6, 140, 8);
            int[] islands = { 0, -6, -12, -6, 0, 6, 12, 6 };
            int previous = 0;
            for (int i = 0; i <= islands.Length; i++)
            {
                int z = i * 16 + 10;
                int x = i == islands.Length ? 6 : islands[i];
                int direction = i < islands.Length - 1 ? Math.Sign(islands[i + 1] - x) : 1;
                if (i < islands.Length)
                {
                    Tile(map, TileKind.Plaza, x, z, 8, i % 2 == 0 ? 2 : 1, 12, 12);
                    // 두 옆 날개가 물거품의 둥근 윤곽을 만든다.
                    for (int side = -1; side <= 1; side += 2)
                        Tile(map, TileKind.Step, x + side * 8, z, 8, 7, 4, 8);
                    if (i == 1 || i == 4 || i == 6) Checkpoint(map, x, z, 8);
                    if (i % 2 == 0) Device(map, DeviceKind.JumpPad, x + direction * 3, 8, z + 5);
                    if (i % 3 == 1) map.Tiles.Add(CourseTile.At(TileKind.Balloon, x + 8, z, 8));
                }
                int reef = i == 0 ? 0 : (islands[i - 1] + x) / 2;
                // 복귀로는 네 묶음이다. 경계마다 아래층에 12m를 비워 전 구간을 우회할 수 없게 한다.
                bool begins = i == 2 || i == 4 || i == 6;
                bool ends = i == 1 || i == 3 || i == 5;
                int center = z - 8 + (begins ? 2 : ends ? -2 : 0);
                Tile(map, TileKind.Deck, reef, center, 0, 1, 16, begins || ends ? 8 : 12);
                if (i > 0 && !begins) Tile(map, TileKind.Bridge, (previous + reef) / 2, z - 16, 0, 2, 6, 4);
                if (i == 0 || i == 3 || i == 5 || i == 7)
                    Device(map, DeviceKind.TeleportPortal, reef, 0, center + 1, 0, new Vector3(x, 8, z - 3));
                previous = reef;
            }
        }

        // 아래층은 직각으로 꺾인 골목이다. 위층의 네온 간판 길을 타면 한 번에 골목을 횡단한다.
        private static void NightShift(CourseLayout map)
        {
            Route(map, (0, -8, 0, 0, 0), (0, 24, 0, 10, 6), (-20, 24, 0, 8, 2),
                (-20, 58, 0, 10, 6), (20, 58, 0, 10, 2), (20, 92, 0, 10, 6),
                (0, 92, 0, 8, 2), (0, 116, 0, 12, 6), (0, 144, 0, 10, 7));
            Checkpoint(map, 0, 24, 0, 3);
            Checkpoint(map, 0, 58, 0, 1);
            Checkpoint(map, 0, 92, 0);
            for (int i = 0; i < 4; ++i)
            {
                int width = 10 - 2 * i;
                Tile(map, TileKind.Ramp, 0, 33 + 6 * i, 2 * i, 5, width, 6);
                Tile(map, TileKind.Stairs, 0, 83 - 6 * i, 2 * i, 6, width, 6, 2);
            }
            Tile(map, TileKind.Truss, 0, 58, 8, 3, 4, 8);
            Device(map, DeviceKind.ElectricFloor, 0, 8, 58);
            for (int side = -1; side <= 1; side += 2)
            {
                int z = side < 0 ? 38 : 72;
                Tile(map, TileKind.Wall, side * 25, z, 0, 6, 0, 14);
                Tile(map, TileKind.Wall, side * 15, z + 3, 0, 2, 0, 8);
                Tile(map, TileKind.Wall, side * 6, 110 - side * 4, 0, 6, 0, 8);
                Device(map, DeviceKind.Laser, side * 23, 0, z - 2, side < 0 ? 1 : 3);
                Device(map, DeviceKind.ElectricFloor, side * 19, 0, z + 5);
            }
            // 마지막 한 블록은 양쪽으로 갈라져 옥상 지름길을 놓친 주자도 역전할 수 있다.
            Tile(map, TileKind.Wall, 0, 104, 0, 6, 0, 10);
            Device(map, DeviceKind.Laser, -9, 0, 55);
            Device(map, DeviceKind.Laser, 9, 0, 61, 2);
            Device(map, DeviceKind.ElectricFloor, -3, 0, 105);
            Device(map, DeviceKind.Laser, -3, 0, 116, 1);
            Device(map, DeviceKind.ElectricFloor, 2, 0, 129);
        }

        // 차체가 끊길 때마다 건너편 열차로 환승한다. 중앙 연결봉은 빠르지만 간격이 넓다.
        private static void Railway(CourseLayout map)
        {
            Route(map, (0, -8, 0, 0, 0), (0, 36, 0, 8, 2), (14, 36, 0, 6, 3),
                (14, 90, 0, 8, 2), (-14, 90, 0, 8, 3), (-14, 136, 0, 8, 2),
                (0, 136, 0, 6, 3), (0, 174, 0, 10, 7));
            Checkpoint(map, 0, 36, 0, 1);
            Checkpoint(map, 0, 90, 0, 3);
            Checkpoint(map, 0, 136, 0);
            // 지붕의 급행 통로. 열차 사이 빈칸은 옆으로 움직이거나 깜박이는 장치로 통과한다.
            foreach (int z in new[] { 48, 64, 80 }) Tile(map, TileKind.Truss, 0, z, 0, 3, 4, 12);
            Tile(map, TileKind.Truss, 0, 101, 0, 3, 4, 14);
            Tile(map, TileKind.Truss, 0, 121, 0, 3, 4, 14);
            Device(map, DeviceKind.MovingPlatform, -2, 0, 56, 1);
            Device(map, DeviceKind.BlinkPlatform, 0, 0, 72);
            Device(map, DeviceKind.MovingPlatform, 2, 0, 111, 3);
            // 짧은 화물칸을 건너는 쪽은 개방된 옆문에서 중앙으로 다시 들어올 수 있다.
            for (int side = -1; side <= 1; side += 2)
            {
                int z = side == -1 ? 34 : 100;
                for (int car = 0; car < 3; ++car)
                {
                    int mid = side == 1 && car == 0 ? 104 : z + car * 18;
                    Tile(map, TileKind.Deck, side * 14, mid, 0, car == 1 ? 4 : 7, 8, 14);
                    Tile(map, TileKind.Railing, side * 18, mid, 0, 3, 0, 12);
                }
                if (side < 0) Tile(map, TileKind.Bridge, -8, 36, 0, 7, 4, 4, 3);
                else Tile(map, TileKind.Bridge, 6, 102, 0, 7, 4, 8, 1);
                Device(map, DeviceKind.StickyFloor, side * 14, 0, z + 18);
            }
            Tile(map, TileKind.Bridge, -6, 65, 0, 1, 4, 8, 3);
            Tile(map, TileKind.Bridge, 8, 136, 0, 1, 4, 4, 1);
            Tile(map, TileKind.Bridge, 6, 119, 0, 1, 4, 8, 1);
            Device(map, DeviceKind.SpeedPad, 0, 0, 9);
            Device(map, DeviceKind.SpeedPad, 14, 0, 52);
            Device(map, DeviceKind.StickyFloor, 14, 0, 76);
            Device(map, DeviceKind.SpeedPad, -14, 0, 104);
            Device(map, DeviceKind.StickyFloor, -14, 0, 120);
            Device(map, DeviceKind.SpeedPad, 0, 0, 150);
        }

        // 채석장 외벽의 긴 내리막과 안쪽의 낙하 지름길이 아래 채굴장 한가운데서 만난다.
        private static void Quarry(CourseLayout map)
        {
            Route(map, (0, -8, 36, 0, 0), (0, 38, 26, 10, 4), (-54, 38, 20, 8, 7),
                (-54, 86, 12, 10, 4), (34, 86, 6, 8, 7), (34, 132, 0, 6, 4), (0, 132, 0, 12, 7));
            Checkpoint(map, 0, 38, 26, 3);
            Checkpoint(map, -54, 86, 12, 1);
            Checkpoint(map, 0, 86, 6, 1);
            Tile(map, TileKind.Step, 0, 51, 21, 3, 10, 10);
            Tile(map, TileKind.Step, 4, 64, 16, 4, 10, 10);
            Tile(map, TileKind.Step, 0, 77, 11, 3, 10, 10);
            // 빗나간 주자는 하부 철골에 떨어져 외벽 계단을 다시 오르지 않고 복귀할 수 있다.
            for (int side = -1; side <= 1; side += 2)
            {
                int x = side * 10;
                Tile(map, TileKind.Truss, x, 53, 6, 1, 10, 14);
                Tile(map, TileKind.Truss, x, 68, 6, 1, 10, 16);
                Tile(map, TileKind.Deck, x, 79, 6, 1, 10, 6);
            }
            Tile(map, TileKind.Railing, -60, 38, 20, 3, 0, 10);
            Tile(map, TileKind.Railing, 40, 86, 6, 3, 0, 10);
            Device(map, DeviceKind.Mine, -31, 20, 38);
            Device(map, DeviceKind.Mine, -54, 12, 74);
            Device(map, DeviceKind.Mine, -19, 6, 86);
            Device(map, DeviceKind.Mine, 16, 6, 86);
            Device(map, DeviceKind.Mine, 34, 0, 117);
            Device(map, DeviceKind.Mine, 11, 0, 132);
            Device(map, DeviceKind.Saw, 3, 16, 64);
            Device(map, DeviceKind.MovingWall, -11, 6, 84, 0);
        }
    }
}
