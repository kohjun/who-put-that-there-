using System;
using System.Numerics;

namespace WhoPutThatThere
{
    // 코스 번호는 메뉴에서만 사용한다. 방과 저장 파일에는 완성한 지형과 기존 테마 번호를 보낸다.
    public static class ChallengeCourses
    {
        public const int Count = 3;
        private static readonly string[] Titles = { "천공 도약탑", "용광로 급강하", "사탕 교차전" };
        private static readonly string[] English = { "Skyhook Spire", "Foundry Freefall", "Candy Crossfire" };

        public static string Name(int index) => Titles[index];
        public static string EnglishName(int index) => English[index];

        public static CourseLayout Create(int index)
        {
            if ((uint)index >= Count) throw new ArgumentOutOfRangeException(nameof(index));
            var map = CourseLayout.Empty();
            map.Name = Name(index);
            map.Tiles[0] = CourseTile.At(TileKind.Start, 0, -8, index == 1 ? 96 : 0);
            switch (index)
            {
                case 0: Spire(map); CourseAttractions.Skyhook(map); CourseAttractions.Flywheel(map); break;
                case 1: Foundry(map); CourseAttractions.SlagChute(map); CourseAttractions.Crucible(map); break;
                case 2: Crossfire(map); CourseAttractions.CandyCannon(map); CourseAttractions.CandyFloss(map); break;
            }
            return map;
        }

        private static void Place(CourseLayout map, DeviceKind kind, int x, int height, int z, int rotation = 0,
            Vector3 exit = default) => map.Devices.Add(new PlacedDevice
            {
                Kind = kind, Position = new Vector3(x, height, z), Rotation = rotation, Owner = -1, Exit = exit
            });

        // 총 세 바퀴. 60m마다 직각으로 꺾고 층마다 점프대 옆에서 발판을 기다리거나 직접 건넌다.
        private static void Spire(CourseLayout map)
        {
            map.Theme = CourseTheme.Clockwork;
            var hazards = new[] { DeviceKind.Pendulum, DeviceKind.ElectricFloor, DeviceKind.RotatingHammer,
                DeviceKind.Saw, DeviceKind.Punch, DeviceKind.MovingWall };
            int x = 0, z = -8, y = 0;
            for (int i = 0; i < 12; i++)
            {
                int turn = i % 4, next = (turn + 1) % 4, side = i % 2 == 0 ? 1 : -1;
                int dx = turn == 1 ? 1 : turn == 3 ? -1 : 0, dz = turn == 0 ? 1 : turn == 2 ? -1 : 0;
                int X(int distance, int across = 0) => x + distance * dx + across * dz;
                int Z(int distance, int across = 0) => z + distance * dz - across * dx;
                // 한 바퀴마다 출발 광장 위에서 나선에 진입한다. 다음 도약대 앞의 직선은 유지한다.
                if (i % 4 == 0)
                {
                    map.Tiles.Add(CourseTile.At(TileKind.Spiral, X(16, 5), Z(16, 5), y, turn, 7));
                    map.Tiles.Add(CourseTile.At(TileKind.Ramp, X(28), Z(28), y + 6, turn, 3).Sized(8, 8));
                    y += 8;
                }
                else for (int j = 0; j < 4; ++j)
                {
                    int d = 11 + j * 6;
                    var kind = (j + i) % 3 == 0 ? TileKind.Stairs : TileKind.Ramp;
                    int width = j == 2 && i >= 4 ? 4 : 8;
                    map.Tiles.Add(CourseTile.At(kind, X(d), Z(d), y, turn, j == 3 ? 3 : 7).Sized(width, 6));
                    y += 2;
                }
                map.Tiles.Add(CourseTile.At(TileKind.Deck, X(36), Z(36), y, turn, 3).Sized(10, 8));
                map.Tiles.Add(CourseTile.At(TileKind.Truss, X(48), Z(48), y, turn, 1).Sized(10, 8));
                Place(map, DeviceKind.JumpPad, X(39, side * 3), y, Z(39, side * 3), turn);
                var support = i % 3 == 0 ? DeviceKind.MovingPlatform :
                    i % 3 == 1 ? DeviceKind.BlinkPlatform : DeviceKind.FakeFloor;
                Place(map, support, X(42, -side * 3), y, Z(42, -side * 3), (turn + side + 4) % 4);
                // 경사 끝과 착지 직후에는 장애물을 놓지 않고 모퉁이에 회피 공간을 둔다.
                x += 60 * dx;
                z += 60 * dz;
                if (i == 11) break;
                map.Tiles.Add(CourseTile.At(TileKind.Plaza, x, z, y, next, 2).Sized(16, 16));
                if (i % 2 == 1)
                    map.Tiles.Add(CourseTile.At(TileKind.Checkpoint, x, z, y, next));
                else Place(map, hazards[i / 2], X(5), y, Z(5), next);
                map.Tiles.Add(CourseTile.At(TileKind.Flag, X(-5, -5), Z(-5, -5), y, next, 3));
            }
            map.Tiles[1] = CourseTile.At(TileKind.Finish, x, z, y, 3);

            // 한 바퀴마다 내측 톱니를 타면 두 모퉁이를 생략할 수 있다.
            // 한 번에 1m씩 오르는 대신 체크포인트를 지나치며, 위층일수록 좁아진다.
            for (int lap = 0; lap < 3; lap++)
            {
                for (int tooth = 0; tooth < 10; tooth++)
                {
                    int shift = (tooth + lap) % 4;
                    int d = tooth == 0 || tooth == 9 ? 40 : 37 + (shift < 2 ? shift * 2 : (4-shift)*2);
                    int width = lap == 2 && tooth % 3 == 1 ? 2 : 4;
                    map.Tiles.Add(CourseTile.At(TileKind.Step, 8 + tooth * 5, d, 8 + lap * 32 + tooth,
                        0, tooth % 2 == 0 ? 3 : 1).Sized(width, lap == 0 ? 6 : 4));
                }
            }
        }

