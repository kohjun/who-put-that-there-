namespace WhoPutThatThere
{
    public static class MultiplayerText
    {
        public const string Title = "로컬 멀티플레이";
        public const string Subtitle = "누가 여기다 놨어?    /    SKY FACTORY";
        public const string Name = "닉네임   ·   1~12자";
        public const string EnterName = "먼저 닉네임을 입력해 주세요.";
        public const string Port = "포트";
        public const string Color = "로봇 색상";
        public const string AutoColor = "선택한 색이 겹치면 다른 색을 배정해요.";
        public const string Help = "같은 PC에서 창을 두 개 열고 포트를 맞춰 주세요. 한쪽은 방을 만들고 다른 쪽은 참가하세요.";
        public const string NameError = "닉네임에 한글, 영숫자, 공백, - 또는 _ 를 사용할 수 있어요.";
        public const string PortError = "포트는 1024~65535 사이의 숫자를 입력하세요.";
        public const string Host = "방 만들기";
        public const string Join = "방 참가하기";
        public const string Solo = "혼자 연습";
        public const string Connecting = "방에 연결하는 중";
        public const string WaitingForResponse = "방장의 응답을 기다리고 있어요.";
        public const string Cancel = "연결 취소";
        public const string Lobby = "대기실";
        public const string Leave = "방 나가기";
        public const string Leader = "방장";
        public const string Me = "나";
        public const string Open = "빈자리";
        public const string Waiting = "대기 중";
        public const string Ready = "준비 완료";
        public const string ToggleOn = "준비   [E]";
        public const string ToggleOff = "준비 취소   [E]";
        public const string QuickPractice = "장치 없이 연습";
        public const string Start = "게임 시작";
        public const string NeedPlayers = "두 명 이상 모여 모두 준비해야 해요.";
        public const string NeedReady = "모두 준비하면 방장이 시작할 수 있어요.";
        public const string ReadyAction = "E 키나 준비 버튼을 누르세요.";
        public const string AllReady = "모두 준비됐어요. 모드를 고르세요.";
        public const string StartSoon = "방장이 모드를 고르면 시작합니다.";
        public const string HostHint = "방장은 자동으로 준비돼요.";
        public const string GuestHint = "색이 겹치면 다른 색이 배정돼요.";
        public const string HostClosing = "방장이 나가면 방이 닫혀요.";
        public const string Race = "SKY FACTORY    /    연습 레이스";
        public const string Controls = "T   출발점       Esc   메뉴       F2   방 나가기";
        public const string HostControls = Controls + "       F3   대기실 복귀";
        public const string FinishedControls = "Esc   메뉴       F2   방 나가기";
        public const string HostFinishedControls = FinishedControls + "       F3   대기실 복귀";
        public const string Resume = "클릭으로 조작 재개   ·   레이스는 계속됩니다";

        public static string RoomInfo(int port) => $"127.0.0.1    /    포트  {port}";
        public static string RoomInfo(int port, int count) => $"{RoomInfo(port)}      ·      {count} / {RoomSession.Capacity}명";
        public static string Readiness(int ready, int count) => $"준비    {ready} / {count}명";
        public static string Occupancy(int count) => $"참가    {count} / {RoomSession.Capacity}명";
        public static string RunnerInfo(int falls, int count) => $"참가  {count}명    ·    추락  {falls}회";
        public static string Finish(int place) => $"{place}위로 완주!";
    }
}
