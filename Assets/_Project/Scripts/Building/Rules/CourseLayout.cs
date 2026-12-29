using System;
using System.Collections.Generic;

namespace WhoPutThatThere
{
    // 앞 여섯 값은 기존 저장 슬롯에서 쓰는 번호다. 종류를 추가할 때 순서를 유지한다.
    public enum TileKind : byte
    {
        Plaza, Deck, Bridge, Step, Start, Finish,
        Ramp, Stairs, Truss, Piston,
        Flag, Sign, Pinwheel, Balloon, Wall, Railing, Checkpoint
    }

    // 각 조각의 원점은 상판 중앙이다. 좌표와 높이는 1 m, 회전은 90도 단위로 저장한다.
    public struct CourseTile : IEquatable<CourseTile>
    {
        public TileKind Kind;
        public int X, Z, Height, Rotation;

        public bool IsGate => Kind == TileKind.Start || Kind == TileKind.Finish;
        public bool IsIncline => Kind == TileKind.Ramp || Kind == TileKind.Stairs;
        public bool IsDecoration => Kind >= TileKind.Flag && Kind <= TileKind.Balloon || Kind == TileKind.Checkpoint;
        public int Rise => IsIncline ? 2 : 0;
        public bool IsBarrier => Kind == TileKind.Wall || Kind == TileKind.Railing;
        public bool IsProp => IsDecoration || IsBarrier;
        public float BarrierHeight => Kind == TileKind.Wall ? 2.8f : Kind == TileKind.Railing ? 1.1f : 0;
        public bool CanResize => Kind <= TileKind.Step || IsIncline || Kind == TileKind.Truss || IsBarrier;
        public const int MaxSpan = 16;
        public int MinLength => IsIncline ? 6 : 2;
        // 회전 전 치수다. 변경하지 않은 조각은 종전 규격을 따르고 벽·난간은 길이만 바꾼다.
        private int width, length;
        public int Breadth => width == 0 ? Size.x : width;
        public int Length => length == 0 ? Size.z : length;
        public float LocalWidth => IsBarrier ? .4f : Breadth;
        public float Width => Rotation % 2 == 0 ? LocalWidth : Length;
        public float Depth => Rotation % 2 == 0 ? Length : LocalWidth;
        internal bool Resized => width != 0 || length != 0;
        internal byte SizeCode => (byte)(width / 2 | (length / 2 << 4));

        public CourseTile Sized(int breadth, int depth)
        {
            var tile = this;
            tile.width = breadth == Size.x ? 0 : breadth;
            tile.length = depth == Size.z ? 0 : depth;
            return tile;
        }

        internal bool ValidSize => !Resized || CanResize && (IsBarrier ? width == 0 : Breadth >= 2) &&
            Breadth <= MaxSpan && Length >= MinLength && Length <= MaxSpan && ((Breadth | Length) & 1) == 0;
        public string Label => Size.name;

        // 커서가 같은 칸에 머물 때 재검사와 구조체 박싱을 피한다.
        public bool Equals(CourseTile other) => Kind == other.Kind && X == other.X && Z == other.Z &&
            Height == other.Height && Rotation == other.Rotation && width == other.width && length == other.length;
        public override bool Equals(object obj) => obj is CourseTile other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Kind, X, Z, Height, Rotation, width, length);

