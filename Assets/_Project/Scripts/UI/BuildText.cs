namespace WhoPutThatThere
{
    internal static class BuildText
    {
        internal const string Pick = "이번에 설치할 장치를 고르세요";
        internal const string Skip = "설치 건너뛰기";
        internal const string Done = "설치 완료";
        internal const string TooExpensive = "남은 크레딧이 부족해요.";
        internal const string ShopTip = "숫자 키 또는 클릭으로 선택    ·    남은 크레딧으로 계속 설치하거나 ‘설치 완료’를 누르세요. 잔액은 이월되지 않아요.";
        internal const string ShopControls = "WASD  이동     Q / E  시점     휠  확대·축소     R  회전     좌클릭  확정     우클릭 / Esc  한 단계 취소     Tab  장치 목록";
        internal static readonly string[] ShopKeys = { "1", "2", "3", "4", "5", "6", "7", "8", "9", "0", "-", "=" };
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
            "움직이는 발판", "회전 망치", "순간이동 포털", "가짜 바닥", "점프 발판", "미끄러운 바닥",
            "대형 선풍기", "컨베이어 벨트", "대포", "지뢰", "회전 원판", "대형 진자"
        };
        internal static readonly string[] Descriptions =
        {
            "빈틈을 왕복하는 발판에 올라타\n새 지름길을 만드세요.",
            "빙빙 도는 망치로\n주변의 로봇을 날려 버려요.",
            "입구와 출구를 차례로 놓으세요.\n두 지점은 3m 이상 떨어져야 해요.",
            "밟으면 잠시 뒤에 무너져요.\n복구될 때까지 조심하세요!",
            "화살표 방향으로 높이 뛰어\n먼 곳까지 한 번에 가요.",
            "한 번 미끄러지면 멈추거나\n방향을 바꾸기 어려워요.",
            "바람이 앞쪽으로 밀어내요.\n공중에서도 조심하세요!",
            "벨트 위에 서면 화살표 방향으로\n저절로 움직여요.",
            "일정한 간격으로 발사하는\n포탄에 맞으면 날아가요.",
            "밟으면 잠시 뒤에 폭발해요.\n주변 로봇도 함께 튀어 올라요!",
            "원판 위에서 빙글빙글 돌아요.\n테두리 쪽이 더 빨라요.",
            "앞뒤로 흔들리는 큰 추를 피해\n틈을 노려 건너가세요."
        };
        internal static string Timer(int seconds) => $"{seconds}초";
        internal static string Progress(int done, int count, int round) =>
            $"{round}라운드   ·   {done} / {count}명 완료";
    }
}
