using UnityEngine;
using Palette = WhoPutThatThere.WorkshopControls.Palette;
using Copy = WhoPutThatThere.WorkshopText;
using static WhoPutThatThere.MultiplayerHud;

namespace WhoPutThatThere
{
    internal sealed partial class BuildHud
    {
        private enum Dialog { Closed, Save, Load, Replace, New, Exit }
        private Dialog dialog;
        private CourseShelf shelf;
        private GUIStyle nameField;
        private string courseName;
        private int saveSlot;
        internal bool DialogOpen => dialog != Dialog.Closed;
        internal void CloseDialog() => dialog = Dialog.Closed;

        internal void RequestSave() => OpenDialog(Dialog.Save);
        internal void RequestExit()
        {
            if (!build.Lab.Edits.Dirty) build.Lab.Exit();
            else OpenDialog(Dialog.Exit);
        }

        private void OpenDialog(Dialog next)
        {
            build.Lab.Deselect();
            dialog = next;
            if (next == Dialog.Save || next == Dialog.Load) shelf = new CourseShelf(build.Lab.Library);
            if (next == Dialog.Save) courseName = build.Room.Layout.Name;
        }

        private bool Chip(float x, float y, float width, float height, string text, Color color,
            bool active = true, int size = 17)
        {
            var rect = new Rect(x, y, width, height);
            bool hover = active && rect.Contains(Event.current.mousePosition);
            Color fill = !active ? Well : hover ? Color.Lerp(color, Paper, .2f) : color;
            Box(x, y, width, height, fill, 13);
            Text(x, y, width, height, text, size, !active ? Muted : color == Well || color == Ink ? Paper : Ink);
            return active && GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }

