using UnityEngine;

namespace WhoPutThatThere
{
    // UI, 마우스 좌표와 편집 명령을 연결한다. 변경을 승인하기 전에는 실제 충돌체를 만들지 않는다.
    internal sealed partial class WorkshopControls
    {
        private readonly BuildController build;
        private readonly CourseTerrain terrain;
        private readonly BuildHud hud;
        private readonly LocalMultiplayer game;
        internal readonly CourseWorkshop Edits;
        private RoomSession Room => game.Room;
        internal CourseLibrary Library => game.Library;
        internal enum Palette { Devices, Ground, Structures, Decorations }
        internal Palette Tab { get; private set; }
        internal bool TerrainTab => Tab != Palette.Devices;
        internal int ToolCount => Tab == Palette.Structures || Tab == Palette.Decorations ? 4 : 6;
        internal TileKind TileAt(int slot) => Tab switch
        {
            Palette.Structures => (TileKind)((int)TileKind.Ramp + slot),
            Palette.Decorations => (TileKind)((int)TileKind.Flag + slot),
            _ => (TileKind)slot
        };
        internal int Tool { get; private set; } = -1;
        internal bool Erasing { get; private set; }
        internal int Height { get; private set; }
        private int rotation;
        private CourseTile? lastTile;
        private CourseLayout lastLayout;
        private int lastDeviceCount;
        private bool valid;
        private string hint;
        internal string Hint { get; private set; }
        internal int EraseDevice { get; private set; } = -1;
        internal int EraseTile { get; private set; } = -1;

        internal WorkshopControls(BuildController controller, LocalMultiplayer session, CourseTerrain view,
            CourseWorkshop changes, BuildHud panel)
        {
            build = controller;
            terrain = view;
            hud = panel;
            game = session;
            Edits = changes;
            Tab = Room.Layout.IsCustom ? Palette.Ground : Palette.Devices;
        }

        internal void HideCursor()
        {
            terrain.HidePreview();
            HideSelectionCursor();
            Hint = null;
            EraseDevice = EraseTile = -1;
        }

        internal void Deselect()
        {
            HideCursor();
            build.ClearPreview();
            lastTile = null;
            Erasing = false;
            Selecting = false;
            Group.Clear();
            StopTransform();
            Tool = -1;
            hud.ClearNotice();
        }

        internal void SetTab(Palette tab)
        {
            Deselect();
            Tab = Room.Layout.IsCustom ? tab : Palette.Devices;
        }

        internal void Choose(int index)
        {
            if ((uint)index >= ToolCount) return;
            Deselect();
            Tool = index;
            rotation = 0;
            if (!TerrainTab) build.Select(index);
            else if (TileAt(index) == TileKind.Start) build.Focus(8);
            else if (TileAt(index) == TileKind.Finish) build.Focus(103);
        }

        internal void AdjustHeight(int delta) =>
            Height = Mathf.Clamp(Height + delta, CourseLayout.MinHeight, CourseLayout.MaxHeight);

        internal void Erase()
        {
            Deselect();
            Erasing = true;
        }

        internal void Undo()
        {
            Deselect();
            if (!Edits.Undo(out string error)) hud.ShowNotice(error);
            if (!Room.Layout.IsCustom) Tab = Palette.Devices;
        }

        internal void Redo()
        {
            Deselect();
            if (!Edits.Redo(out string error)) hud.ShowNotice(error);
            if (!Room.Layout.IsCustom) Tab = Palette.Devices;
        }

        internal bool Replace(CourseLayout next, bool loaded)
        {
            if (!Edits.Change(next, out string error, loaded))
            {
                hud.ShowNotice(error);
                return false;
            }
            SetTab(next.IsCustom ? Palette.Ground : Palette.Devices);
            build.Focus(28);
            return true;
        }

        internal void Exit() => game.ExitLab();

        internal bool DialogOpen => hud.DialogOpen;
        internal void Test() => game.ToggleLabPlay();

