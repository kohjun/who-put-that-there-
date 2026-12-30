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
                case 0: Spire(map); break;
                case 1: Foundry(map); break;
                case 2: Crossfire(map); break;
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
                for (int j = 0; j < 4; ++j)
                {
                    int d = 11 + j * 6;
                    var kind = (j + i) % 3 == 0 ? TileKind.Stairs : TileKind.Ramp;
                    int width = j == 2 && i >= 4 ? 4 : 8;
                    map.Tiles.Add(CourseTile.At(kind, X(d), Z(d), y, turn, j == 3 ? 3 : 7).Sized(width, 6));
                    y += 2;
                }
                map.Tiles.Add(CourseTile.At(TileKind.Deck, X(36), Z(36), y, turn, 3).Sized(10, 8));
                map.Tiles.Add(CourseTile.At(TileKind.Truss, X(48), Z(48), y, turn, 1).Sized(10, 8));
                Place(map, DeviceKind.JumpPad, X(38, side * 3), y, Z(38, side * 3), turn);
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
        }

        // 직하강하면 위험한 중앙에 착지한다. 안쪽 반층을 경유하면 다음 길로 일찍 선회할 수 있다.
        private static void Foundry(CourseLayout map)
        {
            map.Theme = CourseTheme.Scrap;
            var fire = new[] { DeviceKind.Lava, DeviceKind.Mine, DeviceKind.Crusher, DeviceKind.Saw };
            int x = 0, y = 96;
            for (int i = 0; i < 8; ++i)
            {
                int z = i * 28;
                int side = i % 4 == 0 || i % 4 == 3 ? 1 : -1;
                int inward = side == 1 ? 1 : 3;
                map.Tiles.Add(CourseTile.At(TileKind.Deck, x, z + 4, y, 0, 3).Sized(16, 8));
                map.Tiles.Add(CourseTile.At(TileKind.Sign, x + side * 7, z + 4, y, inward));
                if (i > 0) Place(map, i % 2 == 0 ? DeviceKind.IceFloor : DeviceKind.Conveyor,
                    x - side * 3, y, z + 4, inward);
                map.Tiles.Add(CourseTile.At(TileKind.Step, x + side * 6, z + 13, y - 6, 0, 1).Sized(6, 6));
                y -= 12;
                map.Tiles.Add(CourseTile.At(TileKind.Plaza, x + side * 4, z + 20, y, 0, 4).Sized(16, 16));
                Place(map, fire[i % 4], x, y, z + 17);
                if (i % 2 == 0)
                    Place(map, i % 4 == 0 ? DeviceKind.Fan : DeviceKind.Cannon, x + side * 4, y,
                        z + 22, (inward + 2) % 4);
                x += side * 8;
                if (i % 2 == 1 && i < 7) map.Tiles.Add(CourseTile.At(TileKind.Checkpoint, x, z + 25, y));
            }
            map.Tiles[1] = CourseTile.At(TileKind.Finish, x, 232);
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
            map.Tiles[1] = CourseTile.At(TileKind.Finish, 0, 220);
        }
    }
}
