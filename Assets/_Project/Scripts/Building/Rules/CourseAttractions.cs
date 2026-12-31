using System.Numerics;

namespace WhoPutThatThere
{
    // 공식 코스를 처음 만들 때만 추가한다. 저장본을 열 때는 사용자가 수정한 발판·장치 그대로 쓴다.
    // 기존 경로와 체크포인트를 유지해, 지름길에서 떨어지면 마지막으로 밟은 체크포인트로 돌아간다.
    internal static partial class CourseAttractions
    {
        // 모든 인수는 지도에서 읽는 X, Z, 높이 순서다. 크기는 회전 후의 실제 가로·세로다.
        private static void Floor(CourseLayout m, int x, int z, int y, int width, int depth,
            int tint, TileKind kind = TileKind.Deck, int turn = 0)
        {
            var tile = CourseTile.At(kind, x, z, y, turn, tint);
            m.Tiles.Add(turn % 2 == 0 ? tile.Sized(width, depth) : tile.Sized(depth, width));
        }

        private static void Sign(CourseLayout m, int x, int z, int y, int turn) =>
            m.Tiles.Add(CourseTile.At(TileKind.Sign, x, z, y, turn));

        private static void Put(CourseLayout m, DeviceKind kind, int x, int z, int y, int turn = 0,
            Vector3 exit = default) => m.Devices.Add(new PlacedDevice
            {
                Kind = kind, Position = new Vector3(x, y, z), Owner = -1, Rotation = turn, Exit = exit
            });

        // 사탕 조립소 — 첫 리본 옆의 가속 램프. 두 번째 경사 직후 뜀 구간, 착지 후에는 좌회전.
        internal static void SugarRamp(CourseLayout m)
        {
            Floor(m, 10, 10, 0, 10, 10, 5, turn: 1);
            Sign(m, 8, 6, 0, 1);
            Put(m, DeviceKind.SpeedPad, 13, 10, 0, 1);
            for (int i = 0; i < 4; i++)
                Floor(m, 18 + 6 * i + (i >= 2 ? 3 : 0), 10, 2 * i, 6, i < 2 ? 8 : 4,
                    i % 2 == 0 ? 2 : 6, TileKind.Ramp, 1);
            Floor(m, 46, 10, 8, 8, 8, 5);
            Floor(m, 41, 17, 8, 16, 6, 2, turn: 3);
            Put(m, DeviceKind.Turntable, 46, 10, 8);
            Put(m, DeviceKind.Banana, 41, 17, 8);
            m.Tiles.Add(CourseTile.At(TileKind.Pinwheel, 49, 7, 8));

            // 빙판 뒤에서 리본 안쪽의 설탕 조각을 뛰어오르면 두 굽이를 가로지른다.
            for (int i = 0; i < 6; i++)
                Floor(m, 9 + 4 * i, 42 + 3 * i, 1 + i, 4, 4, i % 2 == 0 ? 1 : 5, TileKind.Step);
            Floor(m, 29, 61, 7, 4, 4, 1, TileKind.Step);
            m.Tiles.Add(CourseTile.At(TileKind.Taffy, 21, 51, 4, 1));
            m.Tiles.Add(CourseTile.At(TileKind.Taffy, 0, 28, 0, 2));
            m.Tiles.Add(CourseTile.At(TileKind.Taffy, -36, 93, 16, 2));
        }

        // 태엽 시계탑 — 2m 철골 외곽으로 우회하는 왕복추 회랑. 진자 사이의 망치가 대기 지점을 막는다.
        internal static void Escapement(CourseLayout m)
        {
            foreach (int x in new[] { 0, 30 })
            {
                Floor(m, x, 39, 30, 10, 14, 3, turn: x == 0 ? 1 : 2);
                m.Tiles.Add(CourseTile.At(TileKind.Pinwheel, x, 45, 30));
                Put(m, DeviceKind.Conveyor, x, 36, 30, x == 0 ? 0 : 2);
            }
            for (int i = 0; i < 2; i++)
            {
                Floor(m, 10 + 10 * i, 41, 30, 10, 8, 7, TileKind.Truss, turn: 1);
                Put(m, DeviceKind.Pendulum, 8 + 14 * i, 41, 30, i * 2);
            }
            Put(m, DeviceKind.RotatingHammer, 14, 41, 30);
            Sign(m, -4, 34, 30, 0);

            m.Tiles.Add(CourseTile.At(TileKind.ClockLock, -4, 25, 6, 1));
            m.Tiles.Add(CourseTile.At(TileKind.ClockLock, 29, 30, 30, 2));
        }

