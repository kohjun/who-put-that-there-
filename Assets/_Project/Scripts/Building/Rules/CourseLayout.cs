using System;
using System.Collections.Generic;

namespace WhoPutThatThere
{
    public enum TileKind : byte { Plaza, Deck, Bridge, Step, Start, Finish }

    // 각 조각의 원점은 상판 중앙이다. 좌표와 높이는 1 m, 회전은 90도 단위로 저장한다.
    public struct CourseTile : IEquatable<CourseTile>
    {
        public TileKind Kind;
        public int X, Z, Height, Rotation;

        public bool IsGate => Kind == TileKind.Start || Kind == TileKind.Finish;
        public int Width => Rotation % 2 == 0 ? Size.x : Size.z;
        public int Depth => Rotation % 2 == 0 ? Size.z : Size.x;
        public string Label => Size.name;

        // 커서가 같은 칸에 머물 때 재검사와 구조체 박싱을 피한다.
        public bool Equals(CourseTile other) => Kind == other.Kind && X == other.X && Z == other.Z &&
            Height == other.Height && Rotation == other.Rotation;
        public override bool Equals(object obj) => obj is CourseTile other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Kind, X, Z, Height, Rotation);

        private (int x, int z, string name) Size => Kind switch
        {
            TileKind.Plaza => (10, 10, "광장"),
            TileKind.Deck => (6, 8, "발판"),
            TileKind.Bridge => (2, 10, "좁은 다리"),
            TileKind.Step => (4, 4, "징검돌"),
            TileKind.Start => (CourseLayout.GateSize, CourseLayout.GateSize, "출발"),
            TileKind.Finish => (CourseLayout.GateSize, CourseLayout.GateSize, "결승"),
            _ => (0, 0, string.Empty)
        };

        // 편집기의 커서만 보정한다. 파일과 네트워크에서 받은 값은 그대로 검증한다.
        public static CourseTile At(TileKind kind, int x, int z, int height = 0, int rotation = 0)
        {
            var tile = new CourseTile { Kind = kind, X = x, Z = z, Height = height, Rotation = rotation };
            if (tile.IsGate)
            {
                tile.X = Math.Max(CourseLayout.MinGateX, Math.Min(CourseLayout.MaxGateX, x));
                tile.Z = kind == TileKind.Start ? CourseLayout.StartZ : CourseLayout.FinishZ;
                tile.Height = tile.Rotation = 0;
            }
            return tile;
        }

        internal bool InBounds()
        {
            if (IsGate)
                return X >= CourseLayout.MinGateX && X <= CourseLayout.MaxGateX &&
                       Z == (Kind == TileKind.Start ? CourseLayout.StartZ : CourseLayout.FinishZ) && Height == 0 && Rotation == 0;
            return (byte)Kind <= (byte)TileKind.Step && (uint)Rotation < 4 &&
                   Height >= CourseLayout.MinHeight && Height <= CourseLayout.MaxHeight &&
                   X >= BuildField.Left + Width / 2 && X <= BuildField.Right - Width / 2 &&
                   Z >= BuildField.NearZ + Depth / 2 && Z <= BuildField.FarZ - Depth / 2;
        }