        // 두 번 낙하한 뒤 다음 용광로 쪽으로 길이 꺾인다. 공중에서 다음 착지점을 고를 수 있다.
        private static void Foundry(CourseLayout map)
        {
            map.Theme = CourseTheme.Scrap;
            var fire = new[] { DeviceKind.Lava, DeviceKind.Mine, DeviceKind.Crusher, DeviceKind.Saw };
            int[] drop = { 12, 12, 10, 14, 14, 10, 12, 12 };
            int[] course = { 0, 1, 0, 3 };
            int x = 0, y = 96, z = -8;
            for (int bay = 0; bay < 4; bay++)
            {
                int turn = course[bay], dx = turn == 3 ? -1 : turn, dz = turn == 0 ? 1 : 0;
                int X(int offset, int forward) => x + offset * dz + forward * dx;
                int Z(int offset, int forward) => z - offset * dx + forward * dz;
                void Tile(TileKind kind, int offset, int forward, int h, int tint, int w, int depth) =>
                    map.Tiles.Add(CourseTile.At(kind, X(offset, forward), Z(offset, forward), h, turn, tint).Sized(w, depth));

                for (int step = 0; step < 2; ++step)
                {
                    int row = bay * 2 + step, d = 8 + step * 28;
                    int side = (step == 0 ? 1 : -1) * (bay % 2 == 0 ? 1 : -1);
                    int slot = step == 0 ? 0 : -side * 8;
                    int across = (turn + (side > 0 ? 1 : 3)) % 4;
                    Tile(TileKind.Deck, slot, d+4, y, 3, 16, 8);
                    map.Tiles.Add(CourseTile.At(TileKind.Sign, X(slot+side*7, d+4), Z(slot+side*7, d+4), y, across));
                    if (row > 0)
                        Place(map, step == 0 ? DeviceKind.IceFloor : DeviceKind.Conveyor,
                            X(slot-side*3, d+4), y, Z(slot-side*3, d+4), across);
                    // 안쪽은 낮은 디딤돌, 반대쪽은 좁은 외팔보에서 중간 착지를 생략하는 길이다.
                    int ledge = slot + side * 6;
                    Tile(TileKind.Step, ledge, d+13, y - drop[row]/2, 1, row == 2 || row == 6 ? 4 : 6, 6);
                    Tile(TileKind.Truss, slot-side*5, d+12, y, 7, 4, 8);
                    y -= drop[row];
                    Tile(TileKind.Plaza, slot+side*4, d+20, y, bay == 2 ? 6 : 4, 16, 16);
                    Place(map, fire[row % 4], X(slot, d+17), y, Z(slot, d+17), turn);
                    if (step == 0)
                        Place(map, bay % 2 == 0 ? DeviceKind.Fan : DeviceKind.Cannon,
                            X(slot+side*4, d+22), y, Z(slot+side*4, d+22), (across + 2) % 4);
                    // 서로 다른 폭과 높이의 용광로 가장자리. 추락 중 옆으로 틀어 아래 발판을 밟을 수 있다.
                    int arm = slot - side * 10;
                    Tile(TileKind.Deck, arm, d+21, y, 5, 12, 8);
                    if (bay == 1 || bay == 3)
                        Tile(TileKind.Step, slot-side*13, d+12, y+3, 3, 6, 6);
                }
                x += dx * 72;
                z += dz * 72;
                if (bay < 3)
                {
                    map.Tiles.Add(CourseTile.At(TileKind.Plaza, x, z, y, course[bay+1], 7).Sized(16, 16));
                    map.Tiles.Add(CourseTile.At(TileKind.Checkpoint, x, z, y, course[bay+1]));
                    map.Tiles.Add(CourseTile.At(TileKind.Flag, X(6, 6), Z(6, 6), y, turn));
                }
            }
            map.Tiles[1] = CourseTile.At(TileKind.Finish, x, z, 0, 3);
        }