        // 비눗방울 만 — 연속 공기 분사로 섬 사이를 건넌다. 높이차는 점프대 상승 한도보다 낮다.
        internal static void BubbleJets(CourseLayout m)
        {
            Floor(m, 14, 10, 8, 8, 8, 1, TileKind.Step);
            Floor(m, 14, 74, 8, 8, 8, 1, TileKind.Step, turn: 3);
            for (int i = 0; i < 5; i++)
            {
                int z = 20 + i * 11, y = i == 0 || i == 4 ? 9 : 10;
                Floor(m, 14, z, y, 8, 8, i % 2 == 0 ? 6 : 1, TileKind.RoundIsland);
                Put(m, DeviceKind.JumpPad, 14, z + 2, y);
                m.Tiles.Add(CourseTile.At(TileKind.Balloon, 16, z - 1, y));
            }
            Put(m, DeviceKind.JumpPad, 14, 13, 8);
            Put(m, DeviceKind.Fan, 16, 74, 8, 3);
            Sign(m, 8, 7, 8, 1);

            // 첫 섬 양옆에 회피 폭을 두고, 복귀 포털과 점프대의 발판은 비운다.
            m.Tiles.Add(CourseTile.At(TileKind.Bubble, 0, 11, 8));
            m.Tiles.Add(CourseTile.At(TileKind.Bubble, -12, 42, 8, 1));
            m.Tiles.Add(CourseTile.At(TileKind.Bubble, 6, 92, 8, 3));
        }

        // 한밤의 작업장 — 양쪽의 발사구와 등을 떠미는 벽. 빔을 보고 한 칸씩 돌파한다.
        internal static void LaserTunnel(CourseLayout m)
        {
            // S자 도로의 첫 굽이에서 오른쪽 덕트를 밟으면 벽 뒤로 진입한다.
            Floor(m, 10, 6, 0, 8, 8, 6, TileKind.RoundIsland);
            Floor(m, 16, 15, 0, 8, 8, 2, TileKind.RoundIsland);
            m.Tiles.Add(CourseTile.At(TileKind.Neon, 16, 15, 0, 3));
            Floor(m, 14, 24, 0, 16, 8, 5, turn: 1);
            Floor(m, 20, 34, 0, 10, 12, 6);
            Floor(m, 20, 46, 0, 10, 12, 5);
            Put(m, DeviceKind.MovingWall, 10, 24, 0, 1);
            for (int i = 0; i < 4; ++i)
            {
                int z = 31 + i * 6;
                Put(m, DeviceKind.Laser, i % 2 == 0 ? 17 : 23, z, 0, i % 2 == 0 ? 1 : 3);
            }
            foreach (int x in new[] { 15, 25 })
                foreach (int z in new[] { 34, 46 })
                    m.Tiles.Add(CourseTile.At(TileKind.Wall, x, z, 0, 0, 6).Sized(0, 10));
            Sign(m, 8, 21, 0, 1);

            m.Tiles.Add(CourseTile.At(TileKind.Neon, -21, 32, 0));
            m.Tiles.Add(CourseTile.At(TileKind.Neon, 20, 46, 0, 2));
        }

        // 구름 특급 — 고가 급행선. 가속 타이밍으로 세 화차 사이를 넘고 낮은 승강장에 합류한다.
        internal static void FreightLine(CourseLayout m)
        {
            for (int i = 0; i < 3; ++i)
            {
                Floor(m, 21 + 6 * i, 50, i * 2, 6, 6, 3, TileKind.Stairs, 1);
                Floor(m, 40, 65 + 19 * i, 6, 8, 16, 1 + 2 * i, TileKind.Truss);
                Put(m, DeviceKind.SpeedPad, 40, 68 + 19 * i, 6);
                Put(m, DeviceKind.Punch, 37, 61 + 19 * i, 6, 1);
            }
            Floor(m, 40, 50, 6, 8, 14, 7);
            Floor(m, 40, 120, 6, 8, 12, 7, turn: 3);
            Floor(m, 32, 122, 4, 8, 6, 3, TileKind.Step, turn: 3);
            Floor(m, 24, 126, 2, 6, 6, 1, TileKind.Step);
            // 난간이 끝난 뒤 열린 구간에서 본선 중앙으로 내려온다.
            Floor(m, 22, 135, 0, 6, 8, 7);
            Floor(m, 20, 141, 0, 4, 4, 3, turn: 3);
            Sign(m, 40, 46, 6, 0);
            Sign(m, 17, 46, 0, 1);

            m.Tiles.Add(CourseTile.At(TileKind.Jet, -1, 20, 0, 2));
            m.Tiles.Add(CourseTile.At(TileKind.Jet, 41, 91, 6, 2));
        }