        private void DrawWorkshop(WorkshopControls lab)
        {
            var layout = build.Room.Layout;
            if (DialogOpen)
            {
                DrawDialog(lab);
                DrawNotice();
                return;
            }

            if (Event.current.type == EventType.Repaint)
            {
                DrawZone();
                if (lab.Selecting) DrawSelection(lab);
                else if (lab.Erasing) HighlightRemoval(lab);
            }

            // 1280 × 720 기준의 편집 화면. 좌측 도구함과 상하단 버튼을 월드 클릭에서 제외한다.
            Box(16, 16, 216, h - 32, Ink, 22);
            Text(22, 19, layout.IsCustom ? 102 : 204, 35, layout.IsCustom ? Copy.Editor : Copy.Lab, 19, Gold);
            if (layout.IsCustom && Chip(128, 21, 94, 29, lab.SnapEnabled ? "연결 켬  G" : "연결 끔  G",
                lab.SnapEnabled ? Mint : Well, !lab.SelectionHeld, 15)) lab.ToggleSnap();
            bool devices = Chip(26, 55, 94, 31, "장치", lab.Tab == Palette.Devices ? Mint : Well);
            bool tiles = Chip(128, 55, 94, 31, "지형", lab.Tab == Palette.Ground ? Mint : Well, layout.IsCustom);
            bool structures = Chip(26, 90, 94, 31, "구조물", lab.Tab == Palette.Structures ? Mint : Well, layout.IsCustom);
            bool decorations = Chip(128, 90, 94, 31, "장식", lab.Tab == Palette.Decorations ? Mint : Well, layout.IsCustom);
            int selected = -1;
            if (lab.Selecting) DrawSelectionPanel(lab);
            else
            {
                int last = Mathf.Min(lab.ToolCount, lab.FirstTool + WorkshopControls.PageSize);
                for (int i = lab.FirstTool; i < last; ++i)
                    if (DrawTool(lab, i)) selected = i;
                if (lab.Tab == Palette.Devices)
                {
                    int pages = (lab.ToolCount + WorkshopControls.PageSize - 1) / WorkshopControls.PageSize;
                    string page = $"{lab.FirstTool / WorkshopControls.PageSize + 1} / {pages}    다음 장치  Tab";
                    if (Chip(26, 422, 196, 39, page, Well)) lab.SwitchDevices();
                }
                else if (lab.GetSizeTarget(out var tile)) DrawDimensions(lab, tile);
                else
                {
                    bool decor = lab.Tab == Palette.Decorations;
                    Box(26, 385, 196, 76, Well, 13);
                    Text(26, 392, 196, 29, decor ? "체크포인트는 평지 위에" : "연결 G   ·   1m 이내", 15, Gold);
                    Text(26, 425, 196, 29, decor ? "바닥을 밟으면 복귀점" : "방향키로 조각 크기 변경", 14, Paper);
                }
            }
            bool select = Chip(26, 474, 94, 45, "선택  V", lab.Selecting ? Gold : Well);
            bool erase = Chip(128, 474, 94, 45, "지우개  X", lab.Erasing ? Red : Well);
            bool undo = Chip(26, 528, 94, 45, "되돌리기", Well, lab.Edits.CanUndo, 16);
            bool redo = Chip(128, 528, 94, 45, "다시 실행", Well, lab.Edits.CanRedo, 16);
            if (lab.Selecting)
                Text(26, 584, 196, 42, "Ctrl+Z   /   Ctrl+Y", 15, Muted);
            else if (lab.TerrainTab)
            {
                bool lower = Chip(26, 584, 42, 42, "−", Well, lab.Height > lab.MinimumHeight, 22);
                Text(70, 584, 108, 42, $"높이 {lab.Height} m", 16, Mint);
                bool raise = Chip(180, 584, 42, 42, "+", Well, lab.Height < CourseLayout.MaxHeight, 22);
                if (lower || raise) lab.AdjustHeight(lower ? -1 : 1);
            }
            else if (Chip(26, 584, 196, 42, "장치 모두 지우기", Well, layout.Devices.Count > 0))
            {
                var cleared = layout.Clone();
                cleared.Devices.Clear();
                lab.Replace(cleared, false);
            }
            bool start = Chip(26, 641, 94, 46, "출발 위치", Well);
            bool overview = Chip(128, 641, 94, 46, "전체 보기", Well);

            float bar = w - 707;
            Box(248, 16, w - 264, 70, Ink, 20);
            Text(264, 20, bar - 278, 34, layout.Name + (lab.Edits.Dirty ? " *" : ""), 16, Paper);
            Text(264, 49, bar - 278, 29,
                $"조각 {(layout.IsCustom ? layout.Tiles.Count.ToString() : "기본")}    ·    장치 {layout.Devices.Count}", 15, Mint);
            bool create = Chip(bar, 27, 104, 48, "새 맵", Well);
            bool load = Chip(bar + 113, 27, 117, 48, "불러오기", Well);
            bool save = Chip(bar + 239, 27, 106, 48, "저장", Mint);
            bool play = Chip(bar + 354, 27, 167, 48, "F5   주행", Gold, true, 20);
            bool leave = Chip(bar + 530, 27, 148, 48, "메인 메뉴", Well);

            if (Chip(248, 94, 122, 36, build.Flying ? "비행 중  F" : "자유 비행  F", build.Flying ? Mint : Ink))
                build.ToggleFlight();
            if (layout.IsCustom)
            {
                if (Chip(377, 94, 129, 36, $"색상  {Copy.Tints[lab.Tint]}  B", Gold, !lab.Transforming, 16)) lab.CycleTint();
                bool sliced = !build.SingleLayer && !float.IsInfinity(build.Ceiling);
                if (Chip(513, 94, 127, 36, "위층 숨김  H", sliced ? Mint : Ink)) build.ToggleLayers();
                if (Chip(647, 94, 127, 36, "현재 층만  J", build.SingleLayer ? Mint : Ink)) build.ToggleLayers(true);
                int lower = lab.AdjacentHeight(false), upper = lab.AdjacentHeight(true);
                bool canJump = !lab.SelectionHeld && !lab.Transforming;
                if (Chip(781, 94, 97, 36, lower == lab.Height ? "[   아래층" : $"[   {lower} m",
                    Ink, canJump && lower != lab.Height, 16)) lab.JumpLayer(false);
                Box(885, 94, 175, 36, Well, 13);
                Text(885, 94, 175, 36, $"{lab.Height} m   ·   PgUp / Dn", 15, Paper);
                if (Chip(1067, 94, 97, 36, upper == lab.Height ? "위층   ]" : $"{upper} m   ]",
                    Ink, canJump && upper != lab.Height, 16)) lab.JumpLayer(true);
                if (Chip(w - 109, 94, 93, 36, mapOpen ? "지도 닫기" : "지도 열기", mapOpen ? Mint : Ink, true, 16))
                    mapOpen = !mapOpen;
                if (mapOpen) DrawMiniMap(layout);
            }

            string status = lab.Hint ?? (lab.Transforming ? Copy.PositionHelp : lab.Selecting ? Copy.GroupHelp :
                lab.Tab == Palette.Structures ? Copy.StructureHelp : lab.Tab == Palette.Decorations ? Copy.DecorHelp :
                lab.TerrainTab ? Copy.TerrainHelp : Copy.DeviceHelp);
            if (!build.Choosing)
            {
                status = build.HasTarget && !build.Valid ? build.Reason :
                    build.PickingExit ? $"{BuildText.Exit}   ·   입구 {build.Entrance.y:0.#}m" :
                    build.Kind == DeviceKind.TeleportPortal ? BuildText.Entry :
                    BuildText.Names[(int)build.Kind] + "    ·    " + Copy.DeviceHints[(int)build.Kind];
            }
            else if (build.SingleLayer && !lab.CurrentLevel.Used && lab.Hint == null && !lab.Transforming)
                status = $"{lab.Height}m는 빈 층입니다. 조각을 놓거나 [ / ] 키로 다른 층을 찾아보세요.    ·    J 전체 층";
            Box(248, h - 100, w - 264, 84, Ink, 20);
            bool invalid = (build.HasTarget && !build.Valid) || (lab.Transforming && lab.Hint != null && !lab.PreviewValid);
            Text(260, h - 96, w - 288, 39, status, 18, invalid ? Red : Mint);
            string keys = lab.Transforming ? Copy.TransformKeys : lab.Selecting ? Copy.SelectKeys : Copy.Camera + "       " + Copy.Place;
            Text(260, h - 57, w - 288, 34, keys, 15, Paper);
            DrawNotice();

            if (devices || tiles || structures || decorations)
                lab.SetTab(devices ? Palette.Devices : tiles ? Palette.Ground : structures ? Palette.Structures : Palette.Decorations);
            else if (selected >= 0) lab.Choose(selected);
            else if (select) lab.SelectTool();
            else if (erase) lab.Erase();
            else if (undo) lab.Undo();
            else if (redo) lab.Redo();
            else if (overview || start) build.Focus(overview ? 55 : 20, overview);
            else if (create) OpenDialog(Dialog.New);
            else if (save) RequestSave();
            else if (load) OpenDialog(Dialog.Load);
            else if (play) lab.Test();
            else if (leave) RequestExit();
        }