        // 44m 폭의 합류장에서 다섯 레인을 선택한다. 양팔의 다리 위치가 바뀌며 포털은 반대편으로 통한다.
        private static void Crossfire(CourseLayout map)
        {
            map.Theme = CourseTheme.Candy;
            void Floor(int x, int z, int width, int length, int tint) =>
                map.Tiles.Add(CourseTile.At(TileKind.Deck, x, z, tint: tint).Sized(width, length));
            var center = new[] { DeviceKind.RotatingHammer, DeviceKind.Pendulum, DeviceKind.Saw,
                DeviceKind.MovingWall, DeviceKind.BlackHole };
            for (int heat = 0; heat <= center.Length; ++heat)
            {
                int z = heat * 40, side = heat % 2 == 0 ? 1 : -1;
                Floor(0, z + 6, 16, 12, 7);
                Floor(-15, z + 6, 14, 12, 5);
                Floor(15, z + 6, 14, 12, 2);
                if (heat == center.Length) break;
                if (heat > 0) map.Tiles.Add(CourseTile.At(TileKind.Checkpoint, 0, z + 6));
                Floor(0, z + 17, 4, 10, 3);
                Floor(0, z + 33, 4, 14, 3);
                Place(map, center[heat], 0, 0, z + 32, heat == 3 ? 1 : 0);
                Place(map, heat % 2 == 0 ? DeviceKind.BlinkPlatform : DeviceKind.FakeFloor, 0, 0, z + 24);

                for (int track = -1; track <= 1; track += 2)
                {
                    int towardCenter = track > 0 ? 3 : 1;
                    int color = track == side ? 1 : 6;
                    int first = track == side ? 17 : 34;
                    // 바깥길 포털 입구를 보고 나서도 안쪽으로 갈아탈 수 있다.
                    Floor(track * 4, z + first, 4, 4, 7);
                    Floor(track * 14, z + 51 - first, 4, 4, 7);
                    Floor(track * 9, z + 19, 6, 14, color);
                    Floor(track * 9, z + 33, 6, 14, color);
                    bool raised = heat % 2 == 0 && track == side;
                    if (raised)
                    {
                        // 고가 가속로 끝에 평지를 남겨 횡단 다리로 곧장 갈아탈 수 있다.
                        map.Tiles.Add(CourseTile.At(TileKind.Ramp, track * 19, z + 15, tint: 5).Sized(6, 6));
                        map.Tiles.Add(CourseTile.At(TileKind.Truss, track * 19, z + 22, 2, 0, 3).Sized(6, 8));
                        map.Tiles.Add(CourseTile.At(TileKind.Stairs, track * 19, z + 29, 0, 2, 5).Sized(6, 6));
                        Floor(track * 19, z + 36, 6, 8, 5);
                    }
                    else
                    {
                        Floor(track * 19, z + 19, 6, 14, 5);
                        Floor(track * 19, z + 33, 6, 14, 5);
                    }
                    Place(map, track == side ? DeviceKind.Cannon : DeviceKind.Laser, track * 9, 0,
                        z + (track == side ? 18 : 32), towardCenter);
                    Place(map, heat % 2 == 0 ? DeviceKind.Banana : DeviceKind.StickyFloor, track * 9, 0,
                        z + (track == side ? 33 : 18));
                    Place(map, track == side ? DeviceKind.SpeedPad : DeviceKind.Conveyor, track * 19, raised ? 2 : 0, z + 23);
                }
                if (heat == 1 || heat == 3)
                    Place(map, DeviceKind.TeleportPortal, side * 19, 0, z + 15, 0,
                        new Vector3(-side * 19, 0, z + 37));
                else Place(map, DeviceKind.Turntable, -side * 19, 0, z + 33);
            }
            // 사탕 리본은 바깥쪽에서 올라가 아래 레인 위를 가로지른다. 끝에서 원하는 길로 뛰어내린다.
            for (int ribbon = 0; ribbon < 2; ++ribbon)
            {
                int z = ribbon == 0 ? 0 : 120, sign = ribbon == 0 ? 1 : -1;
                Floor(sign*26, z+6, 8, 12, 1);
                for (int n = 0; n < 4; n++)
                    map.Tiles.Add(CourseTile.At(n == 1 ? TileKind.Stairs : TileKind.Ramp,
                        sign*26, z+15+n*6, n*2, 0, n%2 == 0 ? 1 : 6).Sized(8, 6));
                map.Tiles.Add(CourseTile.At(TileKind.RoundIsland, sign*26, z+40, 8, 0, 1));
                for (int n = 0; n < 3; ++n)
                    map.Tiles.Add(CourseTile.At(TileKind.Bridge, sign*(15-14*n), z+40, 8,
                        sign > 0 ? 3 : 1, n == 1 ? 7 : 6).Sized(n == 1 ? 4 : 6, 14));
                Place(map, DeviceKind.SpeedPad, sign*16, 8, z+40, sign > 0 ? 3 : 1);
                map.Tiles.Add(CourseTile.At(TileKind.Step, -sign*19, z+47, 7, 0, 3).Sized(6, 6));
                map.Tiles.Add(CourseTile.At(TileKind.Step, -sign*13, z+54, 6, 0, 1).Sized(6, 6));
            }
            map.Tiles[1] = CourseTile.At(TileKind.Finish, 0, 220);
        }
    }
}