        internal bool HandleShortcuts()
        {
            if (!Application.isFocused) return false;
            bool escape = Input.GetKeyDown(KeyCode.Escape);
            if (hud.DialogOpen)
            {
                if (escape) hud.CloseDialog();
                return true;
            }
            if (Input.GetKeyDown(KeyCode.F2)) { hud.RequestExit(); return true; }
            if (SelectionHeld)
            {
                if (!escape && !Input.GetMouseButtonDown(1)) return false;
                HideCursor();
                return true;
            }
            if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl))
            {
                if (Input.GetKeyDown(KeyCode.Z)) { if (ShiftHeld) Redo(); else Undo(); }
                else if (Input.GetKeyDown(KeyCode.Y)) Redo();
                else if (Input.GetKeyDown(KeyCode.S)) hud.RequestSave();
                else if (Input.GetKeyDown(KeyCode.D)) BeginTransform(true);
                return true;
            }
            if (Input.GetMouseButtonDown(1) || escape)
            {
                if (Transforming) StopTransform();
                else if (build.PickingExit) build.Cancel();
                else Deselect();
                return true;
            }
            if (Input.GetKeyDown(KeyCode.V)) { SelectTool(); return true; }
            if (Selecting && Group.Count > 0)
            {
                if (Input.GetKeyDown(KeyCode.M)) { BeginTransform(false); return true; }
                if (Input.GetKeyDown(KeyCode.C)) { BeginTransform(true); return true; }
                if (Input.GetKeyDown(KeyCode.Delete)) { if (!Transforming) DeleteGroup(); return true; }
                if (Input.GetKeyDown(KeyCode.R)) { RotateSelection(); return true; }
                if (Input.GetKeyDown(KeyCode.PageUp)) { ShiftHeight(1); return true; }
                if (Input.GetKeyDown(KeyCode.PageDown)) { ShiftHeight(-1); return true; }
            }
            if (Input.GetKeyDown(KeyCode.Delete) || Input.GetKeyDown(KeyCode.X)) { Erase(); return true; }
            for (int i = 0; i < ToolCount; ++i)
                if (Input.GetKeyDown(KeyCode.Alpha1 + i)) { Choose(i); return true; }
            return false;
        }

        internal bool UseTool(bool inWorld, Vector3 mouse, bool canClick)
        {
            if (Selecting)
            {
                UpdateSelectionPointer(inWorld, mouse, canClick);
                return true;
            }
            if (!Erasing && !TerrainTab) return false;
            if (Input.GetKeyDown(KeyCode.R)) { rotation = (rotation + 1) % 4; canClick = false; }
            if (Input.GetKeyDown(KeyCode.PageUp)) { AdjustHeight(1); canClick = false; }
            if (Input.GetKeyDown(KeyCode.PageDown)) { AdjustHeight(-1); canClick = false; }
            if (!inWorld || (!Erasing && Tool < 0)) { HideCursor(); return true; }
            var ray = build.Lens.ScreenPointToRay(mouse);
            if (ray.direction.y >= 0) return true;
            bool click = canClick && Input.GetMouseButtonDown(0);
            if (Erasing) PickErase(ray, click);
            else PickTile(ray, click);
            return true;
        }

        private void PickTile(Ray ray, bool confirm)
        {
            var shape = new CourseTile { Kind = TileAt(Tool) };
            int bottom = shape.IsGate ? 0 : Height;
            // 평평한 상판 위에서는 장식을 해당 높이에 붙이고, 빈 공간에서는 선택한 높이를 유지한다.
            if (shape.IsDecoration)
            {
                int i = terrain.Pick(ray, true);
                if (i >= 0 && i < Room.Layout.Tiles.Count)
                {
                    var floor = Room.Layout.Tiles[i];
                    if (!floor.IsIncline && !floor.IsGate) bottom = floor.Height;
                }
            }
            float height = bottom + shape.Rise * .5f;
            var at = ray.GetPoint((height - ray.origin.y) / ray.direction.y);
            var tile = CourseTile.At(shape.Kind, Mathf.RoundToInt(at.x), Mathf.RoundToInt(at.z), bottom, rotation);
            // 광장 위치도 실제로 보이는 영역에서만 이동한다.
            bool onGate = !tile.IsGate || (Mathf.Abs(at.z - tile.Z) <= CourseLayout.GateSize * .5f && Mathf.Abs(at.x - tile.X) <= 1);
            if (lastLayout != Room.Layout || !lastTile.HasValue || !lastTile.Value.Equals(tile) ||
                lastDeviceCount != Room.Devices.Count)
            {
                lastLayout = Room.Layout;
                lastTile = tile;
                lastDeviceCount = Room.Devices.Count;
                valid = lastLayout.CanPut(tile, out hint);
                if (valid && lastDeviceCount > 0)
                {
                    var candidate = lastLayout.Clone();
                    valid = candidate.Put(tile, out hint) && Room.CanUseLayout(candidate, out hint);
                }
                if (valid) hint = WorkshopText.Position(tile);
            }
            Hint = onGate ? hint : WorkshopText.MoveGate;
            terrain.Preview(tile, valid && onGate);
            if (!confirm || !valid || !onGate) return;
            var changed = Room.Layout.Clone();
            if (!changed.Put(tile, out string error) || !Edits.Change(changed, out error)) hud.ShowNotice(error);
            else HideCursor();
        }

        private void PickErase(Ray ray, bool confirm)
        {
            EraseDevice = EraseTile = -1;
            EraseDevice = PickDevice(ray);
            if (EraseDevice >= 0)
            {
                Hint = BuildText.Names[(int)Room.Devices[EraseDevice].Kind] + WorkshopText.Remove;
                if (!confirm) return;
                var before = Room.Layout.Clone();
                if (Room.RemoveLabDevice(EraseDevice)) Edits.Remember(before);
            }
            else
            {
                int index = Room.Layout.IsCustom ? terrain.Pick(ray) : -1;
                if (index < 0 || Room.Layout.Tiles[index].IsGate)
                {
                    Hint = WorkshopText.EraseTip;
                    return;
                }
                EraseTile = index;
                Hint = Room.Layout.Tiles[index].Label + WorkshopText.Remove;
                if (!confirm) return;
                var changed = Room.Layout.Clone();
                if (changed.RemoveAt(index) && !Edits.Change(changed, out string reason)) hud.ShowNotice(reason);
            }
            HideCursor();
        }

        private static bool Hit(Ray ray, System.Numerics.Vector3 center, DeviceSpec spec, int turn)
        {
            var point = ray.GetPoint((center.Y - ray.origin.y) / ray.direction.y);
            return Mathf.Abs(point.x - center.X) <= (turn % 2 == 0 ? spec.Width : spec.Depth) * .5f &&
                   Mathf.Abs(point.z - center.Z) <= (turn % 2 == 0 ? spec.Depth : spec.Width) * .5f;
        }
    }
}