        private void DrawDimensions(WorkshopControls lab, CourseTile tile)
        {
            // 조각의 화살표 축이 세로다. R로 회전해도 조정한 길이와 폭을 유지한다.
            if (!tile.IsBarrier)
            {
                if (Chip(26, 384, 38, 36, "−", Well, tile.Breadth > 2, 22)) lab.Resize(-2, 0);
                Text(64, 384, 120, 36, $"가로 {tile.Breadth} m", 16, Gold);
                if (Chip(184, 384, 38, 36, "+", Well, tile.Breadth < CourseTile.MaxSpan, 22)) lab.Resize(2, 0);
            }
            else Text(26, 384, 196, 36, $"고정 높이 {tile.BarrierHeight:0.0} m", 15, Muted);
            if (Chip(26, 425, 38, 36, "−", Well, tile.Length > tile.MinLength, 22)) lab.Resize(0, -2);
            Text(64, 425, 120, 36, $"길이 {tile.Length} m", 16, Gold);
            if (Chip(184, 425, 38, 36, "+", Well, tile.Length < CourseTile.MaxSpan, 22)) lab.Resize(0, 2);
        }

        private bool DrawTool(WorkshopControls lab, int i)
        {
            int key = i - lab.FirstTool;
            float step = lab.TerrainTab ? 42 : 49;
            float y = 126 + key * step;
            Rect area = new Rect(26, y, 196, step - 3);
            bool chosen = lab.Tool == i;
            bool hover = area.Contains(Event.current.mousePosition);
            var tint = chosen ? Gold : hover ? Mint : Well;
            Box(area.x, area.y, area.width, area.height, tint, 11);
            float center = area.center.y;
            Box(30, center - 17, 42, 34, Ink, 8);
            var tile = new CourseTile { Kind = lab.TileAt(i) };
            if (Event.current.type == EventType.Repaint)
            {
                if (lab.Tab == Palette.Structures || lab.Tab == Palette.Decorations)
                    DrawPieceIcon(tile.Kind, new Vector2(51, center));
                else if (lab.TerrainTab)
                {
                    float width = Mathf.Min(32, tile.Width * 3f), length = Mathf.Min(27, tile.Depth * 3f);
                    Box(51 - width / 2, center + 2 - length / 2, width, length, Muted, 3);
                    Box(51 - width / 2, center - 1 - length / 2, width, length, tile.IsGate ? Gold : Mint, 3);
                    if (tile.IsGate) Text(30, center - 17, 42, 34, i == 4 ? "S" : "F", 17, Ink);
                }
                else
                {
                    var matrix = GUI.matrix;
                    GUI.matrix *= Matrix4x4.TRS(new Vector3(51, center, 0), Quaternion.identity, Vector3.one * .34f);
                    DrawIcon(0, 0, (DeviceKind)i);
                    GUI.matrix = matrix;
                }
            }
            Text(74, center - 19, 146, 21, Copy.Keys[key] + "  " + (lab.TerrainTab ? tile.Label : BuildText.Names[i]),
                15, chosen || hover ? Ink : Paper);
            Text(74, center, 146, 19, lab.TerrainTab ? Copy.TileHints[(int)tile.Kind] : Copy.DeviceHints[i],
                12, chosen || hover ? Ink : Muted);
            return GUI.Button(area, GUIContent.none, GUIStyle.none);
        }

