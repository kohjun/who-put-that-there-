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

        // 하늘 위 공장의 도색. 밝은 표면과 상태색 위의 본문은 짙은 남색으로 통일한다.
        internal static readonly Color Ink = new Color32(17, 41, 78, 255);
        internal static readonly Color Cloud = new Color32(217, 248, 255, 255);
        internal static readonly Color Well = new Color32(164, 225, 255, 255);
        internal static readonly Color Paper = new Color32(255, 255, 255, 255);
        internal static readonly Color Gold = new Color32(255, 201, 51, 255);
        internal static readonly Color Coral = new Color32(255, 132, 119, 255);
        internal static readonly Color Mint = new Color32(83, 237, 195, 255);
        internal static readonly Color Muted = new Color32(48, 77, 109, 255);
        internal static readonly Color Teal = new Color32(0, 83, 79, 255);
        internal static readonly Color Honey = new Color32(117, 54, 0, 255);
        internal static readonly Color Danger = new Color32(142, 26, 60, 255);
        internal static readonly Color Shade = new Color32(54, 192, 245, 81);

        // 클릭 위치를 바꾸지 않고 눌림과 포커스를 구분한다.
        internal static Color ControlFill(Color color, bool enabled, bool hover, bool pressed)
        {
            if (!enabled) return new Color32(205, 226, 235, 255);
            if (!hover) return color;
            if (color == Ink) return Color.Lerp(Ink, Paper, pressed ? .035f : .075f);
            if (color == Paper || color == Cloud) return Color.Lerp(color, Well, pressed ? .96f : .53f);
            if (color == Well) return Color.Lerp(Well, new Color32(65, 189, 255, 255), pressed ? .66f : .36f);
            return Color.Lerp(color, pressed ? Ink : Paper, pressed ? .12f : .22f);
        }

        private string nickname = "";
        private string portText = "7777";
        private bool online;
        private string joinCode = "";
        private string lastCode, validCode = "";
        private float copyUntil, pasteUntil, connectingSince = -1f;
        private bool copied, hideMessage;
        private OutfitPreview robot;
        private int shownPaint = -1;
        private float paintedAt;
        private MatchHud match;
        private Showroom stage;
        private int first;
        private readonly bool[] compactLabels = new bool[RoomSession.Capacity];
        private readonly TrapActionHud trapAction = new TrapActionHud();
        private readonly ToyControls buttonArt = new ToyControls();
        internal ToyControls Controls => buttonArt;
        private readonly MenuFocus focus = new MenuFocus();
        private bool english;

        internal Showroom Stage => stage ??= new Showroom(game.Practice.Runner, game.GetComponent<RaceAudio>());
        private void ReleaseStage()
        {
            stage?.Dispose();
            stage = null;
            first = 0;
        }

        private void ReleaseRobot()
        {
            robot?.Dispose();
            robot = null;
            shownPaint = -1;
        }

        private void LateUpdate()
        {
            // 색상 변경은 같은 로봇에 적용한다. 꾸미기 화면 또는 대기실이 열리면 카메라를 반납한다.
            if (game && game.enabled && !game.Busy && !game.MenuOpen && outfit == null &&
                game.Room.State == RoomState.Menu && game.Practice && game.Practice.Runner)
            {
                robot ??= new OutfitPreview(game.Practice.Runner, colorIndex, game.Practice.Outfit, RoomLayout.Robot);
                if (shownPaint != colorIndex)
                {
                    shownPaint = colorIndex;
                    robot.SetPaint(colorIndex);
                    paintedAt = Time.unscaledTime;
                }
                float elapsed = Time.unscaledTime - paintedAt;
                robot.Front();
                robot.Turn(10);
                robot.Animate(elapsed < RoomSession.GestureDuration ? RobotGesture.Wave : RobotGesture.Idle, elapsed);
            }
            else if (robot != null) ReleaseRobot();
            // 먼저 무대를 준비한다. 점수창이 열리는 첫 프레임에 이전 시상식이 남지 않게 한다.
            if (game && game.enabled && game.Room.State is RoomState.RoundResult or RoomState.FinalResult)
            {
                if (match.ShowAwards) Stage.PrepareAwards(game.Room, AwardShow.Age(game.Room.Remaining));
                else
                {
                    Stage.FinishAwards();
                    Stage.PrepareResults(game.Room);
                }
            }
            else
            {
                stage?.FinishAwards();
                match?.ResetAwards();
            }
            if (game && game.enabled && game.Room.State == RoomState.Lobby && coursePicker == null && options == null)
            {
                // 카메라가 그려지기 전 한 프레임 먼저 좌석과 옷을 맞춘다.
                first = Mathf.Min(first, Mathf.Max(0, (game.Room.Count - 1) / 4 * 4));
                Stage.PrepareLobby(game.Room, first);
            }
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
        private readonly RaceNameplates nameplates = new RaceNameplates();
        private static RaceNameplates drawingHud;
        private readonly string[] seats = new string[RoomSession.Capacity];
        private readonly string[] measuredNames = new string[RoomSession.Capacity];
        private readonly string[] rosterNames = new string[RoomSession.Capacity];
        private int lastPort = -1, lastLobbyCount = -1, lastReady = -1, lastPlace = -1;
        private string roomInfo, result, readiness, occupancy;

        internal string Seat(int slot) => seats[slot];

        public void Configure(LocalMultiplayer session, Font korean)
        {
            game = session;
            font = korean;
            label = field = null;
            System.Array.Clear(measuredNames, 0, measuredNames.Length);
            for (int i = 0; i < seats.Length; ++i)
                seats[i] = (i + 1).ToString("00", CultureInfo.InvariantCulture);
            match = new MatchHud(this, game);
        }

        internal void CloseOutfit()
        {
            outfit?.Dispose();
            outfit = null;
        }

        // 대기실에서는 주행 입력과 일시정지 메뉴가 꺼져 있어 이 화면이 직접 뒤로 가기를 처리한다.
        private void Update()
        {
            if (!game || !Application.isFocused || game.MenuOpen) return;
            if (!Input.GetKeyDown(KeyCode.Escape) && !ControllerInput.Back) return;
            if (game.Room.State == RoomState.FinalResult) { match.CloseReport(); return; }
            if (game.Room.State is not (RoomState.Menu or RoomState.Lobby)) return;
            if (outfit != null) CloseOutfit();
            else if (options != null) options = null;
            else coursePicker = null;
        }

        private void OnDisable() { match?.ResetAwards(); CloseOutfit(); ReleaseStage(); ReleaseRobot(); }

        private void OnGUI()
        {
            if (!game || !font) return;
            if (english != UiLanguage.English)
            {
                english = UiLanguage.English;
                lastPort = lastPlace = -1;
                matchSummary = null;
            }
            var room = game.Room;
            if (outfit != null && (room.State != RoomState.Menu || game.Busy)) CloseOutfit();
            if (room.State != RoomState.Connecting && !game.Busy) connectingSince = -1f;
            if (room.State == RoomState.Building || game.MenuOpen) return;
            buttonArt.Outlined = room.State == RoomState.Lobby && coursePicker == null;
            int page = match.ShowAwards ? 7 : match.InspectingReport ? 6 : coursePicker != null ? 1 : options != null ? 2 : outfit != null ? 3 : game.Busy ? 4 : online ? 5 : 0;
            // 방 참가 화면에서는 화살표와 Enter를 닉네임·참가 코드 입력기에서만 쓴다.
            focus.Begin((int)room.State * 10 + page, room.State != RoomState.Menu);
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
                    fontSize = 20, alignment = TextAnchor.MiddleLeft,
                    padding = new RectOffset(15, 15, 0, 0)
                };
                field.normal.textColor = field.focused.textColor = Ink;
                field.active.textColor = field.hover.textColor = Ink;
            }

            var previous = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            try
            {
                if (running)
                {
                    bool board = room.IsMatch && Application.isFocused && ControllerInput.Board;
                    int target = !board ? trapAction.Target(game) : -1;
                    nameplates.Clear();
                    var previousHud = drawingHud;
                    drawingHud = board ? null : nameplates;
                    try
                    {
                        if (room.IsMatch) match.DrawRace(w, h);
                        else DrawPractice(room, w, h);
                        if (room.State == RoomState.Racing && !board)
                        {
                            DrawDeviceContact(room);
                            trapAction.Draw(this, game, target);
                        }
                    }
                    finally { drawingHud = previousHud; }
                    if (!board) DrawNames(room, w, h, scale, target);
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
                        if (outfit.Draw()) CloseOutfit();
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
                const float width = RoomLayout.Width;
                float height = lobby || connecting ? RoomLayout.Height : 552;
                GUI.BeginGroup(new Rect((w - width) / 2, (h - height) / 2, width, height));
                try
                {
                    ToyUi.Window(0, 0, width, height, buttonArt);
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
            var preview = RoomLayout.Robot;
            if (robot?.Texture) robot.Draw(preview, 16);
            else
            {
                RoomLayout.Placeholder(preview);
                WindupBadge.DrawMark(preview.center.x - 60, preview.center.y - 60, 120);
            }
            Text(36, 36, 240, 46, MatchText.Menu, 32, Ink, true);
            bool localTab = Button(305, 38, 119, 45, MatchText.Local, online ? Well : Mint);
            bool onlineTab = Button(434, 38, 119, 45, MatchText.Internet, online ? Mint : Well);
            bool solo = Button(583, 38, 157, 45, Copy.Solo, Well);
            const float split = RoomLayout.FieldSplit;
            Text(36, 125, 260, 30, Copy.Name, 18, Ink, true);
            Text(split, 125, 120, 30, online ? MatchText.Code : Copy.Port, 18, Ink, true);
            bool clear = online && Button(548, 119, 86, 32, MatchText.Clear, Well, joinCode.Length > 0);
            bool paste = online && Button(646, 119, 94, 32, MatchText.Paste, Well);
            string name = Field(36, split - 56, "nickname", nickname, 12);
            if (name != nickname) hideMessage = true;
            nickname = name;
            if (online)
            {
                // 너무 긴 붙여넣기를 유효한 16자리 코드로 잘라서 참가하지 않는다.
                string code = Field(split, 740 - split, "code", joinCode, RoomInvite.MaxLength + 1);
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
                string entered = Field(split, 740 - split, "port", portText, 6);
                if (entered != portText) hideMessage = true;
                portText = entered;
            }
            Text(36, 238, 130, 32, Copy.Color, 18, Ink, true);
            bool customize = Button(preview.x, 442, preview.width, 68, OutfitMenu.Title, Well);
            for (int i = 0; i < RoomSession.Capacity; i++)
            {
                var cell = new Rect(36 + i * 44, 282, 44, 44);
                bool selectPaint = focus.Visit(cell, true);
                if (GUI.Button(cell, GUIContent.none, GUIStyle.none) || selectPaint)
                {
                    colorIndex = i;
                    game.GetComponent<RaceAudio>()?.Select();
                }
                bool over = cell.Contains(Event.current.mousePosition);
                bool chosen = i == colorIndex;
                bool highlight = over || focus.IsFocused(cell);
                float radius = highlight ? 21 : chosen ? 19 : 17;
                Panel(cell.center.x - radius, cell.center.y - radius, radius * 2, radius * 2,
                    ControlFill(RunnerColors.Get(i), true, highlight, GUIUtility.hotControl != 0), radius);
                if (chosen) Panel(cell.x + 16, 298, 12, 12, Ink, 6);
            }

            bool validPort = int.TryParse(portText, NumberStyles.None, CultureInfo.InvariantCulture, out int port)
                && port >= 1024 && port <= 65535;
            bool validName = RoomProtocol.ValidName(nickname);
            bool configured = !online || RoomInvite.HasProject(Application.cloudProjectId);
            var steam = game.Steam;
            bool hasOffer = configured && steam != null && (steam.Offered || steam.Busy);
            bool readInvite = hasOffer && Button(36, 343, 704, 40,
                steam.Busy ? UiLanguage.T("Steam 초대 확인 중…", "Checking Steam invite…") : UiLanguage.T("Steam 초대 코드 가져오기", "Read Steam invite code"), Well, !steam.Busy);
            if (!hasOffer) Text(36, 347, 704, 36, !configured ? UiLanguage.T("인터넷 방을 사용하려면 Unity Cloud 연결이 필요합니다.", "Connect Unity Cloud to use online rooms.") :
                steam?.Notice ?? (online ? MatchText.Help : Copy.Help), 16, configured ? Muted : Danger);
            bool pasteNotice = online && Time.unscaledTime < pasteUntil;
            string warning = pasteNotice ? MatchText.InvalidClipboard :
                !online && !validPort ? Copy.PortError :
                online && joinCode.Length > 0 && validCode.Length == 0 ? MatchText.InvalidCode :
                !validName ? nickname.Length == 0 ? Copy.EnterName : Copy.NameError :
                hideMessage ? string.Empty : game.Message;
            Text(36, 383, 704, 36, warning, 16, Danger);
            bool joining = online && validCode.Length > 0;
            bool host = Button(36, 442, 342, 68, online ? MatchText.Create : Copy.Host, joining ? Well : Gold,
                configured && validName && (online || validPort));
            bool join = Button(398, 442, 342, 68, online ? MatchText.Join : Copy.Join, joining ? Gold : Well,
                configured && validName && (online ? validCode.Length > 0 : validPort));

            // 현재 화면의 컨트롤 ID가 모두 발급된 뒤에만 상태를 전환한다.
            if (customize || readInvite || localTab || onlineTab || solo || host || join || paste || clear) GUI.FocusControl(null);
            if (host || join)
            {
                hideMessage = false;
                pasteUntil = copyUntil = 0;
            }
            if (customize)
            {
                ReleaseRobot();
                outfit = new OutfitMenu(game.Practice, font, colorIndex);
            }
            else if (readInvite) steam.ReadInvite(game.Room, Time.realtimeSinceStartupAsDouble);
            else if (paste)
            {
                // 붙여넣기는 입력란만 채운다. 정상 코드여도 사용자가 참가를 눌러야 한다.
                pasteUntil = DesktopInvites.Paste(game) ? 0 : Time.unscaledTime + 2.5f;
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
            ToyUi.Field(new Rect(x, 162, width, 56), focused);
            field.fontSize = id == "code" ? 18 : 20;
            GUI.SetNextControlName(id);
            return UiLabel.Field(new Rect(x, 162, width, 56), value, maxChars, field);
        }

        private void DrawConnecting()
        {
            if (connectingSince < 0) connectingSince = Time.unscaledTime;
            Text(36, 18, 600, 50, Copy.Connecting, 32, Ink, true);
            string message = game.Busy ? game.ConnectionStatus : game.Message;
            Text(36, 66, 984, 36, string.IsNullOrEmpty(message) ? Copy.WaitingForResponse : message, 18, Muted, true);
            if (Time.unscaledTime - connectingSince >= .18f)
            {
                RoomLayout.Placeholder(RoomLayout.Course);
                RoomLayout.Placeholder(RoomLayout.Match);
                RoomLayout.Placeholder(RoomLayout.Stage);
                for (int i = 0; i < 4; ++i) RoomLayout.Placeholder(RoomLayout.Seat(i, true));
            }
            bool cancel = Button(810, 579, 210, 64, Copy.Cancel, Well);
            bool solo = Button(624, 579, 173, 64, Copy.Solo, Well);
            if (cancel) game.Leave();
            else if (solo) game.BackToSolo();
        }

        // 원격 이름 원문은 그대로 둔다. 최소 글자 크기에서도 넘치는 경우에만 명단용 이름을 한 번 만든다.
        internal string RosterName(int slot, string full)
        {
            if (measuredNames[slot] == full) return rosterNames[slot];
            if (Event.current.type != EventType.Repaint) return full;
            measuredNames[slot] = full;
            measure.text = full;
            label.fontSize = 16;
            compactLabels[slot] = label.CalcSize(measure).x <= 110;
            label.fontSize = 12;
            int count = full.Length;
            while (count > 1 && label.CalcSize(measure).x > 146)
                measure.text = full.Substring(0, --count) + "…";
            return rosterNames[slot] = measure.text;
        }

        // 네 이름이 모두 짧으면 한 줄에 맞춘다. 긴 이름이 있는 무대만 두 줄을 사용한다.
        private bool CompactLineup(RoomSession room)
        {
            if (room.Count - first < 4 || Event.current.type != EventType.Repaint) return false;
            int seen = 0;
            for (int i = 0; i < room.Players.Length && seen < first + 4; i++)
            {
                var player = room.Players[i];
                if (player == null || seen++ < first) continue;
                RosterName(i, player.Name);
                if (!compactLabels[i]) return false;
            }
            return true;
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
            Text(36, 18, 117, 50, Copy.Lobby, 32, Ink, true);
            Text(158, 24, 89, 38, room.IsOnline ? MatchText.Internet : MatchText.Local, 18, Muted);
            Text(36, 64, 508, 36, roomInfo, 20, Ink, true);
            Text(540, 222, 252, 36, occupancy, 18, Ink, true);
            Text(806, 222, 202, 36, readiness, 18, Muted, right: true);

            bool copyNotice = room.IsOnline && Time.unscaledTime < copyUntil;
            bool copy = room.IsOnline && Button(548, 38, 148, 46,
                copyNotice && copied ? MatchText.Copied : MatchText.CopyCode, Well, !string.IsNullOrEmpty(code));
            bool solo = Button(710, 38, 148, 46, Copy.Solo, Well);
            bool leave = Button(872, 38, 148, 46, Copy.Leave, Well);
            bool choose = OptionRow(RoomLayout.Course, UiLanguage.T("코스", "Course"),
                UiLanguage.T("맵 선택", "Pick map"), room.IsHost);
            Text(129, 110, 420, 48, room.Layout?.Name ?? WorkshopText.Sky, 20, Ink, true);
            if (matchSummary == null || !room.Options.Equals(displayed) || displayedCourse != room.Layout)
            {
                displayed = room.Options;
                displayedCourse = room.Layout;
                matchSummary = MatchText.Summary(displayed);
                matchModifiers = MatchText.Modifiers(displayed, displayedCourse);
                matchStart = MatchText.Start(displayed.Rounds);
                int count = displayedCourse?.Devices.Count ?? 0;
                courseDetails = count == 0 ? string.Empty :
                    UiLanguage.English ? $"{count} preset devices" : $"사전 장치 {count}개";
            }
            Text(558, 110, 282, 48, courseDetails, 16, Muted, right: true);
            bool configure = OptionRow(RoomLayout.Match, UiLanguage.T("대전", "Match"),
                MatchText.Settings, room.IsHost);
            Text(129, 164, 712, 24, matchSummary, 16, Ink, true);
            Text(129, 188, 712, 24, matchModifiers, 16, Muted, true);
            // 명단은 16석을 유지하고 왼쪽 무대만 네 명씩 전환한다.
            first = Mathf.Min(first, Mathf.Max(0, (room.Count - 1) / 4 * 4));
            var area = RoomLayout.Stage;
            ToyUi.Gauge(area.x - 2, area.y - 2, area.width + 4, area.height + 4, Paper, 16, buttonArt);
            bool paged = room.Count > 4;
            bool wide = room.Count <= 8;
            if (paged)
            {
                Text(52, 228, 226, 34, UiLanguage.T("참가자", "Players"), 18, Ink, true);
                if (Button(288, 228, 102, 36, UiLanguage.T("이전 무대", "Previous"), Well, first > 0)) first -= 4;
                if (Button(398, 228, 102, 36, UiLanguage.T("다음 무대", "Next"), Well, first + 4 < room.Count)) first += 4;
            }
            Stage.Draw(room, RoomLayout.Lineup(paged), null, first);
            string stageHint = null;
            int filled = 0, nextPage = first;
            bool compact = CompactLineup(room);
            float stand = 472f / Mathf.Clamp(room.Count - first, 1, 4);
            for (int i = 0; i < room.Players.Length; i++)
            {
                var player = room.Players[i];
                if (player == null) continue;
                var seat = RoomLayout.Seat(filled, wide);
                string displayName = RosterName(i, player.Name);
                if (displayName != player.Name && seat.Contains(Event.current.mousePosition))
                    stageHint = player.Name;
                float x = seat.x, y = seat.y;
                bool self = i == room.LocalSlot;
                var paint = RunnerColors.Get(player.Color);
                int col = filled++ - first;
                // 4인보다 많을 때 참가자 행 전체를 선택하면 그 로봇이 서 있는 무대로 넘어간다.
                if (paged)
                {
                    if (Button(x, y, seat.width, seat.height, string.Empty, self ? Mint : Paper, row: true))
                        nextPage = (filled - 1) / 4 * 4;
                }
                else Panel(x, y, seat.width, seat.height, self ? Mint : Paper, 9);
                if (col >= 0 && col < 4)
                {
                    // 네 명의 최대 길이 닉네임도 최소 12px로 표시한다. 이웃한 두 이름은 높이를 나눈다.
                    Rect labelArea = RoomLayout.StageName(col, stand, compact);
                    Text(labelArea.x, labelArea.y, labelArea.width, labelArea.height,
                        labelArea.width >= 210 ? player.Name : displayName, 16, Ink);
                }
                Panel(x + 7, y + 7, 22, 22, Ink, 11);
                Panel(x + 8, y + 8, 20, 20, paint, 10);
                // 넓은 명단은 최대 폭의 문자도 생략하지 않는다. 무대 쪽에만 짧은 이름이 남을 수 있다.
                if (wide)
                {
                    Text(x + 40, y, 300, seat.height, player.Name, 18, Ink, true);
                    if (self) Text(x + 342, y, 44, seat.height, Copy.Me, 16, Muted);
                }
                else Text(x + 32, y, 146, seat.height, displayName, 16, Ink, true);
                string state = i == 0 ? Copy.Leader : player.Ready ? Copy.Ready : Copy.Waiting;
                Text(x + (wide ? 387 : 178), y, wide ? 91 : 61, seat.height, state, 16,
                    i == 0 ? Ink : player.Ready ? Teal : Muted, right: true);
            }
            Text(46, 530, 460, 30, stageHint, 16, Muted);
            first = nextPage;
            var me = room.LocalSlot >= 0 ? room.Players[room.LocalSlot] : null;
            bool ready = me != null && me.Ready;
            string hint = room.Count < 2 ? Copy.NeedPlayers :
                !room.IsHost && !ready ? string.Empty :
                readyCount < room.Count ? Copy.NeedReady : room.IsHost ? string.Empty : Copy.StartSoon;
            var steam = game.Steam;
            string note = copyNotice && !copied ? MatchText.CopyFailed :
                room.IsOnline && room.IsHost && steam?.Notice != null ? steam.Notice :
                !string.IsNullOrEmpty(game.Message) ? game.Message :
                room.IsHost && room.Count >= 2 ? Copy.HostClosing : string.Empty;
            Text(36, 572, 383, 35, hint, 18, Ink, true);
            Text(36, 610, 383, 32, note, 16, copyNotice && !copied ? Danger : Muted, true);

            bool invite = room.IsHost && room.IsOnline && steam != null &&
                Button(428, 579, 183, 64, steam.Busy ? UiLanguage.T("초대 준비 중…", "Preparing invite…") : UiLanguage.T("Steam으로 초대", "Invite on Steam"), Well,
                    !steam.Busy && room.Count < RoomSession.Capacity);
            bool quick = room.IsHost && !room.IsOnline &&
                Button(428, 579, 183, 64, Copy.QuickPractice, Well, room.CanStart);
            bool practice = room.IsHost && Button(624, 579, 173, 64, MatchText.Practice, Well, room.CanStart);
            string action = room.IsHost ? matchStart : ready ? Copy.ToggleOff : Copy.ToggleOn;
            bool activate = Button(810, 579, 210, 64, action, Gold,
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

        private bool OptionRow(Rect rect, string labelText, string action, bool host)
        {
            bool selected = false;
            if (host)
            {
                selected = Button(rect.x, rect.y, rect.width, rect.height, string.Empty, Well);
                Text(848, rect.y, 156, rect.height, action, 18, Teal, right: true);
            }
            else Panel(rect.x, rect.y, rect.width, rect.height, Well, 10);
            Text(52, rect.y, 72, rect.height, labelText, 16, Muted, true);
            return selected;
        }

        private void DrawCoursePicker(RoomSession room)
        {
            Text(36, 16, 264, 47, UiLanguage.T("맵 선택", "Pick map"), 32, Ink, true);
            Text(575, 23, 445, 32, UiLanguage.T("변경하면 참가자가 다시 준비해야 합니다.", "Players must ready up again after a change."), 16, Muted);
            for (int i = 0; i < RoomLayout.CourseCount; ++i)
            {
                var choice = new RoomLayout.Choice(i);
                var rect = RoomLayout.Official(i);
                bool clicked = Button(rect.x, rect.y, rect.width, rect.height, string.Empty, Well);
                Text(rect.x + 12, rect.y, 182, rect.height, choice.Name, 16, Ink, true);
                Text(rect.x + 196, rect.y, 116, rect.height, MapTrapText.Name(choice.Trap), 16, Muted, right: true);
                if (!clicked) continue;
                if (room.SelectCourse(choice.Create(), out courseWarning)) coursePicker = null;
                return;
            }
            bool sky = Button(36, 259, 240, 38, WorkshopText.Sky, Well);
            bool lab = Button(284, 259, 240, 38, WorkshopText.Lab, Well);
            bool template = Button(532, 259, 240, 38, WorkshopText.Template, Well);
            bool festival = Button(780, 259, 240, 38, WorkshopText.Festival, Well);
            bool climb = Button(36, 303, 240, 38, UiLanguage.T(CourseRoutes.ClimbName, "Cloud climb"), Well);
            bool descent = Button(284, 303, 240, 38, UiLanguage.T(CourseRoutes.DescentName, "Starfall"), Well);
            bool straight = Button(532, 303, 240, 38, UiLanguage.T(CourseRoutes.StraightName, "Assembly line"), Well);
            bool tower = Button(780, 303, 240, 38, UiLanguage.T(CourseRoutes.TowerName, "Windup spire"), Well);
            Text(36, 341, 984, 28, UiLanguage.T("내가 저장한 맵", "My saved courses"), 18, Ink, true);
            if (Button(36, 577, 282, 57, UiLanguage.T("이전 6개", "Previous 6"), Well)) coursePicker.Turn(-1);
            if (Button(738, 577, 282, 57, UiLanguage.T("다음 6개", "Next 6"), Well)) coursePicker.Turn(1);
            int slot = -1;
            for (int j = 0; j < CourseShelf.PageSize; ++j)
            {
                int i = coursePicker.First + j;
                float left = 36 + j % 2 * 496, top = 371 + j / 2 * 53;
                if (coursePicker.DrawSlot(new Rect(left, top, 488, 46), i, this)) slot = i;
            }
            Text(36, 528, 984, 38, courseWarning, 16, Danger);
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
                Panel(24, 220, 324, 72, Ink, 18);
                Text(40, 222, 294, 31, MapTrapText.Name(trap), 20, shade, true);
                Text(40, 250, 294, 32, caught ? MapTrapText.Hint(trap) : MapTrapText.Avoid(trap), 15, Paper, true);
                if (caught)
                {
                    float left = Mathf.Clamp01((float)pose.TrapTicks / MapTrapRules.Duration(trap));
                    Panel(40, 280, 292, 5, Well, 2);
                    Panel(40, 280, left * 292, 5, shade, 2);
                }
                return;
            }
            if (!contact) return;

            var device = room.Devices[runner.LastDevice];
            var owner = device.Owner < 0 ? null : room.Players[device.Owner];
            bool self = device.Owner == slot;
            string name = device.Owner < 0 ? WorkshopText.Neutral : self ? MatchText.Self : owner?.Name ?? MatchText.Departed;
            var color = owner != null ? RunnerColors.Get(owner.Color) : Muted;
            Panel(24, 220, 324, 72, Ink, 18);
            DeviceIcons.Draw(new Rect(36, 229, 54, 54), device.Kind);
            Text(102, 224, 232, 34, BuildText.Names[(int)device.Kind], 20, self ? Gold : Mint, true);
            Panel(102, 265, 14, 14, color, 7);
            Text(124, 258, 210, 28, name, 16, Paper, true);
        }

#if UNITY_EDITOR
        // 글자가 하나도 없는 시험 주행에서도 실제 IMGUI 그리기 경로를 통과했는지 검사한다.
        internal static System.Action PaintedPractice;
#endif
        private int practiceId = -1;
        private RoomPlayer practiceRunner;
        private float entryUntil;
        private static readonly string[] Numbers = MakeNumbers();

        private static string[] MakeNumbers()
        {
            var values = new string[RoomSession.Capacity + 1];
            for (int i = 0; i < values.Length; ++i) values[i] = i.ToString(CultureInfo.InvariantCulture);
            return values;
        }

        // FinishCount는 퇴장한 완주자의 순위도 보존한다. 인원은 현재 방에 있는 사람만 센다.
        internal static (int running, int finished) Population(RoomPlayer[] players)
        {
            int running = 0, finished = 0;
            foreach (var p in players)
            {
                if (p == null) continue;
                if (p.FinishPlace > 0) finished++;
                else if (!p.Done) running++;
            }
            return (running, finished);
        }

        internal static Rect PopulationArea(float width) => new Rect(width - 236, 22, 212, 60);
        internal static Rect EntryArea(float width) => new Rect(width * .5f - 240, 22, 480, 52);

        internal void DrawPopulation(RoomSession room, float w)
        {
            var area = PopulationArea(w);
            var (running, finished) = Population(room.Players);
            Panel(area.x, area.y, area.width, area.height, Ink, 30);
            RaceIcons.Runner(new Rect(area.x + 13, area.y + 9, 42, 42));
            Text(area.x + 55, area.y, 44, area.height, Numbers[running], 28, Paper);
            RaceIcons.Flag(new Rect(area.x + 111, area.y + 10, 40, 40));
            Text(area.x + 152, area.y, 44, area.height, Numbers[finished], 28, Paper);
        }

        internal void Entry(float w, string title)
        {
            var area = EntryArea(w);
            Panel(area.x, area.y, area.width, area.height, Ink, area.height * .5f);
            Text(area.x + 16, area.y, area.width - 32, area.height, title, 24, Paper);
        }

        internal void DrawStatus(RoomSession room, float w)
        {
            // 시야 중앙은 항상 비워 두고, 응원과 막판 강화가 동시에 작동하면 응원을 우선한다.
            if (game.NeedsFocus)
            {
                Panel(w * .5f - 142, 102, 284, 36, Gold, 18);
                Text(w * .5f - 142, 102, 284, 36, Copy.Resume, 16, Ink);
                return;
            }
            string effect = game.ShowCheer ? MatchText.Cheer(room.Power) :
                room.IsMatch && room.BoostActive ? MatchText.SprintBoost : null;
            if (effect == null) return;
            float x = room.IsMatch ? 248 : 24;
            Panel(x, 33, 172, 38, Mint, 19);
            Text(x + 8, 33, 156, 38, effect, 18, Teal);
        }

        private void DrawPractice(RoomSession room, float w, float h)
        {
            var me = room.LocalSlot >= 0 ? room.Players[room.LocalSlot] : null;
            if (me == null) return;
#if UNITY_EDITOR
            PaintedPractice?.Invoke();
#endif
            if (practiceId != room.RaceId || practiceRunner != me)
            {
                practiceId = room.RaceId;
                practiceRunner = me;
                entryUntil = Time.unscaledTime + 2f;
            }
            if (!room.IsLab) DrawPopulation(room, w);
            if (me.Done)
            {
                if (room.IsLab) Entry(w, WorkshopText.Complete);
                else
                {
                    if (lastPlace != me.FinishPlace)
                    {
                        lastPlace = me.FinishPlace;
                        result = Copy.Finish(lastPlace);
                    }
                    DrawPracticeOutcome(w, h, result);
                }
                return;
            }
            if (Time.unscaledTime < entryUntil) Entry(w, room.Layout?.Name ?? WorkshopText.Sky);
            match.DrawRecovery(w, h, me);
            DrawStatus(room, w);
        }

        private void DrawPracticeOutcome(float w, float h, string outcome)
        {
            if (game.Spectating < 0 && !game.FinishCamera) Entry(w, outcome);
            match.DrawSpectator(w, h, outcome);
        }

        private void DrawNames(RoomSession room, float w, float h, float scale, int target)
        {
            var camera = game.Lens;
            if (!camera) return;
            float focal = camera.projectionMatrix.m11 * h * .5f;
            float near = camera.nearClipPlane, far = camera.farClipPlane;
            for (int i = 0; i < room.Players.Length; i++)
            {
                var player = room.Players[i];
                if (player == null || player.Eliminated) continue;
                var runner = game.Runner(i);
                if (!runner) continue;
                var root = runner.position;
                Vector3 head = camera.WorldToScreenPoint(root + Vector3.up * 1.31f);
                if (head.z <= near || head.z > far) continue;
                Vector3 feet = camera.WorldToScreenPoint(root);
                head.x /= scale;
                head.y = h - head.y / scale;
                float radius = .55f * focal / (camera.orthographic ? 1 : head.z);
                if (head.x < -radius || head.x > w + radius) continue;
                bool labelAllowed = i != room.LocalSlot && i != game.Spectating &&
                    head.x >= 0 && head.x < w && head.y - radius < h - 8;
                nameplates.Project(i, head, new Vector2(feet.x / scale, h - feet.y / scale), radius,
                    labelAllowed, i == target);
            }

            for (int n = 0; n < nameplates.Count; n++)
            {
                var entry = nameplates[n];
                int i = entry.Slot;
                var player = room.Players[i];
                label.fontSize = 16;
                measure.text = player.Name;
                float width = label.CalcSize(measure).x + 40f;
                float x = Mathf.Clamp(entry.Anchor.x - width / 2, 8, w - width - 8);
                var box = new Rect(x, entry.Anchor.y - 28, width, 28);
                if (!nameplates.Place(ref box, i, i == target)) continue;
                Panel(box.x, box.y, width, 28, i == target ? Gold : Ink, 13);
                Panel(box.x + 8, box.y + 7, 14, 14, RunnerColors.Get(player.Color), 7);
                Text(box.x + 27, box.y, width - 32, 28, player.Name, 16, i == target ? Ink : Paper, true);
            }
        }

        internal bool Button(float x, float y, float w, float h, string text, Color color, bool enabled = true, bool row = false)
        {
            var rect = new Rect(x, y, w, h);
            bool selected = focus.Visit(rect, enabled);
            bool dark = color == Ink;
            buttonArt.Button(rect, color, enabled, focus.IsFocused(rect), selected, row);
            Text(x, y, w, h, text, h > 50 ? 20 : 18, !enabled ? Muted : dark ? Paper : Ink);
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
            var rect = new Rect(x, y, w, h);
            drawingHud?.Reserve(rect);
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill,
                true, 0, color, 0, radius);
        }

        internal void Text(float x, float y, float w, float h, string text, int size, Color color, bool left = false, bool right = false)
        {
            if (string.IsNullOrEmpty(text) || Event.current.type != EventType.Repaint) return;
            label.fontSize = size;
            label.normal.textColor = color;
            label.alignment = left ? TextAnchor.MiddleLeft : right ? TextAnchor.MiddleRight : TextAnchor.MiddleCenter;
            UiLabel.Draw(new Rect(x, y, w, h), text, label);
        }
    }
}