        internal bool Overlaps(CourseTile other) =>
            Math.Abs(X - other.X) < (Width + other.Width) / 2 && Math.Abs(Z - other.Z) < (Depth + other.Depth) / 2;
    }

    // 지형과 장치는 함께 저장하되 지지면 높이와 장치 간격은 현재 방의 설정으로 다시 판정한다.
    public sealed class CourseLayout
    {
        public const int MaxTiles = 160, MaxNameLength = 20;
        public const int MinHeight = -2, MaxHeight = 3, GateSize = 16;
        public const int MinGateX = (int)BuildField.Left + GateSize / 2, MaxGateX = (int)BuildField.Right - GateSize / 2;
        public const int StartZ = (int)BuildField.NearZ - GateSize / 2, FinishZ = (int)BuildField.FarZ + GateSize / 2;

        public readonly List<CourseTile> Tiles = new List<CourseTile>();
        public readonly List<PlacedDevice> Devices = new List<PlacedDevice>();
        public string Name = "Sky Factory";
        public bool IsCustom;

        public static CourseLayout Empty()
        {
            var map = new CourseLayout { Name = "나의 코스", IsCustom = true };
            map.Tiles.Add(CourseTile.At(TileKind.Start, 0, StartZ));
            map.Tiles.Add(CourseTile.At(TileKind.Finish, 0, FinishZ));
            return map;
        }

        public static CourseLayout Template()
        {
            var map = Empty();
            map.Name = "구름 조립 라인";
            // 가운데 다리는 한 번에 달릴 수 있다. 양옆의 넓은 발판은 장치를 피하는 우회로다.
            map.Tiles.AddRange(new[]
            {
                CourseTile.At(TileKind.Plaza, 0, 13),
                CourseTile.At(TileKind.Deck, 0, 24),
                CourseTile.At(TileKind.Plaza, 0, 35),
                CourseTile.At(TileKind.Bridge, 0, 45),
                CourseTile.At(TileKind.Deck, 0, 54),
                CourseTile.At(TileKind.Plaza, 0, 63),
                CourseTile.At(TileKind.Step, 0, 72),
                CourseTile.At(TileKind.Deck, 0, 80),
                CourseTile.At(TileKind.Plaza, 0, 89),
                CourseTile.At(TileKind.Deck, 0, 99),
                CourseTile.At(TileKind.Deck, -6, 44),
                CourseTile.At(TileKind.Deck, -6, 54),
                CourseTile.At(TileKind.Step, 5, 43, 1),
                CourseTile.At(TileKind.Step, 5, 49, 1),
                CourseTile.At(TileKind.Step, 5, 55)
            });
            return map;
        }

        public CourseLayout Clone()
        {
            var copy = new CourseLayout { Name = Name, IsCustom = IsCustom };
            copy.Tiles.AddRange(Tiles);
            copy.Devices.AddRange(Devices);
            return copy;
        }

        public bool Validate(out string reason)
        {
            reason = "코스 이름을 1~20자로 입력하세요.";
            if (string.IsNullOrWhiteSpace(Name) || Name.Length > MaxNameLength) return false;
            reason = "코스 이름에 글자, 숫자, 공백, _-!?. 만 사용하세요.";
            foreach (char c in Name)
                if (!(char.IsLetterOrDigit(c) || " _-!?.".IndexOf(c) >= 0)) return false;

            reason = "코스의 지형 개수를 확인하세요.";
            if (IsCustom ? Tiles.Count < 2 || Tiles.Count > MaxTiles : Tiles.Count != 0) return false;
            bool start = false, finish = false;
            for (int i = 0; i < Tiles.Count; ++i)
            {
                CourseTile tile = Tiles[i];
                if (!CheckTile(tile, i, out reason)) return false;
                reason = "출발과 결승은 하나씩만 배치할 수 있습니다.";
                if ((tile.Kind == TileKind.Start && start) || (tile.Kind == TileKind.Finish && finish)) return false;
                if (tile.Kind == TileKind.Start) start = true;
                if (tile.Kind == TileKind.Finish) finish = true;
            }

            reason = "출발과 결승 광장이 모두 필요합니다.";
            if (IsCustom && !(start && finish)) return false;
            reason = string.Empty;
            return true;
        }

        // 높은 바닥 아래로 길을 겹치면 탑다운 설치와 실제 지지면의 의미가 달라지므로 금지한다.
        private bool CheckTile(CourseTile tile, int count, out string reason)
        {
            reason = "지형의 크기, 높이 또는 맵 경계를 확인하세요.";
            if (!tile.InBounds()) return false;
            reason = "다른 지형과 겹칩니다.";
            for (int i = 0; i < count; ++i)
                if (tile.Overlaps(Tiles[i])) return false;
            reason = string.Empty;
            return true;
        }

        public bool CanPut(CourseTile tile, out string reason)
        {
            reason = "직접 만든 코스에서 지형을 편집할 수 있습니다.";
            if (!IsCustom) return false;
            if (tile.IsGate)
            {
                reason = "출발과 결승은 각 광장 구역에서 좌우로만 이동할 수 있습니다.";
                if (!tile.InBounds()) return false;
                reason = string.Empty;
                return true;
            }

            reason = "출발과 결승을 포함해 지형은 최대 160개입니다.";
            return Tiles.Count < MaxTiles && CheckTile(tile, Tiles.Count, out reason);
        }

        public bool Put(CourseTile tile, out string reason)
        {
            if (!CanPut(tile, out reason)) return false;
            if (tile.IsGate)
            {
                for (int i = 0; i < Tiles.Count; ++i)
                {
                    if (Tiles[i].Kind != tile.Kind) continue;
                    Tiles[i] = tile;
                    return true;
                }
                reason = "광장을 찾을 수 없습니다.";
                return false;
            }
            Tiles.Add(tile);
            return true;
        }

        public int IndexAt(float x, float z)
        {
            for (int i = 0; i < Tiles.Count; ++i)
            {
                var tile = Tiles[i];
                if (Math.Abs(x - tile.X) <= tile.Width * .5f && Math.Abs(z - tile.Z) <= tile.Depth * .5f)
                    return i;
            }
            return -1;
        }

        public bool RemoveAt(int index)
        {
            if (!IsCustom || (uint)index >= Tiles.Count || Tiles[index].IsGate) return false;
            Tiles.RemoveAt(index);
            return true;
        }

        // 기존 Sky Factory의 지지면은 SkyBuildField.Read가 원본 콜라이더를 읽어 구성한다.
        public BuildField CreateField()
        {
            if (!IsCustom) throw new InvalidOperationException("기본 맵은 씬의 지지면을 사용하세요.");
            var field = new BuildField();
            foreach (var tile in Tiles)
                field.AddDeck(tile.X - tile.Width / 2, tile.X + tile.Width / 2,
                    tile.Z - tile.Depth / 2, tile.Z + tile.Depth / 2, tile.Height);
            return field;
        }
    }
}
