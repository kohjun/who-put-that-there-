using UnityEngine;

namespace WhoPutThatThere.Tests
{
    // 위치를 덮어쓰지 않고 다음 단면을 바라보는 주행 입력만 만든다. 촬영과 완주 시험 공용.
    internal sealed class TrackDriver
    {
        private readonly CourseTile tile;
        private readonly bool reverse;
        private int step;
        private readonly Vector3 origin;
        private readonly Quaternion orientation;

        internal TrackDriver(CourseTile tile, Vector3 offset = default, bool reverse = false)
        {
            this.tile = tile;
            this.reverse = reverse;
            origin = offset + new Vector3(tile.X, tile.Height, tile.Z);
            orientation = Quaternion.Euler(0, 90 * tile.Rotation, 0);
        }

        internal bool Finished => step > CurvedPath.Count(tile.Kind);

        internal PlayerCommand Next(Vector3 feet)
        {
            bool sprint = tile.Kind == TileKind.Spiral;
            while (!Finished)
            {
                int index = reverse ? CurvedPath.Count(tile.Kind) - step : step;
                var p = CurvedPath.Row(tile.Kind, index, 0);
                var delta = origin + orientation * new Vector3(p.x, 0, p.z) - feet;
                delta.y = 0;
                if (delta.magnitude > (sprint ? 1.45f : 1f))
                    return new PlayerCommand(delta.normalized, sprint, false, false);
                ++step;
            }
            return default;
        }
    }
}