        private static void DrawPieceIcon(TileKind kind, Vector2 center)
        {
            float x = center.x, y = center.y;
            if (kind == TileKind.Ramp || kind == TileKind.Stairs)
            {
                for (int i = 0; i < 4; ++i)
                    Box(x - 16 + i * 8, y + 7 - i * 7, 8, 6 + i * 7, Mint, 1);
                if (kind == TileKind.Ramp)
                    Line(center + new Vector2(-17, 8), center + new Vector2(16, -17), Gold, 5);
            }
            else if (kind == TileKind.Truss)
            {
                for (int i = 0; i < 4; ++i)
                    Line(center + new Vector2(-18 + 9 * i, i % 2 == 0 ? -8 : 8),
                        center + new Vector2(-9 + 9 * i, i % 2 == 0 ? 8 : -8), Gold, 3);
                Box(x - 19, y - 11, 38, 5, Mint, 2);
                Box(x - 19, y + 6, 38, 5, Mint, 2);
            }
            else if (kind == TileKind.Piston)
            {
                Box(x - 7, y - 10, 14, 21, Paper, 3);
                Box(x - 13, y - 15, 26, 8, Gold, 3);
                Box(x - 13, y + 8, 26, 8, Mint, 3);
            }
            else if (kind == TileKind.Wall || kind == TileKind.Railing || kind == TileKind.Checkpoint)
            {
                if (kind == TileKind.Wall) Box(x - 14, y - 10, 28, 21, Mint, 3);
                Color color = kind == TileKind.Checkpoint ? Mint : Gold;
                Box(x - 17, y - 12, 34, 4, color, 2);
                for (int side = -1; side <= 1; side += 2) Box(x + side * 14 - 2, y - 12, 4, 25, Paper, 1);
                if (kind == TileKind.Checkpoint)
                {
                    Line(center + new Vector2(-7, 3), center + new Vector2(-2, 8), Mint, 3);
                    Line(center + new Vector2(-2, 8), center + new Vector2(7, -3), Mint, 3);
                }
                else Box(x - 13, y, 26, 3, color, 1);
            }
            else if (kind == TileKind.Flag)
            {
                Box(x - 10, y - 15, 4, 32, Paper, 2);
                Box(x - 6, y - 13, 20, 14, Red, 3);
                Box(x - 3, y - 9, 6, 6, Gold, 2);
            }
            else if (kind == TileKind.Sign)
            {
                Box(x - 2, y - 3, 4, 20, Paper, 1);
                Arrow(center + new Vector2(-15, -5), center + new Vector2(15, -5), Gold);
            }
            else if (kind == TileKind.Pinwheel)
            {
                Box(x - 2, y, 4, 17, Paper, 1);
                for (int i = 0; i < 4; i++)
                    Dot(new Vector2(x + (i % 2 == 0 ? 7 : -7), y + (i < 2 ? -11 : 3)), 6, i == 0 || i == 3 ? Mint : Red);
                Dot(new Vector2(x, y - 4), 4, Gold);
            }
            else
            {
                Dot(new Vector2(x, y - 5), 13, Red);
                Box(x - 4, y - 17, 8, 23, Gold, 4);
                Box(x - 6, y + 10, 12, 7, Paper, 2);
            }
        }

