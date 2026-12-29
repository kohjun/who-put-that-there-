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
        private bool title, frozeTime;
        private float savedTimeScale, savedUntil;
        private (float master, float music, float effects) savedMix;
        private string sensitivity, volume, music, effects, resolution, pauseStatus;
        private int pauseSeconds;

        public bool IsOpen => page != Page.Closed;

        public void Configure(SoloTrial practice, LocalPlayerInput controls, RaceCamera view, Font korean, bool joiningLocalPair = false)
        {
            solo = practice;
            input = controls;
            cameraRig = view;
            font = korean;
            hud = practice.GetComponent<TrialHud>();
            preferences.Load(view, !joiningLocalPair);
#if UNITY_STANDALONE && !UNITY_EDITOR
            if (!joiningLocalPair) OpenMenu(true);
#endif
        }

        private void Update()
        {
            if (!input || !input.isActiveAndEnabled || !Application.isFocused) return;
            if (IsOpen && frozeTime && Input.GetKeyDown(KeyCode.F2))
            {
                // SoloTrial이 같은 프레임의 F2를 받아 멀티플레이 메뉴를 연다.
                Close();
                return;
            }
            if (!Input.GetKeyDown(KeyCode.Escape)) return;
            if (input.ExternalSimulation && TryGetComponent<LocalMultiplayer>(out var game) && game.Room.IsLab)
                return;
            if (outfit != null) CloseOutfit();
            else if (!IsOpen) OpenMenu(false);
            else if (page != Page.Home)
            {
                RestoreMix();
                page = Page.Home;
            }
            else if (title) page = Page.Quit;
            else Close();
        }

        internal void ShowTitle() => OpenMenu(true);

        private void OpenMenu(bool initial)
        {
            title = initial;
            page = Page.Home;
            savedUntil = 0;
            pauseSeconds = -1;
            pauseStatus = initial ? null : TrialText.Course + "    ·    " + TrialText.FormatTime(solo.Clock.Seconds);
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
            if (!IsOpen) return;
            RestoreMix();
            page = Page.Closed;
            if (frozeTime) Time.timeScale = savedTimeScale;
            frozeTime = false;
            if (input) input.SetMenuOpen(false);
            if (hud) hud.MenuOpen = false;
        }

        private void LateUpdate()
        {
            // 호스트가 경기를 끝내거나 연결이 끊긴 경우 결과 화면과 로비에 입력을 돌려준다.
            if (IsOpen && (!input || !input.isActiveAndEnabled)) Close();
        }

        private void OnDisable() => Close();

        private void OnGUI()
        {
            if (!IsOpen) return;
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            if (scale <= 0) return;
            label ??= new GUIStyle { font = font, alignment = TextAnchor.MiddleCenter, richText = false };
            float w = Screen.width / scale, h = Screen.height / scale;
            float height = page == Page.Settings ? 676 : page == Page.Home ? (multiplayer ? 512 : 596) : 300;
            float width = title && page == Page.Home ? 1024 : 680;
            if (outfit != null)
            {
                width = OutfitMenu.Width;
                height = OutfitMenu.Height;
            }
            var matrix = GUI.matrix;
            int depth = GUI.depth;
            GUI.depth = -100;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            Panel(0, 0, w, h, Shade, 0);
            GUI.BeginGroup(new Rect((w - width) / 2, (h - height) / 2, width, height));
            try
            {
                if (outfit != null)
                {
                    if (outfit.Draw()) CloseOutfit();
                    return;
                }
                Panel(0, 7, width, height - 7, Shade, 34);
                Panel(0, 0, width, height - 7, Ink, 34);
                if (width == 680) Panel(295, 17, 90, 6, Mint, 3);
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
                WindupBadge.Draw(24, 24);
                Text(24, 50, 452, 58, Copy.Title, 39, Gold);
                Text(24, 109, 452, 38, TrialText.Title, 27, Paper);
                Text(24, 461, 452, 35, Copy.Motto, 21, Mint);
                Text(24, 496, 452, 32, TrialText.Motto, 18, Paper);
                Text(508, 24, 489, 47, Copy.Choose, 22, Paper, true);
                practice = Mode(81, Copy.Solo, Copy.SoloHint, Gold);
                rooms = Mode(172, Copy.Multi, solo.Steam?.Offered == true ?
                    "Steam 초대가 도착했어요. 여기에서 확인하세요." : Copy.MultiHint, Mint);
                lab = Mode(263, WorkshopText.Lab, Copy.LabHint, Well);
                editor = Mode(354, WorkshopText.Editor, Copy.EditorHint, Well);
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
                            "    ·    " + MatchText.Remaining(remaining) : MatchText.Practice;
                    }
                }
                Text(0, 30, 680, 53, multiplayer ? Copy.Menu : Copy.Paused, 34, Paper);
                Text(0, 84, 680, 31, pauseStatus, 20, Mint);
                Text(0, 117, 680, 31, multiplayer ? Copy.Online : TrialText.Title, 17, multiplayer ? Gold : Muted);
                resume = Button(48, 165, 584, Copy.Resume, Gold);
                practice = Button(48, 249, 284, !multiplayer ? Copy.Retry : Copy.Solo, Mint);
                rooms = Button(348, 249, 284, Copy.Multi, Mint);
                lab = !multiplayer && Button(48, 333, 284, WorkshopText.Lab, Gold);
                editor = !multiplayer && Button(348, 333, 284, WorkshopText.Editor, Mint);
            }
            float bottom = title ? 452 : multiplayer ? 333 : 417;
            float start = title ? 508 : 48, width = title ? 236 : 284;
            float total = width * 2 + 16;
            float item = multiplayer ? width : (total - 32) / 3;
            bool customize = !multiplayer && Button(start, bottom, item, OutfitMenu.Title, Well);
            bool settings = Button(start + total - item * 2 - 16, bottom, item, Copy.Settings, Well);
            bool quit = Button(start + total - item, bottom, item, Copy.Quit, Well);
            bool saved = Time.unscaledTime < savedUntil;
            Text(start, bottom + (title ? 77 : 93), width * 2 + 16, 42,
                saved ? Copy.Saved : title ? Copy.Hint : Copy.Return, 17, saved ? Mint : Muted);

            if (resume) Close();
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
            else if (customize) outfit = new OutfitMenu(solo, font);
            else if (settings)
            {
                preferences.ReadCurrent(cameraRig);
                savedMix = (preferences.Volume, preferences.Music, preferences.Effects);
                UpdateValues();
                page = Page.Settings;
            }
            else if (quit) page = Page.Quit;
        }

        private void DrawConfirm()
        {
            bool quit = page == Page.Quit;
            string warning = title ? TrialText.Title : !multiplayer ? Copy.SoloWarning :
                multiplayer.Room.IsHost ? Copy.HostWarning : Copy.GuestWarning;
            if (quit && Application.isEditor) warning = Copy.EditorStop;
            Text(0, 47, 680, 61, quit ? Copy.QuitPrompt : Copy.LeavePrompt, 32, Paper);
            Text(0, 112, 680, 48, warning, 18, Mint);
            bool cancel = Button(48, 188, 284, Copy.Cancel, Well);
            bool confirm = Button(348, 188, 284, quit ? Copy.Quit : Copy.Leave, Gold, !quit || !Application.isEditor);
            if (cancel) page = Page.Home;
            if (!confirm) return;
            bool toSolo = page == Page.LeaveForSolo;
            Close();
            if (quit) Application.Quit();
            else if (toSolo) multiplayer.BackToSolo();
            else multiplayer.Leave();
        }

        private void DrawSettings()
        {
            Text(0, 25, 680, 56, Copy.Settings, 33, Gold);
            int mouse = Stepper(86, Copy.Sensitivity, sensitivity, true);
            int sound = Stepper(152, Copy.Volume, volume, true);
            int song = Stepper(218, Copy.Music, music, true);
            int fx = Stepper(284, Copy.Effects, effects, true);
            preferences.InvertY = Toggle(350, Copy.InvertY, preferences.InvertY, true);
            bool canResize = !Application.isEditor;
            int size = Stepper(416, Copy.Resolution, resolution, canResize && preferences.Sizes.Count > 1);
            preferences.Fullscreen = Toggle(482, Copy.Fullscreen, preferences.Fullscreen, canResize);
            if (mouse != 0 || sound != 0 || song != 0 || fx != 0 || size != 0)
            {
                preferences.Sensitivity = Mathf.Clamp(preferences.Sensitivity + mouse * .1f, .1f, 8);
                preferences.Volume = Adjust(preferences.Volume, sound);
                preferences.Music = Adjust(preferences.Music, song);
                preferences.Effects = Adjust(preferences.Effects, fx);
                preferences.ApplyMix();
                int count = preferences.Sizes.Count;
                preferences.Size = (preferences.Size + size + count) % count;
                UpdateValues();
            }
            if (!canResize) Text(0, 543, 680, 32, Copy.Editor, 17, Muted);
            bool cancel = Button(48, 579, 284, Copy.Cancel, Well);
            bool apply = Button(348, 579, 284, Copy.Apply, Mint);
            if (apply)
            {
                preferences.Save(cameraRig);
                savedUntil = Time.unscaledTime + 2f;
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
            (preferences.Volume, preferences.Music, preferences.Effects) = savedMix;
            preferences.ApplyMix();
        }

        private void UpdateValues()
        {
            sensitivity = preferences.Sensitivity.ToString("0.0");
            volume = Mathf.RoundToInt(preferences.Volume * 100) + "%";
            music = Mathf.RoundToInt(preferences.Music * 100) + "%";
            effects = Mathf.RoundToInt(preferences.Effects * 100) + "%";
            var size = preferences.Sizes[preferences.Size];
            resolution = $"{size.x} × {size.y}";
        }

        private int Stepper(float y, string caption, string value, bool active)
        {
            Text(40, y, 238, 54, caption, 20, active ? Paper : Muted);
            Text(367, y, 198, 54, value, 22, active ? Mint : Muted);
            bool less = Button(301, y, 54, "−", Well, active, 54);
            bool more = Button(578, y, 54, "+", Well, active, 54);
            return less ? -1 : more ? 1 : 0;
        }

        private bool Toggle(float y, string caption, bool value, bool active)
        {
            Text(40, y, 238, 54, caption, 20, active ? Paper : Muted);
            bool pressed = Button(301, y, 331, value ? Copy.On : Copy.Off, value ? Mint : Well, active, 54);
            return pressed ? !value : value;
        }

        private bool Mode(float top, string caption, string description, Color color)
        {
            const float x = 508, width = 488;
            var rect = new Rect(x, top, width, 79);
            bool hover = rect.Contains(Event.current.mousePosition);
            float y = top + (hover && GUIUtility.hotControl != 0 ? 3 : 0);
            Panel(x, top + 4, width, 79, Shade, 18);
            Panel(x, y, width, 79, hover ? Color.Lerp(color, Paper, .17f) : color, 18);
            Text(x + 21, y + 6, 408, 35, caption, 23, color == Well ? Paper : Ink, true);
            Text(x + 21, y + 41, 408, 29, description, 17, color == Well ? Paper : Ink, true);
            Panel(x + 432, y + 21, 36, 36, Ink, 18);
            Text(x + 432, y + 19, 36, 36, ">", 23, hover ? Gold : Paper);
            if (!GUI.Button(rect, GUIContent.none, GUIStyle.none)) return false;
            solo.GetComponent<RaceAudio>()?.Select();
            return true;
        }

        private bool Button(float x, float y, float width, string caption, Color color, bool active = true, float height = 65)
        {
            var rect = new Rect(x, y, width, height);
            bool hover = active && rect.Contains(Event.current.mousePosition);
            float offset = hover && GUIUtility.hotControl != 0 ? 3 : 0;
            Panel(x, y + 4, width, height, Shade, 17);
            Panel(x, y + offset, width, height, !active ? Well : hover ? Color.Lerp(color, Paper, .2f) : color, 17);
            Text(x, y + offset, width, height, caption, 21, !active ? Muted : color == Well ? Paper : Ink);
            if (!active || !GUI.Button(rect, GUIContent.none, GUIStyle.none)) return false;
            solo.GetComponent<RaceAudio>()?.Select();
            return true;
        }

        private void Text(float x, float y, float width, float height, string value, int size, Color color, bool left = false)
        {
            if (Event.current.type != EventType.Repaint) return;
            label.fontSize = size;
            label.alignment = left ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
            label.normal.textColor = color;
            GUI.Label(new Rect(x, y, width, height), value, label);
        }
    }
}
