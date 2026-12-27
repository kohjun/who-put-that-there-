namespace WhoPutThatThere
{
    // 화면 문구를 배치 코드와 분리해 이후 언어 테이블로 옮길 수 있게 한다.
    public static class TrialText
    {
        public const string Title = "누가 여기다 놨어?";
        public const string Course = "SKY FACTORY   /   혼자 연습";
        public const string Ready = "앞으로 이동하면 기록 측정 시작!";
        public const string Resume = "클릭으로 조작 재개   ·   Esc로 메뉴 열기";
        public const string Finish = "완주 성공!";
        public const string Motto = "함께 만들고, 함께 후회하세요.";
        public const string Best = "최고 기록   ";
        public const string Retry = "T   다시 도전";
        public const string Falls = "추락  ";
        public const string Controls =
            "WASD   이동      마우스   시점      Space   점프      Shift   달리기      Ctrl   다이빙      T   재시작      Esc   메뉴      F2   멀티플레이";
        public const string Hint = "왼쪽   우회로      /      가운데   점프 지름길      /      오른쪽   좁은 다리";
        public const string Goal = "결승";

        public static string FormatTime(double seconds)
        {
            int tenths = (int)(seconds * 10);
            return $"{tenths / 600:00}:{tenths / 10 % 60:00}.{tenths % 10}";
        }
    }
}