        private void HighlightRemoval(WorkshopControls lab)
        {
            if (lab.EraseDevice >= 0 && lab.EraseDevice < build.Room.Devices.Count)
            {
                TraceDevice(build.Room.Devices[lab.EraseDevice], Red, true);
            }
            else if (lab.EraseTile >= 0 && lab.EraseTile < build.Room.Layout.Tiles.Count)
                TraceTile(build.Room.Layout.Tiles[lab.EraseTile], Red, true);
        }

        private void DrawNotice()
        {
            if (Time.unscaledTime >= denialUntil) return;
            float y = DialogOpen ? h - 70 : h - 151;
            Box(w / 2 - 310, y, 812, 42, Gold, 15);
            Text(w / 2 - 310, y, 812, 42, denial, 16, Ink);
        }

        private void DrawDialog(WorkshopControls lab)
        {
            Box(0, 0, w, h, Shade, 0);
            float x = w / 2 - 398, y = h / 2 - 251;
            Box(x, y, 796, 502, Ink, 28);
            bool saving = dialog == Dialog.Save;
            string title = dialog switch
            {
                Dialog.Exit => "저장하지 않은 변경이 있습니다",
                Dialog.New => "시작할 맵 선택",
                Dialog.Replace => $"{saveSlot + 1}번 슬롯을 덮어쓸까요?",
                Dialog.Load => "내 맵 불러오기",
                _ => "내 맵 저장"
            };
            Text(x, y + 20, 796, 60, title, 28, Gold);
            if (Chip(x + 300, y + 420, 196, 52, "취소   Esc", Well)) { CloseDialog(); return; }
            if (dialog == Dialog.Exit || dialog == Dialog.Replace)
            {
                bool exit = dialog == Dialog.Exit;
                Text(x, y + 132, 796, 66, exit ? "저장 후 메인 메뉴로 돌아갈 수 있어요." : shelf.Labels[saveSlot], 21, Paper);
                if (Chip(x + 168, y + 252, 460, 55, exit ? "저장 화면 열기" : "덮어쓰기", Mint))
                {
                    if (exit) RequestSave();
                    else Save(lab, true);
                }
                else if (exit && Chip(x + 168, y + 322, 460, 55, "저장하지 않고 나가기", Red)) lab.Exit();
                return;
            }
            if (dialog == Dialog.New)
            {
                Text(x, y + 90, 796, 48, "기존 편집은 되돌릴 수 있습니다. 저장한 파일은 유지됩니다.", 18, Paper);
                if (Chip(x + 47, y + 143, 226, 76, CourseRoutes.ClimbName, Gold)) Replace(lab, CourseRoutes.Climb());
                if (Chip(x + 285, y + 143, 226, 76, CourseRoutes.DescentName, Gold)) Replace(lab, CourseRoutes.Descent());
                if (Chip(x + 523, y + 143, 226, 76, CourseRoutes.StraightName, Gold)) Replace(lab, CourseRoutes.Straight());
                if (Chip(x + 47, y + 233, 226, 76, Copy.Empty, Mint)) Replace(lab, CourseLayout.Empty());
                if (Chip(x + 285, y + 233, 226, 76, Copy.Template, Mint)) Replace(lab, CourseLayout.Template());
                if (Chip(x + 523, y + 233, 226, 76, Copy.Festival, Mint)) Replace(lab, CourseLayout.Festival());
                if (Chip(x + 47, y + 323, 226, 76, Copy.Sky, Well)) Replace(lab, new CourseLayout());
                if (Chip(x + 285, y + 323, 226, 76, CourseRoutes.TowerName, Gold)) Replace(lab, CourseRoutes.Tower());
                if (Chip(x + 523, y + 323, 226, 76, Copy.Lab, Well)) Replace(lab, CourseLibrary.Showcase());
                if (Chip(x + 47, y + 420, 226, 52, "맵 코드 복사", Mint))
                {
                    if (lab.Edits.TryExport(out string code))
                    {
                        GUIUtility.systemCopyBuffer = code;
                        ShowNotice("맵 코드를 복사했습니다. 친구에게 그대로 붙여넣어 보내세요.");
                    }
                    else ShowNotice("지금 만든 맵을 F5로 완주한 뒤 코드를 복사하세요.");
                }
                if (Chip(x + 523, y + 420, 226, 52, "코드 붙여넣기", Mint))
                {
                    if (CourseWorkshop.TryReadCode(GUIUtility.systemCopyBuffer, out var decoded)) Replace(lab, decoded);
                    else ShowNotice("클립보드에 올바른 WPTT4- 맵 코드가 없습니다.");
                }
                return;
            }
            if (saving)
            {
                nameField ??= new GUIStyle(GUI.skin.textField)
                {
                    font = font, fontSize = 21, richText = false, alignment = TextAnchor.MiddleCenter
                };
                courseName = GUI.TextField(new Rect(x + 50, y + 83, 696, 52), courseName,
                    CourseLayout.MaxNameLength, nameField);
            }
            Text(x, y + 137, 796, 40, saving ? "맵 이름을 입력하고 저장할 슬롯을 선택하세요." :
                "불러온 뒤에도 이전 편집으로 되돌릴 수 있습니다.", 17, Paper);
            if (Chip(x + 47, y + 420, 226, 52, "이전 6개", Well)) shelf.Turn(-1);
            if (Chip(x + 523, y + 420, 226, 52, "다음 6개", Well)) shelf.Turn(1);
            for (int j = 0; j < CourseShelf.PageSize; j++)
            {
                int i = shelf.First + j;
                float left = x + 43 + j % 2 * 362, top = y + 186 + j / 2 * 74;
                bool click = Chip(left, top, 348, 58, shelf.Labels[i], Well, saving || shelf.Available[i], 14);
                CourseMiniMap.Draw(new Rect(left + 5, top + 5, 43, 48), shelf.Maps[i]);
                if (!click) continue;
                if (saving)
                {
                    saveSlot = i;
                    if (lab.Library.Exists(i)) dialog = Dialog.Replace;
                    else Save(lab, false);
                }
                else if (!lab.Library.Read(i, out var map, out string reason)) ShowNotice(reason);
                else if (lab.Replace(map, true)) CloseDialog();
                return;
            }
        }

        private void Replace(WorkshopControls lab, CourseLayout next)
        {
            if (lab.Replace(next, false)) CloseDialog();
        }

        private void Save(WorkshopControls lab, bool replace)
        {
            if (!lab.Edits.Save(lab.Library, saveSlot, courseName, replace, out string failure))
            {
                dialog = Dialog.Save;
                ShowNotice(failure);
                return;
            }
            CloseDialog();
            ShowNotice($"{saveSlot + 1}번 슬롯에 저장했습니다. 방을 만들고 ‘맵 선택’에서 불러오세요.");
        }
    }
}
