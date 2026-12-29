using UnityEngine;
using Point = System.Numerics.Vector2;

namespace WhoPutThatThere
{
    // 선택 상태는 편집 카메라에만 속한다. 최종 변경 한 번만 되돌리기 목록과 실제 맵에 반영한다.
    internal sealed partial class WorkshopControls
    {
        internal readonly CourseSelection Group = new CourseSelection();
        internal readonly CourseDrag Drag = new CourseDrag();
        internal bool SelectionHeld => Drag.Held;
        internal CourseSelection VisibleGroup => Drag.Dragging ? Drag.Preview : Group;
        private System.Func<System.Numerics.Vector3, Point> projectCenter;
        internal bool Selecting { get; private set; }
        internal bool Transforming { get; private set; }
        internal bool Copying { get; private set; }
        internal int Copies { get; private set; } = 1;
        internal int CopyLimit => Group.CopyLimit(Room.Layout);
        internal CourseLayout Preview { get; private set; }
        internal bool PreviewValid { get; private set; }
        internal int HoverTile { get; private set; } = -1;
        internal int HoverDevice { get; private set; } = -1;
        private int turns, rise;
        private CourseLayout previewSource;
        private (int x, int z, int turn, int height) lastOffset;
        private bool lastConnected;
        private static bool ShiftHeld => Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);

        internal void FilterSelection(LayerFilter layers)
        {
            HideCursor();
            if (!Selecting) return;
            if (Group.Restrict(Room.Layout, layers)) StopTransform();
        }

        // 높이를 바꿔 확정한 선택은 새 층에서 바로 후속 편집할 수 있게 한다.
        private void FollowSelection(int delta)
        {
            if (delta == 0 || float.IsInfinity(build.Ceiling)) return;
            AdjustHeight(delta);
        }

        internal void SelectTool()
        {
            Deselect();
            Selecting = true;
        }

        private void HideSelectionCursor()
        {
            Drag.Cancel();
            HoverTile = HoverDevice = -1;
            previewSource = Preview = null;
            PreviewValid = false;
        }

        internal void StopTransform()
        {
            Transforming = Copying = false;
            Copies = 1;
            turns = rise = 0;
            HideSelectionCursor();
            Hint = null;
        }

        internal void BeginTransform(bool copy, int copies = 1)
        {
            if (!Selecting || Group.Count == 0 || SelectionHeld) return;
            if (copy && CopyLimit < (copies > 1 ? 2 : 1))
            {
                hud.ShowNotice("복사할 공간이 부족합니다. 조각과 장치는 각각 160개까지 놓을 수 있습니다.");
                return;
            }
            StopTransform();
            hud.ClearNotice();
            Transforming = true;
            Copying = copy;
            if (copy) Copies = Mathf.Clamp(copies, 1, CopyLimit);
        }

        internal void AdjustCopies(int delta)
        {
            if (!Copying) return;
            int count = Mathf.Clamp(Copies + delta, 1, CopyLimit);
            if (count == Copies) return;
            Copies = count;
            // 같은 격자에 있어도 개수가 바뀌면 이전 미리보기를 확정하지 않는다.
            HideCursor();
        }

        internal void RotateSelection()
        {
            if (Transforming)
            {
                turns = (turns + 1) % 4;
                build.GetComponent<RaceAudio>()?.Rotate();
            }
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
            if (!Group.TryTransform(Room.Layout, false, 0, 0, turn, dy, out var next, out var reason,
                build.Ceiling, build.SingleLayer) ||
                !Edits.Change(next, out reason))
                hud.ShowNotice(reason);
            else
            {
                hud.ClearNotice();
                if (turn != 0) build.GetComponent<RaceAudio>()?.Rotate();
                FollowSelection(dy);
            }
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
            int nearest = -1;
            float height = float.NegativeInfinity;
            for (int i = Room.Devices.Count - 1; i >= 0; --i)
            {
                var d = Room.Devices[i];
                var spec = Room.Spec(d.Kind);
                if (d.Position.Y > height && Hit(ray, d.Position, spec, d.Rotation))
                {
                    height = d.Position.Y;
                    nearest = i;
                }
                if (d.Kind == DeviceKind.TeleportPortal && d.Exit.Y > height && Hit(ray, d.Exit, spec, d.Rotation))
                {
                    height = d.Exit.Y;
                    nearest = i;
                }
            }
            if (nearest >= 0 && Room.Layout.IsCustom)
            {
                int above = terrain.Pick(ray, true, build.Ceiling);
                if (above >= 0 && Room.Layout.Tiles[above].Height > height + .15f) return -1;
            }
            return nearest;
        }

