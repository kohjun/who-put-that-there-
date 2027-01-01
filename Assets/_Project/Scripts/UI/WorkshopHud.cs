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
        internal void CloseDialog()
        {
            // 덮어쓰기를 취소해도 이름과 현재 페이지는 잃지 않는다.
            if (dialog == Dialog.Replace) { ClearNotice(); dialog = Dialog.Save; }
            else FinishDialog();
        }

        private void FinishDialog()
        {
            dialog = Dialog.Closed;
            shelf = null;
            ClearNotice();
        }

        internal void RequestSave() => OpenDialog(Dialog.Save);
        internal void RequestExit()
        {
            if (!build.Lab.Edits.Dirty) build.Lab.Exit();
            else OpenDialog(Dialog.Exit);
        }

        private void OpenDialog(Dialog next)
        {
            ClearNotice();
            build.Lab.Deselect();
            dialog = next;
            if (next == Dialog.Save || next == Dialog.Load) shelf = new CourseShelf(build.Lab.Library);
            if (next == Dialog.Save) courseName = build.Room.Layout.Name;
        }

        private bool Chip(float x, float y, float width, float height, string text, Color color,
            bool active = true, int size = 18, bool sound = true)
        {
            var rect = new Rect(x, y, width, height);
            buttonArt.Button(rect, color, active);
            if (!string.IsNullOrEmpty(text))
                Text(x, y, width, height, text, size, active ? Ink : Muted);
            // 비활성 도구도 ID를 소비해야 편집 상태가 바뀐 프레임에 탭 클릭이 이웃 버튼으로 넘어가지 않는다.
            bool previous = GUI.enabled;
            GUI.enabled = previous && active;
            try
            {
                if (!GUI.Button(rect, GUIContent.none, GUIStyle.none)) return false;
                if (sound) build.GetComponent<RaceAudio>()?.Select();
                return true;
            }
            finally { GUI.enabled = previous; }
        }

        // 선택하거나 배치 중일 때만 상태 줄을 그린다. 비어 있는 하단은 월드 클릭을 받는다.
        private bool WorkshopStatusVisible(WorkshopControls lab) =>
            lab.Tool >= 0 || lab.Selecting || lab.Erasing || !build.Choosing ||
            Time.unscaledTime < denialUntil || (build.SingleLayer && !lab.CurrentLevel.Used);

        private void DrawWorkshop(WorkshopControls lab)
        {
            var layout = build.Room.Layout;
            if (DialogOpen)
            {
                DrawDialog(lab);
                return;
            }

            if (Event.current.type == EventType.Repaint)
            {
                DrawZone();
                if (lab.Selecting) DrawSelection(lab);
                else if (lab.Erasing) HighlightRemoval(lab);
            }

            // 1280 × 720 기준의 편집 화면. 좌측 도구함과 상하단 버튼을 월드 클릭에서 제외한다.
            ToyUi.Gauge(16, 16, 216, h - 32, Cloud, 22);
            Text(28, 19, layout.IsCustom ? 96 : 192, 35, layout.IsCustom ? Copy.Editor : Copy.Lab, 18, Ink,
                TextAnchor.MiddleLeft);
            if (layout.IsCustom && Chip(128, 21, 94, 29, lab.SnapEnabled ? UiLanguage.T("연결 켬", "Snap on") : UiLanguage.T("연결 끔", "Snap off"),
                lab.SnapEnabled ? Mint : Well, !lab.SelectionHeld, 16)) lab.ToggleSnap();
            bool devices = Chip(26, 55, 62, 31, UiLanguage.T("장치", "Devices"), lab.Tab == Palette.Devices ? Mint : Well, true, 16);
            bool tiles = Chip(93, 55, 60, 31, UiLanguage.T("지형", "Terrain"), lab.Tab == Palette.Ground ? Mint : Well, layout.IsCustom, 16);
            bool kinetic = Chip(158, 55, 64, 31, UiLanguage.T("움직임", "Motion"), lab.Tab == Palette.Kinetic ? Mint : Well, layout.IsCustom, 16);
            bool structures = Chip(26, 90, 62, 31, UiLanguage.T("구조물", "Parts"), lab.Tab == Palette.Structures ? Mint : Well, layout.IsCustom, 16);
            bool decorations = Chip(93, 90, 60, 31, UiLanguage.T("장식", "Decor"), lab.Tab == Palette.Decorations ? Mint : Well, layout.IsCustom, 16);
            bool traps = Chip(158, 90, 64, 31, UiLanguage.T("함정", "Traps"), lab.Tab == Palette.Traps ? Mint : Well, layout.IsCustom, 16);
            int selected = -1;
            if (lab.Selecting) DrawSelectionPanel(lab);
            else
            {
                int last = Mathf.Min(lab.ToolCount, lab.FirstTool + WorkshopControls.PageSize);
                for (int i = lab.FirstTool; i < last; ++i)
                    if (DrawTool(lab, i)) selected = i;
                if (lab.PageCount > 1)
                {
                    if (lab.Tab == Palette.Ground) DrawGroundPanel(lab);
                    int current = lab.FirstTool / WorkshopControls.PageSize + 1;
                    string page = BuildText.Page(current, lab.PageCount) + UiLanguage.T("    다음", "    Next");
                    if (Chip(26, 422, 196, 39, page, Well, true, 16)) lab.SwitchDevices();
                }
                else if (lab.Tab == Palette.Kinetic) DrawMotionGuide(lab);
                else if (lab.GetSizeTarget(out var tile)) DrawDimensions(lab, tile);
                else
                {
                    bool decor = lab.Tab == Palette.Decorations;
                    Text(26, 392, 196, 29, decor ? UiLanguage.T("체크포인트는 평지 위에", "Use a flat deck") : UiLanguage.T("1m 안에서 연결", "Snap within 1 m"), 16, Ink);
                    if (decor) Text(26, 425, 196, 29, UiLanguage.T("바닥을 밟으면 복귀점", "Touch to set respawn"), 16, Muted);
                }
            }
            bool select = Chip(26, 474, 94, 45, UiLanguage.T("선택", "Select"), lab.Selecting ? Mint : Well);
            bool erase = Chip(128, 474, 94, 45, UiLanguage.T("지우개", "Erase"), lab.Erasing ? Coral : Well);
            bool undo = Chip(26, 528, 94, 45, UiLanguage.T("되돌리기", "Undo"), Well, lab.Edits.CanUndo, 16);
            bool redo = Chip(128, 528, 94, 45, UiLanguage.T("다시 실행", "Redo"), Well, lab.Edits.CanRedo, 16);
            if (!lab.Selecting && lab.TerrainTab)
            {
                bool lower = Chip(26, 584, 42, 42, "−", Well, lab.Height > lab.MinimumHeight, 20);
                Text(70, 584, 108, 42, $"{UiLanguage.T("높이 ", "Height ")}{lab.Height} m", 16, Teal);
                bool raise = Chip(180, 584, 42, 42, "+", Well, lab.Height < lab.MaximumHeight, 20);
                if (lower || raise) lab.AdjustHeight(lower ? -1 : 1);
            }
            else if (!lab.Selecting && Chip(26, 584, 196, 42, UiLanguage.T("장치 모두 지우기", "Clear all devices"), Well, layout.Devices.Count > 0))
            {
                var cleared = layout.Clone();
                cleared.Devices.Clear();
                lab.Replace(cleared, false);
            }
            bool start = Chip(26, 641, 94, 46, UiLanguage.T("출발점 보기", "View start"), Well);
            bool overview = Chip(128, 641, 94, 46, UiLanguage.T("전체 보기", "Overview"), Well);

            float bar = w - 646;
            ToyUi.Gauge(248, 16, w - 264, 70, Cloud, 20);
            Text(268, 16, bar - 286, 70, Copy.MapSummary(layout, lab.Edits.Dirty), 16, Muted, TextAnchor.MiddleLeft);
            bool create = Chip(bar, 27, 88, 48, UiLanguage.T("새 맵", "New"), Well);
            bool load = Chip(bar + 98, 27, 105, 48, UiLanguage.T("불러오기", "Open"), Well);
            bool save = Chip(bar + 213, 27, 96, 48, UiLanguage.T("저장", "Save"), Well);
            bool leave = Chip(bar + 319, 27, 136, 48, UiLanguage.T("메인 메뉴로", "Main menu"), Well);
            bool play = Chip(bar + 465, 27, 152, 48, UiLanguage.T("시험 주행", "Test run"), Gold, true, 20);

            if (Chip(248, 94, 122, 36, build.Flying ? UiLanguage.T("비행 중", "Flying") : UiLanguage.T("자유 비행", "Fly"), build.Flying ? Mint : Well))
                build.ToggleFlight();
            if (layout.IsCustom)
            {
                if (Chip(377, 94, 129, 36, $"{UiLanguage.T("색상  ", "")}{Copy.Tints[lab.Tint]}", Well, !lab.Transforming, 16)) lab.CycleTint();
                bool sliced = !build.SingleLayer && !float.IsInfinity(build.Ceiling);
                if (Chip(513, 94, 127, 36, sliced ? UiLanguage.T("위층 보기", "Show upper") : UiLanguage.T("위층 숨기기", "Hide upper"), sliced ? Mint : Well)) build.ToggleLayers();
                if (Chip(647, 94, 127, 36, build.SingleLayer ? UiLanguage.T("모든 층 보기", "All floors") : UiLanguage.T("현재 층만", "One floor"), build.SingleLayer ? Mint : Well)) build.ToggleLayers(true);
                int lower = lab.AdjacentHeight(false), upper = lab.AdjacentHeight(true);
                bool canJump = !lab.SelectionHeld && !lab.Transforming;
                Box(781, 94, 383, 36, Paper, 11);
                if (Chip(781, 94, 97, 36, lower == lab.Height ? UiLanguage.T("아래층", "Down") : $"{lower} m",
                    Well, canJump && lower != lab.Height, 16)) lab.JumpLayer(false);
                Text(885, 94, 175, 36, $"{UiLanguage.T("현재 층", "Floor")}   {lab.Height} m", 16, Ink);
                if (Chip(1067, 94, 97, 36, upper == lab.Height ? UiLanguage.T("위층", "Up") : $"{upper} m",
                    Well, canJump && upper != lab.Height, 16)) lab.JumpLayer(true);
                if (Chip(w - 109, 94, 93, 36, mapOpen ? UiLanguage.T("지도 닫기", "Hide map") : UiLanguage.T("지도 열기", "Map"), mapOpen ? Mint : Well, true, 16))
                    mapOpen = !mapOpen;
                if (mapOpen) DrawMiniMap(layout);
            }

            if (Event.current.type == EventType.Repaint && WorkshopStatusVisible(lab))
                DrawWorkshopStatus(lab);

            if (devices || tiles || kinetic || structures || decorations || traps)
                lab.SetTab(devices ? Palette.Devices : tiles ? Palette.Ground : kinetic ? Palette.Kinetic :
                    structures ? Palette.Structures : traps ? Palette.Traps : Palette.Decorations);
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

        private void DrawWorkshopStatus(WorkshopControls lab)
        {
            string status = lab.Hint ?? (lab.Erasing ? Copy.EraseTip : lab.Transforming ? Copy.PositionHelp : lab.Selecting ? Copy.GroupHelp :
                lab.Tab == Palette.Structures ? Copy.StructureHelp : lab.Tab == Palette.Decorations ? Copy.DecorHelp :
                lab.Tab == Palette.Traps ? Copy.TrapHelp : lab.Tab == Palette.Kinetic ? Copy.KineticHelp :
                !lab.TerrainTab ? Copy.DeviceHelp : lab.FirstTool == 0 ? Copy.TerrainHelp : Copy.ShapeHelp);
            if (!build.Choosing)
            {
                status = build.HasTarget && !build.Valid ? build.Reason :
                    build.PickingExit ? $"{BuildText.Exit}    {UiLanguage.T("입구 ", "Entry ")}{build.Entrance.y:0.#}m" :
                    build.Kind == DeviceKind.TeleportPortal ? BuildText.Entry :
                    BuildText.Names[(int)build.Kind] + "    " + Copy.DeviceHints[(int)build.Kind];
            }
            else if (build.SingleLayer && !lab.CurrentLevel.Used && lab.Hint == null && !lab.Transforming)
                status = UiLanguage.English ? $"No pieces at {lab.Height} m." : $"{lab.Height} m는 빈 층입니다.";
            else if (lab.Hint == null && lab.GetShape(out var shape))
                status = Copy.ShapeRule(shape);
            ToyUi.Gauge(248, h - 60, w - 264, 44, Paper, 16);
            bool invalid = (build.HasTarget && !build.Valid) || (lab.Transforming && lab.Hint != null && !lab.PreviewValid);
            bool notice = Time.unscaledTime < denialUntil;
            Text(268, h - 60, w - 304, 44, notice ? denial : status, 18,
                notice ? Honey : invalid ? Danger : Ink, TextAnchor.MiddleLeft);
        }

        private void DrawDimensions(WorkshopControls lab, CourseTile tile)
        {
            // 조각의 화살표 축이 세로다. R로 회전해도 조정한 길이와 폭을 유지한다.
            if (!tile.IsBarrier)
            {
                if (Chip(26, 384, 38, 36, "−", Well, tile.Breadth > 2, 20)) lab.Resize(-2, 0);
                Text(64, 384, 120, 36, $"{UiLanguage.T("가로 ", "Width ")}{tile.Breadth} m", 16, Honey);
                if (Chip(184, 384, 38, 36, "+", Well, tile.Breadth < CourseTile.MaxSpan, 20)) lab.Resize(2, 0);
            }
            else Text(26, 384, 196, 36, $"{UiLanguage.T("고정 높이 ", "Fixed height ")}{tile.BarrierHeight:0.0} m", 16, Muted);
            if (Chip(26, 425, 38, 36, "−", Well, tile.Length > tile.MinLength, 20)) lab.Resize(0, -2);
            Text(64, 425, 120, 36, $"{UiLanguage.T("길이 ", "Length ")}{tile.Length} m", 16, Honey);
            if (Chip(184, 425, 38, 36, "+", Well, tile.Length < CourseTile.MaxSpan, 20)) lab.Resize(0, 2);
        }

        internal static Rect ToolRow(int key, bool terrain)
        {
            float step = terrain ? 42 : 49;
            return new Rect(26, 128 + key * step, 196, step - 4);
        }

        private bool DrawTool(WorkshopControls lab, int i)
        {
            int key = i - lab.FirstTool;
            Rect area = ToolRow(key, lab.TerrainTab);
            bool chosen = lab.Tool == i;
            buttonArt.Button(area, chosen ? Mint : Paper, row: true);
            float center = area.center.y;
            if (lab.TerrainTab) Box(30, center - 17, 42, 34, Well, 8);
            var tile = new CourseTile { Kind = lab.TileAt(i) };
            if (chosen && lab.GetShape(out var tuned)) tile = tuned;
            if (Event.current.type == EventType.Repaint)
            {
                if (lab.Tab == Palette.Kinetic)
                    MotionIcon(tile.MotionKind, new Vector2(51, center), 14, 0, RoomSession.TickRate);
                else if (lab.Tab == Palette.Traps)
                    TrapIcon(tile.Kind, new Vector2(51, center));
                else if (lab.Tab == Palette.Structures || lab.Tab == Palette.Decorations)
                    DrawPieceIcon(tile.Kind, new Vector2(51, center));
                else if (lab.TerrainTab && tile.IsShaped)
                    ShapeIcon(tile, new Vector2(51, center), 14);
                else if (lab.TerrainTab && tile.IsGate)
                {
                    var gate = new Rect(35, center - 16, 32, 32);
                    if (tile.Kind == TileKind.Start) RaceIcons.Runner(gate);
                    else RaceIcons.Flag(gate);
                }
                else if (lab.TerrainTab)
                {
                    float width = Mathf.Min(32, tile.Width * 3f), length = Mathf.Min(27, tile.Depth * 3f);
                    Box(51 - width / 2, center + 2 - length / 2, width, length, Muted, 3);
                    Box(51 - width / 2, center - 1 - length / 2, width, length, Mint, 3);
                }
                else DeviceIcons.Draw(new Rect(31, center - 20, 40, 40), (DeviceKind)i);
            }
            string name = lab.TerrainTab ? Copy.TileLabel(tile) : BuildText.Names[i];
            Text(76, center - 18, 140, 19, name, 16, Ink, TextAnchor.MiddleLeft);
            Text(76, center, 140, 18, lab.TerrainTab && tile.IsShaped && chosen ? Copy.ShapeDetail(tile) :
                lab.TerrainTab ? Copy.TileHints[(int)tile.Kind] : Copy.DeviceHints[i],
                14, chosen ? Ink : Muted, TextAnchor.MiddleLeft);
            return GUI.Button(area, GUIContent.none, GUIStyle.none);
        }

        private static void DrawPieceIcon(TileKind kind, Vector2 center)
        {
            float x = center.x, y = center.y;
            if (kind == TileKind.Ramp || kind == TileKind.Stairs)
            {
                for (int i = 0; i < 4; ++i)
                    Box(x - 16 + i * 8, y + 7 - i * 7, 8, 6 + i * 7, Teal, 1);
                if (kind == TileKind.Ramp)
                    Line(center + new Vector2(-17, 8), center + new Vector2(16, -17), Gold, 5);
            }
            else if (kind == TileKind.Truss)
            {
                for (int i = 0; i < 4; ++i)
                    Line(center + new Vector2(-18 + 9 * i, i % 2 == 0 ? -8 : 8),
                        center + new Vector2(-9 + 9 * i, i % 2 == 0 ? 8 : -8), Gold, 3);
                Box(x - 19, y - 11, 38, 5, Teal, 2);
                Box(x - 19, y + 6, 38, 5, Teal, 2);
            }
            else if (kind == TileKind.Piston)
            {
                Box(x - 7, y - 10, 14, 21, Ink, 3);
                Box(x - 13, y - 15, 26, 8, Gold, 3);
                Box(x - 13, y + 8, 26, 8, Mint, 3);
            }
            else if (kind == TileKind.Wall || kind == TileKind.Railing || kind == TileKind.Checkpoint)
            {
                if (kind == TileKind.Wall) Box(x - 14, y - 10, 28, 21, Mint, 3);
                Color color = kind == TileKind.Checkpoint ? Teal : Gold;
                Box(x - 17, y - 12, 34, 4, color, 2);
                for (int side = -1; side <= 1; side += 2) Box(x + side * 14 - 2, y - 12, 4, 25, Ink, 1);
                if (kind == TileKind.Checkpoint)
                {
                    Line(center + new Vector2(-7, 3), center + new Vector2(-2, 8), Teal, 3);
                    Line(center + new Vector2(-2, 8), center + new Vector2(7, -3), Teal, 3);
                }
                else Box(x - 13, y, 26, 3, color, 1);
            }
            else if (kind == TileKind.Flag)
            {
                Box(x - 10, y - 15, 4, 32, Ink, 2);
                Box(x - 6, y - 13, 20, 14, Coral, 3);
                Box(x - 3, y - 9, 6, 6, Gold, 2);
            }
            else if (kind == TileKind.Sign)
            {
                Box(x - 2, y - 3, 4, 20, Ink, 1);
                Arrow(center + new Vector2(-15, -5), center + new Vector2(15, -5), Gold);
            }
            else if (kind == TileKind.Pinwheel)
            {
                Box(x - 2, y, 4, 18, Ink, 1);
                for (int i = 0; i < 4; i++)
                    Dot(new Vector2(x + (i % 2 == 0 ? 7 : -7), y + (i < 2 ? -11 : 3)), 6, i == 0 || i == 3 ? Mint : Coral);
                Dot(new Vector2(x, y - 4), 4, Gold);
            }
            else
            {
                Dot(new Vector2(x, y - 5), 13, Coral);
                Box(x - 4, y - 17, 8, 23, Gold, 4);
                Box(x - 6, y + 10, 12, 7, Ink, 2);
            }
        }

        private void HighlightRemoval(WorkshopControls lab)
        {
            if (lab.EraseDevice >= 0 && lab.EraseDevice < build.Room.Devices.Count)
            {
                TraceDevice(build.Room.Devices[lab.EraseDevice], Coral, true);
            }
            else if (lab.EraseTile >= 0 && lab.EraseTile < build.Room.Layout.Tiles.Count)
                TraceTile(build.Room.Layout.Tiles[lab.EraseTile], Coral, true);
        }

        // 안내와 오류가 같은 줄을 사용한다. 버튼을 가리거나 입력 위치를 밀지 않는다.
        private void DialogHint(float x, float y, string hint)
        {
            bool notice = Time.unscaledTime < denialUntil;
            Text(x + 36, y, RoomLayout.Width - 72, 36, notice ? denial : hint, 16, notice ? Honey : Muted, TextAnchor.MiddleLeft);
        }

        private void DrawDialog(WorkshopControls lab)
        {
            Box(0, 0, w, h, Shade, 0);
            // 저장, 덮어쓰기, 맵 선택은 같은 외곽과 하단 동작 위치를 사용한다.
            const float height = 614;
            float x = (w - RoomLayout.Width) * .5f, y = (h - height) * .5f;
            float footer = y + height - 82;
            ToyUi.Window(x, y, RoomLayout.Width, height);
            bool saving = dialog == Dialog.Save;
            string title = dialog switch
            {
                Dialog.Exit => UiLanguage.T("저장하지 않은 변경이 있습니다", "You have unsaved changes"),
                Dialog.New => UiLanguage.T("시작할 맵 선택", "Choose a starting map"),
                Dialog.Replace => UiLanguage.English ? $"Overwrite slot {saveSlot + 1}?" :
                $"{saveSlot + 1}번 슬롯을 덮어쓸까요?",
                Dialog.Load => UiLanguage.T("내 맵 불러오기", "Load a map"),
                _ => UiLanguage.T("내 맵 저장", "Save your map")
            };
            Text(x + 36, y + 10, RoomLayout.Width - 72, 56, title, 32, Ink, TextAnchor.MiddleLeft);
            if (Chip(x + 368, footer, 320, 52, UiLanguage.T("취소", "Cancel"), Well)) { CloseDialog(); return; }
            if (dialog == Dialog.Exit || dialog == Dialog.Replace)
            {
                bool exit = dialog == Dialog.Exit;
                string message = exit ? UiLanguage.T("저장하지 않고 나가면 변경 내용이 사라집니다.", "Leaving without saving will discard your edits.") :
                    UiLanguage.English ? $"“{courseName}” will replace “{shelf.Labels[saveSlot]}”." :
                    $"‘{shelf.Labels[saveSlot]}’ 대신 ‘{courseName}’ 맵을 저장합니다.";
                Text(x + 36, y + 132, RoomLayout.Width - 72, 66, message, 20, Ink);
                if (Chip(x + 298, y + 252, 460, 55, exit ? UiLanguage.T("저장할 슬롯 선택", "Choose a save slot") : UiLanguage.T("덮어쓰기", "Overwrite"), exit ? Gold : Coral))
                {
                    if (exit) RequestSave();
                    else Save(lab, true);
                }
                else if (exit && Chip(x + 298, y + 322, 460, 55, UiLanguage.T("저장하지 않고 나가기", "Leave without saving"), Well)) lab.Exit();
                return;
            }
            if (dialog == Dialog.New)
            {
                DialogHint(x, y + 78, UiLanguage.T("맵을 바꾼 뒤에도 되돌릴 수 있습니다.", "You can undo a map change."));
                // 같은 분류를 버튼마다 반복하지 않고 한 번만 표시한다.
                void Group(int row, string ko, string en) =>
                    Text(x + 36, y + 123 + row * 56, 146, 46, UiLanguage.T(ko, en), 18, Muted, TextAnchor.MiddleLeft);
                Group(0, "움직이는 맵", "Motion");
                Group(1, "도전", "Challenge");
                Group(2, "테마", "Themes");
                Group(4, "경주", "Race");
                Group(5, "편집 예제", "Templates");
                Group(6, "기타", "More");
                // 대기실과 같은 순서로 움직이는 맵, 도전 코스, 테마 코스를 보여 준다.
                for (int i = 0; i < KineticCourses.Count; i++)
                {
                    if (!Chip(x + 196 + i * 278, y + 123, 268, 48, Copy.Kinetic(i), Paper)) continue;
                    Replace(lab, KineticCourses.Create(i));
                    return;
                }
                y += 56;
                for (int i = 0; i < ChallengeCourses.Count; i++)
                {
                    if (!Chip(x + 196 + i * 278, y + 123, 268, 48, WorkshopText.Challenge(i), Paper)) continue;
                    Replace(lab, ChallengeCourses.Create(i));
                    return;
                }
                y += 56;
                for (int i = 0; i < OfficialCourses.Count; i++)
                {
                    var theme = (CourseTheme)(i + 1);
                    if (Chip(x + 196 + (i % 3) * 278, y + 123 + (i / 3) * 56, 268, 48,
                        UiLanguage.T(OfficialCourses.Name(theme), OfficialCourses.EnglishName(theme)), Paper))
                    {
                        Replace(lab, OfficialCourses.Create(theme));
                        return;
                    }
                }
                if (Chip(x + 196, y + 235, 268, 48, UiLanguage.T(CourseRoutes.ClimbName, "Cloud climb"), Paper)) Replace(lab, CourseRoutes.Climb());
                if (Chip(x + 474, y + 235, 268, 48, UiLanguage.T(CourseRoutes.DescentName, "Starfall"), Paper)) Replace(lab, CourseRoutes.Descent());
                if (Chip(x + 752, y + 235, 268, 48, UiLanguage.T(CourseRoutes.StraightName, "Assembly line"), Paper)) Replace(lab, CourseRoutes.Straight());
                if (Chip(x + 196, y + 291, 268, 48, Copy.Empty, Gold)) Replace(lab, CourseLayout.Empty());
                if (Chip(x + 474, y + 291, 268, 48, Copy.Template, Paper)) Replace(lab, CourseLayout.Template());
                if (Chip(x + 752, y + 291, 268, 48, Copy.Festival, Paper)) Replace(lab, CourseLayout.Festival());
                if (Chip(x + 196, y + 347, 268, 48, Copy.Sky, Paper)) Replace(lab, new CourseLayout());
                if (Chip(x + 474, y + 347, 268, 48, UiLanguage.T(CourseRoutes.TowerName, "Windup spire"), Paper)) Replace(lab, CourseRoutes.Tower());
                if (Chip(x + 752, y + 347, 268, 48, Copy.Lab, Paper)) Replace(lab, CourseLibrary.Showcase());
                if (Chip(x + 36, footer, 320, 52, UiLanguage.T("맵 코드 복사", "Copy map code"), Well))
                {
                    if (lab.Edits.TryExport(out string code))
                    {
                        GUIUtility.systemCopyBuffer = code;
                        ShowNotice(UiLanguage.T("맵 코드를 복사했습니다.", "Map code copied."));
                    }
                    else ShowNotice(UiLanguage.T("시험 주행에서 완주한 뒤 코드를 복사하세요.", "Finish a test run to copy the map code."));
                }
                if (Chip(x + 700, footer, 320, 52, UiLanguage.T("맵 코드 붙여넣기", "Paste map code"), Well))
                {
                    if (CourseWorkshop.TryReadCode(GUIUtility.systemCopyBuffer, out var decoded)) Replace(lab, decoded);
                    else ShowNotice(Copy.InvalidCode);
                }
                return;
            }
            if (saving)
            {
                const string fieldId = "courseName";
                ToyUi.Field(new Rect(x + 196, y + 68, 824, 42), GUI.GetNameOfFocusedControl() == fieldId);
                nameField ??= new GUIStyle
                {
                    font = font, fontSize = 18, richText = false, alignment = TextAnchor.MiddleLeft,
                    padding = new RectOffset(12, 12, 0, 0), clipping = TextClipping.Clip,
                    normal = { textColor = Ink }, hover = { textColor = Ink },
                    active = { textColor = Ink }, focused = { textColor = Ink }
                };
                Text(x + 36, y + 68, 146, 42, UiLanguage.T("맵 이름", "Map name"), 18, Ink, TextAnchor.MiddleLeft);
                GUI.SetNextControlName(fieldId);
                courseName = UiLabel.Field(new Rect(x + 196, y + 68, 824, 42), courseName,
                    CourseLayout.MaxNameLength, nameField);
            }
            DialogHint(x, y + 115, saving ? UiLanguage.T("저장할 슬롯을 선택하세요.", "Choose a save slot.") :
                UiLanguage.T("불러온 뒤에도 되돌릴 수 있습니다.", "You can undo loading."));
            if (!saving)
                Text(x + 36, y + 68, 350, 42, BuildText.Page(shelf.First / CourseShelf.PageSize + 1,
                    CourseLibrary.Slots / CourseShelf.PageSize), 18, Ink, TextAnchor.MiddleLeft);
            if (Chip(x + 36, footer, 320, 52, UiLanguage.T("이전 페이지", "Previous page"), Well)) shelf.Turn(-1);
            if (Chip(x + 700, footer, 320, 52, UiLanguage.T("다음 페이지", "Next page"), Well)) shelf.Turn(1);
            for (int j = 0; j < CourseShelf.PageSize; j++)
            {
                int i = shelf.First + j;
                var row = new Rect(x + 36, y + 158 + j * 60, RoomLayout.Width - 72, 52);
                bool active = saving || shelf.Available[i];
                bool click = Chip(row.x, row.y, row.width, row.height, string.Empty, Paper, active);
                var name = shelf.DrawPreview(row, i);
                Text(row.x, row.y, 42, row.height, shelf.Numbers[i], 16, Muted);
                Text(name.x, name.y, name.width, name.height, shelf.Labels[i], 18, active ? Ink : Muted, TextAnchor.MiddleLeft);
                if (!click) continue;
                if (saving)
                {
                    saveSlot = i;
                    if (lab.Library.Exists(i)) OpenDialog(Dialog.Replace);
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
            FinishDialog();
            ShowNotice(UiLanguage.English ? $"Saved to slot {saveSlot + 1}." : $"{saveSlot + 1}번 슬롯에 저장했습니다.");
        }
    }
}
