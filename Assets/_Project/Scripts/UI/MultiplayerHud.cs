using System.Globalization;
using UnityEngine;
using Copy = WhoPutThatThere.MultiplayerText;

namespace WhoPutThatThere
{
    [DisallowMultipleComponent]
    public sealed class MultiplayerHud : MonoBehaviour
    {
        [SerializeField] private LocalMultiplayer game;
        [SerializeField] private Font font;

        internal static readonly Color Ink = new Color32(19, 38, 68, 249);
        internal static readonly Color Well = new Color32(37, 66, 100, 255);
        internal static readonly Color Gold = new Color32(255, 207, 65, 255);
        internal static readonly Color Coral = new Color32(255, 145, 124, 255);
        internal static readonly Color Mint = new Color32(97, 240, 203, 255);
        internal static readonly Color Paper = new Color32(255, 253, 239, 255);
        internal static readonly Color Muted = new Color32(170, 193, 222, 255);
        internal static readonly Color Shade = new Color32(12, 24, 51, 131);

        private string nickname = "";
        private string portText = "7777";
        private bool online;
        private string joinCode = "";
        private string lastCode, validCode = "";
        private float copyUntil, pasteUntil;
        private bool copied, pasted, hideMessage;
        private MatchHud match;
        private Showroom stage;
        private int first;
        private readonly TrapActionHud trapAction = new TrapActionHud();
        private readonly MenuFocus focus = new MenuFocus();
        private bool english;

        internal Showroom Stage => stage ??= new Showroom(game.Practice.Runner);
        private void ReleaseStage()
        {
            stage?.Dispose();
            stage = null;
            first = 0;
        }

        private void LateUpdate()
        {
            if (stage == null) return;
            if (!game || !game.enabled || coursePicker != null || options != null ||
                game.Room.State is not (RoomState.Lobby or RoomState.RoundResult or RoomState.FinalResult))
                ReleaseStage();
        }
        private int colorIndex;
        private OutfitMenu outfit;
        private CourseShelf coursePicker;
        private MatchOptionsHud options;
        private string matchSummary, matchModifiers, matchStart, courseDetails;
        private MatchOptions displayed;
        private CourseLayout displayedCourse;
        private string courseWarning;
        private GUIStyle label, field;
        private readonly GUIContent measure = new GUIContent();
        private readonly Rect[] nameplates = new Rect[RoomSession.Capacity];
        private readonly string[] seats = new string[RoomSession.Capacity];
        private int lastPort = -1, lastLobbyCount = -1, lastReady = -1, lastRaceCount = -1, lastFalls = -1, lastPlace = -1;
        private string roomInfo, runnerInfo, result, readiness, occupancy;

        internal string Seat(int slot) => seats[slot];

        public void Configure(LocalMultiplayer session, Font korean)
        {
            game = session;
            font = korean;
            label = field = null;
            for (int i = 0; i < seats.Length; ++i)
                seats[i] = (i + 1).ToString("00", CultureInfo.InvariantCulture);
            match = new MatchHud(this, game);
        }

        internal void CloseOutfit()
        {
            outfit?.Dispose();
            outfit = null;
        }

        private void OnDisable() { CloseOutfit(); ReleaseStage(); }

