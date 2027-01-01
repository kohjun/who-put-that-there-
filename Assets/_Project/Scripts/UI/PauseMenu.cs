using UnityEngine;
using static WhoPutThatThere.MultiplayerHud;
using Copy = WhoPutThatThere.PauseText;

namespace WhoPutThatThere
{
    // 입력을 읽기 전에 Esc를 처리한다. 설치 중에는 주행 입력 대신 편집 도구의 상태를 확인한다.
    [DisallowMultipleComponent, DefaultExecutionOrder(-80)]
    public sealed class PauseMenu : MonoBehaviour
    {
        private enum Page { Closed, Home, Settings, Help, Quit, LeaveForSolo, LeaveForMenu }

        private const float Width = RoomLayout.Width;
        private const float Left = (Width - 584) / 2, Right = Left + 300;
        private const float Section = (Width - 808) / 2, Option = Section + 224;
        private readonly GamePreferences preferences = new GamePreferences();
        private SoloTrial solo;
        private LocalPlayerInput input;
        private RaceCamera cameraRig;
        private TrialHud hud;
        private LocalMultiplayer multiplayer;
        private Font font;
        private GUIStyle label;
        private Page page;
        private OutfitMenu outfit;
        private OutfitPreview turntable;
        private readonly ToyControls buttonArt = new ToyControls();
        private readonly MenuFocus focus = new MenuFocus();
        private bool language;
        private int focusCycle;
        private bool title, frozeTime;
        private float savedTimeScale, greeting;
        private (float master, float music, float effects) savedMix;
        private string reaction, sensitivity, volume, music, effects, resolution;
        private BuildController builder;
        private ControlHelp.Topic helpTopic;
        private int closedFrame = -1;
        internal bool BlocksBuildInput => IsOpen || closedFrame == Time.frameCount;
        private bool InLab => multiplayer && multiplayer.Room.IsLab;
        private bool HasLabTool => builder && builder.Lab != null &&
            (builder.Lab.Tool >= 0 || builder.Lab.Erasing || builder.Lab.Selecting);
        private readonly VisualBudget budget = new VisualBudget();
        private FrameMeter meter;
        private LocalMultiplayer meterRoom;

        public bool IsOpen => page != Page.Closed;

