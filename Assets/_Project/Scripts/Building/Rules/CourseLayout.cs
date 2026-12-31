using System;
using System.Collections.Generic;

namespace WhoPutThatThere
{
    // 앞 여섯 값은 기존 저장 슬롯에서 쓰는 번호다. 종류를 추가할 때 순서를 유지한다.
    public enum TileKind : byte
    {
        Plaza, Deck, Bridge, Step, Start, Finish,
        Ramp, Stairs, Truss, Piston,
        Flag, Sign, Pinwheel, Balloon, Wall, Railing, Checkpoint, Rotor, Train, Tower,
        Taffy, ClockLock, Bubble, Neon, Jet, Magnet, Downdraft, Geyser, Popcorn, Vortex, Switch, Wreck,
        RoundIsland, Curve, Spiral
    }

    // 각 조각의 원점은 상판 중앙이다. 좌표와 높이는 1 m, 회전은 90도 단위로 저장한다.
    public partial struct CourseTile : IEquatable<CourseTile>
    {
        public TileKind Kind;
        public int X, Z, Height, Rotation, Tint;

        public bool IsKinetic => Kind >= TileKind.Rotor && Kind <= TileKind.Tower;
        public KineticKind MotionKind => (KineticKind)(Kind - TileKind.Rotor);
        public bool IsGate => Kind == TileKind.Start || Kind == TileKind.Finish;
        public bool IsShaped => Kind >= TileKind.RoundIsland && Kind <= TileKind.Spiral;
        public bool IsIncline => Kind is TileKind.Ramp or TileKind.Stairs or TileKind.Spiral || Kind == TileKind.Curve && Rise > 0;
        internal bool EndOnly => IsIncline || Kind == TileKind.Curve;
        internal int PortOffset => Kind != TileKind.Spiral ? 0 : Rotation is 0 or 3 ? -Bend : Bend;
        // 코스에 속한 함정이다. 장식처럼 지지면을 점유하지만 주자의 발판이 되지 않는다.
        internal static bool IsTrapKind(TileKind kind) => kind >= TileKind.Taffy && kind <= TileKind.Wreck;
        public bool IsTrap => IsTrapKind(Kind);
        public bool IsDecoration => Kind >= TileKind.Flag && Kind <= TileKind.Balloon ||
            Kind == TileKind.Checkpoint || IsTrap;
        public bool IsBarrier => Kind == TileKind.Wall || Kind == TileKind.Railing;
        public bool IsProp => IsDecoration || IsBarrier;
        public float BarrierHeight => Kind == TileKind.Wall ? 2.8f : Kind == TileKind.Railing ? 1.1f : 0;
        public bool CanResize => IsShaped || Kind <= TileKind.Step || IsIncline || Kind == TileKind.Truss || IsBarrier;
        public const int MaxSpan = 16;
        // 회전 전 치수다. 변경하지 않은 조각은 종전 규격을 따르고 벽·난간은 길이만 바꾼다.
        private int width, length;
        internal byte ShapeCode { get; private set; }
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

        internal bool ValidSize => (!Resized || CanResize && (IsBarrier ? width == 0 : Breadth >= MinBreadth) &&
            Breadth <= MaxBreadth && Length >= MinLength && Length <= MaxLength && ((Breadth | Length) & 1) == 0) &&
            (IsShaped ? ValidShape : ShapeCode == 0);
        public string Label => Size.name;