        private void OnGUI()
        {
            if (!game || !font) return;
            if (english != UiLanguage.English)
            {
                english = UiLanguage.English;
                lastPort = lastRaceCount = lastPlace = -1;
                matchSummary = null;
            }
            var room = game.Room;
            if (outfit != null && (room.State != RoomState.Menu || game.Busy)) CloseOutfit();
            if (room.State == RoomState.Building || game.MenuOpen) return;
            focus.Begin((int)room.State * 10 + (coursePicker != null ? 1 : options != null ? 2 : outfit != null ? 3 : online ? 4 : 0));
            bool running = room.State == RoomState.Racing || room.State == RoomState.Countdown;
            if (running && Event.current.type != EventType.Repaint) return;
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            if (scale <= 0) return;
            float w = Screen.width / scale, h = Screen.height / scale;
            if (label == null)
            {
                // 입력 및 수신한 닉네임은 서식 태그가 없는 일반 텍스트로 그린다.
                label = new GUIStyle { font = font, richText = false, clipping = TextClipping.Clip };
                field = new GUIStyle(label)
                {
                    fontSize = 22, alignment = TextAnchor.MiddleLeft,
                    padding = new RectOffset(15, 15, 0, 0)
                };
                field.normal.textColor = field.focused.textColor = Paper;
                field.active.textColor = field.hover.textColor = Paper;
            }

            var previous = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            try
            {
                if (running)
                {
                    bool board = room.IsMatch && Application.isFocused && ControllerInput.Board;
                    int target = !board ? trapAction.Target(game) : -1;
                    if (!board) DrawNames(room, w, h, scale, target);
                    if (room.IsMatch) match.DrawRace(w, h);
                    else DrawPractice(room, w, h);
                    if (room.State == RoomState.Racing && !board)
                    {
                        DrawDeviceContact(room);
                        trapAction.Draw(this, game, h, target);
                    }
                    return;
                }
                if (room.State == RoomState.RoundResult || room.State == RoomState.FinalResult)
                {
                    match.DrawResults(w, h);
                    return;
                }

                Panel(0, 0, w, h, Shade, 0);
                if (outfit != null)
                {
                    GUI.BeginGroup(new Rect((w - OutfitMenu.Width) / 2, (h - OutfitMenu.Height) / 2,
                        OutfitMenu.Width, OutfitMenu.Height));
                    try
                    {
                        if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.Escape)
                        {
                            Event.current.Use();
                            CloseOutfit();
                        }
                        else if (outfit.Draw()) CloseOutfit();
                    }
                    finally { GUI.EndGroup(); }
                    return;
                }
                bool lobby = room.State == RoomState.Lobby;
                bool connecting = room.State == RoomState.Connecting || game.Busy;
                if (!lobby || !room.IsHost)
                {
                    coursePicker = null;
                    options = null;
                }
                float width = lobby ? 1056 : 784;
                float height = lobby ? 680 : connecting ? 276 : 552;
                GUI.BeginGroup(new Rect((w - width) / 2, (h - height) / 2, width, height));
                try
                {
                    Panel(0, 6, width, height - 6, Shade, 32);
                    Panel(0, 0, width, height - 6, Ink, 32);
                    Panel(width * .5f - 36, 9, 72, 5, Mint, 3);
                    if (coursePicker != null) DrawCoursePicker(room);
                    else if (lobby && options != null)
                    {
                        if (options.Draw(room)) options = null;
                    }
                    else if (lobby) DrawLobby(room);
                    else if (connecting) DrawConnecting();
                    else DrawMenu();
                }
                finally { GUI.EndGroup(); }
            }
            finally { GUI.matrix = previous; }
        }

        internal void SetLocalPlayer(string name, int color, int port)
        {
            online = false;
            nickname = name;
            colorIndex = color;
            portText = port.ToString(CultureInfo.InvariantCulture);
            hideMessage = false;
        }

        internal void SetOnlinePlayer(string name, int color)
        {
            nickname = name;
            colorIndex = color;
            SetInvite(string.Empty);
            hideMessage = false;
        }

        internal void SetInvite(string code)
        {
            online = true;
            joinCode = code;
            RoomInvite.TryRead(code, out validCode);
            pasteUntil = copyUntil = 0;
            hideMessage = true;
        }

