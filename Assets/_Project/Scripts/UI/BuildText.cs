namespace WhoPutThatThere
{
    internal static class BuildText
    {
        internal const string Pick = "이번에 설치할 장치를 고르세요";
        internal const string Skip = "설치 건너뛰기";
        internal const string Wait = "다른 플레이어의 설치를 기다리고 있어요.";
        internal const string Dealing = "장치 카드를 받고 있어요.";
        internal const string Pending = "방장이 설치 요청을 확인하고 있어요.";
        internal const string LostEntry = "입구를 놓을 수 없게 됐어요. 입구부터 다시 골라 주세요.";
        internal const string Entry = "1 / 2   포털 입구 선택";
        internal const string Exit = "2 / 2   포털 출구 선택";
        internal const string Valid = "좌클릭으로 설치 확정";
        internal const string ConfirmEntry = "좌클릭으로 입구를 정한 뒤 출구를 고르세요.";
        internal const string Aim = "민트색 경계 안에서 위치를 고르세요.";
        internal const string Controls = "WASD  이동     Q / E  시점     휠  확대·축소     R  회전     좌클릭  확정     우클릭 / Esc  취소     1 / 2 / 3  카드 변경";
        internal const string Tip = "숫자 키 또는 클릭으로 선택하세요. 설치 전까지 카드를 바꿀 수 있어요.";
        internal const string Cells = "민트색 점   설치 가능한 칸";
        internal const string Tracks = "노란 선   기존 발판의 왕복 경로";
        internal const string Guest = "F2   방 나가기";
        internal const string Host = "F2   방 나가기      F3   대기실 복귀";
        internal const string Deck = "상판 위";
        internal const string Gap = "바닥 사이 빈틈";
        internal static readonly string[] Keys = { "1", "2", "3" };
        internal static readonly string[] Names =
        {
            "움직이는 발판", "회전 망치", "순간이동 포털", "가짜 바닥", "점프 발판", "미끄러운 바닥"
        };
        internal static readonly string[] Descriptions =
        {
            "빈틈을 왕복하는 발판에 올라타\n새 지름길을 만드세요.",
            "빙빙 도는 망치로\n주변의 로봇을 날려 버려요.",
            "입구와 출구를 차례로 놓으세요.\n두 지점은 3m 이상 떨어져야 해요.",
            "밟으면 잠시 뒤에 무너져요.\n복구될 때까지 조심하세요!",
            "화살표 방향으로 높이 뛰어\n먼 곳까지 한 번에 가요.",
            "한 번 미끄러지면 멈추거나\n방향을 바꾸기 어려워요."
        };
        internal static string Timer(int seconds) => $"{seconds}초";
        internal static string Progress(int done, int count, int round) =>
            $"{round}라운드   ·   {done} / {count}명 완료";
    }
}
