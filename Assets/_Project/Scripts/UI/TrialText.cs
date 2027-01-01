namespace WhoPutThatThere
{
    // 화면 문구를 배치 코드와 분리해 이후 언어 테이블로 옮길 수 있게 한다.
    public static class TrialText
    {
        public const string Title = "누가 여기다 놨어?";
        public const string Course = "Sky Factory";
        public const string Back = "출발점 복귀";
        public const string Hanging = "매달리는 중";
        public const string PersonalBest = "이번 연습 최고";
        public const string NoRecord = "기록 없음";
        public const string Finish = "완주 성공!";
        public const string Motto = "함께 만들고, 함께 후회하세요.";
        public const string Best = "최고 기록   ";
        public const string Falls = "추락  ";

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