        private void DrawMenu()
        {
            Text(40, 27, 240, 46, MatchText.Menu, 32, Paper, true);
            Text(40, 76, 265, 30, Copy.Subtitle, 16, Mint, true);
            bool localTab = Button(309, 38, 119, 45, MatchText.Local, online ? Well : Mint);
            bool onlineTab = Button(438, 38, 119, 45, MatchText.Internet, online ? Mint : Well);
            bool solo = Button(587, 38, 157, 45, Copy.Solo, Well);
            float split = online ? 382 : 555;
            Text(40, 125, 260, 30, Copy.Name, 18, Paper, true);
            Text(split, 125, 120, 30, online ? MatchText.Code : Copy.Port, 18, Paper, true);
            bool clear = online && Button(552, 119, 86, 32, MatchText.Clear, Well, joinCode.Length > 0);
            bool paste = online && Button(650, 119, 94, 32, MatchText.Paste, Mint);
            string name = Field(40, split - 60, "nickname", nickname, 12);
            if (name != nickname) hideMessage = true;
            nickname = name;
            if (online)
            {
                // 너무 긴 붙여넣기를 유효한 16자리 코드로 잘라서 참가하지 않는다.
                string code = Field(split, 744 - split, "code", joinCode, RoomInvite.MaxLength + 1);
                if (code != joinCode)
                {
                    joinCode = code;
                    RoomInvite.TryRead(code, out validCode);
                    pasteUntil = 0;
                    hideMessage = true;
                }
            }
            else
            {
                string entered = Field(split, 744 - split, "port", portText, 6);
                if (entered != portText) hideMessage = true;
                portText = entered;
            }
            Text(40, 238, 130, 32, Copy.Color, 18, Paper, true);
            bool customize = Button(180, 233, 174, 40, OutfitMenu.Title, Mint);
            Text(382, 238, 362, 32, Copy.AutoColor, 16, Muted);
            for (int i = 0; i < RoomSession.Capacity; i++)
            {
                var cell = new Rect(40 + i * 44, 282, 44, 44);
                if (GUI.Button(cell, GUIContent.none, GUIStyle.none))
                {
                    colorIndex = i;
                    game.GetComponent<RaceAudio>()?.Select();
                }
                if (i == colorIndex || cell.Contains(Event.current.mousePosition))
                    Panel(cell.x + 1, 283, 42, 42, i == colorIndex ? Paper : Muted, 21);
                Panel(cell.x + 4, 286, 36, 36, Ink, 18);
                Panel(cell.x + 6, 288, 32, 32, RunnerColors.Get(i), 16);
                if (i == colorIndex) Panel(cell.x + 17, 299, 10, 10, Ink, 5);
            }

            bool validPort = int.TryParse(portText, NumberStyles.None, CultureInfo.InvariantCulture, out int port)
                && port >= 1024 && port <= 65535;
            bool validName = RoomProtocol.ValidName(nickname);
            bool configured = !online || RoomInvite.HasProject(Application.cloudProjectId);
            var steam = game.Steam;
            bool hasOffer = steam != null && (steam.Offered || steam.Busy);
            bool readInvite = hasOffer && Button(40, 343, 704, 40,
                steam.Busy ? UiLanguage.T("Steam 초대 확인 중…", "Checking Steam invite…") : UiLanguage.T("Steam 초대 확인   ·   참가 코드 가져오기", "Read Steam invite code"), Mint, !steam.Busy);
            if (!hasOffer) Text(40, 347, 704, 36, steam?.Notice ?? (!configured ? UiLanguage.T("로컬 빌드입니다. 인터넷 방에는 UGS 버전 ZIP이 필요합니다.", "Online rooms need a ZIP with UGS configured.") :
                online ? MatchText.Help : Copy.Help), 16, configured ? Muted : Gold);
            bool pasteNotice = online && Time.unscaledTime < pasteUntil;
            string warning = pasteNotice ? pasted ? MatchText.Pasted : MatchText.InvalidClipboard :
                !online && !validPort ? Copy.PortError :
                online && joinCode.Length > 0 && validCode.Length == 0 ? MatchText.InvalidCode :
                !validName ? nickname.Length == 0 ? Copy.EnterName : Copy.NameError :
                hideMessage ? string.Empty : game.Message;
            Text(40, 383, 704, 36, warning, 17, pasteNotice && pasted ? Mint : Gold);
            bool host = Button(40, 442, 342, 68, online ? MatchText.Create : Copy.Host, Gold,
                validName && (online || validPort));
            bool join = Button(402, 442, 342, 68, online ? MatchText.Join : Copy.Join, Mint,
                validName && (online ? validCode.Length > 0 : validPort));

            // 현재 화면의 컨트롤 ID가 모두 발급된 뒤에만 상태를 전환한다.
            if (customize || readInvite || localTab || onlineTab || solo || host || join || paste || clear) GUI.FocusControl(null);
            if (host || join)
            {
                hideMessage = false;
                pasteUntil = copyUntil = 0;
            }
            if (customize) outfit = new OutfitMenu(game.Practice, font, colorIndex);
            else if (readInvite) steam.ReadInvite(game.Room, Time.realtimeSinceStartupAsDouble);
            else if (paste)
            {
                // 붙여넣기는 입력란만 채운다. 정상 코드여도 사용자가 참가를 눌러야 한다.
                pasted = DesktopInvites.Paste(game);
                pasteUntil = Time.unscaledTime + 2.5f;
            }
            else if (clear) SetInvite(string.Empty);
            else if (localTab || onlineTab)
            {
                if (online != onlineTab) hideMessage = true;
                online = onlineTab;
                pasteUntil = 0;
            }
            else if (solo) game.BackToSolo();
            else if (host && online) game.HostOnline(nickname.Trim(), colorIndex);
            else if (join && online) game.JoinOnline(nickname.Trim(), colorIndex, validCode);
            else if (host) game.Host(nickname.Trim(), colorIndex, port);
            else if (join) game.Join(nickname.Trim(), colorIndex, port);
        }