        private Point ProjectCenter(System.Numerics.Vector3 center)
        {
            var lens = build.Lens;
            Vector3 screen = lens.WorldToScreenPoint(PlayerMotor.ToUnity(center));
            return screen.z < lens.nearClipPlane || screen.z > lens.farClipPlane
                ? new Point(float.NaN, float.NaN) : new Point(screen.x, screen.y);
        }

        // 입력과 투영은 화면 픽셀 좌표로 비교한다. IMGUI 배율과 Y축 반전은 그릴 때만 적용한다.
        private void UpdateSelectionPointer(bool inWorld, Vector3 mouse, bool canClick)
        {
            if (!inWorld || !canClick)
            {
                HideCursor();
                return;
            }
            bool pressed = Input.GetMouseButtonDown(0);
            bool groundOnly = Input.GetKey(KeyCode.LeftAlt) || Input.GetKey(KeyCode.RightAlt);
            var point = new Point(mouse.x, mouse.y);
            if (pressed && !Transforming)
            {
                float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
                Drag.Begin(Room.Layout, point, Mathf.Max(4f, 6f * scale), ShiftHeld, groundOnly);
                hud.ClearNotice();
            }
            if (!Drag.Held)
            {
                AimSelection(build.Lens.ScreenPointToRay(mouse), pressed && Transforming, ShiftHeld, groundOnly);
                return;
            }
            bool released = Input.GetMouseButtonUp(0);
            if (!released && !Input.GetMouseButton(0))
            {
                HideCursor();
                return;
            }
            Drag.Move(Room.Layout, Group, point, projectCenter ??= ProjectCenter, build.Ceiling, build.SingleLayer);
            if (!Drag.Held) { HideCursor(); return; }
            if (!Drag.Dragging)
            {
                var origin = new Vector3(Drag.Start.X, Drag.Start.Y, 0);
                AimSelection(build.Lens.ScreenPointToRay(origin), released, Drag.Additive, Drag.GroundOnly);
                if (released) Drag.Cancel();
                return;
            }
            HoverTile = HoverDevice = -1;
            Hint = Drag.GroundOnly ? WorkshopText.DragGroundHelp : WorkshopText.DragHelp;
            if (released)
            {
                Drag.Commit(Group);
                Hint = null;
            }
        }

        internal void AimSelection(Ray ray, bool click, bool additive, bool groundOnly)
        {
            if (!Selecting) return;
            if (ray.direction.y >= -.001f) { HideCursor(); return; }
            if (Transforming)
            {
                PreviewGroup(ray, click);
                return;
            }
            var source = Room.Layout;
            int previousDevice = HoverDevice, previousTile = HoverTile;
            HoverDevice = groundOnly ? -1 : PickDevice(ray);
            int tile = HoverDevice < 0 && source.IsCustom ? terrain.Pick(ray, groundOnly, build.Ceiling) : -1;
            HoverTile = (uint)tile < source.Tiles.Count && !source.Tiles[tile].IsGate ? tile : -1;
            if (HoverDevice < 0 && HoverTile < 0)
                Hint = tile >= 0 ? WorkshopText.Protected : null;
            else if (previousDevice != HoverDevice || previousTile != HoverTile)
                Hint = (HoverDevice >= 0 ? WorkshopText.DeviceLabel(source.Devices[HoverDevice]) :
                    source.Tiles[HoverTile].Label) + WorkshopText.Pick;

            if (!click) return;
            hud.ClearNotice();
            if (!additive) Group.Clear();
            if (HoverDevice >= 0) Group.ToggleDevice(source, HoverDevice);
            else if (HoverTile >= 0) Group.ToggleTile(source, HoverTile);
        }