        // 고철 산맥 — 자력에 끌리기 전에 크기가 줄어드는 고철 더미로 낙하한다.
        internal static void MagnetYard(CourseLayout m)
        {
            Floor(m, 13, 38, 26, 14, 8, 3, turn: 1);
            Floor(m, 28, 39, 21, 12, 12, 7, TileKind.Truss);
            Floor(m, 33, 53, 16, 10, 10, 3, TileKind.Truss);
            Floor(m, 29, 65, 11, 8, 8, 7, TileKind.Truss);
            Floor(m, 34, 76, 6, 8, 8, 3, TileKind.Truss);
            Put(m, DeviceKind.Conveyor, 16, 38, 26, 1);
            Put(m, DeviceKind.BlackHole, 25, 39, 21);
            Put(m, DeviceKind.Cannon, 36, 54, 16, 3);
            Put(m, DeviceKind.BlackHole, 27, 64, 11);
            Put(m, DeviceKind.Saw, 36, 76, 6);
            Sign(m, 8, 35, 26, 1);

            // 산맥 안쪽의 폐드럼은 체크포인트를 건너뛰는 편도 낙하로다.
            for (int i = 0; i < 4; ++i)
                Floor(m, -42 + i * 6, 48 + i * 10, 17 - i * 3, 8, 8, 7 - i, TileKind.RoundIsland);
            m.Tiles.Add(CourseTile.At(TileKind.Magnet, -36, 59, 14, 2));
            m.Tiles.Add(CourseTile.At(TileKind.Magnet, -38, 38, 20, 1));
            m.Tiles.Add(CourseTile.At(TileKind.Magnet, 0, 54, 21, 2));
        }

        // 천공 도약탑 — 두 번째 바퀴 한정. 끊어지는 가느다란 외팔보 끝에 다음 층으로 가는 승강구가 있다.
        internal static void Skyhook(CourseLayout m)
        {
            Floor(m, -13, 52, 40, 10, 6, 7, TileKind.Truss, turn: 3);
            Floor(m, -27, 52, 40, 10, 4, 3, TileKind.Bridge, turn: 3);
            Floor(m, -40, 52, 40, 8, 8, 5);
            Put(m, DeviceKind.FakeFloor, -20, 52, 40);
            Put(m, DeviceKind.BlinkPlatform, -34, 52, 40);
            Put(m, DeviceKind.Pendulum, -27, 52, 40);
            Floor(m, 76, -8, 56, 16, 10, 5, turn: 3);
            Put(m, DeviceKind.TeleportPortal, -40, 52, 40, 3, new Vector3(76, 56, -8));
            m.Tiles.Add(CourseTile.At(TileKind.Balloon, -43, 55, 40));
            m.Tiles.Add(CourseTile.At(TileKind.Balloon, 83, -5, 56));
            Sign(m, -10, 50, 40, 3);

            m.Tiles.Add(CourseTile.At(TileKind.Downdraft, 3, 39, 8));
            m.Tiles.Add(CourseTile.At(TileKind.Downdraft, -14, 52, 40, 3));
        }

        // 용광로 급강하 — 광장 아래 60m를 가로지르는 용재 수로. 방향을 틀어 가며 다음 도가니를 잡는다.
        internal static void SlagChute(CourseLayout m)
        {
            for (int i = 0; i < 5; i++)
            {
                int x = i * 7, z = 79 + 10 * i, y = 62 - 10 * i;
                Floor(m, x, z, y, 8, 8, i % 2 == 0 ? 3 : 7, TileKind.RoundIsland);
                Put(m, i % 2 == 0 ? DeviceKind.Lava : DeviceKind.Crusher, x, z, y);
            }
            Sign(m, -5, 70, 72, 0);

            m.Tiles.Add(CourseTile.At(TileKind.Geyser, 10, 22, 84, 3));
            m.Tiles.Add(CourseTile.At(TileKind.Geyser, 82, 89, 34, 1));
        }

