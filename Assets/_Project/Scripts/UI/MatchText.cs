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
        internal const string Settings = "대전 설정";
        internal const string Standard = "기본값";
        internal const string FinishPriority = "완주 우선  ·  2인 추천";
        internal const string FinishPriorityHint = "6코인에 콤보 없이 달려요. 다른 종류를 섞어 보세요.";
        internal const string TimeHint = "첫 완주·복귀 보호·콤보 버튼을 눌러 시간을 바꾸세요.";
        internal const string Classic = "클래식 5라운드";
        internal const string Credits = "설치 코인 자유 설치";
        internal const string Cards = "무작위 카드 3장";
        internal const string Placement = "설치 방식";
        internal const string FallRule = "추락 시";
        internal const string Elimination = "탈락 후 관전";
        internal const string Respawn = "체크포인트에서 재도전";
        internal const string LastMinute = "마지막 1분 강화";
        internal const string Enabled = "켜기";
        internal const string Disabled = "끄기";
        internal const string Rounds = "라운드 수";
        internal const string RaceTime = "레이스 제한 시간";
        internal const string BuildTime = "설치 시간";
        internal const string Budget = "매 라운드 1인 설치 코인";
        internal const string ShopRule = "설치 코인은 매 라운드 새로 받아요. 남은 코인은 사라져요.";
        internal static string HitLimits(ScoreRules rules) =>
            (rules.HitKindCap > 0 ? $"   ·   같은 상대·같은 종류 최대 {rules.HitKindCap}점" : string.Empty) +
            $"   ·   타격 합계 최대 {rules.HitCap}점";
        internal const string CardRule = "매 라운드 무작위로 받은 세 장 중 하나를 설치합니다.";
        internal const string RespawnHint = "떨어지면 마지막 체크포인트 또는 출발점에서 다시 달려요. 시간 안에 완주하세요!";
        internal const string EliminationHint = "한 번 떨어지면 이번 라운드는 끝나요. 살아남은 친구를 관전할 수 있어요.";
        internal static readonly string Boost = $"마지막 1분   ·   이동 속도 +{PlayerMotor.BoostSpeedPercent}%    점프 높이 +{PlayerMotor.BoostHeightPercent}%";
        internal const string NoBoost = "마지막 1분에도 이동 속도와 점프 높이가 그대로예요.";
        internal const string OptionsHint = "설정이 바뀌면 참가자들이 다시 준비해야 해요.";
        internal const string Cancel = "취소";
        internal const string Apply = "적용";
        internal const string RaceClock = "남은 시간";
        internal const string RetryAtStart = "떨어지면 출발점에서 다시 시작해요. 시간 안에 완주하세요!";
        internal const string RetryAtCheckpoint = "체크포인트를 밟아 두면 떨어져도 거기서 다시 시작해요.";
        internal const string DropOut = "추락 시 탈락";
        internal const string StartPoint = "복귀   ·   출발점";
        internal const string SavedPoint = "복귀   ·   체크포인트";
        internal static string RespawnCount(int count, int? height) => height.HasValue ?
            $"높이 {height}m   ·   재도전 {count}회" : $"재도전  {count}회";
        internal static string HitReward(int gain) => $"함정 적중   +{gain}";
        internal const string Checkpoint = "체크포인트 저장";
        internal const string ReturnStart = "출발점에서 재도전";
        internal const string ReturnPoint = "체크포인트에서 재도전";
        internal const string LastChase = "첫 완주! 마지막 추격";
        internal static string Protection(int seconds) => $"복귀 보호 중  ·  {seconds}초";
        internal static string Pursuit(MatchOptions options, CourseLayout course)
        {
            if (!options.ShortFinish) return "첫 완주 후 시간 유지";
            return options.FinishSeconds == 0 ? $"첫 완주 후 자동  ·  최대 {options.FinishLimit(course)}초" :
                $"첫 완주 후 최대 {options.FinishSeconds}초";
        }
        internal static string Recovery(MatchOptions options) => options.Elimination ? "복귀 보호 없음" :
            options.RecoverySeconds == 0 ? "복귀 보호 끔" : $"복귀 보호 {options.RecoverySeconds}초";
        internal static string Combo(MatchOptions options) => options.Combos ?
            $"콤보 보너스 {options.ComboSeconds}초 이내" : "콤보 보너스 끔";
        internal static string Start(int rounds) => $"{rounds}라운드 대전";
        internal static string Summary(MatchOptions options) =>
            $"{options.Rounds}라운드    ·    레이스 {Remaining(options.RaceSeconds)}    ·    설치 {options.BuildSeconds}초    ·    " +
            (options.UseCredits ? $"1인 {options.Credits}코인" : "카드 3장") +
            (options.Elimination ? "    ·    추락 탈락" : "    ·    재도전") +
            (options.FinalBoost ? "    ·    막판 강화" : "    ·    강화 끔");
        internal static string Modifiers(MatchOptions options, CourseLayout course) =>
            $"{Pursuit(options, course)}    ·    {Recovery(options)}    ·    {Combo(options)}";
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
        internal const string Hits = "타격 점수";
        internal const string Points = "이번 점수";
        internal const string LastStatus = "마지막 레이스";
        internal const string LastDevice = "마지막 라운드 탈락 원인";
        internal const string LastPoints = "마지막 점수";
        internal const string MyBreakdown = "내 점수 내역";
        internal const string LastBreakdown = "내 마지막 라운드";
        internal const string NotSettled = "이번 라운드 점수는 레이스가 끝나면 반영돼요.";
        internal static readonly string[] BreakdownLabels = { "기본", "타격", "탈락 유도", "선두", "단독", "자기 장치", "합계" };
        internal const string TimeEnded = "제한 시간 종료";
        internal const string Total = "누적 점수";
        internal const string Lobby = "대기실 복귀";
        internal const string Rematch = "다시하기";
        internal const string Waiting = "방장이 다시하기 또는 대기실 복귀를 선택하고 있어요.";
        internal const string ResetHint = "다시하면 점수와 장치를 초기화해요.";
        internal const string None = "–";

        internal static string OnlineInfo(string code) => $"참가 코드    {code}";
        internal static string Round(int round, int count) => $"라운드   {round} / {count}";
        internal static string Result(int round) => $"{round}라운드 결과";
        internal static string Winner(string name) => $"우승   {name}";
        internal static string Next(int seconds) => $"{seconds}초 후 다음 라운드의 장치를 고릅니다.";
        internal static string FinalIn(int seconds) => $"{seconds}초 후 최종 순위를 발표합니다.";
        internal static string Remaining(int seconds) => $"{seconds / 60:00}:{seconds % 60:00}";
        internal static string Progress(int active, int finished) => $"레이스 중  {active}명     ·     완주  {finished}명";
        internal static string Score(int score, int hits) => $"누적  {score}점    ·    타격  +{hits}";
        internal static string RankLabel(int position) => $"{position}위";
        internal static string PersonalRank(int position, int score) => $"나    {position}위    ·    {score}점";
        internal static string Finish(int position) => $"{position}위 완주";
        internal static string Cause(string owner, string device) => $"{owner}  /  {device}";
    }
}