        private (int x, int z, string name) Size => Kind switch
        {
            TileKind.Plaza => (10, 10, "광장"),
            TileKind.Deck => (6, 8, "발판"),
            TileKind.Bridge => (2, 10, "좁은 다리"),
            TileKind.Step => (4, 4, "징검돌"),
            TileKind.Start => (CourseLayout.GateSize, CourseLayout.GateSize, "출발"),
            TileKind.Finish => (CourseLayout.GateSize, CourseLayout.GateSize, "결승"),
            TileKind.Ramp => (4, 8, "경사로"),
            TileKind.Stairs => (4, 6, "계단"),
            TileKind.Truss => (4, 12, "철골 다리"),
            TileKind.Piston => (2, 2, "피스톤 기둥"),
            TileKind.Flag => (2, 2, "깃발"),
            TileKind.Sign => (2, 2, "방향 표지판"),
            TileKind.Pinwheel => (2, 2, "바람개비"),
            TileKind.Balloon => (2, 2, "열기구"),
            TileKind.Wall => (0, 6, "벽"),
            TileKind.Railing => (0, 6, "난간"),
            TileKind.Checkpoint => (4, 2, "체크포인트"),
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
                tile.Rotation = 0;
            }
            return tile;
        }

        internal bool InBounds()
        {
            if (!ValidSize) return false;
            if (IsGate)
                return X >= CourseLayout.MinGateX && X <= CourseLayout.MaxGateX &&
                       Z == (Kind == TileKind.Start ? CourseLayout.StartZ : CourseLayout.FinishZ) &&
                       Height >= 0 && Height <= CourseLayout.MaxHeight && Rotation == 0;
            return Kind <= TileKind.Checkpoint && (uint)Rotation < 4 &&
                   Height >= CourseLayout.MinHeight && Height <= CourseLayout.MaxHeight - Rise &&
                   X >= BuildField.Left + Width / 2 && X <= BuildField.Right - Width / 2 &&
                   Z >= BuildField.NearZ + Depth / 2 && Z <= BuildField.FarZ - Depth / 2;
        }

        internal bool Overlaps(CourseTile other) =>
            Math.Abs(X - other.X) < (Width + other.Width) / 2 && Math.Abs(Z - other.Z) < (Depth + other.Depth) / 2;

        // 경사와 계단은 로컬 +Z 쪽이 높다. 상판의 진행 방향과 물리 경사를 같은 값으로 만든다.
        public float SurfaceHeight(float x, float z)
        {
            if (!IsIncline) return Height;
            float along = Rotation switch { 0 => z - Z, 1 => x - X, 2 => Z - z, _ => X - x };
            return Height + Rise * Math.Clamp(.5f + along / Length, 0f, 1f);
        }

        // 난간과 벽의 중심선은 바닥 가장자리에 딱 붙여 놓을 수 있다.
        internal bool CanCarry(CourseTile prop) => !IsIncline && !IsGate && !IsProp &&
            Math.Abs(prop.X - X) * 2 + (int)prop.Width <= Width &&
            Math.Abs(prop.Z - Z) * 2 + (int)prop.Depth <= Depth;

        internal bool Joins(CourseTile other) => IsBarrier && other.IsBarrier &&
            Rotation % 2 != other.Rotation % 2 && Height == other.Height &&
            (Math.Abs(X - other.X) * 2 == (int)(Width + other.Width) ||
             Math.Abs(Z - other.Z) * 2 == (int)(Depth + other.Depth));
    }

    // 지형과 장치는 함께 저장하되 지지면 높이와 장치 간격은 현재 방의 설정으로 다시 판정한다.
    public sealed class CourseLayout
    {
        public const int MaxTiles = 160, MaxNameLength = 20;
        public const int MinHeight = -2, MaxHeight = 20, GateSize = 16;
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

        // 낮은 쪽에서 오르는 길과 내려가는 길을 이어 두고, 오른쪽에 징검 기둥 지름길을 둔다.
        public static CourseLayout Festival()
        {
            var map = Empty();
            map.Name = "하늘 축제길";
            map.Tiles.AddRange(new[]
            {
                CourseTile.At(TileKind.Plaza, 0, 13),
                CourseTile.At(TileKind.Ramp, 0, 22),
                CourseTile.At(TileKind.Truss, 0, 32, 2),
                CourseTile.At(TileKind.Stairs, 0, 41, 0, 2),
                CourseTile.At(TileKind.Deck, 0, 48),
                CourseTile.At(TileKind.Plaza, 0, 57),
                CourseTile.At(TileKind.Stairs, 0, 65),
                CourseTile.At(TileKind.Truss, 0, 74, 2),
                CourseTile.At(TileKind.Ramp, 0, 84, 0, 2),
                CourseTile.At(TileKind.Step, 0, 90),
                CourseTile.At(TileKind.Plaza, 0, 98),
                CourseTile.At(TileKind.Sign, -3, 15),
                CourseTile.At(TileKind.Flag, -1, 32, 2),
                CourseTile.At(TileKind.Pinwheel, -4, 56),
                CourseTile.At(TileKind.Balloon, -6, 70, 1),
                CourseTile.At(TileKind.Balloon, 7, 77, 3),
                CourseTile.At(TileKind.Sign, 3, 59),
                CourseTile.At(TileKind.Flag, 4, 97),
                CourseTile.At(TileKind.Flag, -4, 97)
            });
            for (int i = 0; i < 6; i++)
                map.Tiles.Add(CourseTile.At(TileKind.Piston, 5, 21 + i * 4, i == 2 || i == 3 ? 1 : 0));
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

            reason = "코스의 조각 개수를 확인하세요.";
            if (IsCustom ? Tiles.Count < 2 || Tiles.Count > MaxTiles : Tiles.Count != 0) return false;
            bool start = false, finish = false;
            // 벽의 지지면은 목록 뒤에 있을 수 있다. 전체 범위를 먼저 검사한 뒤 쌍별 검사를 진행한다.
            foreach (var part in Tiles)
            {
                if (part.InBounds()) continue;
                reason = "조각의 크기, 높이 또는 맵 경계를 확인하세요.";
                return false;
            }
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
            reason = tile.IsIncline && tile.Height > MaxHeight - tile.Rise
                ? "경사로와 계단은 낮은 끝의 높이를 18m 이하로 설정하세요."
                : "조각의 크기, 높이 또는 맵 경계를 확인하세요.";
            if (!tile.InBounds()) return false;
            if (tile.IsBarrier || tile.Kind == TileKind.Checkpoint)
            {
                reason = "벽, 난간, 체크포인트는 한 상판에 높이와 길이를 맞춰 놓으세요.";
                bool supported = false;
                foreach (var floor in Tiles)
                    if (floor.Height == tile.Height && floor.CanCarry(tile)) { supported = true; break; }
                if (!supported) return false;
            }
            for (int i = 0; i < count; ++i)
            {
                var other = Tiles[i];
                if (!tile.Overlaps(other)) continue;
                if (tile.IsBarrier || other.IsBarrier)
                {
                    var adjacent = tile.IsBarrier ? other : tile;
                    if (!adjacent.IsProp && !adjacent.IsIncline && !adjacent.IsGate) continue;
                    if (tile.Joins(other)) continue;
                    reason = "벽이나 난간이 다른 구조물 또는 장식과 겹칩니다.";
                }
                // 순서와 무관하게 장식 한 개의 밑면이 평평한 상판 안에 들어갈 때만 겹침을 허용한다.
                else if (tile.IsDecoration != other.IsDecoration)
                {
                    var floor = tile.IsDecoration ? other : tile;
                    var prop = tile.IsDecoration ? tile : other;
                    if (floor.CanCarry(prop) && prop.Height == floor.Height) continue;
                    reason = "장식은 평평한 상판 안에 높이를 맞추거나 빈 공간에 놓으세요.";
                }
                else reason = tile.IsDecoration ? "다른 장식과 겹칩니다." : "다른 지형과 겹칩니다.";
                return false;
            }
            reason = string.Empty;
            return true;
        }

        public bool CanPut(CourseTile tile, out string reason)
        {
            reason = "직접 만든 코스에서 지형을 편집할 수 있습니다.";
            if (!IsCustom) return false;
            if (tile.IsGate)
            {
                reason = "출발과 결승은 광장 구역 안에서 높이 0~20m로 설정하세요.";
                if (!tile.InBounds()) return false;
                reason = string.Empty;
                return true;
            }

            reason = "출발·결승, 지형, 구조물과 장식은 합쳐서 최대 160개입니다.";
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
            {
                float left = tile.X - tile.Width / 2, right = tile.X + tile.Width / 2;
                float back = tile.Z - tile.Depth / 2, front = tile.Z + tile.Depth / 2;
                if (tile.IsProp || tile.IsIncline) field.Exclude(left, right, back, front);
                else field.AddDeck(left, right, back, front, tile.Height);
            }
            return field;
        }
    }
}
