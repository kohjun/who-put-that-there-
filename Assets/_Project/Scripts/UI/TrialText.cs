namespace WhoPutThatThere
{
    // 화면 문구를 배치 코드와 분리해 이후 언어 테이블로 옮길 수 있게 한다.
    public static class TrialText
    {
        public const string Title = "누가 여기다 놨어?";
        public const string Course = "SKY FACTORY   /   혼자 연습";
        public const string Ready = "출발 지점을 벗어나면 기록 측정 시작!";
        internal const string Back = "출발점으로 복귀   ·   기록 측정은 계속돼요.";
        internal const string Hanging = "매달리는 중     Space   올라가기     Ctrl   놓기";
        internal const string Start = "출발";
        internal const string PersonalBest = "이번 연습 최고";
        internal const string NoRecord = "기록 없음";
        public const string Resume = "클릭으로 조작 재개   ·   Esc로 메뉴 열기";
        public const string Finish = "완주 성공!";
        public const string Motto = "함께 만들고, 함께 후회하세요.";
        public const string Best = "최고 기록   ";
        public const string Retry = "T   다시 도전";
        public const string Falls = "추락  ";
        public const string Controls =
            "WASD   이동      마우스   시점      Space   점프      Shift   달리기      Ctrl   다이빙      T   재시작      Esc   메뉴      F2   멀티플레이";
        internal static readonly (string key, string action, int width)[] Shortcuts =
        {
            ("WASD", "이동", 132), ("마우스", "시점", 128), ("Space", "점프", 127),
            ("Shift", "달리기", 133), ("Ctrl", "다이빙", 130), ("T", "재시작", 112),
            ("Esc", "메뉴", 104), ("F2", "멀티플레이", 144)
        };
        public const string Hint = "왼쪽   우회로      /      가운데   점프 지름길      /      오른쪽   좁은 다리";
        public const string Goal = "결승";

        // 결승선 옆으로 지나가도 코스 축의 투영값은 1이 된다. 실제 통과 전에는 100%로 표시하지 않는다.
        internal static int ProgressPercent(float fraction, bool finished) =>
            finished ? 100 : System.Math.Clamp((int)(fraction * 100), 0, 99);

        public static string FormatTime(double seconds)
        {
            int tenths = (int)(seconds * 10);
            return $"{tenths / 600:00}:{tenths / 10 % 60:00}.{tenths % 10}";
        }
    }
}
