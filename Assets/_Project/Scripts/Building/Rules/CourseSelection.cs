using System;
using System.Collections.Generic;
using System.Numerics;

namespace WhoPutThatThere
{
    // 선택 순서는 회전 중심에만 쓴다. 저장 및 전송에 쓰는 원래 장치 순서는 바꾸지 않는다.
    public sealed class CourseSelection
    {
        private readonly List<int> tiles = new List<int>();
        private readonly List<int> devices = new List<int>();
        // 순서가 필요한 회전 중심은 목록을 유지하고, 드래그와 매 프레임의 외곽선 검사는 번호로 바로 조회한다.
        private readonly bool[] tileFlags = new bool[CourseLayout.MaxTiles];
        private readonly bool[] deviceFlags = new bool[CourseCodec.MaxDevices];
        internal const int MaxCopies = 16;

        public int TileCount => tiles.Count;
        internal int FirstTile => TileCount == 0 ? -1 : tiles[0];
        public int DeviceCount => devices.Count;
        public int Count => TileCount + DeviceCount;
        public bool HasTile(int i) => (uint)i < tileFlags.Length && tileFlags[i];
        public bool HasDevice(int i) => (uint)i < deviceFlags.Length && deviceFlags[i];

        public void Clear()
        {
            if (TileCount != 0) Array.Clear(tileFlags, 0, tileFlags.Length);
            if (DeviceCount != 0) Array.Clear(deviceFlags, 0, deviceFlags.Length);
            tiles.Clear();
            devices.Clear();
        }

        // 선택 순서도 복구해야 Shift로 추가할 때 기존 회전 중심이 유지된다.
        internal void CopyFrom(CourseSelection source)
        {
            if (source == this) return;
            tiles.Clear();
            devices.Clear();
            tiles.AddRange(source.tiles);
            devices.AddRange(source.devices);
            source.tileFlags.CopyTo(tileFlags, 0);
            source.deviceFlags.CopyTo(deviceFlags, 0);
        }

        private static bool Selectable(CourseLayout source, int index) =>
            source.IsCustom && (uint)index < source.Tiles.Count && !source.Tiles[index].IsGate;

        public bool ToggleTile(CourseLayout source, int index)
        {
            if (!Selectable(source, index) || index >= tileFlags.Length) return false;
            if (tileFlags[index]) tiles.Remove(index);
            else tiles.Add(index);
            tileFlags[index] = !tileFlags[index];
            return true;
        }

        public bool ToggleDevice(CourseLayout source, int index)
        {
            if ((uint)index >= source.Devices.Count || index >= deviceFlags.Length) return false;
            if (deviceFlags[index]) devices.Remove(index);
            else devices.Add(index);
            deviceFlags[index] = !deviceFlags[index];
            return true;
        }

        // 숨은 조각은 삭제·색상 등 다음 명령의 대상에서 뺀다. 포털은 한쪽만 보여도 한 쌍이다.
        internal bool Restrict(CourseLayout source, LayerFilter layers)
        {
            int before = Count;
            for (int i = tiles.Count - 1; i >= 0; --i)
            {
                int index = tiles[i];
                if (Selectable(source, index) && layers.Contains(source.Tiles[index].Height)) continue;
                tileFlags[index] = false;
                tiles.RemoveAt(i);
            }
            for (int i = devices.Count - 1; i >= 0; --i)
            {
                int index = devices[i];
                if ((uint)index < source.Devices.Count && layers.Contains(source.Devices[index])) continue;
                deviceFlags[index] = false;
                devices.RemoveAt(i);
            }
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

        // 기존 단일 이동·복사 호출은 그대로 유지한다. 실제 편집 미리보기에서는 방의 전체 검사를 한 번만 거친다.
        public bool TryTransform(CourseLayout source, bool copy, int dxHalf, int dzHalf, int turns, int dy,
            out CourseLayout candidate, out string reason, float maxHeight = float.PositiveInfinity, bool currentOnly = false) =>
            Compose(source, copy, 1, dxHalf, dzHalf, turns, dy, new LayerFilter(maxHeight, currentOnly),
                out candidate, out reason) && candidate.Validate(out reason);

        internal int CopyLimit(CourseLayout source)
        {
            if (Count == 0) return 0;
            int limit = MaxCopies;
            if (TileCount > 0) limit = Math.Min(limit, (CourseLayout.MaxTiles - source.Tiles.Count) / TileCount);
            if (DeviceCount > 0) limit = Math.Min(limit, (CourseCodec.MaxDevices - source.Devices.Count) / DeviceCount);
            return Math.Max(0, limit);
        }

        // 복사본의 방향은 동일하다. 원본으로부터의 간격만 배수로 계산해 긴 계단도 누적 오차가 없다.
        internal bool Compose(CourseLayout source, bool copy, int copies, int dxHalf, int dzHalf, int turns, int dy,
            LayerFilter layers, out CourseLayout candidate, out string reason)
        {
            candidate = null;
            if (!CheckSelection(source, out reason)) return false;
            if (!float.IsPositiveInfinity(layers.Ceiling))
            {
                reason = "숨긴 층의 조각이나 장치는 다시 선택하세요.";
                foreach (int i in tiles) if (!layers.Contains(source.Tiles[i].Height)) return false;
                foreach (int i in devices) if (!layers.Contains(source.Devices[i])) return false;
            }
            reason = "조각은 1m 단위로 이동하세요.";
            if (TileCount > 0 && ((dxHalf | dzHalf) & 1) != 0) return false;
            reason = "반복 횟수나 남은 공간을 확인하세요. 조각과 장치는 각각 160개까지 놓을 수 있습니다.";
            if (copies < 1 || (copy ? copies > CopyLimit(source) : copies != 1)) return false;
            reason = "복사 간격이 맵 경계를 넘습니다.";
            if (Math.Abs((long)dy) > CourseLayout.MaxHeight - CourseLayout.MinHeight ||
                Math.Abs((long)dxHalf) > (CourseLayout.MaxX - CourseLayout.MinX) * 2 ||
                Math.Abs((long)dzHalf) > (CourseLayout.MaxZ - CourseLayout.MinZ) * 2) return false;

            turns &= 3;
            var pivot = Pivot(source, layers.Ceiling, layers.Single);
            var step = new Vector3(dxHalf * BuildField.Grid, dy, dzHalf * BuildField.Grid);
            candidate = source.Clone(copy ? TileCount * copies : 0, copy ? DeviceCount * copies : 0);
            for (int n = 1; n <= copies; ++n)
            {
                var offset = step * n;
                // 순번은 선택 순서가 아니라 원본 파일 순서를 따른다. 포털의 양 끝도 같은 변환을 사용한다.
                for (int i = 0; i < source.Tiles.Count; ++i)
                {
                    if (!HasTile(i)) continue;
                    var tile = source.Tiles[i];
                    var point = Transform(new Vector3(tile.X, 0, tile.Z), pivot, turns, offset);
                    tile.X = (int)point.X;
                    tile.Z = (int)point.Z;
                    tile.Height += dy * n;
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
            }
            reason = string.Empty;
            return true;
        }
    }
}
