using System;

namespace WhoPutThatThere
{
    // 배치·이동·복사에서 같은 연결점을 찾는다. 허용 여부와 장치 지지면은 스냅한 결과로 다시 검사한다.
    public static class CourseConnection
    {
        public static bool TrySnap(CourseLayout map, CourseTile source, out CourseTile result,
            int ignoreIndex = -1, float dxPerMeter = 0, float dzPerMeter = 0, float maxHeight = float.PositiveInfinity, bool currentOnly = false)
        {
            var layers = new LayerFilter(maxHeight, currentOnly);
            result = source;
            if (source.IsGate || source.IsDecoration || !source.ValidSize) return false;
            int best = int.MaxValue;
            for (int i = 0; i < map.Tiles.Count; ++i)
            {
                var floor = map.Tiles[i];
                if (i == ignoreIndex || floor.IsProp || !layers.Contains(floor.Height)) continue;
                // 0, 1, 2, 3은 각각 +Z, +X, -Z, -X 변이다. 경사면은 양 끝으로만 연결한다.
                for (int edge = 0; edge < 4; ++edge)
                {
                    bool across = edge % 2 == 1;
                    int sign = edge < 2 ? 1 : -1;
                    int normal = across ? floor.X : floor.Z;
                    int tangent = across ? floor.Z : floor.X;
                    // 높은 구간은 지면을 기준으로 찍으면 경사진 카메라에서 최대 수십 칸 어긋난다.
                    // 후보 상판의 높이에 광선을 한 번 더 투영해 같은 화면 지점을 비교한다.
                    int height = floor.Height + (floor.Rotation == edge ? floor.Rise : 0)
                        - (source.Rotation == (edge + 2) % 4 ? source.Rise : 0);
                    int delta = height - source.Height;
                    int x = source.X + (int)Math.Round(delta * dxPerMeter);
                    int z = source.Z + (int)Math.Round(delta * dzPerMeter);
                    int cursor = across ? x : z;
                    int original = across ? z : x;
                    int along = original;
                    int reach = (int)(across ? floor.Width : floor.Depth) / 2;
                    int half = (int)(across ? floor.Depth : floor.Width) / 2;
                    int tip = (int)(across ? source.Width : source.Depth) / 2;
                    int span = (int)(across ? source.Depth : source.Width) / 2;
                    if (source.IsBarrier)
                    {
                        if (floor.IsGate || floor.IsShaped || floor.IsIncline || tip != 0 || span > half) continue;
                        along = Math.Clamp(along, tangent - half + span, tangent + half - span);
                    }
                    else
                    {
                        if (floor.EndOnly && floor.Rotation % 2 != edge % 2 ||
                            source.EndOnly && source.Rotation % 2 != edge % 2) continue;
                        tangent += floor.PortOffset - source.PortOffset;
                        // 섬은 네 극점, 나선은 실제 반지름에서 연결한다. 양쪽이 곡면이면
                        // 중심선을 맞춰 빈 모서리끼리 붙여 버리는 스냅을 막는다.
                        int gap = Math.Abs(along - tangent);
                        if (floor.IsShaped && source.IsShaped && gap > 1) continue;
                        float floorPort = floor.IsShaped ?
                            (floor.Kind == TileKind.RoundIsland ? 0 : CurvedPath.LaneHalf(floor)) : half;
                        float brushPort = source.IsShaped ?
                            (source.Kind == TileKind.RoundIsland ? 0 : CurvedPath.LaneHalf(source)) : span;
                        if (gap > 1 && gap >= floorPort + brushPort) continue;
                    }

                    int target = normal + sign * (reach + tip);
                    if (Math.Abs(cursor - target) > 1) continue;
                    if (Math.Abs(along - tangent) <= 1) along = tangent;
                    int offset = Math.Abs(along - original);
                    if (offset > 1) continue;
                    var candidate = source;
                    candidate.X = across ? target : along;
                    candidate.Z = across ? along : target;
                    candidate.Height = height;
                    if (!candidate.InBounds() || !layers.Contains(height)) continue;
                    int distance = (Math.Abs(cursor - target) + offset) * 32 + Math.Abs(delta);
                    if (distance >= best) continue;
                    result = candidate;
                    best = distance;
                }
            }
            return best != int.MaxValue;
        }
    }
}
