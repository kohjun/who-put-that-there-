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
        internal enum Palette { Devices, Ground, Structures, Decorations, Kinetic, Traps }
        internal Palette Tab { get; private set; }
        internal bool TerrainTab => Tab != Palette.Devices;
        internal int ToolCount => Tab switch
        {
            Palette.Devices => DeviceSpec.Count,
            Palette.Ground => 9,
            Palette.Decorations => 5,
            Palette.Kinetic => 3,
            Palette.Traps => MapTrapRules.Count,
            _ => 6
        };
        internal const int PageSize = 6;
        // 탭마다 마지막에 고른 쪽을 기억한다. 도구 번호는 탭 내부의 절대 번호다.
        private readonly int[] pages = new int[(int)Palette.Traps + 1];
        internal int PageCount => (ToolCount + PageSize - 1) / PageSize;
        internal int FirstTool => pages[(int)Tab] * PageSize;
        internal bool SnapEnabled { get; private set; } = true;
        internal void ToggleSnap() => SnapEnabled = !SnapEnabled;
        internal void SwitchDevices()
        {
            Deselect();
            pages[(int)Tab] = (pages[(int)Tab] + 1) % PageCount;
        }

        internal TileKind TileAt(int slot) => Tab switch
        {
            Palette.Ground when slot >= PageSize => (TileKind)((int)TileKind.RoundIsland + slot - PageSize),
            Palette.Traps => (TileKind)((int)TileKind.Taffy + slot),
            Palette.Kinetic => (TileKind)((int)TileKind.Rotor + slot),
            Palette.Structures => slot < 4 ? (TileKind)((int)TileKind.Ramp + slot) : slot == 4 ? TileKind.Wall : TileKind.Railing,
            Palette.Decorations => slot == 4 ? TileKind.Checkpoint : (TileKind)((int)TileKind.Flag + slot),
            _ => (TileKind)slot
        };
        internal int Tool { get; private set; } = -1;
        internal bool Erasing { get; private set; }
        internal int Height { get; private set; }
        private readonly CourseLayers levels = new CourseLayers();
        internal CourseLayers.Level CurrentLevel
        {
            get { levels.Refresh(Room.Layout); return levels.At(Height); }
        }

        internal int AdjacentHeight(bool up)
        {
            levels.Refresh(Room.Layout);
            return levels.Adjacent(Height, up, MinimumHeight);
        }

        internal void JumpLayer(bool up)
        {
            if (!Room.Layout.IsCustom || SelectionHeld || Transforming) return;
            int next = AdjacentHeight(up);
            if (next == Height) return;
            AdjustHeight(next - Height);
            build.FocusLayer(Height, CurrentLevel);
        }
        private int rotation;
        internal int BrushRotation => rotation;
        internal void RotateBrush()
        {
            rotation = (rotation + 1) % 4;
            build.GetComponent<RaceAudio>()?.Rotate();
        }
        internal int Tint { get; private set; }

        internal void CycleTint()
        {
            Tint = (Tint + 1) % 8;
            if (!Selecting || Transforming || Group.TileCount == 0) return;
            var next = Room.Layout.Clone();
            for (int i = 0; i < next.Tiles.Count; i++)
            {
                if (!Group.HasTile(i)) continue;
                var tile = next.Tiles[i];
                tile.Tint = Tint;
                next.Tiles[i] = tile;
            }
            if (!Edits.Change(next, out string error)) hud.ShowNotice(error);
        }
        private CourseTile brush;
        internal bool GetSizeTarget(out CourseTile tile)
        {
            tile = default;
            if (Selecting)
            {
                if (Transforming || SelectionHeld || Group.Count != 1 || Group.TileCount != 1 ||
                    (uint)Group.FirstTile >= Room.Layout.Tiles.Count) return false;
                tile = Room.Layout.Tiles[Group.FirstTile];
            }
            else if (Tool >= 0 && TerrainTab)
            {
                tile = brush;
                tile.Height = Height;
                tile.Rotation = rotation;
                tile.Tint = Tint;
            }
            else return false;
            return tile.CanResize;
        }

        internal void Resize(int dx, int dz)
        {
            if (!GetSizeTarget(out var tile)) return;
            if (tile.IsShaped) SetShape(tile.Breadth + dx, tile.Length + dz, tile.Bend, tile.Rise);
            else ApplySize(tile, tile.Sized(tile.Breadth + dx, tile.Length + dz));
        }

        internal bool GetShape(out CourseTile tile) => GetSizeTarget(out tile) && tile.IsShaped;

        internal void Bend(int delta)
        {
            if (GetShape(out var tile)) SetShape(tile.Breadth, tile.Length, tile.Bend + delta, tile.Rise);
        }

        internal void Lift(int delta)
        {
            if (GetShape(out var tile)) SetShape(tile.Breadth, tile.Length, tile.Bend, tile.Rise + delta);
        }

        internal void ResetShape()
        {
            if (!GetShape(out var tile)) return;
            var original = CourseTile.At(tile.Kind, tile.X, tile.Z, tile.Height, tile.Rotation, tile.Tint);
            ApplySize(tile, original);
        }

        internal void SetShape(int breadth, int length, int bend, int rise)
        {
            if (GetShape(out var tile)) ApplySize(tile, tile.Shaped(breadth, length, bend, rise));
        }

        private void ApplySize(CourseTile tile, CourseTile resized)
        {
            if (!resized.ValidSize || tile.Equals(resized)) return;
            hud.ClearNotice();
            HideCursor();
            if (!Selecting)
            {
                brush = resized;
                if (Height > MaximumHeight) AdjustHeight(MaximumHeight - Height);
            }
            else
            {
                var next = Room.Layout.Clone();
                // 변경 후에도 장치와 벽이 제 층의 실제 상판에 놓일 때만 편집 이력을 남긴다.
                next.Tiles[Group.FirstTile] = resized;
                if (!Edits.Change(next, out string reason)) hud.ShowNotice(WorkshopText.PlacementError(reason));
            }
        }

        private CourseTile? lastTile;
        private CourseLayout lastLayout;
        private int lastDeviceCount;
        private bool valid, lastSnap;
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
            foreach (var tile in Room.Layout.Tiles)
                if (tile.Kind == TileKind.Start) { Height = tile.Height; break; }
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
            pages[(int)Tab] = index / PageSize;
            if (!TerrainTab)
            {
                build.Select(index);
                return;
            }
            brush = new CourseTile { Kind = TileAt(index) };
            if (Height > MaximumHeight) AdjustHeight(MaximumHeight - Height);
            build.GetComponent<RaceAudio>()?.Select();
            if (brush.IsGate)
            {
                foreach (var tile in Room.Layout.Tiles)
                    if (tile.Kind == brush.Kind)
                    {
                        Height = tile.Height;
                        build.RefreshLayers();
                        rotation = tile.Rotation;
                        Tint = tile.Tint;
                        build.CenterView(new Vector3(tile.X, tile.Height, tile.Z), 22);
                        break;
                    }
            }
        }

        internal int MinimumHeight => TerrainTab && Tool >= 0 && brush.IsGate ? 0 : CourseLayout.MinHeight;
        internal int MaximumHeight => CourseLayout.MaxHeight -
            (TerrainTab && Tool >= 0 && brush.IsShaped ? brush.Rise : 0);
        internal void AdjustHeight(int delta)
        {
            Height = Mathf.Clamp(Height + delta, MinimumHeight, MaximumHeight);
            build.RefreshLayers();
        }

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
            Height = 0;
            foreach (var tile in next.Tiles)
                if (tile.Kind == TileKind.Start) { Height = tile.Height; break; }
            build.Focus(28);
            return true;
        }

        internal void Exit() => game.ExitLab();

        internal bool DialogOpen => hud.DialogOpen;
        internal void Test() => game.ToggleLabPlay();

        internal void CancelTool()
        {
            if (Transforming) StopTransform();
            else if (build.PickingExit) build.Cancel();
            else Deselect();
        }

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
                CancelTool();
                return true;
            }
            if (Room.Layout.IsCustom && (Input.GetKeyDown(KeyCode.LeftBracket) || Input.GetKeyDown(KeyCode.RightBracket)))
            {
                JumpLayer(Input.GetKeyDown(KeyCode.RightBracket));
                return true;
            }
            if (Room.Layout.IsCustom && Input.GetKeyDown(KeyCode.B)) { CycleTint(); return true; }
            if (Room.Layout.IsCustom && (Input.GetKeyDown(KeyCode.PageUp) || Input.GetKeyDown(KeyCode.PageDown)))
            {
                int step = (Input.GetKeyDown(KeyCode.PageUp) ? 1 : -1) * (ShiftHeld ? 10 : 1);
                if (Selecting && Group.TileCount > 0) ShiftHeight(step);
                else AdjustHeight(step);
                return true;
            }
            if (Input.GetKeyDown(KeyCode.V)) { SelectTool(); return true; }
            if (Room.Layout.IsCustom && Input.GetKeyDown(KeyCode.G)) { ToggleSnap(); return true; }
            if (PageCount > 1 && Input.GetKeyDown(KeyCode.Tab)) { SwitchDevices(); return true; }
            if (GetSizeTarget(out var tile))
            {
                if (tile.IsShaped)
                {
                    if (Input.GetKeyDown(KeyCode.K)) { Bend(-1); return true; }
                    if (Input.GetKeyDown(KeyCode.L)) { Bend(1); return true; }
                    if (Input.GetKeyDown(KeyCode.U)) { Lift(-1); return true; }
                    if (Input.GetKeyDown(KeyCode.I)) { Lift(1); return true; }
                    if (Input.GetKeyDown(KeyCode.Backspace)) { ResetShape(); return true; }
                }
                if (Input.GetKeyDown(KeyCode.UpArrow)) { Resize(0, 2); return true; }
                if (Input.GetKeyDown(KeyCode.DownArrow) && tile.Length > tile.MinLength) { Resize(0, -2); return true; }
                if (!tile.IsBarrier && Input.GetKeyDown(KeyCode.RightArrow)) { Resize(2, 0); return true; }
                if (!tile.IsBarrier && Input.GetKeyDown(KeyCode.LeftArrow) && tile.Breadth > tile.MinBreadth) { Resize(-2, 0); return true; }
            }
            if (Selecting && Group.Count > 0)
            {
                if (Input.GetKeyDown(KeyCode.M)) { BeginTransform(false); return true; }
                if (Input.GetKeyDown(KeyCode.C)) { BeginTransform(true); return true; }
                if (Input.GetKeyDown(KeyCode.N)) { BeginTransform(true, 3); return true; }
                if (Copying && (Input.GetKeyDown(KeyCode.Minus) || Input.GetKeyDown(KeyCode.KeypadMinus)))
                {
                    AdjustCopies(-1);
                    return true;
                }
                if (Copying && (Input.GetKeyDown(KeyCode.Equals) || Input.GetKeyDown(KeyCode.Plus) ||
                    Input.GetKeyDown(KeyCode.KeypadPlus)))
                {
                    AdjustCopies(1);
                    return true;
                }
                if (Input.GetKeyDown(KeyCode.Delete)) { if (!Transforming) DeleteGroup(); return true; }
                if (Input.GetKeyDown(KeyCode.R)) { RotateSelection(); return true; }
            }
            if (Input.GetKeyDown(KeyCode.Delete) || Input.GetKeyDown(KeyCode.X)) { Erase(); return true; }
            for (int i = 0; i < PageSize && i + FirstTool < ToolCount; ++i)
                if (Input.GetKeyDown(KeyCode.Alpha1 + i)) { Choose(i + FirstTool); return true; }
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
            if (Input.GetKeyDown(KeyCode.R))
            {
                RotateBrush();
                canClick = false;
            }
            if (!inWorld || (!Erasing && Tool < 0)) { HideCursor(); return true; }
            var ray = build.Lens.ScreenPointToRay(mouse);
            if (ray.direction.y >= -.001f) { HideCursor(); return true; }
            bool click = canClick && Input.GetMouseButtonDown(0);
            if (Erasing) PickErase(ray, click);
            else PickTile(ray, click);
            return true;
        }

        internal void PickTile(Ray ray, bool confirm)
        {
            if (!TerrainTab || Tool < 0 || ray.direction.y >= 0) return;
            int bottom = Height;
            // 장식과 벽·난간은 평평한 상판에 붙인다. 공중 장식은 현재 선택한 높이를 유지한다.
            if (brush.IsProp)
            {
                int i = terrain.Pick(ray, true, build.Ceiling);
                if (i >= 0 && i < Room.Layout.Tiles.Count)
                {
                    var floor = Room.Layout.Tiles[i];
                    if (!floor.IsIncline && !floor.IsGate) bottom = floor.Height;
                }
            }
            float height = bottom + brush.Rise * .5f;
            if (height >= ray.origin.y) { HideCursor(); Hint = UiLanguage.T("배치 높이보다 위에서 내려다보세요.", "Look down from above the target height."); return; }
            var at = ray.GetPoint((height - ray.origin.y) / ray.direction.y);
            // 크기만 복원하면 굽이와 상승량이 사라진다. 전체 조각을 복사한 후 위치만 맞춘다.
            var raw = brush;
            raw.X = Mathf.RoundToInt(at.x);
            raw.Z = Mathf.RoundToInt(at.z);
            raw.Height = bottom;
            raw.Rotation = rotation;
            raw.Tint = Tint;
            var tile = raw;
            bool snapped = SnapEnabled && CourseConnection.TrySnap(Room.Layout, raw, out tile, -1,
                ray.direction.x / ray.direction.y, ray.direction.z / ray.direction.y, build.Ceiling, build.SingleLayer);
            // 광장 위치도 실제로 보이는 영역에서만 이동한다.
            bool onGate = !tile.IsGate || (Mathf.Abs(at.z - tile.Z) <= CourseLayout.GateSize * .5f && Mathf.Abs(at.x - tile.X) <= 1);
            if (lastLayout != Room.Layout || lastSnap != snapped || !lastTile.HasValue || !lastTile.Value.Equals(tile) ||
                lastDeviceCount != Room.Devices.Count)
            {
                lastLayout = Room.Layout;
                lastTile = tile;
                lastSnap = snapped;
                lastDeviceCount = Room.Devices.Count;
                valid = lastLayout.CanPut(tile, out hint);
                if (valid && lastDeviceCount > 0)
                {
                    var candidate = lastLayout.Clone();
                    valid = candidate.Put(tile, out hint) && Room.TryPreviewLayout(candidate, out var resolved, out hint) &&
                        candidate.KeepsDeviceLayers(resolved, out hint);
                }
                if (valid) hint = (snapped ? WorkshopText.Connected : string.Empty) + WorkshopText.Position(tile);
            }
            Hint = !onGate ? WorkshopText.MoveGate : valid ? hint : WorkshopText.PlacementError(hint);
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
                Hint = WorkshopText.DeviceLabel(Room.Devices[EraseDevice]) + WorkshopText.Remove;
                if (!confirm) return;
                var before = Room.Layout.Clone();
                if (Room.RemoveLabDevice(EraseDevice)) Edits.Remember(before);
            }
            else
            {
                int index = Room.Layout.IsCustom ? terrain.Pick(ray, false, build.Ceiling) : -1;
                if (index < 0 || Room.Layout.Tiles[index].IsGate)
                {
                    Hint = WorkshopText.EraseTip;
                    return;
                }
                EraseTile = index;
                Hint = WorkshopText.TileLabel(Room.Layout.Tiles[index]) + WorkshopText.Remove;
                if (!confirm) return;
                var changed = Room.Layout.Clone();
                if (changed.RemoveAt(index) && !Edits.Change(changed, out string reason)) hud.ShowNotice(reason);
            }
            HideCursor();
        }

        private bool Hit(Ray ray, System.Numerics.Vector3 center, DeviceSpec spec, int turn)
        {
            if (!build.Layers.Contains(center.Y) || center.Y >= ray.origin.y) return false;
            var point = ray.GetPoint((center.Y - ray.origin.y) / ray.direction.y);
            return Mathf.Abs(point.x - center.X) <= (turn % 2 == 0 ? spec.Width : spec.Depth) * .5f &&
                   Mathf.Abs(point.z - center.Z) <= (turn % 2 == 0 ? spec.Depth : spec.Width) * .5f;
        }
    }
}