        // 사탕 교차전 — 두 공중 리본 사이를 횡단하는 사선 발사대. 측면 포격과 점프가 번갈아 온다.
        internal static void CandyCannon(CourseLayout m)
        {
            Floor(m, -26, 40, 8, 12, 8, 2);
            for (int i = 0; i < 5; ++i)
            {
                int x = -30 - (i % 2) * 5, z = 53 + i * 15;
                Floor(m, x, z, 8, 8, 12, i % 2 == 0 ? 2 : 5, TileKind.Bridge);
                Put(m, DeviceKind.Cannon, x - 3, z - 2, 8, 1);
                Put(m, DeviceKind.JumpPad, x, z + 5, 8);
            }
            Floor(m, -34, 128, 8, 8, 12, 7);
            Floor(m, -34, 144, 8, 8, 14, 2, TileKind.Bridge);
            Floor(m, -34, 160, 8, 8, 12, 5, turn: 1);
            Put(m, DeviceKind.SpeedPad, -34, 131, 8);
            Put(m, DeviceKind.Turntable, -34, 144, 8);
            m.Tiles.Add(CourseTile.At(TileKind.Pinwheel, -37, 131, 8));
            Sign(m, -29, 38, 8, 0);

            m.Tiles.Add(CourseTile.At(TileKind.Popcorn, 0, 14, 0, 1));
            m.Tiles.Add(CourseTile.At(TileKind.Popcorn, 9, 108, 0, 3));
        }

        // 태엽 대회전 — 중앙의 도미노 다리. 2초씩 늦게 무너져 회전교 두 개를 건너뛸 수 있다.
        internal static void Domino(CourseLayout m)
        {
            for (int i = 0; i < 5; ++i)
                m.Tiles.Add(CourseTile.At(TileKind.Tower, 24, 39 + 12 * i, 0, (4 - i) % 4, 3));
            Floor(m, 25, 96, 0, 10, 8, 3, turn: 1);
            Floor(m, 36, 96, 0, 12, 6, 7, TileKind.Truss, turn: 1);
            Put(m, DeviceKind.SpeedPad, 27, 96, 0, 1);
            Sign(m, 27, 31, 0, 0);

            // 움직이는 구간의 고정 환승 광장 위에 둔다.
            m.Tiles.Add(CourseTile.At(TileKind.Vortex, 24, 29, 0));
            m.Tiles.Add(CourseTile.At(TileKind.Vortex, 51, 52, 0, 2));

            // 첫 광장 왼쪽의 좁은 진입로에서 태엽을 감아 올라간다. 열차는
            // 옥상 다섯 곳이 무너지는 동안에도 6m 위에서 다음 착륙장까지 왕복한다.
            Floor(m, 17, 38, 0, 2, 12, 3, TileKind.Bridge);
            m.Tiles.Add(CourseTile.At(TileKind.Spiral, 8, 48, 0, 3, 3));
            Floor(m, -4, 44, 6, 8, 10, 7);
            Sign(m, -7, 42, 6, 0);
            m.Tiles.Add(CourseTile.At(TileKind.Train, -4, 72, 6));
            Floor(m, -2, 99, 6, 12, 8, 7, TileKind.Truss, 1);
            Sign(m, -6, 101, 6, 1);
            // 낮은 쪽에서 서쪽으로 향하도록 만들어 동쪽으로 달리는 주자가 내려간다.
            Floor(m, 7, 99, 4, 6, 6, 3, TileKind.Stairs, 3);
            Floor(m, 13, 99, 2, 6, 6, 7, TileKind.Ramp, 3);
            Floor(m, 18, 97, 0, 4, 6, 3, turn: 1);
        }

