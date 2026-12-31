namespace WhoPutThatThere
{
    internal static class MatchText
    {
        internal static string Replay => UiLanguage.T("결승 다시 보기     Space   건너뛰기", "Finish replay     Space   Skip");
        internal static string WatchNow => UiLanguage.T("Space   바로 관전", "Space   Watch now");
        internal static string Scores => UiLanguage.T("순위 보기", "Show scores");
        internal static string Awards => UiLanguage.T("시상식", "Awards");
        internal static string Menu => UiLanguage.T("멀티플레이", "Multiplayer");
        internal static string Local => UiLanguage.T("로컬", "Local");
        internal static string Internet => UiLanguage.T("인터넷", "Online");
        internal static string Code => UiLanguage.T("참가 코드", "Join code");
        internal static string Help => UiLanguage.T("참가할 때만 방장이 보낸 코드를 입력하세요.", "Only guests need a room code.");
        internal static string Create => UiLanguage.T("인터넷 방 만들기", "Create online room");
        internal static string Join => UiLanguage.T("코드로 참가", "Join with code");
        internal static string Paste => UiLanguage.T("붙여넣기", "Paste");
        internal static string Clear => UiLanguage.T("지우기", "Clear");
        internal static string InvalidClipboard => UiLanguage.T("클립보드에 유효한 참가 코드가 없습니다.", "No valid code found. Your input is unchanged.");
        internal static string InvalidCode => UiLanguage.T("참가 코드는 영문과 숫자로 1~16자까지 입력하세요.", "Enter 1–16 letters and numbers.");
        internal static string Pasted => UiLanguage.T("코드를 붙여넣었습니다.", "Code pasted.");
        internal static string CopyCode => UiLanguage.T("코드 복사", "Copy code");
        internal static string Copied => UiLanguage.T("복사 완료", "Copied");
        internal static string CopyFailed => UiLanguage.T("복사할 수 없어요. 표시된 코드를 직접 알려 주세요.", "Copy failed. Share the code manually.");
        internal static string SendInvite => UiLanguage.T("친구에게 참가 코드를 보내 주세요.", "Send the code to your friends.");
        internal static string Practice => UiLanguage.T("연습 레이스", "Practice race");
        internal static string Settings => UiLanguage.T("대전 설정", "Match settings");
        internal static string Standard => UiLanguage.T("기본값", "Default");
        internal static string FinishPriority => UiLanguage.T("완주 우선 (2인 추천)", "Two-player sprint");
        internal static string FinishPriorityHint => UiLanguage.T("설치 코인 6개, 콤보 없음", "6 coins, no combos");
        internal static string TimeHint => UiLanguage.T("추격, 복귀 보호, 콤보는 누를 때마다 시간이 바뀝니다.", "Select a timing rule to change it.");
        internal static string Classic => UiLanguage.T("클래식 5라운드", "Classic (5 rounds)");
        internal static string Credits => UiLanguage.T("설치 코인 사용", "Build coins");
        internal static string Cards => UiLanguage.T("무작위 카드 3장", "Draw 3 cards");
        internal static string Placement => UiLanguage.T("설치 방식", "Build mode");
        internal static string FallRule => UiLanguage.T("추락 시", "On fall");
        internal static string Elimination => UiLanguage.T("탈락 후 관전", "Eliminate and watch");
        internal static string Respawn => UiLanguage.T("체크포인트에서 재도전", "Retry from checkpoint");
        internal static string LastMinute => UiLanguage.T("마지막 1분 강화", "Final minute boost");
        internal static string Enabled => UiLanguage.T("켜기", "On");
        internal static string Disabled => UiLanguage.T("끄기", "Off");
        internal static string Rounds => UiLanguage.T("라운드 수", "Rounds");
        internal static string RaceTime => UiLanguage.T("레이스 제한 시간", "Race duration");
        internal static string BuildTime => UiLanguage.T("설치 시간", "Build time");
        internal static string Budget => UiLanguage.T("라운드당 개인 코인", "Coins per player");
        internal static string ShopRule => UiLanguage.T("코인은 매 라운드 초기화됩니다.", "Unspent coins expire at the end of each round.");
        internal static string HitLimits(ScoreRules rules) =>
            UiLanguage.English
                ? (rules.HitKindCap > 0 ? $"    {rules.HitKindCap} pts per trap type and rival" : string.Empty) +
                    $"    {rules.HitCap} hit pts max"
                : (rules.HitKindCap > 0 ? $"    같은 상대에게 같은 종류로 최대 {rules.HitKindCap}점" : string.Empty) +
                    $"    타격 합계 최대 {rules.HitCap}점";
        internal static string CardRule => UiLanguage.T("매 라운드 무작위로 받은 세 장 중 하나를 설치합니다.", "Pick one device from three random cards.");
        internal static string RespawnHint => UiLanguage.T("추락하면 마지막 체크포인트나 출발점에서 다시 시작합니다.", "Fall and retry from your last checkpoint or start.");
        internal static string EliminationHint => UiLanguage.T("추락하면 라운드가 끝날 때까지 관전합니다.", "One fall ends your run. Watch your friends race.");
        internal static string Cheer(LandmarkPower power) => power switch
        {
            LandmarkPower.Wings => UiLanguage.T("오리 날개    Shift로 활공", "Duck wings    Hold Shift to glide"),
            LandmarkPower.Spring => UiLanguage.T("젤리 탄력    달리며 높이 점프", "Jelly spring    Sprint and jump higher"),
            LandmarkPower.Pause => UiLanguage.T("시계 정지    점프 꼭대기에서 천천히", "Time stop    Float at the top of a jump"),
            LandmarkPower.Bubble => UiLanguage.T("복어 방울    공중에서 Space 한 번 더", "Puffer bubble    Press Space again in air"),
            LandmarkPower.Comet => UiLanguage.T("혜성 돌진    Ctrl로 멀리 다이빙", "Comet    Ctrl for a longer dive"),
            LandmarkPower.Chute => UiLanguage.T("택배 낙하산    천천히 착지", "Parcel chute    Fall slowly"),
            LandmarkPower.Magnet => UiLanguage.T("자석 장갑    공중에서 빠르게 방향 전환", "Magnet    Turn faster in the air"),
            LandmarkPower.Moon => UiLanguage.T("달빛 도약    낮아진 중력", "Moon hop    Low gravity"),
            LandmarkPower.Plunge => UiLanguage.T("용광로 급강하    Ctrl로 내려찍기", "Furnace    Ctrl to plunge"),
            LandmarkPower.Rush => UiLanguage.T("사탕 질주    Shift로 더 빠르게", "Sugar rush    Hold Shift to sprint faster"),
            LandmarkPower.Brake => UiLanguage.T("회전목마    회전교 감속 후 복귀", "Carousel    Rotors slow then catch up"),
            LandmarkPower.Depart => UiLanguage.T("긴급 출발    열차 가속 후 복귀", "Express    Trains accelerate then ease off"),
            LandmarkPower.Brace => UiLanguage.T("비상 지지대    건물 붕괴 지연", "Braces    Buildings collapse later"),
            _ => UiLanguage.T("마스코트 응원", "Mascot boost")
        };
        internal static string Boost => UiLanguage.English ? BoostEn : BoostKo;
        private static readonly string BoostEn = $"Final minute    Speed +{PlayerMotor.BoostSpeedPercent}%    Jump height +{PlayerMotor.BoostHeightPercent}%";
        private static readonly string BoostKo = $"마지막 1분    이동 속도 +{PlayerMotor.BoostSpeedPercent}%    점프 높이 +{PlayerMotor.BoostHeightPercent}%";
        internal static string NoBoost => UiLanguage.T("마지막 1분에도 이동 속도와 점프 높이가 그대로예요.", "Normal speed and jump height throughout.");
        internal static string OptionsHint => UiLanguage.T("변경 후에는 참가자가 다시 준비해야 합니다.", "Players must ready up again after changes.");
        internal static string Cancel => UiLanguage.T("취소", "Cancel");
        internal static string Apply => UiLanguage.T("적용", "Apply");
        internal static string RaceClock => UiLanguage.T("남은 시간", "Time left");
        internal static string RetryAtStart => UiLanguage.T("떨어지면 출발점에서 다시 시작해요. 시간 안에 완주하세요!", "Fall and retry from the start.");
        internal static string RetryAtCheckpoint => UiLanguage.T("체크포인트를 밟아 두면 떨어져도 거기서 다시 시작해요.", "Touch a checkpoint to save your respawn spot.");
        internal static string DropOut => UiLanguage.T("추락 시 탈락", "Eliminated on fall");
        internal static string StartPoint => UiLanguage.T("출발점 복귀", "Start line");
        internal static string SavedPoint => UiLanguage.T("체크포인트 복귀", "Checkpoint");
        internal static string RespawnCount(int count, int? height) =>
            UiLanguage.English
                ? (height.HasValue ? $"{height} m    Retries {count}" : $"Retries  {count}")
                : (height.HasValue ? $"높이 {height}m    재도전 {count}회" : $"재도전  {count}회");
        internal static string HitReward(int gain) =>
            UiLanguage.English ? $"Trap hit   +{gain}" : $"함정 적중   +{gain}";
        internal static string Checkpoint => UiLanguage.T("체크포인트 저장", "Checkpoint saved");
        internal static string ReturnStart => UiLanguage.T("출발점에서 재도전", "Back to start");
        internal static string ReturnPoint => UiLanguage.T("체크포인트에서 재도전", "Back to checkpoint");
        internal static string LastChase => UiLanguage.T("마지막 추격", "Catch up!");
        internal static string Protection(int seconds) =>
            UiLanguage.English ? $"Protected {seconds}s" : $"복귀 보호 {seconds}초";
        internal static string Pursuit(MatchOptions options, CourseLayout course)
        {
            if (!options.ShortFinish) return UiLanguage.T("첫 완주 후 시간 유지", "Keep time after first finish");
            if (UiLanguage.English)
                return options.FinishSeconds == 0 ? $"First finish, auto limit {options.FinishLimit(course)}s" :
                    $"First finish, max {options.FinishSeconds}s";
            return options.FinishSeconds == 0 ? $"첫 완주 후 최대 {options.FinishLimit(course)}초 (자동)" :
                $"첫 완주 후 최대 {options.FinishSeconds}초";
        }
        internal static string Recovery(MatchOptions options)
        {
            if (options.Elimination) return UiLanguage.T("복귀 보호 없음", "No respawn shield");
            if (options.RecoverySeconds == 0) return UiLanguage.T("복귀 보호 끔", "Respawn shield off");
            return UiLanguage.English ? $"Respawn shield {options.RecoverySeconds}s" : $"복귀 보호 {options.RecoverySeconds}초";
        }
        internal static string Combo(MatchOptions options)
        {
            if (!options.Combos) return UiLanguage.T("콤보 보너스 끔", "Combo bonus off");
            return UiLanguage.English ? $"Combo window {options.ComboSeconds}s" : $"콤보 보너스 {options.ComboSeconds}초 이내";
        }
        private static string RoundCount(int rounds) => rounds == 1 ? "1 round" : $"{rounds} rounds";
        internal static string Start(int rounds) =>
            UiLanguage.English ? $"Play {RoundCount(rounds)}" : $"{rounds}라운드 대전";
        internal static string Summary(MatchOptions options)
        {
            if (UiLanguage.English)
                return $"{RoundCount(options.Rounds)}    Race {Remaining(options.RaceSeconds)}    Build {options.BuildSeconds}s    " +
                    (options.UseCredits ? $"{options.Credits} coins each" : "3 cards") +
                    (options.Elimination ? "    Elimination" : "    Respawn") +
                    (options.FinalBoost ? "    Late boost" : "    No boost");
            return $"{options.Rounds}라운드    레이스 {Remaining(options.RaceSeconds)}    설치 {options.BuildSeconds}초    " +
                (options.UseCredits ? $"1인 {options.Credits}코인" : "카드 3장") +
                (options.Elimination ? "    추락 탈락" : "    재도전") +
                (options.FinalBoost ? "    막판 강화" : "    강화 끔");
        }
        internal static string Modifiers(MatchOptions options, CourseLayout course) =>
            $"{Pursuit(options, course)}    {Recovery(options)}    {Combo(options)}";
        internal static string Ready => UiLanguage.T("출발 준비", "Get ready");
        internal static string Finished => UiLanguage.T("완주", "Finished");
        internal static string Racing => UiLanguage.T("달리는 중", "Running");
        internal static string Eliminated => UiLanguage.T("탈락", "Out");
        internal static string TimedOut => UiLanguage.T("시간 초과", "Time up");
        internal static string Fall => UiLanguage.T("추락", "Fall");
        internal static string Self => UiLanguage.T("자기 장치", "Own trap");
        internal static string Departed => UiLanguage.T("퇴장한 참가자", "Left room");
        internal static string Spectating => UiLanguage.T("관전 중", "Watching");
        internal static string ChangeTarget => UiLanguage.T("좌우 방향키   관전 대상 변경", "Left or right to switch runners");
        internal static string LastRunner => UiLanguage.T("마지막 주자", "Last runner");
        internal static string Settling => UiLanguage.T("라운드 결과를 기다리고 있어요.", "Waiting for round results.");
        internal static string PracticeOver => UiLanguage.T("전원 완주! 방장이 대기실로 돌아갈 수 있어요.", "All finished! Waiting for host.");
        internal static string PracticeOverHost => UiLanguage.T("전원 완주! F3으로 대기실에 돌아가세요.", "All finished! Press F3 for the lobby.");
        internal static string Keys => UiLanguage.T("Tab   순위표      Esc   메뉴      F2   방 나가기", "Tab   Standings      Esc   Menu      F2   Leave");
        internal static string HostKeys => UiLanguage.T("Tab   순위표      Esc   메뉴      F2   방 나가기      F3   대기실 복귀", "Tab   Standings      Esc   Menu      F2   Leave      F3   Lobby");
        internal static string Tab => UiLanguage.T("누적 순위", "Standings");
        internal static string Close => UiLanguage.T("Tab을 놓으면 순위표가 닫힙니다.", "Release Tab to close.");
        internal static string Final => UiLanguage.T("최종 순위", "Final standings");
        internal static string Live => UiLanguage.T("예상 순위", "Live rank");
        internal static string Rank => UiLanguage.T("순위", "Rank");
        internal static string Seat => UiLanguage.T("자리", "Slot");
        internal static string Ties => UiLanguage.T("동점이면 자리 번호가 낮은 사람이 앞섭니다.", "Ties are decided by lower slot number.");
        internal static string Player => UiLanguage.T("플레이어", "Runner");
        internal static string Status => UiLanguage.T("레이스", "Race");
        internal static string Device => UiLanguage.T("탈락 원인", "Cause");
        internal static string Hits => UiLanguage.T("타격 점수", "Hits");
        internal static string Points => UiLanguage.T("이번 점수", "Round");
        internal static string LastStatus => UiLanguage.T("마지막 레이스", "Last race");
        internal static string LastDevice => UiLanguage.T("마지막 라운드 탈락 원인", "Last elimination");
        internal static string LastPoints => UiLanguage.T("마지막 점수", "Last pts");
        internal static string MyBreakdown => UiLanguage.T("내 점수 내역", "My points");
        internal static string LastBreakdown => UiLanguage.T("내 마지막 라운드", "Last round");
        internal static string NotSettled => UiLanguage.T("라운드 점수는 레이스가 끝나면 반영됩니다.", "Round points are applied after the race.");
        internal static string[] BreakdownLabels => UiLanguage.English ? BreakdownLabelsEn : BreakdownLabelsKo;
        private static readonly string[] BreakdownLabelsEn =
        {
            "Finish",
            "Hit",
            "Trap",
            "Leader",
            "Solo",
            "Self",
            "Total"
        };
        private static readonly string[] BreakdownLabelsKo = { "기본", "타격", "탈락 유도", "선두", "단독", "자기 장치", "합계" };
        internal static string TimeEnded => UiLanguage.T("제한 시간 종료", "Time expired");
        internal static string Total => UiLanguage.T("누적 점수", "Total");
        internal static string Lobby => UiLanguage.T("대기실 복귀", "Return to lobby");
        internal static string Rematch => UiLanguage.T("다시하기", "Play again");
        internal static string Waiting => UiLanguage.T("방장의 선택을 기다리고 있습니다.", "Waiting for the host.");
        internal static string ResetHint => UiLanguage.T("다시하면 점수와 장치를 초기화해요.", "Resets scores and placed devices.");
        internal const string None = "–";

        internal static string WaitForInput => UiLanguage.T("입력 확인 대기 중", "Waiting for input acknowledgement");
        internal static string Network(int average, int gap, int correction) =>
            UiLanguage.English
                ? $"Average input delay {average}ms    Longest gap {gap}ms    Largest correction {correction}cm"
                : $"입력 확인 평균 {average}ms    수신 간격 최대 {gap}ms    위치 보정 최대 {correction}cm";
        internal static string OnlineInfo(string code) =>
            UiLanguage.English ? $"Join code    {code}" : $"참가 코드    {code}";
        internal static string Round(int round, int count) =>
            count == 1 ? UiLanguage.T("단판 승부", "Single round") :
            UiLanguage.English ? $"Round {round} of {count}" : $"총 {count}라운드 중 {round}라운드";
        internal static string Result(int round) =>
            UiLanguage.English ? $"Round {round} results" : $"{round}라운드 결과";
        internal static string Leader(bool final) => final ? UiLanguage.T("우승", "Winner") : UiLanguage.T("누적 선두", "Leader");
        internal static string Inspect => UiLanguage.T("주자를 선택하면 점수 내역이 보입니다.", "Select a runner to see their points.");
        internal static string RunnerScore(ScoreBreakdown score) =>
            UiLanguage.English ? $"Finish {score.Base:+0;-0;0}     Hits {score.Hit:+0;-0;0}" :
                $"완주 {score.Base:+0;-0;0}     타격 {score.Hit:+0;-0;0}";
        internal static string Next(int seconds) =>
            UiLanguage.English ? $"Next build phase in {seconds}s" : $"{seconds}초 후 다음 라운드의 장치를 고릅니다.";
        internal static string FinalIn(int seconds) =>
            UiLanguage.English ? $"Final standings in {seconds}s" : $"{seconds}초 후 최종 순위를 발표합니다.";
        internal static string Remaining(int seconds) => $"{seconds / 60:00}:{seconds % 60:00}";
        internal static string Progress(int active, int finished) =>
            UiLanguage.English ? $"Racing  {active}    Finished  {finished}" : $"레이스 중  {active}명    완주  {finished}명";
        internal static string Score(int score, int hits) =>
            UiLanguage.English ? $"Total  {score}    Hits  +{hits}" : $"누적  {score}점    타격  +{hits}";
        internal static string RankLabel(int position) =>
            UiLanguage.English ? $"#{position}" : $"{position}위";
        internal static string PersonalRank(int position, int score) =>
            UiLanguage.English ? $"You    #{position}    {score} pts" : $"나    {position}위    {score}점";
        internal static string Finish(int position) =>
            UiLanguage.English ? $"Finish #{position}" : $"{position}위 완주";
        internal static string Cause(string owner, string device) => $"{owner}   {device}";
    }
}
