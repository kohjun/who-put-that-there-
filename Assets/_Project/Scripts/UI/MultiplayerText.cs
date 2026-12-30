namespace WhoPutThatThere
{
    public static class MultiplayerText
    {
        public static string Title => UiLanguage.T("로컬 멀티플레이", "Local race");
        public static string Subtitle => UiLanguage.T("Sky Factory", "Sky Factory");
        public static string Name => UiLanguage.T("닉네임 (1~12자)", "Nickname (1–12 characters)");
        public static string EnterName => UiLanguage.T("닉네임을 입력하세요.", "Enter your nickname.");
        public static string Port => UiLanguage.T("포트", "Port");
        public static string Color => UiLanguage.T("로봇 색상", "Robot paint");
        public static string AutoColor => UiLanguage.T("선택한 색이 겹치면 다른 색을 배정해요.", "Duplicate colours are reassigned.");
        public static string Help => UiLanguage.T("같은 PC에서 두 창의 포트를 맞추세요.", "Use the same port in both windows on this PC.");
        public static string NameError => UiLanguage.T("닉네임에는 글자, 숫자, 공백, -와 _만 쓸 수 있습니다.", "Use letters, numbers, spaces, - or _.");
        public static string PortError => UiLanguage.T("1024~65535 사이의 포트 번호를 입력하세요.", "Choose a port from 1024 to 65535.");
        public static string Host => UiLanguage.T("방 만들기", "Create room");
        public static string Join => UiLanguage.T("방 참가하기", "Join room");
        public static string Solo => UiLanguage.T("혼자 연습", "Solo practice");
        public static string Connecting => UiLanguage.T("방에 연결하는 중", "Connecting");
        public static string WaitingForResponse => UiLanguage.T("방장 응답 대기 중", "Waiting for the host…");
        public static string Cancel => UiLanguage.T("연결 취소", "Cancel");
        public static string Lobby => UiLanguage.T("대기실", "Lobby");
        public static string Leave => UiLanguage.T("방 나가기", "Leave room");
        public static string Leader => UiLanguage.T("방장", "Host");
        public static string Me => UiLanguage.T("나", "Me");
        public static string Open => UiLanguage.T("빈자리", "Open");
        public static string Waiting => UiLanguage.T("대기 중", "Waiting");
        public static string Ready => UiLanguage.T("준비", "Ready");
        public static string ToggleOn => UiLanguage.T("준비   [E]", "Ready   [E]");
        public static string ToggleOff => UiLanguage.T("준비 취소   [E]", "Unready   [E]");
        public static string QuickPractice => UiLanguage.T("장치 없이 연습", "Run without traps");
        public static string Start => UiLanguage.T("게임 시작", "Start game");
        public static string NeedPlayers => UiLanguage.T("2명부터 시작할 수 있습니다.", "At least two players are needed.");
        public static string NeedReady => UiLanguage.T("참가자 준비 대기 중", "Waiting for everyone to get ready.");
        public static string ReadyAction => UiLanguage.T("E 키나 준비 버튼을 누르세요.", "Press E or choose Ready.");
        public static string AllReady => UiLanguage.T("모두 준비됐어요. 모드를 고르세요.", "All ready! Choose a mode.");
        public static string StartSoon => UiLanguage.T("방장이 시작할 때까지 기다리세요.", "Waiting for the host to start.");
        public static string HostHint => UiLanguage.T("방장은 자동으로 준비돼요.", "Hosts are ready automatically.");
        public static string GuestHint => UiLanguage.T("색이 겹치면 다른 색이 배정돼요.", "Duplicate colours are reassigned.");
        public static string HostClosing => UiLanguage.T("방장이 나가면 방이 닫힙니다.", "Leaving as host closes the room.");
        public static string Race => UiLanguage.T("연습 레이스", "Practice race");
        public static string Controls => UiLanguage.T("T   출발점       Esc   메뉴       F2   방 나가기", "T   Reset      Esc   Menu      F2   Leave");
        public static string HostControls => UiLanguage.T("T   출발점       Esc   메뉴       F2   방 나가기       F3   대기실 복귀", "T   Reset      Esc   Menu      F2   Leave      F3   Lobby");
        public static string FinishedControls => UiLanguage.T("Esc   메뉴       F2   방 나가기", "Esc   Menu      F2   Leave");
        public static string HostFinishedControls => UiLanguage.T("Esc   메뉴       F2   방 나가기       F3   대기실 복귀", "Esc   Menu      F2   Leave      F3   Lobby");
        public static string Resume => UnityEngine.Application.isFocused
            ? UiLanguage.T("마우스를 움직여 주행 재개", "Move the mouse to resume")
            : UiLanguage.T("게임 화면을 클릭하세요", "Click the game window");

        public static string RoomInfo(int port) =>
            UiLanguage.English ? $"127.0.0.1     Port  {port}" : $"127.0.0.1     포트  {port}";
        public static string RoomInfo(int port, int count) =>
            UiLanguage.English ? $"{RoomInfo(port)}      {count} of {RoomSession.Capacity} players" :
                $"{RoomInfo(port)}      {count}명 (최대 {RoomSession.Capacity}명)";
        public static string Readiness(int ready, int count) =>
            UiLanguage.English ? $"Ready  {ready} of {count}" : $"준비 {ready}명";
        public static string Occupancy(int count) =>
            UiLanguage.English ? $"Players  {count} of {RoomSession.Capacity}" : $"정원 {RoomSession.Capacity}명 중 {count}명";
        public static string RunnerInfo(int falls, int count) =>
            UiLanguage.English ? $"Players  {count}    Falls  {falls}" : $"참가  {count}명    추락  {falls}회";
        public static string Finish(int place) =>
            UiLanguage.English ? $"Finished in place {place}" : $"{place}위 완주";
    }
}