        private string Field(float x, float width, string id, string value, int maxChars)
        {
            bool focused = GUI.GetNameOfFocusedControl() == id;
            Panel(x, 162, width, 56, focused ? Mint : Well, 14);
            Panel(x + 2, 164, width - 4, 52, Well, 12);
            field.fontSize = id == "code" ? 19 : 22;
            GUI.SetNextControlName(id);
            return GUI.TextField(new Rect(x, 162, width, 56), value, maxChars, field);
        }

        private void DrawConnecting()
        {
            Text(40, 37, 704, 56, Copy.Connecting, 30, Paper);
            string message = game.Busy ? game.ConnectionStatus : game.Message;
            Text(40, 98, 704, 40, string.IsNullOrEmpty(message) ? Copy.WaitingForResponse : message, 18, Mint);
            bool cancel = Button(40, 172, 342, 64, Copy.Cancel, Gold);
            bool solo = Button(402, 172, 342, 64, Copy.Solo, Well);
            if (cancel) game.Leave();
            else if (solo) game.BackToSolo();
        }

        private void DrawLobby(RoomSession room)
        {
            string code = room.IsOnline ? room.JoinCode : null;
            int readyCount = room.ReadyCount;
            if (lastPort != room.Port || lastLobbyCount != room.Count || lastCode != code || lastReady != readyCount)
            {
                if (lastCode != code) copyUntil = 0;
                lastPort = room.Port;
                lastLobbyCount = room.Count;
                lastReady = readyCount;
                lastCode = code;
                roomInfo = room.IsOnline ? MatchText.OnlineInfo(code) : Copy.RoomInfo(lastPort);
                readiness = Copy.Readiness(readyCount, room.Count);
                occupancy = Copy.Occupancy(room.Count);
            }
            Text(36, 17, 117, 50, Copy.Lobby, 32, Paper, true);
            Panel(158, 24, 89, 38, Well, 15);
            Text(158, 24, 89, 38, room.IsOnline ? MatchText.Internet : MatchText.Local, 16, Mint);
            Text(260, 18, 141, 50, occupancy, 17, Paper);
            Text(406, 18, 138, 50, readiness, 17, Gold);
            Text(36, 69, 508, 36, roomInfo, 21, Mint, true);

            bool copyNotice = room.IsOnline && Time.unscaledTime < copyUntil;
            bool copy = room.IsOnline && Button(548, 38, 148, 46,
                copyNotice && copied ? MatchText.Copied : MatchText.CopyCode, Mint, !string.IsNullOrEmpty(code));
            bool solo = Button(710, 38, 148, 46, Copy.Solo, Well);
            bool leave = Button(872, 38, 148, 46, Copy.Leave, Well);
            Panel(36, 110, 984, 48, Well, 13);
            Text(55, 110, 75, 48, UiLanguage.T("코스","Course"), 16, Muted, true);
            Text(129, 110, 396, 48, room.Layout?.Name ?? WorkshopText.Sky, 19, Gold, true);
            bool choose = room.IsHost && Button(862, 114, 149, 38, UiLanguage.T("맵 선택","Pick map"), Mint);
            if (matchSummary == null || !room.Options.Equals(displayed) || displayedCourse != room.Layout)
            {
                displayed = room.Options;
                displayedCourse = room.Layout;
                matchSummary = MatchText.Summary(displayed);
                matchModifiers = MatchText.Modifiers(displayed, displayedCourse);
                matchStart = MatchText.Start(displayed.Rounds);
                courseDetails = displayedCourse == null ? UiLanguage.T("기본 코스", "Standard course")
                    : UiLanguage.English ? $"{displayedCourse.Devices.Count} preset devices    ·    Auto share"
                    : $"사전 장치 {displayedCourse.Devices.Count}개    ·    자동 공유";
            }
            Text(526, 110, 325, 48, courseDetails, 16, Paper);
            Panel(36, 164, 984, 48, Well, 13);
            Text(55, 164, 75, 48, UiLanguage.T("대전","Match"), 16, Muted, true);
            Text(129, 164, 728, 24, matchSummary, 16, Paper, true);
            Text(129, 188, 728, 24, matchModifiers, 15, Mint, true);
            bool configure = room.IsHost && Button(862, 168, 149, 38, MatchText.Settings, Gold);
            // 명단은 16석을 유지하고 왼쪽 무대만 네 명씩 전환한다.
            first = Mathf.Min(first, Mathf.Max(0, (room.Count - 1) / 4 * 4));
            Panel(36, 222, 480, 340, Well, 20);
            Text(53, 228, 295, 34, "WPTT   /   CREW", 17, Mint, true);
            if (Button(370, 228, 60, 32, "<", Ink, first > 0)) first -= 4;
            if (Button(440, 228, 60, 32, ">", Ink, first + 4 < room.Count)) first += 4;
            Stage.Draw(room, new Rect(40, 270, 472, 210), null, first);
            Text(46, 517, 460, 37, UiLanguage.T("F6 인사    F7 환호    F8 꾸벅", "F6 Wave    F7 Cheer    F8 Bow"), 16, Muted);
            int filled = 0;
            float stand = 472f / Mathf.Clamp(room.Count - first, 1, 4);
            for (int i = 0; i < room.Players.Length; i++)
            {
                var player = room.Players[i];
                float x = 530 + (i / 8) * 248, y = 222 + i % 8 * 43;
                bool self = i == room.LocalSlot;
                Panel(x, y, 242, 39, self ? Paper : Well, 11);
                if (player == null)
                {
                    Text(x + 12, y, 37, 39, Seat(i), 14, Muted);
                    Text(x + 55, y, 174, 39, Copy.Open, 15, Muted, true);
                    continue;
                }
                var paint = RunnerColors.Get(player.Color);
                int col = filled++ - first;
                if (col >= 0 && col < 4)
                {
                    float u = 40 + stand * col;
                    Panel(u + 11, 478, stand - 22, 5, paint, 2);
                    Text(u + 4, 484, stand - 8, 30, player.Name, 16, Paper);
                }
                Panel(x + 6, y + 6, 27, 27, Ink, 14);
                Panel(x + 9, y + 9, 21, 21, paint, 11);
                Text(x + 36, y, 130, 39, player.Name, 16, self ? Ink : Paper, true);
                string state = i == 0 ? Copy.Leader : player.Ready ? Copy.Ready : Copy.Waiting;
                Panel(x + 168, y + 5, 68, 29, Ink, 11);
                Text(x + 170, y + 5, 64, 29, state, 14, i == 0 ? Gold : player.Ready ? Mint : Muted);
            }
            var me = room.LocalSlot >= 0 ? room.Players[room.LocalSlot] : null;
            bool ready = me != null && me.Ready;
            string hint = room.Count < 2 ? Copy.NeedPlayers :
                !room.IsHost && !ready ? Copy.ReadyAction :
                readyCount < room.Count ? Copy.NeedReady : room.IsHost ? Copy.AllReady : Copy.StartSoon;
            var steam = game.Steam;
            string note = copyNotice ? copied ? MatchText.SendInvite : MatchText.CopyFailed :
                room.IsOnline && room.IsHost && steam?.Notice != null ? steam.Notice :
                !string.IsNullOrEmpty(game.Message) ? game.Message :
                room.IsHost ? room.Count < 2 ? Copy.HostHint : Copy.HostClosing : Copy.GuestHint;
            Text(36, 572, 383, 35, hint, 18, Paper, true);
            Text(36, 610, 383, 32, note, 16, copyNotice && copied ? Mint : Gold, true);

            bool invite = room.IsHost && room.IsOnline && steam != null &&
                Button(428, 579, 183, 64, steam.Busy ? UiLanguage.T("초대 준비 중…", "Preparing invite…") : UiLanguage.T("Steam 초대", "Steam invite"), Mint,
                    !steam.Busy && room.Count < RoomSession.Capacity);
            bool quick = room.IsHost && !room.IsOnline &&
                Button(428, 579, 183, 64, Copy.QuickPractice, Well, room.CanStart);
            bool practice = room.IsHost && Button(624, 579, 173, 64, MatchText.Practice, Well, room.CanStart);
            string action = room.IsHost ? matchStart : ready ? Copy.ToggleOff : Copy.ToggleOn;
            bool activate = Button(810, 579, 210, 64, action, room.IsHost ? Gold : Mint,
                room.IsHost ? room.CanStart : me != null);
            if (invite) steam.Invite(room, Time.realtimeSinceStartupAsDouble);
            else if (copy)
            {
                copied = DesktopInvites.Copy(room);
                copyUntil = Time.unscaledTime + 2;
            }
            else if (leave) game.Leave();
            else if (solo) game.BackToSolo();
            else if (configure) options = new MatchOptionsHud(this, room.Options);
            else if (choose)
            {
                coursePicker = new CourseShelf(game.Library);
                courseWarning = string.Empty;
            }
            else if (quick) room.StartLocalPractice();
            else if (practice) game.StartRace();
            else if (activate && room.IsHost) game.StartMatch();
            else if (activate) game.ToggleReady();
        }

