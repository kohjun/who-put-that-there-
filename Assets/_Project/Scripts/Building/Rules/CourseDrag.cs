using System;
using System.Numerics;

namespace WhoPutThatThere
{
    // 실제 선택은 마우스를 놓을 때만 교체한다. 미리보기는 드래그 방향과 관계없이 같은 범위를 쓴다.
    public sealed class CourseDrag
    {
        private CourseLayout source;
        private float thresholdSquared;
        public bool Held => source != null;
        public bool Dragging { get; private set; }
        public bool Additive { get; private set; }
        public bool GroundOnly { get; private set; }
        public Vector2 Start { get; private set; }
        public Vector2 Min { get; private set; }
        public Vector2 Max { get; private set; }
        public CourseSelection Preview { get; } = new CourseSelection();

        public void Begin(CourseLayout layout, Vector2 point, float threshold, bool additive, bool groundOnly)
        {
            Cancel();
            source = layout;
            Start = point;
            thresholdSquared = threshold * threshold;
            Additive = additive;
            GroundOnly = groundOnly;
        }

        public void Cancel()
        {
            source = null;
            Dragging = false;
            Preview.Clear();
        }

        public void Move(CourseLayout layout, CourseSelection selected, Vector2 point, Func<Vector3, Vector2> project,
            float maxHeight = float.PositiveInfinity, bool currentOnly = false)
        {
            var layers = new LayerFilter(maxHeight, currentOnly);
            if (!Held) return;
            if (source != layout)
            {
                Cancel();
                return;
            }
            // 작은 손 떨림은 클릭이다. 한 번 상자가 나타났으면 시작점으로 돌아와도 클릭하지 않는다.
            if (!Dragging && Vector2.DistanceSquared(Start, point) < thresholdSquared) return;

            Dragging = true;
            Min = Vector2.Min(Start, point);
            Max = Vector2.Max(Start, point);
            if (Additive)
            {
                Preview.CopyFrom(selected);
                Preview.Restrict(layout, layers);
            }
            else Preview.Clear();
            if (layout.IsCustom)
            {
                for (int i = 0; i < layout.Tiles.Count; i++)
                {
                    var tile = layout.Tiles[i];
                    if (!layers.Contains(tile.Height) || tile.IsGate || (GroundOnly && tile.IsProp) || (Additive && selected.HasTile(i))) continue;
                    var center = new Vector3(tile.X, tile.Height + (tile.Rise + tile.BarrierHeight) * .5f, tile.Z);
                    if (Contains(project(center))) Preview.ToggleTile(layout, i);
                }
            }
            if (GroundOnly) return;
            for (int i = 0; i < layout.Devices.Count; i++)
            {
                if (Additive && selected.HasDevice(i)) continue;
                var device = layout.Devices[i];
                // 양쪽 고리가 동시에 들어와도 한 쌍으로 선택한다.
                if (layers.Contains(device.Position.Y) && Contains(project(device.Position)) ||
                    device.Kind == DeviceKind.TeleportPortal && layers.Contains(device.Exit.Y) && Contains(project(device.Exit)))
                    Preview.ToggleDevice(layout, i);
            }
        }

        private bool Contains(Vector2 point) => point.X >= Min.X && point.X <= Max.X &&
            point.Y >= Min.Y && point.Y <= Max.Y;

        public void Commit(CourseSelection selected)
        {
            if (Dragging) selected.CopyFrom(Preview);
            Cancel();
        }
    }
}
