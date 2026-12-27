namespace WhoPutThatThere
{
    internal static class MatchText
    {
        internal const string Menu = "멀티플레이";
        internal const string Local = "로컬";
        internal const string Internet = "인터넷";
        internal const string Code = "참가 코드";
        internal const string Help = "방을 만들 때는 코드가 필요 없어요. 참가할 때는 방장이 보낸 코드를 입력하세요.";
        internal const string Create = "인터넷 방 만들기";
        internal const string Join = "코드로 참가";
        internal const string Paste = "붙여넣기";
        internal const string Clear = "지우기";
        internal const string InvalidClipboard = "클립보드에 올바른 참가 코드가 없어요. 입력 중인 코드는 그대로 두었어요.";
        internal const string InvalidCode = "참가 코드는 영문과 숫자로 1~16자까지 입력하세요.";
        internal const string Pasted = "코드를 붙여넣었어요. 닉네임을 확인하고 ‘코드로 참가’를 누르세요.";
        internal const string CopyCode = "코드 복사";
        internal const string Copied = "복사 완료";
        internal const string CopyFailed = "복사할 수 없어요. 표시된 코드를 직접 알려 주세요.";
        internal const string SendInvite = "친구에게 참가 코드를 보내 주세요.";
        internal const string Practice = "연습 레이스";
        internal const string Start = "5라운드 대전";
        internal const string Ready = "출발 준비";
        internal const string Racing = "달리는 중";
        internal const string Eliminated = "탈락";
        internal const string TimedOut = "시간 초과";
        internal const string Fall = "추락";
        internal const string Self = "자기 장치";
        internal const string Departed = "퇴장한 참가자";
        internal const string Spectating = "관전 중";
        internal const string ChangeTarget = "좌우 방향키   관전 대상 변경";
        internal const string LastRunner = "마지막 주자";
        internal const string Settling = "라운드 결과를 기다리고 있어요.";
        internal const string PracticeOver = "전원 완주! 방장이 대기실로 돌아갈 수 있어요.";
        internal const string PracticeOverHost = "전원 완주! F3으로 대기실에 돌아가세요.";
        internal const string Keys = "Tab   순위표      Esc   메뉴      F2   방 나가기";
        internal const string HostKeys = Keys + "      F3   대기실 복귀";
        internal const string Tab = "누적 순위";
        internal const string Close = "Tab을 놓으면 순위표가 닫힙니다.";
        internal const string Final = "최종 순위";
        internal const string Live = "예상 순위";
        internal const string Rank = "순위";
        internal const string Seat = "자리";
        internal const string Ties = "누적 점수가 같으면 자리 번호가 작은 순서로 정해져요.";
        internal const string Player = "플레이어";
        internal const string Status = "레이스";
        internal const string Device = "탈락 원인";
        internal const string Points = "이번 점수";
        internal const string LastStatus = "마지막 레이스";
        internal const string LastDevice = "마지막 라운드 탈락 원인";
        internal const string LastPoints = "마지막 점수";
        internal const string MyBreakdown = "내 점수 내역";
        internal const string LastBreakdown = "내 마지막 라운드";
        internal const string NotSettled = "이번 라운드 점수는 레이스가 끝나면 반영돼요.";
        internal static readonly string[] BreakdownLabels = { "기본", "함정", "선두", "단독", "자기 장치", "합계" };
        internal const string TimeEnded = "제한 시간 종료";
        internal const string Total = "누적 점수";
        internal const string Lobby = "대기실 복귀";
        internal const string Rematch = "다시하기";
        internal const string Waiting = "방장이 다시하기 또는 대기실 복귀를 선택하고 있어요.";
        internal const string ResetHint = "다시하면 점수와 장치를 초기화해요.";
        internal const string None = "–";

        internal static string OnlineInfo(string code) => $"참가 코드    {code}";
        internal static string Round(int round) => $"라운드   {round} / {RoomSession.MaxRounds}";
        internal static string Result(int round) => $"{round}라운드 결과";
        internal static string Winner(string name) => $"우승   {name}";
        internal static string Next(int seconds) => $"{seconds}초 후 다음 라운드의 장치를 고릅니다.";
        internal static string FinalIn(int seconds) => $"{seconds}초 후 최종 순위를 발표합니다.";
        internal static string Remaining(int seconds) => $"{seconds / 60:00}:{seconds % 60:00}";
        internal static string Progress(int active, int finished) => $"레이스 중  {active}명     ·     완주  {finished}명";
        internal static string Score(int score) => $"누적  {score}점";
        internal static string RankLabel(int position) => $"{position}위";
        internal static string PersonalRank(int position, int score) => $"나    {position}위    ·    {score}점";
        internal static string Finish(int position) => $"{position}위 완주";
        internal static string Cause(string owner, string device) => $"{owner}  /  {device}";
    }
}
