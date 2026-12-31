using UnityEngine;
using static WhoPutThatThere.MultiplayerHud;
using Copy = WhoPutThatThere.PauseText;

namespace WhoPutThatThere
{
    // 입력을 읽기 전에 Esc를 처리한다. 설치 단계에서는 입력 컴포넌트가 꺼져 있어 Esc를 가로채지 않는다.
    [DisallowMultipleComponent, DefaultExecutionOrder(-80)]
    public sealed class PauseMenu : MonoBehaviour
    {
        private enum Page { Closed, Home, Settings, Quit, LeaveForSolo, LeaveForMenu }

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
        private string reaction, sensitivity, volume, music, effects, resolution, pauseStatus;
        private int pauseSeconds;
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
            if (!input || !input.isActiveAndEnabled || !Application.isFocused) return;
            if (IsOpen && frozeTime && Input.GetKeyDown(KeyCode.F2))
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
            if (input.ExternalSimulation && TryGetComponent<LocalMultiplayer>(out var game) && game.Room.IsLab)
                return;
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

        internal void ShowTitle() => OpenMenu(true);

        private void OpenMenu(bool initial)
        {
            // 닫기 직전의 선택이 새로 연 메뉴의 종료·저장 버튼에 남지 않게 한다.
            focusCycle ^= 32;
            title = initial;
            page = Page.Home;
            pauseSeconds = -1;
            pauseStatus = initial ? null : "Sky Factory     " + TrialText.FormatTime(solo.Clock.Seconds);
            multiplayer = input.ExternalSimulation ? solo.GetComponent<LocalMultiplayer>() : null;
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
            if (IsOpen && (!input || !input.isActiveAndEnabled)) Close();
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
            float height = page == Page.Settings ? 702 : page != Page.Home ? 300 :
                title ? RoomLayout.TitleHeight : multiplayer ? 492 : 588;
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
            bool resume = false, practice, rooms, lab, editor;
            if (title)
            {
                var stage = RoomLayout.TitleStage;
                Text(stage.x, 36, stage.width, 76, UiLanguage.T(TrialText.Title, Copy.Title), 56, Ink);
                Text(stage.x, 114, stage.width, 32, UiLanguage.T(TrialText.Motto, Copy.Motto), 20, Ink);

                // 제목 옆의 첫째 행을 패드와 키보드에서도 먼저 선택한다.
                rooms = Mode(0, Copy.Multi, solo.Steam?.Offered == true ? Copy.Invitation : Copy.MultiHint);
                practice = Mode(1, Copy.Solo, Copy.SoloHint);
                lab = Mode(2, WorkshopText.Lab, Copy.LabHint);
                editor = Mode(3, WorkshopText.Editor, Copy.EditorHint);
            }
            else
            {
                if (multiplayer)
                {
                    var room = multiplayer.Room;
                    int remaining = Mathf.Max(0, Mathf.CeilToInt((float)room.Remaining));
                    if (remaining != pauseSeconds)
                    {
                        pauseSeconds = remaining;
                        pauseStatus = room.IsMatch ? MatchText.Round(room.Round, room.Options.Rounds) +
                            "       " + MatchText.Remaining(remaining) : MatchText.Practice;
                    }
                }
                Text(0, 30, Width, 53, multiplayer ? Copy.Menu : Copy.Paused, 32, Ink);
                Text(0, 84, Width, 31, pauseStatus, 20, Ink);
                if (multiplayer) Text(0, 117, Width, 31, Copy.Online, 18, Muted);
                resume = Button(Left, 165, 584, Copy.Resume, Gold);
                practice = Button(Left, 249, 284, !multiplayer ? Copy.Retry : Copy.Solo, Well);
                rooms = Button(Right, 249, 284, multiplayer ? Copy.Leave : Copy.Multi, Well);
                lab = !multiplayer && Button(Left, 333, 284, WorkshopText.Lab, Well);
                editor = !multiplayer && Button(Right, 333, 284, WorkshopText.Editor, Well);
            }
            float bottom = title ? 468 : multiplayer ? 333 : 417;
            float start = title ? RoomLayout.TitleMode(0).x : Left, width = title ? 234 : 284;
            float total = width * 2 + 16;
            float item = multiplayer ? width : (total - 32) / 3;
            var tools = title ? Cloud : Paper;
            bool customize = !multiplayer && Button(start, bottom, item, OutfitMenu.Title, tools);
            bool settings = Button(start + total - item * 2 - 16, bottom, item, Copy.Settings, tools);
            bool quit = Button(start + total - item, bottom, item, Copy.Quit, tools);
            bool toTitle = !title && !multiplayer && Button(Left, 505, 168, Copy.TitleScreen, Well, true, 50);
            Text(start + (!title && !multiplayer ? 174 : 0), bottom + (title ? 77 : 93), total - (!title && !multiplayer ? 174 : 0), 42,
                title ? Copy.Hint : Copy.Return, 16, title ? Ink : Muted);

            if (toTitle) title = true;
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
