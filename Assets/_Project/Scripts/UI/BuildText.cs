namespace WhoPutThatThere
{
    internal static class BuildText
    {
        internal static string Shop => UiLanguage.T("장치 상점", "Device shop");
        internal static string OpenShop => UiLanguage.T("장치 목록 열기   Tab", "Show devices   Tab");
        internal static string Previous => UiLanguage.T("이전   [", "Previous   [");
        internal static string Next => UiLanguage.T("다음   ]", "Next   ]");
        internal static string Page(int current, int count) =>
            UiLanguage.English ? $"{current} of {count}" : $"{count}쪽 중 {current}쪽";
        internal static string ShowAll => UiLanguage.T("전체 장치 보기", "All devices");
        internal static string Affordable(bool enabled) => enabled ?
            UiLanguage.T("구매 가능만   켬", "Affordable only   On") : UiLanguage.T("구매 가능만   끔", "Affordable only   Off");
        internal static string Pick => UiLanguage.T("장치 선택", "Pick a device");
        internal static string Skip => UiLanguage.T("설치 건너뛰기", "Skip");
        internal static string Done => UiLanguage.T("설치 완료", "Done building");
        internal static string TooExpensive => UiLanguage.T("설치 코인이 부족합니다. 더 저렴한 장치를 선택하세요.", "Not enough coins. Choose a cheaper device.");
        internal static string ShopTip => UiLanguage.T("1~9  장치 선택     남은 코인은 다음 라운드로 넘어가지 않습니다.", "1–9   Choose a device     Unspent coins expire each round.");
        internal static string ShopControls => UiLanguage.T("F 비행    WASD 이동    Space 상승    Z 하강    휠 드래그 시점    R 회전    좌클릭 확정    우클릭 또는 Esc 취소    Tab 목록", "F Fly    WASD Move    Space Up    Z Down    Middle drag Look    R Rotate    Click Place    Right click or Esc Back    Tab Devices");
        internal static string[] Groups => UiLanguage.English ? GroupsEn : GroupsKo;
        private static readonly string[] GroupsEn =
        {
            "All",
            "Movement",
            "Floor traps",
            "Strikers"
        };
        private static readonly string[] GroupsKo = { "전체", "이동 장치", "바닥 함정", "공격 장치" };
        internal static string EmptyGroup => UiLanguage.T("이 분류에는 남은 코인으로 살 수 있는 장치가 없습니다.", "No devices in this category fit your remaining coins.");
        internal static readonly string[] ShopKeys = { "1", "2", "3", "4", "5", "6", "7", "8", "9" };
        internal static string Wait => UiLanguage.T("다른 플레이어의 설치를 기다리고 있어요.", "Waiting for other players to finish building.");
        internal static string Dealing => UiLanguage.T("장치 카드를 받고 있어요.", "Drawing cards…");
        internal static string Pending => UiLanguage.T("방장이 설치 요청을 확인하고 있어요.", "Waiting for the host to confirm.");
        internal static string LostEntry => UiLanguage.T("입구를 놓을 수 없게 됐어요. 입구부터 다시 골라 주세요.", "That entrance is no longer available. Choose another.");
        internal static string Entry => UiLanguage.T("포털 입구 선택", "Choose portal entrance");
        internal static string Exit => UiLanguage.T("포털 출구 선택", "Choose portal exit");
        internal static string Valid => UiLanguage.T("설치할 수 있습니다.", "Ready to place");
        internal static string ConfirmEntry => UiLanguage.T("입구를 놓으면 출구를 선택할 수 있습니다.", "Set an entrance, then choose the exit.");
        internal static string Aim => UiLanguage.T("민트색 경계 안에서 위치를 고르세요.", "Choose a point inside the mint lines.");
        internal static string Controls => UiLanguage.T("F 비행    WASD 이동    Space 상승    Z 하강    휠 드래그 시점    R 회전    좌클릭 확정    우클릭 또는 Esc 취소    1~3 카드 변경", "F Fly    WASD Move    Space Up    Z Down    Middle drag Look    R Rotate    Click Place    Right click or Esc Back    1–3 Change card");
        internal static string Tip => UiLanguage.T("클릭 또는 1~3 키로 설치 전까지 변경할 수 있습니다.", "Click or press a number. Change cards before placing.");
        internal static string Cells => UiLanguage.T("설치 가능한 칸", "Buildable cells");
        internal static string Tracks => UiLanguage.T("발판과 벽의 왕복 경로", "Platform and wall travel");
        internal static string Guest => UiLanguage.T("F2   방 나가기", "F2   Leave");
        internal static string Host => UiLanguage.T("F2   방 나가기      F3   대기실 복귀", "F2   Leave     F3   Lobby");
        internal static string Deck => UiLanguage.T("상판 위", "On deck");
        internal static string Gap => UiLanguage.T("바닥 사이 빈틈", "Across gap");
        internal static readonly string[] Keys = { "1", "2", "3" };
        internal static string[] Names => UiLanguage.English ? NamesEn : NamesKo;
        private static readonly string[] NamesEn =
        {
            "Moving platform",
            "Spin hammer",
            "Portal",
            "Fake floor",
            "Jump pad",
            "Ice floor",
            "Fan",
            "Conveyor",
            "Cannon",
            "Mine",
            "Turntable",
            "Pendulum",
            "Spring punch",
            "Crusher",
            "Live floor",
            "Speed pad",
            "Banana peel",
            "Black hole",
            "Lava",
            "Blink platform",
            "Laser",
            "Saw blade",
            "Sticky floor",
            "Bumper",
            "Sliding wall"
        };
        private static readonly string[] NamesKo =
        {
            "움직이는 발판", "회전 망치", "순간이동 포털", "가짜 바닥", "점프 발판", "미끄러운 바닥",
            "대형 선풍기", "컨베이어 벨트", "대포", "지뢰", "회전 원판", "대형 진자",
            "스프링 펀치", "압축기", "전기 바닥", "가속 발판", "바나나 껍질", "블랙홀", "용암",
            "점멸 발판", "레이저", "회전 톱날", "끈끈이 바닥", "탄성 벽", "이동 벽"
        };
        // 상점의 좁은 본문에는 한 동작을 두 줄 이내로 적는다. 클래식과 상세 설명은 따로 둔다.
        internal static string[] CardHints => UiLanguage.English ? HintsEn : HintsKo;
        private static readonly string[] HintsKo =
        {
            "빈틈을 왕복해요.\n올라타면 건너가요.", "빙글빙글 돌면서\n주변을 쳐내요.", "입구와 출구 한 쌍.\n같은 층은 3m 이상.",
            "밟으면 무너졌다가\n다시 돌아와요.", "화살표를 따라\n높이 뛰어올라요.", "멈추기 어렵고\n방향 전환이 느려요.",
            "공중에서도 바람에\n밀려나요.", "발을 디디면 화살표를\n따라 움직여요.", "일정한 간격으로\n포탄을 쏴요.",
            "밟으면 터져요.", "가장자리에 설수록\n크게 돌아요.", "추가 앞뒤로 흔들려\n길을 막아요.",
            "갑자기 주먹이 나와\n앞으로 밀쳐요.", "내려찍어 잠시\n기절시켜요.", "전기가 흐를 때 밟으면\n잠깐 멈춰요.",
            "화살표 방향으로\n빠르게 질주해요.", "몸이 반대로 돌고\n앞으로 미끄러져요.", "주변 로봇을 가운데로\n끌어당겨요.",
            "닿으면 바로\n추락 처리돼요.", "주기적으로 사라져요.\n흔들릴 때 조심해요.", "빛에 닿으면\n옆으로 튕겨요.",
            "닿으면 톱날의 회전\n방향으로 날아가요.", "발이 달라붙어\n느려져요.", "다가온 방향으로\n되돌아가요.",
            "왕복하는 벽이\n진행 방향으로 밀어요."
        };
        private static readonly string[] HintsEn =
        {
            "Ride back and forth\nacross a gap.", "Sweeps runners\noff the deck.", "Place two ends. Keep\n3 m apart on one level.",
            "Collapses underfoot,\nthen returns.", "Launch up and forward.", "Harder to stop or turn.",
            "Pushes you even in\nmidair.", "Ride in the direction\nof the arrows.", "Fires at regular\nintervals.",
            "Explodes underfoot.", "Spin around the hub.", "Swings across the path.",
            "Throws a sudden jab.", "Slams down and stuns.", "Stuns while powered.",
            "Dash along the arrows.", "Spin and slip forward.", "Pulls runners inward.",
            "Counts as a fall.", "Disappears at intervals.", "The beam knocks you\nsideways.",
            "Flings you with the spin.", "Slows you down.", "Bounces you back.",
            "Pushes you as it slides."
        };

        internal static string[] Descriptions => UiLanguage.English ? DescriptionsEn : DescriptionsKo;
        private static readonly string[] DescriptionsEn =
        {
            "Ride across a gap to open a shortcut.",
            "Sweeps runners off the deck.",
            "Place both ends. On the same floor,\nkeep them at least 3 m apart.",
            "Collapses after a short delay.",
            "Launch upwards and forwards.",
            "Slide past a tight turn.",
            "Push runners with a gust of air.",
            "Carry runners down the belt.",
            "Fires at regular intervals.",
            "Detonates underfoot.",
            "Carry riders around a pivot.",
            "Swings across the path.",
            "Throws a sudden jab.",
            "Slams down and stuns.",
            "Shocks runners in bursts.",
            "Dash in the marked direction.",
            "Trip and skid on contact.",
            "Pulls nearby runners inward.",
            "Touch to respawn or drop out.",
            "Vanishes at regular intervals.",
            "Time your run between pulses.",
            "Knocks runners off course.",
            "Slows runners on contact.",
            "Bounce away from the wall.",
            "Pushes runners as it slides."
        };
        private static readonly string[] DescriptionsKo =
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
        internal static string Timer(int seconds) => UiLanguage.English ? $"{seconds}s" : $"{seconds}초";
        internal static string Progress(int done, int count, int round) =>
            UiLanguage.English ? $"Round {round}    {done} of {count} ready" : $"{round}라운드    {count}명 중 {done}명 완료";
    }
}
