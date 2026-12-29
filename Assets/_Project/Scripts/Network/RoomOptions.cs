using System;
using System.IO;

namespace WhoPutThatThere
{
    // 방장이 사본을 수정하고 한 번에 적용한다. 대전 도중에는 설정을 바꿀 수 없다.
    [Serializable]
    public struct MatchOptions
    {
        public const int MinRaceSeconds = 60, MaxRaceSeconds = 1800;
        public const int MinBuildSeconds = 15, MaxBuildSeconds = 180;
        public const int MinCredits = 2, MaxCredits = 10;
        public const int FinishStep = 30, MaxFinishSeconds = 180;
        public const int MaxRecoverySeconds = 5, MaxComboSeconds = 5;

        public int Rounds, RaceSeconds, BuildSeconds, Credits;
        public bool UseCredits, FinalBoost, Elimination, ShortFinish, Combos;
        // 추격 시간 0은 코스에 맞춰 자동 결정한다. 시간 단축을 쓰지 않는 방은 ShortFinish를 끈다.
        public int FinishSeconds, RecoverySeconds, ComboSeconds;

        public static MatchOptions Default => new MatchOptions
        {
            Rounds = 3, RaceSeconds = RoomSession.RaceDuration, BuildSeconds = RoomSession.BuildDuration,
            Credits = 8, UseCredits = true, FinalBoost = true, Combos = true, ShortFinish = true,
            RecoverySeconds = RoomSession.RecoveryTicks / RoomSession.TickRate, ComboSeconds = 3
        };

        // 2인 첫 라운드에는 상대 한 명과 2코인 장치 3개로 얻을 수 있는 기본 타격 점수가 15점이다.
        // 이후 누적 장치도 일반 대전과 똑같이 점수를 주므로 먼저 완주해도 역전될 수 있다.
        public static MatchOptions FinishPriority
        {
            get
            {
                var options = Default;
                options.Credits = 6;
                options.Combos = false;
                return options;
            }
        }

        public static MatchOptions Classic => new MatchOptions
        {
            Rounds = 5, RaceSeconds = 90, BuildSeconds = RoomSession.BuildDuration,
            Credits = 8, UseCredits = false, FinalBoost = false, Elimination = true,
            RecoverySeconds = RoomSession.RecoveryTicks / RoomSession.TickRate, ComboSeconds = 3
        };

        public bool Valid => Rounds >= 1 && Rounds <= RoomSession.MaxRounds &&
            RaceSeconds >= MinRaceSeconds && RaceSeconds <= MaxRaceSeconds &&
            BuildSeconds >= MinBuildSeconds && BuildSeconds <= MaxBuildSeconds &&
            Credits >= MinCredits && Credits <= MaxCredits &&
            FinishSeconds >= 0 && FinishSeconds <= MaxFinishSeconds && FinishSeconds % FinishStep == 0 &&
            RecoverySeconds >= 0 && RecoverySeconds <= MaxRecoverySeconds &&
            ComboSeconds >= 1 && ComboSeconds <= MaxComboSeconds;

        // 나선탑은 높이 8m마다 수평으로 32m를 진행한다. 대각선 직선로와 수직 코스를 모두 고려하되
        // 장식이나 중복 바닥의 개수에 의존하지 않는다. 5m/s는 기본 걷기에서 회전 여유를 뺀 추정치다.
        public int FinishLimit(CourseLayout map)
        {
            if (!ShortFinish) return 0;
            if (FinishSeconds > 0) return Math.Min(RaceSeconds, FinishSeconds);
            int seconds = RoomSession.FinishWindow;
            if (map?.IsCustom == true)
            {
                CourseTile start = default, end = default;
                foreach (var tile in map.Tiles)
                {
                    if (tile.Kind == TileKind.Start) start = tile;
                    if (tile.Kind == TileKind.Finish) end = tile;
                }
                int dx = end.X - start.X, dz = end.Z - start.Z;
                double distance = Math.Max(Math.Sqrt(dx * dx + dz * dz), 4 * Math.Abs(end.Height - start.Height));
                int steps = (int)Math.Ceiling(distance / (5 * FinishStep));
                seconds = Math.Clamp(steps * FinishStep, seconds, MaxFinishSeconds);
            }
            return Math.Min(RaceSeconds, seconds);
        }
    }

