using System.Collections.Generic;
using System.Numerics;

namespace WhoPutThatThere
{
    // 선택 순서는 회전 중심에만 쓴다. 저장 및 전송에 쓰는 원래 장치 순서는 바꾸지 않는다.
    public sealed class CourseSelection
    {
        private readonly List<int> tiles = new List<int>();
        private readonly List<int> devices = new List<int>();

        public int TileCount => tiles.Count;
        internal int FirstTile => TileCount == 0 ? -1 : tiles[0];
        public int DeviceCount => devices.Count;
        public int Count => TileCount + DeviceCount;
        public bool HasTile(int i) => tiles.Contains(i);
        public bool HasDevice(int i) => devices.Contains(i);

        public void Clear()
        {
            tiles.Clear();
            devices.Clear();
        }

        // 선택 순서도 복구해야 Shift로 추가할 때 기존 회전 중심이 유지된다.
        internal void CopyFrom(CourseSelection source)
        {
            if (source == this) return;
            Clear();
            tiles.AddRange(source.tiles);
            devices.AddRange(source.devices);
        }

        private static bool Selectable(CourseLayout source, int index) =>
            source.IsCustom && (uint)index < source.Tiles.Count && !source.Tiles[index].IsGate;

        public bool ToggleTile(CourseLayout source, int index)
        {
            if (!Selectable(source, index)) return false;
            if (!tiles.Remove(index)) tiles.Add(index);
            return true;
        }

        public bool ToggleDevice(CourseLayout source, int index)
        {
            if ((uint)index >= source.Devices.Count) return false;
            if (!devices.Remove(index)) devices.Add(index);
            return true;
        }

        // 숨은 조각은 삭제·색상 등 다음 명령의 대상에서 뺀다. 포털은 한쪽만 보여도 한 쌍이다.
        internal bool Restrict(CourseLayout source, LayerFilter layers)
        {
            int before = Count;
            for (int i = tiles.Count - 1; i >= 0; --i)
                if (!Selectable(source, tiles[i]) || !layers.Contains(source.Tiles[tiles[i]].Height)) tiles.RemoveAt(i);
            for (int i = devices.Count - 1; i >= 0; --i)
                if ((uint)devices[i] >= source.Devices.Count || !layers.Contains(source.Devices[devices[i]])) devices.RemoveAt(i);
            return Count != before;
        }

        public Vector3 Pivot(CourseLayout source, float maxHeight = float.PositiveInfinity, bool currentOnly = false)
        {
            if (TileCount > 0 && Selectable(source, tiles[0]))
            {
                var tile = source.Tiles[tiles[0]];
                return new Vector3(tile.X, tile.Height + tile.Rise * .5f, tile.Z);
            }
            if (DeviceCount == 0 || (uint)devices[0] >= source.Devices.Count) return Vector3.Zero;
            var device = source.Devices[devices[0]];
            var layers = new LayerFilter(maxHeight, currentOnly);
            return device.Kind == DeviceKind.TeleportPortal && !layers.Contains(device.Position.Y) &&
                layers.Contains(device.Exit.Y) ? device.Exit : device.Position;
        }

        private bool CheckSelection(CourseLayout source, out string reason)
        {
            reason = "지형이나 장치를 먼저 선택하세요.";
            if (Count == 0) return false;
            reason = "코스가 바뀌었습니다. 다시 선택하세요.";
            foreach (int i in tiles)
                if (!Selectable(source, i)) return false;
            foreach (int i in devices)
                if ((uint)i >= source.Devices.Count) return false;
            reason = string.Empty;
            return true;
        }

        public bool TryDelete(CourseLayout source, out CourseLayout candidate, out string reason)
        {
            candidate = null;
            if (!CheckSelection(source, out reason)) return false;
            candidate = source.Clone();
            for (int i = source.Tiles.Count - 1; i >= 0; --i)
                if (HasTile(i)) candidate.Tiles.RemoveAt(i);
            for (int i = source.Devices.Count - 1; i >= 0; --i)
                if (HasDevice(i)) candidate.Devices.RemoveAt(i);
            return candidate.Validate(out reason);
        }

        // 격자 정밀도를 유지하려고 회전에 삼각함수를 쓰지 않는다. +90도는 +Z에서 +X 방향이다.
        private static Vector3 Transform(Vector3 point, Vector3 pivot, int turns, Vector3 offset)
        {
            float x = point.X - pivot.X, z = point.Z - pivot.Z;
            for (int i = 0; i < turns; ++i) (x, z) = (z, -x);
            return new Vector3(pivot.X + x + offset.X, point.Y + offset.Y, pivot.Z + z + offset.Z);
        }

        // 잘못된 위치도 빨간 미리보기를 그릴 수 있게 후보를 돌려준다.
        // 후보가 유효해도 장치 간격·지지면·높이는 RoomSession에서 다시 검사한 뒤 한 번에 반영한다.
        public bool TryTransform(CourseLayout source, bool copy, int dxHalf, int dzHalf, int turns, int dy,
            out CourseLayout candidate, out string reason, float maxHeight = float.PositiveInfinity, bool currentOnly = false)
        {
            candidate = null;
            if (!CheckSelection(source, out reason)) return false;
            reason = "조각은 1m 단위로 이동하세요.";
            if (TileCount > 0 && ((dxHalf | dzHalf) & 1) != 0) return false;
            if (copy)
            {
                reason = "조각과 장치는 각각 최대 160개까지 배치할 수 있습니다.";
                if (source.Tiles.Count + TileCount > CourseLayout.MaxTiles ||
                    source.Devices.Count + DeviceCount > CourseCodec.MaxDevices) return false;
            }

            turns &= 3;
            var pivot = Pivot(source, maxHeight, currentOnly);
            var offset = new Vector3(dxHalf * BuildField.Grid, dy, dzHalf * BuildField.Grid);
            candidate = source.Clone();
            for (int i = 0; i < source.Tiles.Count; ++i)
            {
                if (!HasTile(i)) continue;
                var tile = source.Tiles[i];
                var point = Transform(new Vector3(tile.X, 0, tile.Z), pivot, turns, offset);
                tile.X = (int)point.X;
                tile.Z = (int)point.Z;
                tile.Height += dy;
                tile.Rotation = (tile.Rotation + turns) % 4;
                if (copy) candidate.Tiles.Add(tile);
                else candidate.Tiles[i] = tile;
            }
            for (int i = 0; i < source.Devices.Count; ++i)
            {
                if (!HasDevice(i)) continue;
                var device = source.Devices[i];
                device.Position = Transform(device.Position, pivot, turns, offset);
                if (device.Kind == DeviceKind.TeleportPortal)
                    device.Exit = Transform(device.Exit, pivot, turns, offset);
                device.Rotation = (device.Rotation + turns) % 4;
                if (copy) candidate.Devices.Add(device);
                else candidate.Devices[i] = device;
            }
            return candidate.Validate(out reason);
        }
    }
}