        private void DrawCoursePicker(RoomSession room)
        {
            Text(32, 5, 992, 42, UiLanguage.T("함께 달릴 맵 선택", "Choose a course"), 29, Gold);
            Text(32, 43, 992, 28, WorkshopText.LobbyTip, 16, Paper);
            for (int i = 0; i < KineticCourses.Count; i++)
            {
                if (!Button(62 + i * 314, 75, 303, 40, WorkshopText.Kinetic(i), Mint)) continue;
                if (room.SelectCourse(KineticCourses.Create(i), out courseWarning)) coursePicker = null;
                return;
            }
            for (int i = 0; i < ChallengeCourses.Count; i++)
            {
                if (!Button(62 + i * 314, 123, 303, 40, WorkshopText.Challenge(i), Coral)) continue;
                if (room.SelectCourse(ChallengeCourses.Create(i), out courseWarning)) coursePicker = null;
                return;
            }
            for (int i = 0; i < OfficialCourses.Count; i++)
            {
                var theme = (CourseTheme)(i + 1);
                if (Button(62 + i % 3 * 314, 171 + i / 3 * 44, 303, 36,
                    UiLanguage.T(OfficialCourses.Name(theme), OfficialCourses.EnglishName(theme)), Gold))
                {
                    if (room.SelectCourse(OfficialCourses.Create(theme), out courseWarning)) coursePicker = null;
                    return;
                }
            }
            bool sky = Button(62, 259, 223, 36, WorkshopText.Sky, Mint);
            bool lab = Button(298, 259, 223, 36, WorkshopText.Lab, Gold);
            bool template = Button(534, 259, 223, 36, WorkshopText.Template, Mint);
            bool festival = Button(770, 259, 223, 36, WorkshopText.Festival, Mint);
            bool climb = Button(62, 303, 223, 36, UiLanguage.T(CourseRoutes.ClimbName, "Cloud climb"), Mint);
            bool descent = Button(298, 303, 223, 36, UiLanguage.T(CourseRoutes.DescentName, "Starfall"), Mint);
            bool straight = Button(534, 303, 223, 36, UiLanguage.T(CourseRoutes.StraightName, "Assembly line"), Mint);
            bool tower = Button(770, 303, 223, 36, UiLanguage.T(CourseRoutes.TowerName, "Windup spire"), Gold);
            Text(62, 341, 932, 28, UiLanguage.T("내가 저장한 맵", "My saved courses"), 17, Mint, true);
            if (Button(62, 577, 255, 57, UiLanguage.T("이전 6개", "Previous 6"), Well)) coursePicker.Turn(-1);
            if (Button(739, 577, 255, 57, UiLanguage.T("다음 6개", "Next 6"), Well)) coursePicker.Turn(1);
            int slot = -1;
            for (int j = 0; j < CourseShelf.PageSize; ++j)
            {
                int i = coursePicker.First + j;
                float left = 62 + j % 2 * 476, top = 371 + j / 2 * 53;
                if (Button(left, top, 456, 46, coursePicker.Labels[i], Well, coursePicker.Available[i])) slot = i;
                CourseMiniMap.Draw(new Rect(left + 6, top + 3, 42, 43), coursePicker.Maps[i]);
            }
            Text(40, 528, 976, 38, courseWarning, 16, Gold);
            if (Button(346, 577, 364, 57, UiLanguage.T("대기실로 돌아가기", "Back to lobby"), Well))
            {
                coursePicker = null;
                return;
            }
            if (slot < 0 && !sky && !lab && !template && !climb && !descent && !straight && !tower && !festival) return;
            CourseLayout selected = lab ? CourseLibrary.Showcase() : template ? CourseLayout.Template() :
                tower ? CourseRoutes.Tower() : festival ? CourseLayout.Festival() :
                climb ? CourseRoutes.Climb() : descent ? CourseRoutes.Descent() : straight ? CourseRoutes.Straight() : null;
            if (slot >= 0 && !game.Library.Read(slot, out selected, out courseWarning)) return;
            if (room.SelectCourse(selected, out courseWarning)) coursePicker = null;
        }

