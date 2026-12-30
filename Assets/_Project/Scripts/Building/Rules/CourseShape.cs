using System;
using System.IO;

namespace WhoPutThatThere
{
    public partial struct CourseTile
    {
        // 가로·세로는 기존 4비트 치수(2m 단위)를 사용한다. 아래 한 바이트의 0은
        // 0.37의 원래 단면을 뜻하므로 구버전 조각을 불러온 뒤 별도의 초기화가 필요 없다.
        private const int ShapeSpan = 30;
        public int MinBreadth => Kind switch
        {
            TileKind.Spiral => 12, TileKind.Curve => 6, TileKind.RoundIsland => 4, _ => 2
        };
        public int MinLength => Kind switch
        {
            TileKind.Spiral => 12, TileKind.Curve => 8, TileKind.RoundIsland => 4, _ => IsIncline ? 6 : 2
        };
        public int MaxBreadth => IsShaped ? ShapeSpan : MaxSpan;
        public int MaxLength => MaxBreadth;
        public int MinBend => Kind == TileKind.Spiral ? 3 : -7;
        public int MaxBend => Kind == TileKind.Spiral ? Math.Min(Breadth, Length) / 2 - 2 : 7;
        public int MinRise => Kind == TileKind.Spiral ? 5 : 0;
        // 나선 안쪽의 가장 가파른 지점과 위층까지의 머리 공간을 함께 제한한다.
        public int MaxRise => Kind switch
        {
            TileKind.Spiral => Math.Min(15, (int)(3.55f * (Bend - CurvedPath.LaneHalf(this)))),
            TileKind.Curve => Math.Min(8, Length / 2),
            _ => 0
        };

        private int DefaultProfile => Kind switch
        {
            TileKind.Curve => 13, TileKind.RoundIsland => 7, TileKind.Spiral => (6 << 4) | 5, _ => 0
        };
        internal bool HasShapeSettings => IsShaped && (Resized || ShapeCode != 0);
        public int Bend => !IsShaped ? 0 : ((ShapeCode ^ DefaultProfile) & 15) - (Kind == TileKind.Spiral ? 0 : 7);
        public int Rise => IsShaped ? (ShapeCode ^ DefaultProfile) >> 4 : Kind is TileKind.Ramp or TileKind.Stairs ? 2 : 0;
        private bool ValidShape => Bend >= MinBend && Bend <= MaxBend && Rise >= MinRise && Rise <= MaxRise;

        // 에디터에서는 치수를 먼저 정한 뒤 그 안에 들어가는 반지름과 높이 순서로 조절한다.
        public CourseTile Shaped(int breadth, int length, int bend, int rise)
        {
            if (!IsShaped) throw new InvalidOperationException("곡면 지형만 조절할 수 있습니다.");
            var tile = Sized(Math.Clamp(breadth, MinBreadth, MaxBreadth) & ~1,
                Math.Clamp(length, MinLength, MaxLength) & ~1);
            int lane = Math.Clamp(bend, tile.MinBend, tile.MaxBend) + (Kind == TileKind.Spiral ? 0 : 7);
            tile.ShapeCode = (byte)(lane ^ DefaultProfile);
            int climb = Math.Clamp(rise, tile.MinRise, tile.MaxRise);
            tile.ShapeCode ^= (byte)(climb << 4);
            return tile;
        }

        // 파일과 패킷은 허용 범위로 자동 보정하면 방장과 참가자 사이에 다른 맵이 생긴다.
        internal CourseTile WithShapeCode(byte code)
        {
            var tile = this;
            tile.ShapeCode = code;
            if (!IsShaped || !tile.ValidSize) throw new InvalidDataException("곡면의 크기, 굽이와 높이를 확인하세요.");
            return tile;
        }
    }
}
