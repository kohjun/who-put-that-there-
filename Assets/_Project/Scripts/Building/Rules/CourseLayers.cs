using System;

namespace WhoPutThatThere
{
    // 편집 표시 범위만 제한한다. 설치 검증과 저장, 경기에는 모든 층이 남는다.
    internal readonly struct LayerFilter
    {
        internal readonly float Ceiling;
        internal readonly bool Single;
        internal LayerFilter(float ceiling, bool single = false)
        {
            Ceiling = ceiling;
            Single = single && !float.IsPositiveInfinity(ceiling);
        }

        // 중간 높이 발판(예: 7.5m)은 H로 처음 보이는 8m 층에만 포함한다.
        internal bool Contains(float height) => height <= Ceiling && (!Single || height > Ceiling - 1);
        internal bool Contains(PlacedDevice device) => Contains(device.Position.Y) ||
            device.Kind == DeviceKind.TeleportPortal && Contains(device.Exit.Y);
        internal bool SameAs(LayerFilter other) => Ceiling == other.Ceiling && Single == other.Single;
    }

    // 레이아웃 교체나 장치 추가·삭제 때만 갱신한다. 빈 높이는 층 이동에서 건너뛴다.
    internal sealed class CourseLayers
    {
        internal struct Level
        {
            internal int Tiles, Devices;
            internal float Left, Right, Near, Far;
            internal bool Used => Tiles + Devices > 0;

            internal void Include(float x, float z, float width, float depth)
            {
                float halfX = width / 2, halfZ = depth / 2;
                Left = Used ? Math.Min(Left, x - halfX) : x - halfX;
                Right = Used ? Math.Max(Right, x + halfX) : x + halfX;
                Near = Used ? Math.Min(Near, z - halfZ) : z - halfZ;
                Far = Used ? Math.Max(Far, z + halfZ) : z + halfZ;
            }
        }

        private readonly Level[] levels = new Level[CourseLayout.MaxHeight - CourseLayout.MinHeight + 1];
        private CourseLayout source;
        private int tileCount, deviceCount;
        internal Level At(int height) => levels[height - CourseLayout.MinHeight];

        internal void Refresh(CourseLayout map)
        {
            if (map == source && map.Tiles.Count == tileCount && map.Devices.Count == deviceCount) return;
            source = map;
            tileCount = map.Tiles.Count;
            deviceCount = map.Devices.Count;
            Array.Clear(levels, 0, levels.Length);
            if (!map.IsCustom) return;
            foreach (var tile in map.Tiles)
            {
                ref var level = ref levels[tile.Height - CourseLayout.MinHeight];
                level.Include(tile.X, tile.Z, tile.Width, tile.Depth);
                level.Tiles++;
            }
            foreach (var device in map.Devices)
            {
                int height = (int)Math.Ceiling(device.Position.Y);
                ref var entry = ref levels[height - CourseLayout.MinHeight];
                entry.Include(device.Position.X, device.Position.Z, 0, 0);
                entry.Devices++;
                if (device.Kind != DeviceKind.TeleportPortal) continue;
                int other = (int)Math.Ceiling(device.Exit.Y);
                ref var exit = ref levels[other - CourseLayout.MinHeight];
                exit.Include(device.Exit.X, device.Exit.Z, 0, 0);
                if (other != height) exit.Devices++;
            }
        }

        internal int Adjacent(int height, bool up, int minimum)
        {
            int step = up ? 1 : -1;
            for (int i = height + step; i >= minimum && i <= CourseLayout.MaxHeight; i += step)
                if (At(i).Used) return i;
            return height;
        }
    }
}