        // 내 캐릭터 또는 관전 대상에게 마지막으로 작용한 장치를 호스트의 기록으로 보여 준다.
        private void DrawDeviceContact(RoomSession room)
        {
            int slot = game.Spectating >= 0 ? game.Spectating : room.LocalSlot;
            if ((uint)slot >= room.Players.Length) return;
            var runner = room.Players[slot];
            if (runner == null || runner.Done) return;
            var pose = runner.Pose;
            bool contact = (uint)runner.LastDevice < room.Devices.Count &&
                room.SnapshotTick - runner.LastDeviceTick <= RoomSession.TickRate * 2;
            bool caught = pose.TrapTicks > 0;
            int tick = game.DeviceTick;
            var trap = caught ? pose.Trap : contact ? default : MapTrapText.Nearby(room.Layout, pose, tick);
            if (trap != default)
            {
                var shade = caught ? Mint : MapTrapRules.Active(trap, tick) ? Coral : Gold;
                Panel(24, 166, 324, 72, Ink, 18);
                Text(40, 168, 294, 31, MapTrapText.Name(trap), 19, shade, true);
                Text(40, 196, 294, 30, caught ? MapTrapText.Hint(trap) : MapTrapText.Avoid(trap), 15, Paper, true);
                if (caught)
                {
                    float left = Mathf.Clamp01((float)pose.TrapTicks / MapTrapRules.Duration(trap));
                    Panel(40, 226, 292, 5, Well, 2);
                    Panel(40, 226, left * 292, 5, shade, 2);
                }
                return;
            }
            if (!contact) return;

            var device = room.Devices[runner.LastDevice];
            var owner = device.Owner < 0 ? null : room.Players[device.Owner];
            bool self = device.Owner == slot;
            string name = device.Owner < 0 ? WorkshopText.Neutral : self ? MatchText.Self : owner?.Name ?? MatchText.Departed;
            var color = owner != null ? RunnerColors.Get(owner.Color) : Muted;
            Panel(24, 166, 324, 72, Ink, 18);
            DeviceIcons.Draw(new Rect(36, 175, 54, 54), device.Kind);
            Text(102, 170, 232, 34, BuildText.Names[(int)device.Kind], 19, self ? Gold : Mint, true);
            Panel(102, 211, 14, 14, color, 7);
            Text(124, 204, 210, 28, name, 15, Paper, true);
        }