        // 하늘 환승역 — 횡단 열차를 놓친 플레이어가 회전교를 타고 상행 열차 옆문으로 환승한다.
        internal static void Turnstile(CourseLayout m)
        {
            Floor(m, 0, 78, 0, 10, 16, 7);
            Floor(m, 0, 90, 0, 10, 8, 3, turn: 1);
            Floor(m, 10, 90, 0, 10, 6, 3, TileKind.Truss, turn: 1);
            m.Tiles.Add(CourseTile.At(TileKind.Rotor, 31, 90, 0, 2));
            Floor(m, 50, 90, 0, 6, 8, 3, turn: 1);
            Put(m, DeviceKind.Conveyor, 0, 76, 0);
            Sign(m, 3, 87, 0, 1);
            Sign(m, 4, 72, 0, 0);

            m.Tiles.Add(CourseTile.At(TileKind.Switch, 0, 67, 0, 1));
            m.Tiles.Add(CourseTile.At(TileKind.Switch, 66, 120, 0, 3));

            // 급행 환승로. 30m 회전교 두 대가 서로 반대로 돌아 만나는 순간
            // 두 끝은 같은 방향으로 움직인다. 4초와 12초에 폭 2m의 틈을 건넌다.
            m.Tiles.Add(CourseTile.At(TileKind.Spiral, 16, -1, 0, 1, 1));
            Floor(m, 28, 4, 6, 8, 8, 3);
            Sign(m, 31, 1, 6, 0);
            m.Tiles.Add(CourseTile.At(TileKind.Rotor, 28, 24, 6, 2));
            m.Tiles.Add(CourseTile.At(TileKind.Rotor, 60, 24, 6, 0));
            // 전환기를 건드리지 않고 두 번째 역으로 합류하는 계단식 하차장.
            Floor(m, 60, 43, 4, 8, 6, 1, TileKind.Step);
            Floor(m, 60, 49, 2, 6, 6, 3, TileKind.Step);
            Floor(m, 60, 53, 0, 8, 2, 7);
        }

        // 와르르 빌딩숲 — 타워 붕괴를 기다리지 않고 계단식 옥상을 타는 고가 횡단로.
        internal static void Rooftops(CourseLayout m)
        {
            // 철거 추를 지나 옆 골목을 돌면 2층 옥상의 평평한 출구로 이어진다.
            m.Tiles.Add(CourseTile.At(TileKind.Spiral, 16, 49, 0, 1, 3));
            Floor(m, 25, 54, 6, 2, 6, 7);
            for (int i = 3; i < 6; ++i)
                Floor(m, 11 + i * 6, 54, i * 2, 6, 6, i % 2 == 0 ? 3 : 7, TileKind.Stairs, 1);
            Floor(m, 50, 54, 12, 12, 12, 3);
            Put(m, DeviceKind.JumpPad, 50, 59, 12);
            for (int i = 0; i < 3; i++)
            {
                int x = 50 + i % 2 * 6, z = 68 + i * 13, y = 9 - 3 * i;
                Floor(m, x, z, y, 10, 10, 7 - i * 2, TileKind.Truss);
                Put(m, DeviceKind.MovingWall, x - 2, z, y, 1);
            }
            Sign(m, 7, 57, 0, 1);

            m.Tiles.Add(CourseTile.At(TileKind.Wreck, -3, 50, 0, 1));
            m.Tiles.Add(CourseTile.At(TileKind.Wreck, 3, 112, 0, 3));

            // 본선 빌딩 12채의 타이밍은 유지한다. 첫 붕괴를 피하려면 왼쪽으로
            // 올라가 6m 높이에서 수평 왕복 발판과 점멸 발판의 서로 다른 주기를 읽는다.
            for (int i = 0; i < 3; ++i)
                Floor(m, -9 - i * 6, 4, i * 2, 6, 6, i % 2 == 0 ? 2 : 6, TileKind.Stairs, 3);
            Floor(m, -28, 4, 6, 8, 8, 6);
            Sign(m, -25, 1, 6, 0);
            Put(m, DeviceKind.MovingPlatform, -28, 11, 6);
            Floor(m, -28, 21, 6, 8, 8, 2, TileKind.Truss);
            m.Tiles.Add(CourseTile.At(TileKind.Curve, -28, 33, 6, 0, 6));
            Put(m, DeviceKind.BlinkPlatform, -28, 44, 6);
            Floor(m, -28, 54, 6, 8, 14, 6, TileKind.Truss, 1);
            Sign(m, -31, 50, 6, 1);
            m.Tiles.Add(CourseTile.At(TileKind.Curve, -16, 54, 4, 1, 2));
        }
    }
}
