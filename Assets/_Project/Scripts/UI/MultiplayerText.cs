namespace WhoPutThatThere
{
    public static class MultiplayerText
    {
        public static string Title => UiLanguage.T("로컬 멀티플레이", "Local race");
        public static string Subtitle => UiLanguage.T("누가 여기다 놨어?    /    SKY FACTORY", "WHO PUT THAT THERE?    /    SKY FACTORY");
        public static string Name => UiLanguage.T("닉네임   ·   1~12자", "Nickname   ·   1–12 characters");
        public static string EnterName => UiLanguage.T("먼저 닉네임을 입력해 주세요.", "Enter your nickname.");
        public static string Port => UiLanguage.T("포트", "Port");
        public static string Color => UiLanguage.T("로봇 색상", "Robot paint");
        public static string AutoColor => UiLanguage.T("선택한 색이 겹치면 다른 색을 배정해요.", "Duplicate colours are reassigned.");
        public static string Help => UiLanguage.T("같은 PC에서 창을 두 개 열고 포트를 맞춰 주세요. 한쪽은 방을 만들고 다른 쪽은 참가하세요.", "Use two windows on the same PC with matching ports. Host in one and join in the other.");
        public static string NameError => UiLanguage.T("닉네임에 한글, 영숫자, 공백, - 또는 _ 를 사용할 수 있어요.", "Use letters, numbers, spaces, - or _.");
        public static string PortError => UiLanguage.T("포트는 1024~65535 사이의 숫자를 입력하세요.", "Choose a port from 1024 to 65535.");
        public static string Host => UiLanguage.T("방 만들기", "Create room");
        public static string Join => UiLanguage.T("방 참가하기", "Join room");
        public static string Solo => UiLanguage.T("혼자 연습", "Solo practice");
        public static string Connecting => UiLanguage.T("방에 연결하는 중", "Connecting");
        public static string WaitingForResponse => UiLanguage.T("방장의 응답을 기다리고 있어요.", "Waiting for the host…");
        public static string Cancel => UiLanguage.T("연결 취소", "Cancel");
        public static string Lobby => UiLanguage.T("대기실", "Lobby");
        public static string Leave => UiLanguage.T("방 나가기", "Leave room");
        public static string Leader => UiLanguage.T("방장", "Host");
        public static string Me => UiLanguage.T("나", "Me");
        public static string Open => UiLanguage.T("빈자리", "Open");
        public static string Waiting => UiLanguage.T("대기 중", "Waiting");
        public static string Ready => UiLanguage.T("준비 완료", "Ready");
        public static string ToggleOn => UiLanguage.T("준비   [E]", "Ready   [E]");
        public static string ToggleOff => UiLanguage.T("준비 취소   [E]", "Unready   [E]");
        public static string QuickPractice => UiLanguage.T("장치 없이 연습", "No devices");
        public static string Start => UiLanguage.T("게임 시작", "Start game");
        public static string NeedPlayers => UiLanguage.T("두 명 이상 모여 모두 준비해야 해요.", "At least two players are needed.");
        public static string NeedReady => UiLanguage.T("모두 준비하면 방장이 시작할 수 있어요.", "Waiting for everyone to get ready.");
        public static string ReadyAction => UiLanguage.T("E 키나 준비 버튼을 누르세요.", "Press E or choose Ready.");
        public static string AllReady => UiLanguage.T("모두 준비됐어요. 모드를 고르세요.", "All ready! Choose a mode.");
        public static string StartSoon => UiLanguage.T("방장이 모드를 고르면 시작합니다.", "Waiting for the host to start.");
        public static string HostHint => UiLanguage.T("방장은 자동으로 준비돼요.", "Hosts are ready automatically.");
        public static string GuestHint => UiLanguage.T("색이 겹치면 다른 색이 배정돼요.", "Duplicate colours are reassigned.");
        public static string HostClosing => UiLanguage.T("방장이 나가면 방이 닫혀요.", "Leaving as host closes the room.");
        public static string Race => UiLanguage.T("SKY FACTORY    /    연습 레이스", "SKY FACTORY    /    Practice race");
        public static string Controls => UiLanguage.T("T   출발점       Esc   메뉴       F2   방 나가기", "T   Reset      Esc   Menu      F2   Leave");
        public static string HostControls => UiLanguage.T("T   출발점       Esc   메뉴       F2   방 나가기       F3   대기실 복귀", "T   Reset      Esc   Menu      F2   Leave      F3   Lobby");
        public static string FinishedControls => UiLanguage.T("Esc   메뉴       F2   방 나가기", "Esc   Menu      F2   Leave");
        public static string HostFinishedControls => UiLanguage.T("Esc   메뉴       F2   방 나가기       F3   대기실 복귀", "Esc   Menu      F2   Leave      F3   Lobby");
        public static string Resume => UiLanguage.T("클릭으로 조작 재개   ·   레이스는 계속됩니다", "Click to resume. The race is still live.");

        public static string RoomInfo(int port) =>
            UiLanguage.English ? $"127.0.0.1    /    Port  {port}" : $"127.0.0.1    /    포트  {port}";
        public static string RoomInfo(int port, int count) =>
            UiLanguage.English ? $"{RoomInfo(port)}      ·      {count} / {RoomSession.Capacity} players" :
                $"{RoomInfo(port)}      ·      {count} / {RoomSession.Capacity}명";
        public static string Readiness(int ready, int count) =>
            UiLanguage.English ? $"Ready    {ready} / {count}" : $"준비    {ready} / {count}명";
        public static string Occupancy(int count) =>
            UiLanguage.English ? $"Players    {count} / {RoomSession.Capacity}" : $"참가    {count} / {RoomSession.Capacity}명";
        public static string RunnerInfo(int falls, int count) =>
            UiLanguage.English ? $"Players  {count}    ·    Falls  {falls}" : $"참가  {count}명    ·    추락  {falls}회";
        public static string Finish(int place) =>
            UiLanguage.English ? $"You finished #{place}!" : $"{place}위로 완주!";
    }
}