        private void DrawPractice(RoomSession room, float w, float h)
        {
            var me = room.LocalSlot >= 0 ? room.Players[room.LocalSlot] : null;
            if (me == null) return;
            if (!me.Done) match.DrawRecovery(w, h, me);
            if (room.IsLab)
            {
                Panel(24, 24, 328, 72, Ink, 20);
                Text(40, 30, 296, 32, room.Layout.Name, 21, Gold);
                Text(40, 59, 296, 27, WorkshopText.Testing, 16, Mint);
                Panel(w / 2 - 335, h - 80, 670, 54, Ink, 20);
                Text(w / 2 - 335, h - 80, 670, 54, WorkshopText.TestKeys, 18, Paper);
                if (me.Done || !game.Captured)
                {
                    Panel(w / 2 - 220, 32, 440, 58, Gold, 21);
                    Text(w / 2 - 220, 32, 440, 58, me.Done ? WorkshopText.Complete : Copy.Resume, 20, Ink);
                }
                return;
            }
            if (lastFalls != me.Falls || lastRaceCount != room.Count)
            {
                lastFalls = me.Falls;
                lastRaceCount = room.Count;
                runnerInfo = Copy.RunnerInfo(lastFalls, lastRaceCount);
            }
            if (lastPlace != me.FinishPlace)
            {
                lastPlace = me.FinishPlace;
                result = Copy.Finish(lastPlace);
            }
            Panel(24, 24, 340, 72, Ink, 20);
            Panel(42, 45, 30, 30, RunnerColors.Get(me.Color), 15);
            Text(86, 29, 263, 34, me.Name, 20, Paper, true);
            Text(86, 62, 263, 26, MatchText.Practice, 15, Mint, true);
            Panel(w - 266, 24, 242, 56, Ink, 19);
            Text(w - 266, 24, 242, 56, runnerInfo, 18, Gold);
            if (lastPlace > 0)
            {
                Panel(w / 2 - 140, 24, 280, 58, Gold, 24);
                Text(w / 2 - 140, 24, 280, 58, result, 25, Ink);
                match.DrawSpectator(w, h, result);
            }
            if (!game.Captured && !me.Done)
            {
                Panel(w / 2 - 240, 107, 480, 42, Gold, 21);
                Text(w / 2 - 240, 107, 480, 42, Copy.Resume, 17, Ink);
            }
            Panel(w / 2 - 306, h - 72, 612, 48, Ink, 20);
            string controls = me.Done ? room.IsHost ? Copy.HostFinishedControls : Copy.FinishedControls :
                room.IsHost ? Copy.HostControls : Copy.Controls;
            Text(w / 2 - 306, h - 72, 612, 48, controls, 17, Paper);
        }