    public sealed partial class RoomSession
    {
        public const int BoostSeconds = 60;
        public MatchOptions Options { get; private set; } = MatchOptions.Default;
        public bool EliminationRace => IsMatch && Options.Elimination;
        public bool CreditBuild => IsMatch && Options.UseCredits;
        // 호스트도 스냅샷과 같은 정밀도로 60초 경계를 판정한다. 누적 오차로 한 틱 늦어지는 것을 막는다.
        public bool BoostActive => IsMatch && State == RoomState.Racing && Options.FinalBoost &&
            Remaining > 0 && (float)Remaining <= BoostSeconds;

        // 포털은 입구와 출구를 한 쌍으로 승인할 때 한 번만 차감한다.
        public static int DeviceCost(DeviceKind kind) => kind switch
        {
            DeviceKind.Banana or DeviceKind.StickyFloor or DeviceKind.BlinkPlatform => MatchOptions.MinCredits,
            DeviceKind.SpeedPad or DeviceKind.ElectricFloor or DeviceKind.Bumper => 3,
            DeviceKind.Punch or DeviceKind.Crusher or DeviceKind.Saw or DeviceKind.MovingWall => 4,
            DeviceKind.Lava or DeviceKind.Laser or DeviceKind.BlackHole => 5,
            DeviceKind.IceFloor or DeviceKind.FakeFloor or DeviceKind.Conveyor => MatchOptions.MinCredits,
            DeviceKind.MovingPlatform or DeviceKind.JumpPad or DeviceKind.Fan or DeviceKind.Turntable => 3,
            DeviceKind.RotatingHammer or DeviceKind.Mine or DeviceKind.Pendulum => 4,
            DeviceKind.TeleportPortal or DeviceKind.Cannon => 5,
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };

        public bool SetOptions(MatchOptions next)
        {
            if (!IsHost || State != RoomState.Lobby || !next.Valid) return false;
            if (Options.Equals(next)) return true;
            Options = next;
            InvalidateReady();
            SendRoster();
            return true;
        }

        // 이전 맵이나 규칙을 보고 보낸 준비 요청은 새 대기실에서 적용하지 않는다.
        private void InvalidateReady()
        {
            RaceId++;
            for (int i = 1; i < Capacity; ++i)
                if (Players[i] != null) Players[i].Ready = false;
        }

        private void WriteOptions()
        {
            writer.Write((byte)Options.Rounds);
            writer.Write((ushort)Options.RaceSeconds);
            writer.Write((byte)Options.BuildSeconds);
            writer.Write((byte)Options.Credits);
            writer.Write((byte)((Options.UseCredits ? 1 : 0) | (Options.FinalBoost ? 2 : 0) | (Options.Elimination ? 4 : 0) |
                (Options.ShortFinish ? 8 : 0) | (Options.Combos ? 16 : 0)));
            writer.Write((byte)Options.FinishSeconds);
            writer.Write((byte)Options.RecoverySeconds);
            writer.Write((byte)Options.ComboSeconds);
        }

        private static MatchOptions ReadOptions(BinaryReader reader)
        {
            var options = new MatchOptions
            {
                Rounds = reader.ReadByte(), RaceSeconds = reader.ReadUInt16(),
                BuildSeconds = reader.ReadByte(), Credits = reader.ReadByte()
            };
            int flags = reader.ReadByte();
            options.FinishSeconds = reader.ReadByte();
            options.RecoverySeconds = reader.ReadByte();
            options.ComboSeconds = reader.ReadByte();
            if (!options.Valid || flags > 31) throw new InvalidDataException();
            options.UseCredits = (flags & 1) != 0;
            options.FinalBoost = (flags & 2) != 0;
            options.Elimination = (flags & 4) != 0;
            options.ShortFinish = (flags & 8) != 0;
            options.Combos = (flags & 16) != 0;
            return options;
        }
    }
}
