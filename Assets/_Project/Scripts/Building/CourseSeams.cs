using System.Collections.Generic;

namespace WhoPutThatThere
{
    // 조각 가장자리의 중심과 높이가 모두 맞아야 길로 연결한다. 경사로의 양옆과
    // 움직이는 기계에는 이음 표식을 새기지 않는다. 원본 맵과 전송 데이터는 그대로 둔다.
    internal sealed class CourseSeams
    {
        private readonly HashSet<(int, int, int, int)> ends = new();
        private readonly HashSet<(int, int, int, int)> galleryWalls = new();
        private CourseLayout layout;
        internal const byte Plinth = 32;
        internal const byte Gallery = 64;

        // 타일 순서가 뒤집혀도 같은 결과가 나와야 하므로 등록과 조회를 분리한다.
        internal void Index(CourseLayout map)
        {
            layout = map;
            ends.Clear();
            galleryWalls.Clear();
            foreach (var tile in map.Tiles)
            {
                if (tile.Kind == TileKind.Wall && tile.Length == 12)
                    galleryWalls.Add((tile.X, tile.Height, tile.Z, tile.Rotation % 2));
                if (tile.IsProp || tile.IsKinetic) continue;
                for (int local = 0; local < 4; local += tile.EndOnly ? 2 : 1)
                    ends.Add(End(tile, local, false));
            }
        }

        // 지상 6m 이하의 하부 건축은 다른 발판 밑으로 통과하는 경로나 옆에서 뛰어드는
        // 주자가 있는 곳에서는 뺀다. 편집과 미리보기가 같은 캐시 키를 사용한다.
        internal byte Mould(CourseTile tile)
        {
            byte code = Pattern(tile);
            if (layout == null || layout.Theme == CourseTheme.Sky ||
                tile.Kind is not (TileKind.Deck or TileKind.Plaza) || tile.Width < 8 || tile.Depth < 8)
                return code;
            if (HasGalleryWalls(tile)) return (byte)(code | Gallery);
            foreach (var lower in layout.Tiles)
            {
                if (lower.Height >= tile.Height || lower.Height + lower.Rise < tile.Height - 16) continue;
                if (System.Math.Abs(lower.X - tile.X) <= 5 + lower.Width * .5f &&
                    System.Math.Abs(lower.Z - tile.Z) <= 5 + lower.Depth * .5f) return code;
            }
            return (byte)(code | Plinth);
        }

        // 같은 층의 양쪽 벽이 있을 때만 지붕 밑에 창틀을 단다. 편집 시 벽을 하나라도
        // 옮기면 덩달아 사라져야 하므로 테마·지도 이름이나 타일 순서로 판정하지 않는다.
        private bool HasGalleryWalls(CourseTile roof)
        {
            if (roof.Kind != TileKind.Deck || roof.Length != 12) return false;
            int axis = roof.Rotation % 2;
            int edge = roof.Breadth / 2 - 1;
            int dx = axis == 0 ? edge : 0, dz = axis == 0 ? 0 : edge;
            return galleryWalls.Contains((roof.X - dx, roof.Height - 6, roof.Z - dz, axis)) &&
                galleryWalls.Contains((roof.X + dx, roof.Height - 6, roof.Z + dz, axis));
        }

        private static (int, int, int, int) End(CourseTile tile, int local, bool opposite)
        {
            int world = (local + tile.Rotation) & 3;
            int span = ((local & 1) == 0 ? tile.Length : tile.Breadth) / 2;
            int x = tile.X + (world == 1 ? span : world == 3 ? -span : 0);
            int z = tile.Z + (world == 0 ? span : world == 2 ? -span : 0);
            if (world % 2 == 0) x += tile.PortOffset; else z += tile.PortOffset;
            int height = tile.Height + (local == 0 ? tile.Rise : 0);
            return (x, height, z, opposite ? world ^ 2 : world);
        }

        // 아래 네 비트는 +Z, +X, -Z, -X 순이다. 5번째 비트는 독립 섬의 두 번째 금형이다.
        internal const byte Alternate = 16;
        internal byte Pattern(CourseTile tile)
        {
            if (tile.IsProp || tile.IsKinetic) return 0;
            byte result = 0;
            for (int local = 0; local < 4; local += tile.EndOnly ? 2 : 1)
                if (ends.Contains(End(tile, local, true))) result |= (byte)(1 << local);
            if (result == 0 && tile.Kind is (TileKind.Plaza or TileKind.Step or TileKind.Deck))
            {
                // 이름, 실행 환경과 난수에 의존하지 않는 작은 좌표 해시다.
                int seed = unchecked(tile.X * 73 + tile.Z * 23 + tile.Height * 109);
                if (((seed ^ (seed >> 3) ^ (seed >> 5)) & 1) != 0) return Alternate;
            }
            return result;
        }
    }
}