        private void DrawNames(RoomSession room, float w, float h, float scale, int target)
        {
            var camera = game.Lens;
            if (!camera) return;
            int visible = 0;
            for (int i = 0; i < room.Players.Length; i++)
            {
                var player = room.Players[i];
                if (player == null || i == room.LocalSlot || player.Eliminated || i == game.Spectating) continue;
                var runner = game.Runner(i);
                if (!runner) continue;
                Vector3 screen = camera.WorldToScreenPoint(runner.position + Vector3.up * 1.97f);
                if (screen.z <= camera.nearClipPlane || screen.z > camera.farClipPlane) continue;
                label.fontSize = 15;
                measure.text = player.Name;
                float width = label.CalcSize(measure).x + 40f;
                var box = new Rect(screen.x / scale - width / 2, h - screen.y / scale - 28, width, 28);
                if (screen.x < 0 || screen.x >= Screen.width ||
                    box.yMax > h - (game.Spectating >= 0 ? 163 : 78)) continue;
                box.x = Mathf.Clamp(box.x, 8, w - width - 8);
                // 출발할 때 몰려 있는 로봇의 이름표를 위쪽 빈 줄로 민다.
                for (int j = 0; j < visible; j++)
                {
                    if (!box.Overlaps(nameplates[j])) continue;
                    box.y = nameplates[j].y - 30;
                    j = -1;
                }
                if (box.y < 100) continue;
                nameplates[visible++] = box;
                if (i == target) Panel(box.x - 2, box.y - 2, width + 4, 32, Gold, 15);
                Panel(box.x, box.y, width, 28, Ink, 13);
                Panel(box.x + 8, box.y + 7, 14, 14, RunnerColors.Get(player.Color), 7);
                Text(box.x + 27, box.y, width - 32, 28, player.Name, 15, Paper, true);
            }
        }

        internal bool Button(float x, float y, float w, float h, string text, Color color, bool enabled = true)
        {
            var rect = new Rect(x, y, w, h);
            bool selected = focus.Visit(rect, enabled);
            bool hover = enabled && rect.Contains(Event.current.mousePosition);
            float offset = hover && GUIUtility.hotControl != 0 ? 3 : 0;
            var fill = !enabled ? Well : hover ? Color.Lerp(color, Paper, .18f) : color;
            Panel(x, y + 4, w, h, Shade, 18);
            Panel(x, y + offset, w, h, fill, 18);
            Text(x, y + offset, w, h, text, h > 50 ? 22 : 17, !enabled ? Muted : color == Well || color == Ink ? Paper : Ink);
            // 준비 상태나 코드 유효성이 바뀌어도 뒤따르는 입력란의 IMGUI ID를 보존한다.
            bool previous = GUI.enabled;
            GUI.enabled = previous && enabled;
            try
            {
                if (!GUI.Button(rect, GUIContent.none, GUIStyle.none) && !selected) return false;
                game.GetComponent<RaceAudio>()?.Select();
                return true;
            }
            finally { GUI.enabled = previous; }
        }

        internal static void Panel(float x, float y, float w, float h, Color color, float radius)
        {
            if (Event.current.type != EventType.Repaint) return;
            GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture, ScaleMode.StretchToFill,
                true, 0, color, 0, radius);
        }

        internal void Text(float x, float y, float w, float h, string text, int size, Color color, bool left = false)
        {
            if (string.IsNullOrEmpty(text) || Event.current.type != EventType.Repaint) return;
            label.fontSize = size;
            label.normal.textColor = color;
            label.alignment = left ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
            // 최대 길이 닉네임과 점수가 옆 열을 침범하지 않도록 긴 문자열만 실측한다.
            if (text.Length * size >= w)
            {
                measure.text = text;
                float measured = label.CalcSize(measure).x;
                if (measured > w) label.fontSize = Mathf.Max(12, Mathf.FloorToInt(size * (w - 2) / measured));
            }
            GUI.Label(new Rect(x, y, w, h), text, label);
        }
    }
}
