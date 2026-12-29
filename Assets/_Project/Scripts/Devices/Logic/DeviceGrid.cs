using System;
using System.Collections.Generic;
using System.Numerics;

namespace WhoPutThatThere
{
    // 장치 목록이 확정되는 레이스 시작 시 한 번만 만든다. 움직이는 장치는 왕복 경로 전체를 등록한다.
    internal sealed class DeviceGrid
    {
        internal sealed class Cell
        {
            internal readonly List<int> Contacts = new List<int>();
            internal readonly List<int> Strikes = new List<int>();

            internal void Add(int index, DeviceKind kind)
            {
                if (FactoryHazards.Strikes(kind))
                {
                    Strikes.Add(index);
                    // 지뢰는 밟아 시동하는 단계와 폭발 타격 단계가 모두 필요하다.
                    if (kind != DeviceKind.Mine) return;
                }
                Contacts.Add(index);
            }
        }

        private const int CellSize = 16;
        private const float Padding = 2f;
        private readonly Dictionary<(int, int, int), Cell> cells;
        private readonly Cell all = new Cell();
        private static readonly Cell Empty = new Cell();

        internal DeviceGrid(RoomSession room, IComparer<int> strikeOrder)
        {
            // 작은 목록에서는 전체 검색이 가볍다. 긴 선분을 위한 전체 목록도 같은 순서로 만든다.
            if (room.Devices.Count > 12) cells = new Dictionary<(int, int, int), Cell>();
            for (int i = 0; i < room.Devices.Count; ++i)
            {
                var device = room.Devices[i];
                all.Add(i, device.Kind);
                if (cells != null) Insert(i, device, room.Spec(device.Kind));
            }
            all.Strikes.Sort(strikeOrder);
            if (cells == null) return;
            foreach (var cell in cells.Values)
                if (cell.Strikes.Count > 1) cell.Strikes.Sort(strikeOrder);
        }

        private static int Index(float coordinate) => (int)Math.Floor(coordinate / CellSize);

        private void Insert(int i, in PlacedDevice device, in DeviceSpec spec)
        {
            // 관련 장치의 값만 읽는다. 사용하지 않는 설정값은 장치별 검증 상한이 없다.
            bool travels = device.Kind is DeviceKind.Cannon or DeviceKind.Laser or DeviceKind.Fan or
                DeviceKind.MovingPlatform or DeviceKind.MovingWall or DeviceKind.Punch;
            bool radial = device.Kind is DeviceKind.Pendulum or DeviceKind.RotatingHammer or
                DeviceKind.Mine or DeviceKind.BlackHole;
            var at = device.Position;
            var end = travels ? at + DeviceEffects.Forward(device.Rotation) * spec.Travel : at;
            float arm = radial ? spec.ArmLength : 0;
            // 가로는 회전된 상판과 최대 타격 반경 + 로봇 반경(진자 0.72m + 0.38m)을 포함한다.
            // 세로는 아래로 캡슐 높이, 위로 압축기·지뢰 폭발·진자의 최고점을 넉넉히 포함한다.
            float side = Math.Max(arm, Math.Max(spec.Width, spec.Depth) * .5f) + 1.25f + Padding;
            var min = Vector3.Min(at, end) - new Vector3(side, 2f + Padding, side);
            var max = Vector3.Max(at, end) + new Vector3(side, Math.Max(3f, arm + 1) + Padding, side);
            int xMax = Index(max.X), yMax = Index(max.Y), zMax = Index(max.Z);
            for (int x = Index(min.X); x <= xMax; ++x)
            for (int y = Index(min.Y); y <= yMax; ++y)
            for (int z = Index(min.Z); z <= zMax; ++z)
            {
                var key = (x, y, z);
                if (!cells.TryGetValue(key, out var cell)) cells.Add(key, cell = new Cell());
                cell.Add(i, device.Kind);
            }
        }

        internal Cell At(Vector3 position)
        {
            if (cells == null) return all;
            var key = (Index(position.X), Index(position.Y), Index(position.Z));
            return cells.TryGetValue(key, out var found) ? found : Empty;
        }

        // 한 틱에 각 축 2m까지는 출발 셀의 여유 범위로 선분 전체가 덮인다.
        // 그보다 긴 넉백·보정은 빠르게 건너뛴 중간 장치도 놓치지 않도록 전부 검사한다.
        internal Cell Sweep(Vector3 start, Vector3 end) =>
            cells == null || Math.Abs(start.X - end.X) > Padding || Math.Abs(start.Y - end.Y) > Padding ||
            Math.Abs(start.Z - end.Z) > Padding ? all : At(start);
    }
}
