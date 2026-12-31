using System;
using System.Numerics;

namespace WhoPutThatThere
{
    // 움직이는 구역 사이의 역과 광장은 항상 정지한다. 이곳에서만 장치를 놓거나 복귀한다.
    public static class KineticCourses
    {
        public const int Count = 3;
        private static readonly string[] Titles = { "태엽 대회전", "하늘 환승역", "와르르 빌딩숲" };
        private static readonly string[] English = { "Windup Junction", "Skyrail Exchange", "Tumble Town" };
        public static string Name(int index) => Titles[index];
        public static string EnglishName(int index) => English[index];

        public static CourseLayout Create(int index)
        {
            if ((uint)index >= Count) throw new ArgumentOutOfRangeException(nameof(index));
            var map = CourseLayout.Empty();
            map.Name = Titles[index];
            map.Tiles[0] = CourseTile.At(TileKind.Start, 0, -8);
            map.Tiles.Add(CourseTile.At(TileKind.Deck, 0, 4, tint: 7).Sized(12, 8));
            map.Tiles.Add(CourseTile.At(TileKind.Sign, -5, 5));
            switch (index)
            {
                case 0: Clock(map); CourseAttractions.Domino(map); CourseAttractions.OuterDial(map); break;
                case 1: Railway(map); CourseAttractions.Turnstile(map); CourseAttractions.BaggageLift(map); break;
                case 2: Downtown(map); CourseAttractions.Rooftops(map); CourseAttractions.FireEscape(map); break;
            }
            return map;
        }

        private static void Station(CourseLayout map, int x, int z, int turn)
        {
            map.Tiles.Add(CourseTile.At(TileKind.Plaza, x, z, 0, turn, 7).Sized(16, 16));
            map.Tiles.Add(CourseTile.At(TileKind.Checkpoint, x, z, 0, turn));
            map.Tiles.Add(CourseTile.At(TileKind.Flag, x - 6, z + 6, 0, turn, 3));
            map.Tiles.Add(CourseTile.At(TileKind.Sign, x + 5, z + 5, 0, turn, 3));
        }

        private static void Put(CourseLayout map, DeviceKind kind, int x, int z, int turn = 0) =>
            map.Devices.Add(new PlacedDevice
            {
                Kind = kind, Position = new Vector3(x, 0, z), Owner = -1, Rotation = turn
            });

        private static void Clock(CourseLayout map)
        {
            map.Theme = CourseTheme.Clockwork;
            // 첫 날개는 우회전, 둘째는 좌회전, 마지막은 맞은편으로 횡단한다.
            map.Tiles.Add(CourseTile.At(TileKind.Rotor, 0, 24, 0, 2));
            Station(map, 24, 24, 1);
            map.Tiles.Add(CourseTile.At(TileKind.Rotor, 48, 24, 0, 1));
            Station(map, 48, 48, 0);
            map.Tiles.Add(CourseTile.At(TileKind.Rotor, 48, 72));
            map.Tiles.Add(CourseTile.At(TileKind.Deck, 48, 96, tint: 3).Sized(12, 16));
            map.Tiles[1] = CourseTile.At(TileKind.Finish, 48, 112);
            // 첫 회전교에 늦었을 때 안쪽 빈틈을 이용하는 작은 디딤돌 길.
            map.Tiles.Add(CourseTile.At(TileKind.Step, 10, 4, 1, 1, 3).Sized(4, 6));
            map.Tiles.Add(CourseTile.At(TileKind.RoundIsland, 19, 4, 2, 0, 1));
            map.Tiles.Add(CourseTile.At(TileKind.Step, 21, 12, 1, 0, 3).Sized(4, 4));
            Put(map, DeviceKind.Turntable, 28, 20);
            Put(map, DeviceKind.ElectricFloor, 43, 45);
            Put(map, DeviceKind.RotatingHammer, 50, 96);
        }

        private static void Railway(CourseLayout map)
        {
            map.Theme = CourseTheme.Express;
            map.Tiles.Add(CourseTile.At(TileKind.Train, 0, 31));
            Station(map, 0, 62, 1);
            map.Tiles.Add(CourseTile.At(TileKind.Train, 31, 62, 0, 1));
            Station(map, 62, 62, 0);
            // 두 편성이 정확히 반대 시점에 도착하므로 마음이 급하면 옆 칸으로 환승할 수 있다.
            map.Tiles.Add(CourseTile.At(TileKind.Train, 57, 93));
            map.Tiles.Add(CourseTile.At(TileKind.Train, 67, 93, 0, 2));
            map.Tiles.Add(CourseTile.At(TileKind.Deck, 62, 132, tint: 2).Sized(12, 16));
            map.Tiles[1] = CourseTile.At(TileKind.Finish, 62, 148);
            map.Tiles.Add(CourseTile.At(TileKind.Plaza, 62, 120, tint: 3).Sized(16, 8));
            Put(map, DeviceKind.StickyFloor, -4, 58);
            Put(map, DeviceKind.Conveyor, 63, 66);
            Put(map, DeviceKind.SpeedPad, 62, 132);
            // 첫 열차를 놓치면 역 뒤의 수하물 부표를 건너갈 수 있다.
            for (int i = 0; i <= 5; ++i)
                map.Tiles.Add(CourseTile.At(TileKind.RoundIsland, -10 - i % 2 * 2, 5 + 11 * i, i % 2, 0, 2 + i % 2));
        }

        private static void Downtown(CourseLayout map)
        {
            map.Theme = CourseTheme.Midnight;
            for (int i = 0; i < 3; i++)
                map.Tiles.Add(CourseTile.At(TileKind.Tower, 0, 15 + 12 * i, 0, (4 - i) % 4));
            Station(map, 0, 54, 0);
            for (int i = 0; i < 3; i++)
            {
                // 쌍둥이 빌딩에서 진행 방향과 역방향의 붕괴 파도를 번갈아 건넌다.
                map.Tiles.Add(CourseTile.At(TileKind.Tower, -6, 69 + 12 * i, 0, (4 - i) % 4));
                map.Tiles.Add(CourseTile.At(TileKind.Tower, 6, 69 + 12 * i, 0, (2 + i) % 4));
            }
            Station(map, 0, 108, 1);
            for (int i = 0; i < 3; i++)
                map.Tiles.Add(CourseTile.At(TileKind.Tower, 15 + 12 * i, 108, 0, (5 - i) % 4));
            map.Tiles[1] = CourseTile.At(TileKind.Finish, 54, 108, 0, 1);
            Put(map, DeviceKind.ElectricFloor, 5, 51);
            Put(map, DeviceKind.SpeedPad, 2, 58);
            Put(map, DeviceKind.Laser, -4, 104, 1);
        }
    }
}