        private void PreviewGroup(Ray ray, bool confirm)
        {
            var source = Room.Layout;
            var pivot = Group.Pivot(source, build.Ceiling, build.SingleLayer);
            float grid = Group.TileCount > 0 ? 1f : BuildField.Grid;
            var hit = ray.GetPoint((pivot.Y + rise - ray.origin.y) / ray.direction.y);
            // 단차 위의 장치를 옮길 때는 커서가 실제로 가리킨 상판에 맞춘다.
            int dy = rise;
            if (Group.TileCount == 0 && Physics.Raycast(ray, out var deck, build.Lens.farClipPlane, 1,
                QueryTriggerInteraction.Ignore))
            {
                hit = deck.point;
                // 선택한 장치만 다른 층으로 옮길 때에는 직접 가리킨 층을 새 기준으로 삼는다.
                if (source.IsCustom) dy = Mathf.RoundToInt(hit.y - pivot.Y);
            }
            // 비행 중 뒤쪽 평면에 생긴 교점으로 보이지 않는 묶음을 확정하지 않는다.
            if (hit.y >= ray.origin.y)
            {
                HideCursor();
                Hint = "배치 높이보다 위에서 내려다보세요.";
                return;
            }
            int dx = Mathf.RoundToInt((hit.x - pivot.X) / grid) * (grid == 1f ? 2 : 1);
            int dz = Mathf.RoundToInt((hit.z - pivot.Z) / grid) * (grid == 1f ? 2 : 1);
            bool connected = false;
            if (SnapEnabled && Group.TileCount == 1)
            {
                int index = Group.FirstTile;
                var tile = source.Tiles[index];
                var raw = tile;
                raw.X += dx / 2;
                raw.Z += dz / 2;
                raw.Rotation = (tile.Rotation + turns) % 4;
                raw.Height += dy;
                connected = CourseConnection.TrySnap(source, raw, out var aligned, Copying ? -1 : index,
                    rise == 0 ? ray.direction.x / ray.direction.y : 0, rise == 0 ? ray.direction.z / ray.direction.y : 0,
                    build.Ceiling, build.SingleLayer);
                if (connected)
                {
                    dx = (aligned.X - tile.X) * 2;
                    dz = (aligned.Z - tile.Z) * 2;
                    if (rise == 0) dy = aligned.Height - tile.Height;
                }
            }
            var key = (dx, dz, turns, dy);
            if (previewSource != source || lastOffset != key || lastConnected != connected)
            {
                previewSource = source;
                lastOffset = key;
                lastConnected = connected;
                PreviewValid = Edits.PreviewGroup(Group, Copying, Copies, dx, dz, turns, dy, build.Layers,
                    out var candidate, out var reason);
                Preview = candidate;
                Hint = PreviewValid ? (connected ? WorkshopText.Connected : string.Empty) +
                    WorkshopText.Transform(Copying, dx, dz, turns, dy, Copies) : reason;
            }
            if (!confirm || !PreviewValid) return;
            if (!Copying && key == (0, 0, 0, 0)) { StopTransform(); return; }
            if (!Edits.Change(Preview, out string error)) { hud.ShowNotice(error); return; }
            if (Copying)
            {
                // 긴 구간 뒤에 바로 다음 구간을 이을 수 있도록 마지막 한 묶음만 선택한다.
                int firstTile = Room.Layout.Tiles.Count - Group.TileCount;
                int firstDevice = Room.Layout.Devices.Count - Group.DeviceCount;
                Group.Clear();
                for (int i = firstTile; i < Room.Layout.Tiles.Count; i++) Group.ToggleTile(Room.Layout, i);
                for (int i = firstDevice; i < Room.Layout.Devices.Count; i++) Group.ToggleDevice(Room.Layout, i);
            }
            FollowSelection(dy * Copies);
            StopTransform();
        }
    }
}