        public void Configure(SoloTrial practice, LocalPlayerInput controls, RaceCamera view, Font korean, bool joiningLocalPair = false)
        {
            solo = practice;
            input = controls;
            cameraRig = view;
            font = korean;
            hud = practice.GetComponent<TrialHud>();
            UiLanguage.Load();
            preferences.Load(view, !joiningLocalPair);
            budget.Apply(GamePreferences.SavedEconomy);
#if UNITY_STANDALONE && !UNITY_EDITOR
            if (!joiningLocalPair) OpenMenu(true);
#endif
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.F9)) meter = meter == null ? new FrameMeter() : null;
            if (meter != null && Application.isFocused && !IsOpen)
            {
                if (!meterRoom && solo) meterRoom = solo.GetComponent<LocalMultiplayer>();
                meter.Update(Time.unscaledDeltaTime, meterRoom && meterRoom.isActiveAndEnabled ? meterRoom.Room : null);
            }
            if (!input || !Application.isFocused) return;
            if (page == Page.Home && outfit == null && frozeTime && Input.GetKeyDown(KeyCode.F2))
            {
                // SoloTrial이 같은 프레임의 F2를 받아 멀티플레이 메뉴를 연다.
                Close();
                return;
            }
            if (!IsOpen && !input.ExternalSimulation && Input.GetKeyDown(KeyCode.Home))
            {
                ShowTitle();
                return;
            }
            if (!Input.GetKeyDown(KeyCode.Escape) && !ControllerInput.Menu && !(IsOpen && ControllerInput.Back)) return;
            if (!IsOpen && !CanOpenMenu()) return;
            if (outfit != null) CloseOutfit();
            else if (!IsOpen) OpenMenu(false);
            else if (page != Page.Home)
            {
                RestoreMix();
                page = Page.Home;
            }
            else if (title) AskToQuit();
            else Close();
        }

        private bool CanOpenMenu()
        {
            if (input.isActiveAndEnabled) return true;
            // 파일 대화상자와 드래그가 먼저 Esc를 받는다. 로비와 결과 화면도 각자 뒤로 가기를 처리한다.
            return input.ExternalSimulation && TryGetComponent<BuildController>(out var tools) &&
                tools.isActiveAndEnabled && tools.Room?.State == RoomState.Building &&
                tools.Lab?.DialogOpen != true && tools.Lab?.SelectionHeld != true;
        }

        internal void ShowTitle() => OpenMenu(true);

        private void OpenMenu(bool initial)
        {
            // 닫기 직전의 선택이 새로 연 메뉴의 종료·저장 버튼에 남지 않게 한다.
            focusCycle ^= 32;
            title = initial;
            page = Page.Home;
            multiplayer = input.ExternalSimulation ? solo.GetComponent<LocalMultiplayer>() : null;
            builder = multiplayer && multiplayer.Room.State == RoomState.Building ? GetComponent<BuildController>() : null;
            input.SetMenuOpen(true);
            if (hud) hud.MenuOpen = true;
            frozeTime = !input.ExternalSimulation && solo.isActiveAndEnabled;
            if (!frozeTime) return;
            savedTimeScale = Time.timeScale;
            Time.timeScale = 0;
        }

        private void CloseOutfit()
        {
            outfit?.Dispose();
            outfit = null;
        }

        internal void Close()
        {
            CloseOutfit();
            ReleasePreview();
            if (!IsOpen) return;
            RestoreMix();
            page = Page.Closed;
            closedFrame = Time.frameCount;
            builder = null;
            if (frozeTime) Time.timeScale = savedTimeScale;
            frozeTime = false;
            if (input) input.SetMenuOpen(false);
            if (hud) hud.MenuOpen = false;
        }

        private void ReleasePreview()
        {
            turntable?.Dispose();
            turntable = null;
        }

        private void LateUpdate()
        {
            if (title && page == Page.Home && outfit == null && solo && solo.Runner)
            {
                if (turntable == null)
                {
                    greeting = Time.unscaledTime;
                    turntable = new OutfitPreview(solo.Runner, 0, solo.Outfit, RoomLayout.TitleStage, true);
                }
                if (turntable.Texture)
                {
                    float t = Time.unscaledTime - greeting;
                    turntable.Front();
                    turntable.Turn(-11 + 6 * Mathf.Sin(t * .72f));
                    turntable.Animate(t < RoomSession.GestureDuration ? RobotGesture.Wave : RobotGesture.Idle, t);
                }
            }
            else if (turntable != null) ReleasePreview();
            // 호스트가 경기를 끝내거나 연결이 끊긴 경우 결과 화면과 로비에 입력을 돌려준다.
            if (IsOpen && (!input || !CanOpenMenu())) Close();
        }

        private void OnDisable() => Close();
        private void OnDestroy() => budget.Dispose();

        private void OnGUI()
        {
            if (!IsOpen) { meter?.Draw(font); return; }
            focus.Begin(focusCycle + (int)page + (outfit != null ? 10 : title ? 20 : 0));
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            if (scale <= 0) return;
            label ??= new GUIStyle { font = font, alignment = TextAnchor.MiddleCenter, richText = false, clipping = TextClipping.Clip };
            float w = Screen.width / scale, h = Screen.height / scale;
            float height = page == Page.Settings ? 702 : page == Page.Help ? RoomLayout.Height : page != Page.Home ? 300 :
                title ? RoomLayout.TitleHeight : InLab ? (builder && !HasLabTool ? 282 : 366) : multiplayer ? 470 : 530;
            if (outfit != null) height = OutfitMenu.Height;
            var matrix = GUI.matrix;
            int depth = GUI.depth;
            GUI.depth = -100;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            bool cover = title && page == Page.Home && outfit == null;
            if (cover)
            {
                // 전용 카메라와 같은 색을 화면 끝까지 이어 3D 로봇과 메뉴를 한 무대에 놓는다.
                Panel(0, 0, w, h, Showroom.Sky, 0);
                var frame = RoomLayout.TitleStage;
                frame.position += new Vector2((w - Width) * .5f, (h - height) * .5f);
                if (turntable?.Texture) turntable.Draw(frame, 0);
                else WindupBadge.Draw(frame);
                ToyMarks.Skyline(w, h, frame);
            }
            else Panel(0, 0, w, h, Shade, 0);
            GUI.BeginGroup(new Rect((w - Width) / 2, (h - height) / 2, Width, height));
            try
            {
                if (outfit != null)
                {
                    if (outfit.Draw()) CloseOutfit();
                    return;
                }
                // 확인과 설정은 현재 메뉴를 교체한다. 배경과 입력 영역을 하나씩만 유지한다.
                buttonArt.Outlined = page == Page.Settings;
                if (!cover) ToyUi.Window(0, 0, Width, height, buttonArt);
                if (page == Page.Home) DrawHome();
                else if (page == Page.Settings) DrawSettings();
                else if (page == Page.Help) DrawHelp();
                else DrawConfirm();
            }
            finally
            {
                GUI.EndGroup();
                GUI.matrix = matrix;
                GUI.depth = depth;
            }
        }

        private void DrawHome()
        {
            if (InLab)
            {
                DrawLabMenu();
                return;
            }
            bool resume = false, practice, rooms, lab, editor;
            if (title)
            {
                var stage = RoomLayout.TitleStage;
                // 받침과 같은 타원형 명판에 공식명을 한 번만 표시한다.
                ToyUi.Paint(new Rect(stage.x, 36, stage.width, 74), Ink, 37);
                Text(stage.x, 34, stage.width, 76, UiLanguage.T(TrialText.Title, Copy.Title), 56, Paper);
                Text(stage.x, 114, stage.width, 32, UiLanguage.T(TrialText.Motto, Copy.Motto), 20, Ink);

                // 제목 옆의 첫째 행을 패드와 키보드에서도 먼저 선택한다.
                rooms = Mode(0, Copy.Multi, solo.Steam?.Offered == true ? Copy.Invitation : Copy.MultiHint);
                practice = Mode(1, Copy.Solo, Copy.SoloHint);
                lab = Mode(2, WorkshopText.Lab, Copy.LabHint);
                editor = Mode(3, WorkshopText.Editor, Copy.EditorHint);
            }
            else
            {
                Text(0, 22, Width, 53, multiplayer ? Copy.Menu : Copy.Paused, 32, Ink);
                if (multiplayer) Text(0, 74, Width, 31, Copy.Online, 18, Muted);
                float y = multiplayer ? 123 : 93;
                resume = Button(Left, y, 584, Copy.Resume, Gold);
                practice = Button(Left, y + 84, 284, !multiplayer ? Copy.Retry : Copy.Solo, Well);
                rooms = Button(Right, y + 84, 284, multiplayer ? Copy.Leave : Copy.Multi, Well);
                lab = !multiplayer && Button(Left, y + 168, 284, WorkshopText.Lab, Well);
                editor = !multiplayer && Button(Right, y + 168, 284, WorkshopText.Editor, Well);
            }
            float bottom = title ? 468 : multiplayer ? 291 : 345;
            float start = title ? RoomLayout.TitleMode(0).x : Left, width = title ? 234 : 284;
            float total = width * 2 + 16;
            float item = multiplayer ? width : (total - 32) / 3;
            var tools = title ? Cloud : Paper;
            bool customize = !multiplayer && Button(start, bottom, item, OutfitMenu.Title, tools);
            bool settings = Button(start + total - item * 2 - 16, bottom, item, Copy.Settings, tools);
            bool quit = Button(start + total - item, bottom, item, Copy.Quit, tools);
            bool toTitle = !title && !multiplayer && Button(Left, bottom + 84, 284, Copy.TitleScreen, Well);
            bool cancel = builder && !builder.Choosing && Button(Left, bottom + 84, 284, Copy.CancelPlacement, Well);
            bool practiceHost = multiplayer && !builder && multiplayer.Room.IsHost && !multiplayer.Room.IsMatch;
            bool lobby = practiceHost && Button(Left, bottom + 84, 284, MatchText.Lobby, Well);
            bool wide = multiplayer && !practiceHost && (!builder || builder.Choosing);
            bool help = !title && Button(wide ? Left : Right, bottom + 84, wide ? 584 : 284, Copy.Help, Well);

            if (help) OpenHelp();
            else if (lobby) { Close(); multiplayer.ReturnToLobby(); }
            else if (cancel) { builder.Cancel(); Close(); }
            else if (toTitle) title = true;
            else if (resume) Close();
            else if (lab || editor)
            {
                Close();
                solo.OpenMultiplayer();
                solo.GetComponent<LocalMultiplayer>().OpenLab(editor);
            }
            else if (practice || rooms)
            {
                if (multiplayer) page = practice ? Page.LeaveForSolo : Page.LeaveForMenu;
                else
                {
                    Close();
                    if (rooms) solo.OpenMultiplayer();
                    else solo.Restart();
                }
            }
            else if (customize) OpenOutfit();
            else if (settings) OpenSettings();
            else if (quit) AskToQuit();
        }

        // 실험실에서 일반 방 나가기나 종료를 노출하면 저장 확인 없이 작업을 잃을 수 있다.
        private void DrawLabMenu()
        {
            Text(0, 22, Width, 53, Copy.Menu, 32, Ink);
            bool resume = Button(Left, 93, 584, Copy.Resume, Gold);
            bool help = Button(Left, 177, 284, Copy.Help, Well);
            bool settings = Button(Right, 177, 284, Copy.Settings, Well);
            bool edit = !builder && Button(Left, 261, 584, Copy.Edit, Paper);
            bool cancel = HasLabTool && Button(Left, 261, 584, Copy.CancelPlacement, Paper);
            if (resume) Close();
            else if (help) OpenHelp();
            else if (settings) OpenSettings();
            else if (edit) { Close(); multiplayer.ToggleLabPlay(); }
            else if (cancel) { builder.Lab.CancelTool(); Close(); }
        }

        internal void OpenHelp()
        {
            if (!IsOpen && CanOpenMenu()) OpenMenu(false);
            if (page != Page.Home || title || outfit != null) return;
            helpTopic = builder ? (InLab ? ControlHelp.Topic.Workshop : ControlHelp.Topic.Build) :
                multiplayer && multiplayer.Spectating >= 0 ? ControlHelp.Topic.Party : ControlHelp.Topic.Race;
            page = Page.Help;
        }

        private void DrawHelp()
        {
            const float x = 36, width = Width - 2 * x;
            Text(x, 18, 420, 52, Copy.Help, 32, Ink, true);
            bool back = Button(Width - x - 164, 20, 164, Copy.Back, Paper, true, 48);
            var topics = ControlHelp.Guides;
            float slot = (width + 12) / topics.Length;
            for (int i = 0; i < topics.Length; i++)
                if (Button(x + i * slot, 84, slot - 12, topics[i].Title,
                    (int)helpTopic == i ? Gold : Well, true, 48))
                    helpTopic = (ControlHelp.Topic)i;

            var topic = topics[(int)helpTopic];
            float key = topic.Gamepad ? 468 : 600;
            Text(56, 144, key - 72, 32, UiLanguage.T("동작", "Action"), 18, Muted, true);
            Text(key, 144, 288, 32, UiLanguage.T("키보드와 마우스", "Keyboard and mouse"), 18, Muted, true);
            if (topic.Gamepad) Text(784, 144, 216, 32, UiLanguage.T("게임패드", "Gamepad"), 18, Muted, true);
            for (int i = 0; i < topic.Rows.Length; ++i)
            {
                var row = topic.Rows[i];
                float y = 181 + 37 * i;
                if (i % 2 == 0) Panel(x, y, width, 37, Well, 9);
                Text(56, y, key - 72, 37, row.Action, 20, Ink, true);
                Text(key, y, (topic.Gamepad ? 768 : 1000) - key, 37, row.Key, 20, Ink, true);
                if (row.Pad.Length > 0) Text(784, y, 216, 37, row.Pad, 20, Ink, true);
            }

            if (Event.current.type == EventType.Repaint)
            {
                Panel(x, 600, width, 58, Ink, 16);
                RaceIcons.Timer(new Rect(58, 610, 38, 38), .65f);
                RaceIcons.Runner(new Rect(452, 610, 38, 38));
                RaceIcons.Flag(new Rect(740, 610, 38, 38));
                Text(111, 600, 330, 58, UiLanguage.T("줄어드는 게이지는 남은 시간", "Gauge shows time remaining"), 18, Paper, true);
                Text(507, 600, 218, 58, UiLanguage.T("레이스 중인 인원", "Still racing"), 18, Paper, true);
                Text(795, 600, 207, 58, UiLanguage.T("완주 인원", "Finished"), 18, Paper, true);
            }
            if (back) page = Page.Home;
        }

        internal void AskToQuit()
        {
            if (page == Page.Home) page = Page.Quit;
        }

        internal void OpenOutfit()
        {
            if (outfit != null || page != Page.Home || !solo.enabled) return;
            ReleasePreview();
            outfit = new OutfitMenu(solo, font);
        }

        internal void OpenSettings()
        {
            language = UiLanguage.English;
            preferences.ReadCurrent(cameraRig);
            savedMix = (preferences.Volume, preferences.Music, preferences.Effects);
            UpdateValues();
            page = Page.Settings;
        }

        private void DrawConfirm()
        {
            bool quit = page == Page.Quit;
            bool toSolo = page == Page.LeaveForSolo;
            string warning = title ? string.Empty : !multiplayer ? Copy.SoloWarning :
                multiplayer.Room.IsHost ? Copy.HostWarning : Copy.GuestWarning;
            if (quit && Application.isEditor) warning = Copy.EditorStop;
            string prompt = quit ? Copy.QuitPrompt : toSolo ? Copy.SoloPrompt : Copy.LeavePrompt;
            Text(0, warning.Length == 0 ? 62 : 39, Width, 61, prompt, 32, Ink);
            if (warning.Length > 0) Text(0, 103, Width, 45, warning, 18, quit && Application.isEditor ? Muted : Danger);
            bool cancel = Button(Left, 188, 284, Copy.Cancel, Well);
            bool confirm = Button(Right, 188, 284, quit ? Copy.Quit : Copy.Leave, Coral, !quit || !Application.isEditor);
            if (cancel) page = Page.Home;
            if (!confirm) return;
            Close();
            if (quit) Application.Quit();
            else if (toSolo) multiplayer.BackToSolo();
            else multiplayer.Leave();
        }

        private void DrawSettings()
        {
            Text(Section, 19, 280, 50, Copy.Settings, 32, Ink, true);
            bool languagePressed = Button(Option + 300, 23, 284, Copy.Language, Paper, true, 44);

            // 카메라, 음량, 화면 순서. 언어를 바꿔도 그룹 간격과 조작 위치는 고정한다.
            Text(Section, 84, 200, 46, Copy.View, 24, Ink, true);
            Text(Section, 256, 200, 46, Copy.Audio, 24, Ink, true);
            Text(Section, 428, 200, 46, Copy.Display, 24, Ink, true);
            int mouse = Stepper(84, Copy.Sensitivity, sensitivity, true);
            int kick = Stepper(138, Copy.Reaction, reaction, true);
            preferences.InvertY = Toggle(192, Copy.InvertY, preferences.InvertY, true);
            int sound = Stepper(256, Copy.Volume, volume, true);
            int song = Stepper(310, Copy.Music, music, true);
            int fx = Stepper(364, Copy.Effects, effects, true);
            bool canResize = !Application.isEditor;
            int size = Stepper(428, Copy.Resolution, resolution, canResize && preferences.Sizes.Count > 1);
            preferences.Fullscreen = Toggle(482, Copy.Fullscreen, preferences.Fullscreen, canResize);
            preferences.Economy = Toggle(536, Copy.Economy, preferences.Economy, true);
            if (kick != 0 || mouse != 0 || sound != 0 || song != 0 || fx != 0 || size != 0)
            {
                preferences.Sensitivity = Mathf.Clamp(preferences.Sensitivity + mouse * .1f, .1f, 8);
                preferences.Reaction = Adjust(preferences.Reaction, kick * 2);
                preferences.Volume = Adjust(preferences.Volume, sound);
                preferences.Music = Adjust(preferences.Music, song);
                preferences.Effects = Adjust(preferences.Effects, fx);
                preferences.ApplyMix();
                int count = preferences.Sizes.Count;
                preferences.Size = (preferences.Size + size + count) % count;
                UpdateValues();
            }
            if (!canResize) Text(Option, 588, 584, 30, Copy.Editor, 16, Muted);
            bool cancel = Button(Option, 627, 284, Copy.Cancel, Well, true, 52);
            bool apply = Button(Option + 300, 627, 284, Copy.Apply, Gold, true, 52);
            if (languagePressed) UiLanguage.English = !UiLanguage.English;
            if (apply)
            {
                UiLanguage.Save();
                preferences.Save(cameraRig);
                budget.Apply(preferences.Economy);
                if (meter != null) meter = new FrameMeter();
            }
            else if (cancel) RestoreMix();
            if (cancel || apply) page = Page.Home;
        }

        // 작은 부동소수 오차 때문에 0%에서 소리가 남지 않게 정수 단위로 이동한다.
        private static float Adjust(float level, int delta) =>
            delta == 0 ? level : Mathf.Clamp(Mathf.RoundToInt(level * 100) + 5 * delta, 0, 100) / 100f;

        private void RestoreMix()
        {
            if (page != Page.Settings) return;
            UiLanguage.English = language;
            (preferences.Volume, preferences.Music, preferences.Effects) = savedMix;
            preferences.ApplyMix();
        }

        private void UpdateValues()
        {
            sensitivity = preferences.Sensitivity.ToString("0.0");
            reaction = Mathf.RoundToInt(preferences.Reaction * 100) + "%";
            volume = Mathf.RoundToInt(preferences.Volume * 100) + "%";
            music = Mathf.RoundToInt(preferences.Music * 100) + "%";
            effects = Mathf.RoundToInt(preferences.Effects * 100) + "%";
            var size = preferences.Sizes[preferences.Size];
            resolution = $"{size.x} × {size.y}";
        }

        // 빼기와 더하기가 행을 절반씩 차지한다. 제목과 숫자를 포함해 빈 클릭 영역이 없다.
        private int Stepper(float y, string caption, string value, bool active)
        {
            const float half = 292;
            bool less = Control(new Rect(Option, y, half, 46), Well, active, -3);
            bool more = Control(new Rect(Option + half, y, half, 46), Well, active, 3);
            var color = active ? Ink : Muted;
            Text(Option, y, 52, 46, "−", 24, color);
            Text(Option + 58, y, 222, 46, caption, 18, color, true);
            Text(Option + 304, y, 220, 46, value, 20, color);
            Text(Option + 532, y, 52, 46, "+", 24, color);
            return less ? -1 : more ? 1 : 0;
        }

        private bool Toggle(float y, string caption, bool value, bool active)
        {
            bool pressed = Control(new Rect(Option, y, 584, 46), Well, active);
            Text(Option + 58, y, 354, 46, caption, 18, active ? Ink : Muted, true);
            Text(Option + 430, y, 78, 46, value ? Copy.On : Copy.Off, 16, active ? Ink : Muted);
            // 위치와 글자로도 상태를 표시해 색만으로 판단할 필요가 없다.
            var track = !active ? Muted : value ? Teal : Ink;
            Panel(Option + 517, y + 10, 50, 26, track, 13);
            Panel(Option + (value ? 544 : 520), y + 13, 20, 20, value ? Mint : Paper, 10);
            return pressed ? !value : value;
        }

        private bool Mode(int index, string caption, string description)
        {
            var row = RoomLayout.TitleMode(index);
            bool primary = index == 0;
            bool pressed = Control(row, primary ? Gold : Paper, true);
            ToyMarks.Mode(row, index);
            float x = row.x + 106, width = row.width - 124;
            Text(x, row.y + (primary ? 12 : 8), width, primary ? 44 : 36, caption, primary ? 32 : 24, Ink, true);
            Text(x, row.y + (primary ? 58 : 44), width, 30, description, primary ? 18 : 16,
                primary ? Ink : Muted, true);
            return pressed;
        }

        private bool Button(float x, float y, float width, string caption, Color color, bool active = true, float height = 65)
        {
            bool pressed = Control(new Rect(x, y, width, height), color, active);
            Text(x, y, width, height, caption, height < 55 ? 18 : 20, active ? Ink : Muted);
            return pressed;
        }

        // 버튼을 누를 때도 클릭 영역과 글자 위치는 유지한다.
        private bool Control(Rect rect, Color color, bool active, float seam = 0)
        {
            bool selected = focus.Visit(rect, active);
            buttonArt.Button(rect, color, active, focus.IsFocused(rect), selected, seam: seam);
            if (!active || (!GUI.Button(rect, GUIContent.none, GUIStyle.none) && !selected)) return false;
            solo.GetComponent<RaceAudio>()?.Select();
            return true;
        }

        private void Text(float x, float y, float width, float height, string value, int size, Color color, bool left = false)
        {
            if (Event.current.type != EventType.Repaint) return;
            label.fontSize = size;
            label.alignment = left ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
            label.normal.textColor = color;
            UiLabel.Draw(new Rect(x, y, width, height), value, label);
        }
    }
}