        // 커서가 같은 칸에 머물 때 재검사와 구조체 박싱을 피한다.
        public bool Equals(CourseTile other) => Kind == other.Kind && X == other.X && Z == other.Z &&
            Height == other.Height && Rotation == other.Rotation && Tint == other.Tint && width == other.width && length == other.length && ShapeCode == other.ShapeCode;
        public override bool Equals(object obj) => obj is CourseTile other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Kind, X, Z, Height, Rotation, Tint, width, HashCode.Combine(length, ShapeCode));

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
            // 고정 조각과 장치는 현재 위치뿐 아니라 이동 중 지나갈 영역 밖에만 둔다.
            TileKind.Rotor => (32, 32, "회전교"),
            TileKind.Train => (8, 46, "왕복 열차"),
            TileKind.Tower => (10, 10, "붕괴 빌딩"),
            TileKind.Taffy => (2, 2, "엿가락"),
            TileKind.ClockLock => (2, 2, "시계 감옥"),
            TileKind.Bubble => (2, 2, "방울 감옥"),
            TileKind.Neon => (2, 2, "네온 전격"),
            TileKind.Jet => (2, 2, "역풍 엔진"),
            TileKind.Magnet => (2, 2, "자석 코일"),
            TileKind.Downdraft => (2, 2, "하강 기류"),
            TileKind.Geyser => (2, 2, "용암 간헐천"),
            TileKind.Popcorn => (2, 2, "팝콘 폭죽"),
            TileKind.Vortex => (2, 2, "소용돌이"),
            TileKind.Switch => (2, 2, "선로 전환기"),
            TileKind.Wreck => (2, 2, "철거 추"),
            TileKind.RoundIsland => (8, 8, "원형 섬"),
            TileKind.Curve => (12, 16, "곡선 도로"),
            TileKind.Spiral => (16, 16, "나선 경사로"),
            _ => (0, 0, string.Empty)
        };

        // 위치와 방향은 출발·결승도 그대로 저장한다. 맵 경계에서 반대쪽으로 감기는 보정은 하지 않는다.
        public static CourseTile At(TileKind kind, int x, int z, int height = 0, int rotation = 0, int tint = 0) =>
            new CourseTile { Kind = kind, X = x, Z = z, Height = height, Rotation = rotation, Tint = tint };

        internal bool InBounds() => ValidSize && Kind <= TileKind.Spiral && (uint)Rotation < 4 && (uint)Tint < 8 &&
            Height >= (IsGate ? 0 : CourseLayout.MinHeight) && Height <= CourseLayout.MaxHeight - Rise &&
            X >= CourseLayout.MinX + Width / 2 && X <= CourseLayout.MaxX - Width / 2 &&
            Z >= CourseLayout.MinZ + Depth / 2 && Z <= CourseLayout.MaxZ - Depth / 2;

        // 이전 파일의 좌표는 새 영역에 들어오더라도 해당 버전에서 허용한 범위로만 해석한다.
        internal bool FitsOldMap => Tint == 0 && Height + Rise <= 20 && (IsGate ?
            Rotation == 0 && X >= BuildField.Left + Width / 2 && X <= BuildField.Right - Width / 2 &&
            Z == (Kind == TileKind.Start ? CourseLayout.StartZ : CourseLayout.FinishZ) :
            X >= BuildField.Left + Width / 2 && X <= BuildField.Right - Width / 2 &&
            Z >= BuildField.NearZ + Depth / 2 && Z <= BuildField.FarZ - Depth / 2);

        // 풀에서 사용하는 하부 프레임과 아치까지 고려한다. 경사면은 가장 높은 끝을 기준으로 한다.
        internal int Underhang => Kind == TileKind.Tower ? 28 : Kind == TileKind.Rotor ? 18 :
            Kind == TileKind.Train ? 8 : Kind == TileKind.Piston ? 4 : Kind == TileKind.Truss ? 3 : IsProp ? 0 : 1;
        private int Headroom => Kind == TileKind.Finish ? 7 : Kind == TileKind.Balloon ? 5 : 4;
        internal bool SeparateLayer(CourseTile other)
        {
            var lower = Height <= other.Height ? this : other;
            var upper = Height <= other.Height ? other : this;
            return upper.Height - lower.Height - lower.Rise >=
                Math.Max(CourseLayout.LayerSpacing, lower.Headroom + upper.Underhang);
        }

        internal bool Overlaps(CourseTile other)
        {
            // 두 조각이 최대 크기여도 닿지 않는 경우 회전별 폭·길이를 계산하지 않는다.
            int dx = Math.Abs(X - other.X), dz = Math.Abs(Z - other.Z);
            int limit = IsKinetic || other.IsKinetic ? 46 : ShapeSpan;
            return dx < limit && dz < limit && dx < (Width + other.Width) / 2 && dz < (Depth + other.Depth) / 2;
        }

        // 경사와 계단은 로컬 +Z 쪽이 높다. 상판의 진행 방향과 물리 경사를 같은 값으로 만든다.
        public float SurfaceHeight(float x, float z)
        {
            if (!IsIncline) return Height;
            float along = Rotation switch { 0 => z - Z, 1 => x - X, 2 => Z - z, _ => X - x };
            if (Kind == TileKind.Spiral)
            {
                float side = Rotation switch { 0 => x - X, 1 => Z - z, 2 => X - x, _ => z - Z };
                // 위에서 본 가장 높은 면. 겹치는 진입부의 발밑 판정에는 메시 광선을 쓴다.
                float inner = Bend - CurvedPath.LaneHalf(this), outer = Bend + CurvedPath.LaneHalf(this);
                if (side <= -inner && along >= 0) return Height + Rise;
                if (side <= -inner && side * side + along * along > outer * outer) return Height;
                float angle = MathF.Atan2(along, -side);
                return Height + Rise * (angle < 0 ? 1 + angle / CurvedPath.Tau : angle / CurvedPath.Tau);
            }
            return Height + Rise * Math.Clamp(.5f + along / Length, 0f, 1f);
        }

        // 난간과 벽의 중심선은 바닥 가장자리에 딱 붙여 놓을 수 있다.
        internal bool CanCarry(CourseTile prop) => !IsKinetic && !IsIncline && !IsGate && !IsProp &&
            Math.Abs(prop.X - X) * 2 + (int)prop.Width <= Width &&
            Math.Abs(prop.Z - Z) * 2 + (int)prop.Depth <= Depth &&
            CurvedPath.Supports(this, prop.X - X, prop.Z - Z, prop.Width / 2, prop.Depth / 2);

        internal bool Joins(CourseTile other) => IsBarrier && other.IsBarrier &&
            Rotation % 2 != other.Rotation % 2 && Height == other.Height &&
            (Math.Abs(X - other.X) * 2 == (int)(Width + other.Width) ||
             Math.Abs(Z - other.Z) * 2 == (int)(Depth + other.Depth));
    }

    // 지형과 장치는 함께 저장하되 지지면 높이와 장치 간격은 현재 방의 설정으로 다시 판정한다.
    public sealed class CourseLayout
    {
        public const int MaxKineticTiles = 12;
        public const int MaxTiles = 160, MaxNameLength = 20;
        public const int MinHeight = -2, MaxHeight = 200, GateSize = 16, LayerSpacing = 5;
        public const int MinX = -256, MaxX = 256, MinZ = -256, MaxZ = 256;
        public const int MinGateX = MinX + GateSize / 2, MaxGateX = MaxX - GateSize / 2;
        public const int StartZ = (int)BuildField.NearZ - GateSize / 2, FinishZ = (int)BuildField.FarZ + GateSize / 2;

        public readonly List<CourseTile> Tiles = new List<CourseTile>();
        public readonly List<PlacedDevice> Devices = new List<PlacedDevice>();
        public string Name = "Sky Factory";
        public bool IsCustom;
        public CourseTheme Theme;
        // 저장·전송하지 않는다. 각 방에서 프리셋과 실제 장치 치수로 복구한다.
        internal int HiddenRibbons;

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

        public CourseLayout Clone() => Clone(0, 0);

        internal CourseLayout Clone(int extraTiles, int extraDevices)
        {
            var copy = new CourseLayout { Name = Name, IsCustom = IsCustom, Theme = Theme };
            copy.Tiles.Capacity = Tiles.Count + extraTiles;
            copy.Devices.Capacity = Devices.Count + extraDevices;
            copy.Tiles.AddRange(Tiles);
            copy.Devices.AddRange(Devices);
            return copy;
        }

        public bool Validate(out string reason)
        {
            reason = "지원하지 않는 코스 테마입니다.";
            if (Theme > CourseTheme.Scrap || !IsCustom && Theme != CourseTheme.Sky) return false;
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

        // 기존 1~3 형식은 서로 겹치는 두 층이나 서로 다른 방향의 출발·결승을 표현할 수 없다.
        internal bool RequiresVerticalFormat()
        {
            for (int i = 0; i < Tiles.Count; ++i)
            {
                var tile = Tiles[i];
                if (!tile.FitsOldMap) return true;
                for (int j = 0; j < i; ++j)
                    if (tile.Overlaps(Tiles[j]) && tile.SeparateLayer(Tiles[j])) return true;
            }
            return false;
        }

        private bool CheckTile(CourseTile tile, int count, out string reason, bool replaceGate = false)
        {
            reason = tile.IsIncline && tile.Height > MaxHeight - tile.Rise
                ? $"경사로와 계단은 낮은 끝의 높이를 {MaxHeight - tile.Rise}m 이하로 설정하세요."
                : "조각의 크기, 높이 또는 맵 경계를 확인하세요.";
            if (!tile.InBounds()) return false;
            if (tile.IsBarrier || tile.Kind == TileKind.Checkpoint || tile.IsTrap)
            {
                reason = tile.IsTrap ? "코스 함정은 한 개의 평평한 고정 상판 위에 놓으세요." :
                    "벽, 난간, 체크포인트는 한 상판에 높이와 길이를 맞춰 놓으세요.";
                bool supported = false;
                foreach (var floor in Tiles)
                    if (floor.Height == tile.Height && floor.CanCarry(tile)) { supported = true; break; }
                if (!supported) return false;
            }
            int moving = tile.IsKinetic ? 1 : 0;
            for (int i = 0; i < count; ++i)
            {
                var other = Tiles[i];
                if (tile.IsKinetic && other.IsKinetic && ++moving > MaxKineticTiles)
                {
                    reason = "움직이는 지형은 최대 12개까지 놓을 수 있습니다.";
                    return false;
                }
                if (replaceGate && other.Kind == tile.Kind) continue;
                if (!tile.Overlaps(other) || tile.SeparateLayer(other)) continue;
                if (tile.IsKinetic || other.IsKinetic)
                {
                    reason = "움직이는 지형의 작동 범위가 겹칩니다.";
                    return false;
                }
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
                else reason = tile.IsDecoration ? "다른 장식과 겹칩니다." :
                    "지형이 겹칩니다. 층간 간격은 5m 이상이고 아치나 하부 구조가 크면 더 필요합니다.";
                return false;
            }
            reason = string.Empty;
            return true;
        }

        public bool CanPut(CourseTile tile, out string reason)
        {
            reason = "직접 만든 코스에서 지형을 편집할 수 있습니다.";
            if (!IsCustom) return false;
            if (tile.IsGate) return CheckTile(tile, Tiles.Count, out reason, true);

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
                if (Math.Abs(x - tile.X) <= tile.Width * .5f && Math.Abs(z - tile.Z) <= tile.Depth * .5f &&
                    CurvedPath.Covers(tile, x - tile.X, z - tile.Z))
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

        // 지형만 지울 때 장치가 같은 XZ의 다른 층으로 튀지 않도록 한다.
        // 함께 옮긴 장치는 이미 그만큼 높이를 바꾼 뒤 비교하므로 수직 복제도 가능하다.
        public bool KeepsDeviceLayers(CourseLayout resolved, out string reason)
        {
            reason = "다른 층으로 넘어가는 장치가 있습니다. 바닥과 장치를 함께 선택하세요.";
            if (resolved == null || Devices.Count != resolved.Devices.Count) return false;
            for (int i = 0; i < Devices.Count; ++i)
            {
                var target = Devices[i];
                var actual = resolved.Devices[i];
                if (Math.Abs(target.Position.Y - actual.Position.Y) >= LayerSpacing ||
                    target.Kind == DeviceKind.TeleportPortal && Math.Abs(target.Exit.Y - actual.Exit.Y) >= LayerSpacing)
                    return false;
            }
            reason = string.Empty;
            return true;
        }

        // 기존 Sky Factory의 지지면은 SkyBuildField.Read가 원본 콜라이더를 읽어 구성한다.
        public BuildField CreateField()
        {
            if (!IsCustom) throw new InvalidOperationException("기본 맵은 씬의 지지면을 사용하세요.");
            var field = new BuildField(true);
            foreach (var tile in Tiles)
            {
                if (tile.IsTrap)
                {
                    // 2m 모형 밖으로 나오는 발동 반경까지 장치의 본체·포털 출구·작동 궤도에서 비운다.
                    float radius = MapTrapRules.Radius(tile.Kind);
                    field.Exclude(tile.X - radius, tile.X + radius, tile.Z - radius, tile.Z + radius,
                        tile.Height, 0, tile.Kind);
                    continue;
                }
                float left = tile.X - tile.Width / 2, right = tile.X + tile.Width / 2;
                float back = tile.Z - tile.Depth / 2, front = tile.Z + tile.Depth / 2;
                if (tile.IsProp || tile.IsIncline || tile.IsGate || tile.IsKinetic)
                    field.Exclude(left, right, back, front, tile.Height, tile.Rise, tile.Kind, tile.IsKinetic ? tile.Underhang : 1);
                if (!tile.IsProp && !tile.IsIncline && !tile.IsKinetic)
                    field.AddDeck(left, right, back, front, tile.Height, tile.Underhang, tile);
            }
            return field;
        }
    }
}
