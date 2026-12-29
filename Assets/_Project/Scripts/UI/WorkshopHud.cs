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
            Text(x, y, width, height, text, size, !active ? Muted : color == Well ? Paper : Ink);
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
            Text(22, 19, 204, 35, layout.IsCustom ? Copy.Editor : Copy.Lab, 21, Gold);
            bool devices = Chip(26, 55, 94, 31, "장치", lab.Tab == Palette.Devices ? Mint : Well);
            bool tiles = Chip(128, 55, 94, 31, "지형", lab.Tab == Palette.Ground ? Mint : Well, layout.IsCustom);
            bool structures = Chip(26, 90, 94, 31, "구조물", lab.Tab == Palette.Structures ? Mint : Well, layout.IsCustom);
            bool decorations = Chip(128, 90, 94, 31, "장식", lab.Tab == Palette.Decorations ? Mint : Well, layout.IsCustom);
            int selected = -1;
            if (lab.Selecting) DrawSelectionPanel(lab);
            else
            {
                for (int i = 0; i < lab.ToolCount; ++i)
                    if (DrawTool(lab, i)) selected = i;
                if (lab.ToolCount == 4)
                {
                    bool decor = lab.Tab == Palette.Decorations;
                    Box(26, 366, 196, 94, Well, 13);
                    Text(26, 370, 196, 27, decor ? "충돌 없는 장식" : "경사로와 계단", 16, Gold);
                    Text(26, 397, 196, 27, decor ? "상판 높이에 자동으로 맞춤" : "화살표 쪽으로 2m 상승", 14, Paper);
                    Text(26, 423, 196, 27, decor ? "빈 공간은 높이 조절 가능" : "R로 오르막 방향 변경", 14, Paper);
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
                bool lower = Chip(26, 584, 42, 42, "−", Well, lab.Height > CourseLayout.MinHeight, 22);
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

            string status = lab.Hint ?? (lab.Transforming ? Copy.PositionHelp : lab.Selecting ? Copy.GroupHelp :
                lab.Tab == Palette.Structures ? Copy.StructureHelp : lab.Tab == Palette.Decorations ? Copy.DecorHelp :
                lab.TerrainTab ? Copy.TerrainHelp : Copy.DeviceHelp);
            if (!build.Choosing)
            {
                status = build.HasTarget && !build.Valid ? build.Reason :
                    build.PickingExit ? BuildText.Exit : build.Kind == DeviceKind.TeleportPortal ? BuildText.Entry :
                    BuildText.Names[(int)build.Kind] + "    ·    " + Copy.DeviceHints[(int)build.Kind];
            }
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

        private bool DrawTool(WorkshopControls lab, int i)
        {
            float y = 126 + i * 58;
            Rect area = new Rect(26, y, 196, 52);
            bool chosen = lab.Tool == i;
            bool hover = area.Contains(Event.current.mousePosition);
            var tint = chosen ? Gold : hover ? Mint : Well;
            Box(area.x, area.y, area.width, area.height, tint, 13);
            Box(31, y + 2, 50, 48, Ink, 10);
            var tile = new CourseTile { Kind = lab.TileAt(i) };
            if (Event.current.type == EventType.Repaint)
            {
                if (lab.Tab == Palette.Structures || lab.Tab == Palette.Decorations)
                    DrawPieceIcon(tile.Kind, new Vector2(56, y + 26));
                else if (lab.TerrainTab)
                {
                    float width = Mathf.Min(38, tile.Width * 3.6f), length = Mathf.Min(38, tile.Depth * 3.6f);
                    Box(56 - width / 2, y + 32 - length / 2, width, length, Muted, 3);
                    Box(56 - width / 2, y + 28 - length / 2, width, length, tile.IsGate ? Gold : Mint, 3);
                    if (tile.IsGate) Text(31, y + 4, 50, 48, i == 4 ? "S" : "F", 19, Ink);
                }
                else
                {
                    var matrix = GUI.matrix;
                    GUI.matrix *= Matrix4x4.TRS(new Vector3(56, y + 26, 0), Quaternion.identity, Vector3.one * .39f);
                    DrawIcon(0, 0, (DeviceKind)i);
                    GUI.matrix = matrix;
                }
            }
            Text(83, y + 2, 138, 24, Copy.Keys[i] + "  " + (lab.TerrainTab ? tile.Label : BuildText.Names[i]),
                15, chosen || hover ? Ink : Paper);
            Text(83, y + 26, 138, 23, lab.TerrainTab ? Copy.TileHints[(int)tile.Kind] : Copy.DeviceHints[i],
                13, chosen || hover ? Ink : Muted);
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
                if (Chip(x + 47, y + 148, 702, 72, Copy.Festival + "    ·    구조물과 장식 예제", Gold, true, 22))
                    Replace(lab, CourseLayout.Festival());
                if (Chip(x + 47, y + 232, 342, 72, Copy.Empty, Mint, true, 22)) Replace(lab, CourseLayout.Empty());
                if (Chip(x + 407, y + 232, 342, 72, Copy.Template, Mint, true, 22)) Replace(lab, CourseLayout.Template());
                if (Chip(x + 47, y + 316, 342, 72, Copy.Sky, Well, true, 22)) Replace(lab, new CourseLayout());
                if (Chip(x + 407, y + 316, 342, 72, Copy.Lab, Well, true, 22)) Replace(lab, CourseLibrary.Showcase());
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
            for (int i = 0; i < CourseLibrary.Slots; i++)
            {
                if (!Chip(x + 43 + (i % 2) * 362, y + 186 + (i / 2) * 74, 348, 58,
                    shelf.Labels[i], Well, saving || shelf.Available[i], 14)) continue;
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
