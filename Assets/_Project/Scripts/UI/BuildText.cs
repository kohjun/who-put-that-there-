namespace WhoPutThatThere
{
    internal static class BuildText
    {
        internal const string Pick = "이번에 설치할 장치를 고르세요";
        internal const string Skip = "설치 건너뛰기";
        internal const string Done = "설치 완료";
        internal const string TooExpensive = "남은 설치 코인이 부족해요.";
        internal const string ShopTip = "1~9  선택    ·    [  ]  페이지 이동    ·    다 놓으면 ‘설치 완료’를 누르세요. 남은 설치 코인은 이월되지 않아요.";
        internal const string ShopControls = "F  비행 전환   WASD  이동   Space / Z  상하   휠 클릭 드래그  시점     R  회전     좌클릭  확정     우클릭 / Esc  한 단계 취소     Tab  장치 목록";
        internal static readonly string[] Groups = { "전체", "이동 장치", "바닥 함정", "공격 장치" };
        internal const string EmptyGroup = "이 분류에는 남은 설치 코인으로 살 수 있는 장치가 없어요.";
        internal static readonly string[] ShopKeys = { "1", "2", "3", "4", "5", "6", "7", "8", "9" };
        internal const string Wait = "다른 플레이어의 설치를 기다리고 있어요.";
        internal const string Dealing = "장치 카드를 받고 있어요.";
        internal const string Pending = "방장이 설치 요청을 확인하고 있어요.";
        internal const string LostEntry = "입구를 놓을 수 없게 됐어요. 입구부터 다시 골라 주세요.";
        internal const string Entry = "1 / 2   포털 입구 선택";
        internal const string Exit = "2 / 2   포털 출구 선택";
        internal const string Valid = "좌클릭으로 설치 확정";
        internal const string ConfirmEntry = "좌클릭으로 입구를 정한 뒤 출구를 고르세요.";
        internal const string Aim = "민트색 경계 안에서 위치를 고르세요.";
        internal const string Controls = "F  비행 전환   WASD  이동   Space / Z  상하   휠 클릭 드래그  시점     R  회전     좌클릭  확정     우클릭 / Esc  취소     1 / 2 / 3  카드 변경";
        internal const string Tip = "숫자 키 또는 클릭으로 선택하세요. 설치 전까지 카드를 바꿀 수 있어요.";
        internal const string Cells = "민트색 점   설치 가능한 칸";
        internal const string Tracks = "노란 선   발판과 벽의 왕복 경로";
        internal const string Guest = "F2   방 나가기";
        internal const string Host = "F2   방 나가기      F3   대기실 복귀";
        internal const string Deck = "상판 위";
        internal const string Gap = "바닥 사이 빈틈";
        internal static readonly string[] Keys = { "1", "2", "3" };
        internal static readonly string[] Names =
        {
            "움직이는 발판", "회전 망치", "순간이동 포털", "가짜 바닥", "점프 발판", "미끄러운 바닥",
            "대형 선풍기", "컨베이어 벨트", "대포", "지뢰", "회전 원판", "대형 진자",
            "스프링 펀치", "압축기", "전기 바닥", "가속 발판", "바나나 껍질", "블랙홀", "용암",
            "점멸 발판", "레이저", "회전 톱날", "끈끈이 바닥", "탄성 벽", "이동 벽"
        };
        internal static readonly string[] Descriptions =
        {
            "빈틈을 왕복하는 발판에 올라타\n새 지름길을 만드세요.",
            "빙빙 도는 망치로\n주변의 로봇을 날려 버려요.",
            "입구와 출구를 차례로 놓으세요.\n같은 층은 3m 이상 띄워 주세요.",
            "밟으면 잠시 뒤에 무너져요.\n복구될 때까지 조심하세요!",
            "화살표 방향으로 높이 뛰어\n먼 곳까지 한 번에 가요.",
            "한 번 미끄러지면 멈추거나\n방향을 바꾸기 어려워요.",
            "바람이 앞쪽으로 밀어내요.\n공중에서도 조심하세요!",
            "벨트 위에 서면 화살표 방향으로\n저절로 움직여요.",
            "일정한 간격으로 발사하는\n포탄에 맞으면 날아가요.",
            "밟으면 잠시 뒤에 폭발해요.\n주변 로봇도 함께 튀어 올라요!",
            "원판 위에서 빙글빙글 돌아요.\n테두리 쪽이 더 빨라요.",
            "앞뒤로 흔들리는 큰 추를 피해\n틈을 노려 건너가세요.",
            "주먹이 앞으로 뻗을 때 맞으면\n멀리 날아가요.",
            "압축기가 내려왔을 때 닿으면\n바닥으로 내리눌려요.",
            "전기가 흐르는 동안 밟으면\n잠깐 움직이지 못해요.",
            "바닥을 밟자마자 화살표 방향으로\n빠르게 질주해요.",
            "밟으면 몸이 반대로 돌고\n화살표 방향으로 미끄러져요.",
            "주변 로봇을 중심으로 당겨요.\n달려서 빠져나오세요!",
            "밟으면 바로 추락 처리돼요.\n점프로 피하세요!",
            "아무도 밟지 않아도 사라져요.\n흔들리면 얼른 건너세요.",
            "빛이 켜지면 옆으로 튕겨요.\n뛰어넘거나 꺼질 때 건너세요.",
            "낮은 톱날에 닿으면 회전하는\n방향으로 날아가요.",
            "발이 바닥에 달라붙어\n걷기와 달리기가 느려져요.",
            "어느 쪽에서 다가오든\n들어온 쪽으로 튕겨요.",
            "왕복하는 벽에 닿으면\n벽의 진행 방향으로 밀려요."
        };
        internal static string Timer(int seconds) => $"{seconds}초";
        internal static string Progress(int done, int count, int round) =>
            $"{round}라운드   ·   {done} / {count}명 완료";
    }
}
