using UnityEngine;

namespace WhoPutThatThere
{
    // 선택 상태는 편집 카메라에만 속한다. 최종 변경 한 번만 되돌리기 목록과 실제 맵에 반영한다.
    internal sealed partial class WorkshopControls
    {
        internal readonly CourseSelection Group = new CourseSelection();
        internal bool Selecting { get; private set; }
        internal bool Transforming { get; private set; }
        internal bool Copying { get; private set; }
        internal CourseLayout Preview { get; private set; }
        internal bool PreviewValid { get; private set; }
        internal int HoverTile { get; private set; } = -1;
        internal int HoverDevice { get; private set; } = -1;
        private int turns, rise;
        private CourseLayout previewSource;
        private (int x, int z, int turn, int height) lastOffset;
        private static bool ShiftHeld => Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);

        internal void SelectTool()
        {
            Deselect();
            Selecting = true;
        }

        private void HideSelectionCursor()
        {
            HoverTile = HoverDevice = -1;
            previewSource = Preview = null;
            PreviewValid = false;
        }

        internal void StopTransform()
        {
            Transforming = Copying = false;
            turns = rise = 0;
            HideSelectionCursor();
            Hint = null;
        }

        internal void BeginTransform(bool copy)
        {
            if (!Selecting || Group.Count == 0) return;
            StopTransform();
            hud.ClearNotice();
            Transforming = true;
            Copying = copy;
        }

        internal void RotateSelection()
        {
            if (Transforming) turns = (turns + 1) % 4;
            else ApplyAtPivot(1, 0);
        }

        internal void ShiftHeight(int step)
        {
            if (Group.TileCount == 0) return;
            if (Transforming)
            {
                int span = CourseLayout.MaxHeight - CourseLayout.MinHeight;
                rise = Mathf.Clamp(rise + step, -span, span);
            }
            else ApplyAtPivot(0, step);
        }

        private void ApplyAtPivot(int turn, int dy)
        {
            if (!Group.TryTransform(Room.Layout, false, 0, 0, turn, dy, out var next, out var reason) ||
                !Edits.Change(next, out reason))
                hud.ShowNotice(reason);
            else hud.ClearNotice();
            StopTransform();
        }

        internal void DeleteGroup()
        {
            if (Transforming || Group.Count == 0) return;
            if (!Group.TryDelete(Room.Layout, out var next, out var reason) || !Edits.Change(next, out reason))
            {
                hud.ShowNotice(reason);
                return;
            }
            SelectTool();
        }

        // 장치는 충돌체가 없을 수 있다. 어느 쪽 고리를 선택해도 같은 포털 번호를 사용한다.
        private int PickDevice(Ray ray)
        {
            for (int i = Room.Devices.Count - 1; i >= 0; --i)
            {
                var d = Room.Devices[i];
                var spec = Room.Spec(d.Kind);
                if (Hit(ray, d.Position, spec, d.Rotation) ||
                    d.Kind == DeviceKind.TeleportPortal && Hit(ray, d.Exit, spec, d.Rotation))
                    return i;
            }
            return -1;
        }

        internal void AimSelection(Ray ray, bool click, bool additive, bool groundOnly)
        {
            if (!Selecting || ray.direction.y >= 0) return;
            if (Transforming)
            {
                PreviewGroup(ray, click);
                return;
            }
            var source = Room.Layout;
            HoverDevice = groundOnly ? -1 : PickDevice(ray);
            int tile = HoverDevice < 0 && source.IsCustom ? terrain.Pick(ray) : -1;
            HoverTile = (uint)tile < source.Tiles.Count && !source.Tiles[tile].IsGate ? tile : -1;
            Hint = tile >= 0 && HoverTile < 0 ? WorkshopText.Protected :
                HoverDevice >= 0 ? BuildText.Names[(int)source.Devices[HoverDevice].Kind] + WorkshopText.Pick :
                HoverTile >= 0 ? source.Tiles[HoverTile].Label + WorkshopText.Pick : null;

            if (!click) return;
            hud.ClearNotice();
            if (!additive) Group.Clear();
            if (HoverDevice >= 0) Group.ToggleDevice(source, HoverDevice);
            else if (HoverTile >= 0) Group.ToggleTile(source, HoverTile);
        }

        private void PreviewGroup(Ray ray, bool confirm)
        {
            var source = Room.Layout;
            var pivot = Group.Pivot(source);
            float grid = Group.TileCount > 0 ? 1f : BuildField.Grid;
            var hit = ray.GetPoint((pivot.Y + rise - ray.origin.y) / ray.direction.y);
            // 단차 위의 장치를 옮길 때는 커서가 실제로 가리킨 상판에 맞춘다.
            if (Group.TileCount == 0 && Physics.Raycast(ray, out var deck, build.Lens.farClipPlane, 1,
                QueryTriggerInteraction.Ignore)) hit = deck.point;
            int dx = Mathf.RoundToInt((hit.x - pivot.X) / grid) * (grid == 1f ? 2 : 1);
            int dz = Mathf.RoundToInt((hit.z - pivot.Z) / grid) * (grid == 1f ? 2 : 1);
            var key = (dx, dz, turns, rise);
            if (previewSource != source || lastOffset != key)
            {
                previewSource = source;
                lastOffset = key;
                PreviewValid = Group.TryTransform(source, Copying, dx, dz, turns, rise, out var candidate, out var reason);
                Preview = candidate;
                if (PreviewValid)
                {
                    PreviewValid = Room.TryPreviewLayout(candidate, out var resolved, out reason);
                    if (PreviewValid) Preview = resolved;
                }
                Hint = PreviewValid ? WorkshopText.Transform(Copying, dx, dz, turns, rise) : reason;
            }
            if (!confirm || !PreviewValid) return;
            if (!Copying && key == (0, 0, 0, 0)) { StopTransform(); return; }
            if (!Edits.Change(Preview, out string error)) { hud.ShowNotice(error); return; }
            if (Copying)
            {
                // 복제 결과를 이어서 이동하거나 회전할 수 있게 새 번호로 선택을 넘긴다.
                Group.Clear();
                for (int i = source.Tiles.Count; i < Room.Layout.Tiles.Count; i++) Group.ToggleTile(Room.Layout, i);
                for (int i = source.Devices.Count; i < Room.Layout.Devices.Count; i++) Group.ToggleDevice(Room.Layout, i);
            }
            StopTransform();
        }
    }
}
