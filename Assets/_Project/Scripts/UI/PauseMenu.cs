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
        private bool title, frozeTime;
        private float savedTimeScale, savedUntil;
        private string sensitivity, volume, resolution;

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
            if (!IsOpen) OpenMenu(false);
            else if (page != Page.Home) page = Page.Home;
            else if (title) page = Page.Quit;
            else Close();
        }

        internal void ShowTitle() => OpenMenu(true);

        private void OpenMenu(bool initial)
        {
            title = initial;
            page = Page.Home;
            savedUntil = 0;
            multiplayer = input.ExternalSimulation ? solo.GetComponent<LocalMultiplayer>() : null;
            input.SetMenuOpen(true);
            if (hud) hud.MenuOpen = true;
            frozeTime = !input.ExternalSimulation && solo.isActiveAndEnabled;
            if (!frozeTime) return;
            savedTimeScale = Time.timeScale;
            Time.timeScale = 0;
        }

        internal void Close()
        {
            if (!IsOpen) return;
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
            float height = page == Page.Settings ? 592 : page == Page.Home ? (multiplayer ? 512 : 596) : 300;
            var matrix = GUI.matrix;
            int depth = GUI.depth;
            GUI.depth = -100;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            Panel(0, 0, w, h, Shade, 0);
            GUI.BeginGroup(new Rect((w - 680) / 2, (h - height) / 2, 680, height));
            try
            {
                Panel(0, 7, 680, height - 7, Shade, 34);
                Panel(0, 0, 680, height - 7, Ink, 34);
                Panel(295, 17, 90, 6, Mint, 3);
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
            if (title)
            {
                Text(0, 40, 680, 63, Copy.Title, 45, Gold);
                Text(0, 104, 680, 44, TrialText.Title, 30, Paper);
                Text(0, 160, 680, 30, Copy.Motto, 18, Mint);
                Text(0, 192, 680, 30, TrialText.Motto, 18, Paper);
            }
            else
            {
                Text(0, 44, 680, 61, multiplayer ? Copy.Menu : Copy.Paused, 37, Paper);
                Text(0, 105, 680, 34, multiplayer ? Copy.Online : TrialText.Title, 18, Mint);
            }
            bool resume = !title && Button(48, 165, 584, Copy.Resume, Gold);
            bool practice = Button(48, 249, 284, !title && !multiplayer ? Copy.Retry : Copy.Solo, title ? Gold : Mint);
            bool rooms = Button(348, 249, 284, Copy.Multi, Mint);
            bool lab = !multiplayer && Button(48, 333, 284, WorkshopText.Lab, Gold);
            bool editor = !multiplayer && Button(348, 333, 284, WorkshopText.Editor, Mint);
            float bottom = multiplayer ? 333 : 417;
            bool settings = Button(48, bottom, 284, Copy.Settings, Well);
            bool quit = Button(348, bottom, 284, Copy.Quit, Well);
            bool saved = Time.unscaledTime < savedUntil;
            Text(0, bottom + 93, 680, 42, saved ? Copy.Saved : title ? Copy.Hint : Copy.Return, 17, saved ? Mint : Muted);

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
            else if (settings)
            {
                preferences.ReadCurrent(cameraRig);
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
            Text(0, 33, 680, 56, Copy.Settings, 33, Gold);
            int mouse = Stepper(108, Copy.Sensitivity, sensitivity, true);
            int sound = Stepper(175, Copy.Volume, volume, true);
            preferences.InvertY = Toggle(242, Copy.InvertY, preferences.InvertY, true);
            bool canResize = !Application.isEditor;
            int size = Stepper(309, Copy.Resolution, resolution, canResize && preferences.Sizes.Count > 1);
            preferences.Fullscreen = Toggle(376, Copy.Fullscreen, preferences.Fullscreen, canResize);
            if (mouse != 0 || sound != 0 || size != 0)
            {
                preferences.Sensitivity = Mathf.Clamp(preferences.Sensitivity + mouse * .1f, .1f, 8);
                preferences.Volume = Mathf.Clamp01(preferences.Volume + sound * .05f);
                int count = preferences.Sizes.Count;
                preferences.Size = (preferences.Size + size + count) % count;
                UpdateValues();
            }
            if (!canResize) Text(0, 440, 680, 32, Copy.Editor, 17, Muted);
            bool cancel = Button(48, 485, 284, Copy.Cancel, Well);
            bool apply = Button(348, 485, 284, Copy.Apply, Mint);
            if (apply)
            {
                preferences.Save(cameraRig);
                savedUntil = Time.unscaledTime + 2f;
            }
            if (cancel || apply) page = Page.Home;
        }

        private void UpdateValues()
        {
            sensitivity = preferences.Sensitivity.ToString("0.0");
            volume = Mathf.RoundToInt(preferences.Volume * 100) + "%";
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

        private bool Button(float x, float y, float width, string caption, Color color, bool active = true, float height = 65)
        {
            var rect = new Rect(x, y, width, height);
            bool hover = active && rect.Contains(Event.current.mousePosition);
            float offset = hover && GUIUtility.hotControl != 0 ? 3 : 0;
            Panel(x, y + 4, width, height, Shade, 17);
            Panel(x, y + offset, width, height, !active ? Well : hover ? Color.Lerp(color, Paper, .2f) : color, 17);
            Text(x, y + offset, width, height, caption, 21, !active ? Muted : color == Well ? Paper : Ink);
            return active && GUI.Button(rect, GUIContent.none, GUIStyle.none);
        }

        private void Text(float x, float y, float width, float height, string value, int size, Color color)
        {
            if (Event.current.type != EventType.Repaint) return;
            label.fontSize = size;
            label.normal.textColor = color;
            GUI.Label(new Rect(x, y, width, height), value, label);
        }
    }
}
