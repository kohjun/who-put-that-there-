namespace WhoPutThatThere
{
    internal static class WorkshopText
    {
        private static readonly string[] MovingKo = {
            "움직이는 맵  ·  " + KineticCourses.Name(0), "움직이는 맵  ·  " + KineticCourses.Name(1),
            "움직이는 맵  ·  " + KineticCourses.Name(2)
        };
        private static readonly string[] MovingEn = {
            "Motion  /  " + KineticCourses.EnglishName(0), "Motion  /  " + KineticCourses.EnglishName(1),
            "Motion  /  " + KineticCourses.EnglishName(2)
        };
        internal static string Kinetic(int index) => (UiLanguage.English ? MovingEn : MovingKo)[index];
        private static readonly string[] ChallengesKo = {
            "등반 96m  ·  " + ChallengeCourses.Name(0), "낙하 96m  ·  " + ChallengeCourses.Name(1),
            "5레인  ·  " + ChallengeCourses.Name(2)
        };
        private static readonly string[] ChallengesEn = {
            "Up 96m  /  " + ChallengeCourses.EnglishName(0), "Down 96m  /  " + ChallengeCourses.EnglishName(1),
            "5 lanes  /  " + ChallengeCourses.EnglishName(2)
        };
        internal static string Challenge(int index) => (UiLanguage.English ? ChallengesEn : ChallengesKo)[index];

        internal static string[] Tints => UiLanguage.English ? TintsEn : TintsKo;
        private static readonly string[] TintsEn =
        {
            "Default",
            "Mint",
            "Sky",
            "Gold",
            "Orange",
            "Red",
            "Purple",
            "White"
        };
        private static readonly string[] TintsKo = { "기본", "민트", "하늘", "노랑", "주황", "빨강", "보라", "흰색" };
        internal static string Lab => UiLanguage.T("장치 실험실", "Device lab");
        internal static string Editor => UiLanguage.T("맵 만들기", "Map studio");
        internal static string Neutral => UiLanguage.T("맵 장치", "Map device");
        internal static string Testing => UiLanguage.T("테스트 주행", "Test run");
        internal static string TestKeys => UiLanguage.T("F5 / Esc   편집으로 돌아가기       T   다시 출발       Space   점프", "F5   Edit      T   Reset      Esc   Back");
        internal static string Complete => UiLanguage.T("완주!  F5 → 새 맵 → 맵 코드 복사    ·    T 다시 도전", "Course cleared!");
        internal static string EraseTip => UiLanguage.T("지울 조각이나 장치를 클릭하세요. 출발과 결승은 옮길 수 있어요.", "Click a device to remove it.");
        internal static string GroupHelp => UiLanguage.T("클릭하거나 드래그해서 선택하세요. Shift로 추가하고 Alt로 바닥만 고를 수 있어요.", "Drag to select. Hold Alt for floors only.");
        internal static string DragHelp => UiLanguage.T("조각과 장치의 중심을 감싸세요.   ·   버튼을 놓으면 확정   /   Esc 취소", "Release to select objects. Esc cancels.");
        internal static string DragGroundHelp => UiLanguage.T("지형과 구조물의 중심을 감싸세요.   ·   버튼을 놓으면 확정   /   Esc 취소", "Release to select terrain. Esc cancels.");
        internal static string Protected => UiLanguage.T("출발과 결승은 지형 탭에서 자유롭게 옮길 수 있어요.", "Move both plazas under Terrain.");
        internal static string Pick => UiLanguage.T("   ·   클릭·드래그로 선택   /   Shift로 추가", "  ·  Click or drag to select, Shift to add");
        internal static string SelectKeys => UiLanguage.T("드래그 선택    Shift 추가    Alt 바닥만    M 이동    C 복사    N 반복    R 회전    Del 삭제    Esc 취소", "Drag   Select    Shift   Add    Alt   Floors    M   Move    C   Copy    N   Repeat    R   Rotate    Del   Delete    Esc   Cancel");
        internal static string PositionHelp => UiLanguage.T("미리보기가 초록색이면 클릭하여 확정하세요.", "Click when the preview turns green.");
        internal static string TransformKeys => UiLanguage.T("좌클릭   확정     우클릭 / Esc   취소     R   회전     PageUp / PageDown   높이     WASD   이동     휠   확대", "Click to confirm   Esc to cancel   R to rotate   PgUp / PgDn for height   WASD to move");
        internal static string CopyKeys => UiLanguage.T("마우스 첫 복사 위치    − / + 개수    PgUp / Dn 높이    R 회전    좌클릭 모두 놓기    Esc 취소", "Move first copy    − / + count    PgUp / PgDn height    R rotate    Click to confirm    Esc cancel");
        internal static string DeviceCopyKeys => UiLanguage.T("첫 복사 위치의 상판을 가리키세요.    − / + 개수    R 회전    좌클릭 모두 놓기    Esc 취소", "Choose the first deck    − / + count    R rotate    Click to confirm    Esc cancel");
        internal static string Transform(bool copy, int dx, int dz, int turn, int dy, int copies) => UiLanguage.English ?
            (copies > 1 ? $"{copies} copies   ·   X {dx * .5f}m   Z {dz * .5f}m   Height {dy}m each   ·   Turn {turn * 90}°" :
            $"{(copy ? "Copy" : "Move")}   X {dx * .5f} m   Z {dz * .5f} m   Turn {turn * 90}°   Height {dy} m") :
            copies > 1 ?
            $"복사본 {copies}개    ·    간격 X {dx * .5f}m    Z {dz * .5f}m    높이 {dy}m씩    ·    회전 {turn * 90}°" :
            $"{(copy ? "복사" : "이동")}    X {dx * .5f} m    Z {dz * .5f} m    회전 {turn * 90}°    높이 변화 {dy} m";
        internal static string Connected => UiLanguage.T("연결   ·   ", "Connected   ·   ");
        internal static string MoveGate => UiLanguage.T("원하는 위치에 광장을 배치하세요.", "Choose a new plaza location.");
        internal static string Remove => UiLanguage.T("   ·   클릭하여 삭제", "   ·   Click to delete");
        internal static string Place => UiLanguage.T("좌클릭   놓기     우클릭   취소     R   회전     X   지우개     Ctrl+Z   실행 취소", "   ·   Click to place");
        internal static string Camera => UiLanguage.T("F 비행   WASD 이동   Space/Z 상하   휠 드래그 시점", "WASD   Move      Wheel   Zoom      F   Flight");
        internal static string KineticHelp => UiLanguage.T(
            "숫자 1~3으로 선택하세요. 움직이는 범위 전체를 비우고 장치와 복귀점은 고정 지형에 놓으세요.",
            "Pick 1–3. Leave the full path clear. Use fixed ground for devices and checkpoints.");
        internal static string MotionKeys => UiLanguage.T(
            "1~3  조각 선택     좌클릭  배치     R  방향 또는 타이밍     우클릭  취소     F5  주행",
            "1–3   Pick     Click   Place     R   Direction or timing     Right click   Cancel     F5   Test");
        internal static string InvalidCode => UiLanguage.T(
            "WPTT4-, WPTT5-, WPTT6- 또는 WPTT7-로 시작하는 전체 맵 코드를 복사하세요.",
            "Copy the entire WPTT4-, WPTT5-, WPTT6- or WPTT7- map code.");
        internal static string PlacementError(string reason) => !UiLanguage.English ? reason : reason switch
        {
            "움직이는 지형은 최대 12개까지 놓을 수 있습니다." => $"Up to {CourseLayout.MaxKineticTiles} moving tiles per map.",
            "움직이는 지형의 작동 범위가 겹칩니다." => "Leave the whole moving area clear of other pieces.",
            "조각의 크기, 높이 또는 맵 경계를 확인하세요." => "Check tile size, height and course limits.",
            "벽, 난간, 체크포인트는 한 상판에 높이와 길이를 맞춰 놓으세요." => "Place this piece on one fixed flat surface.",
            "코스 함정은 한 개의 평평한 고정 상판 위에 놓으세요." => "Place the trap on one flat, fixed deck.",
            "코스 함정과 장치의 작동 범위가 겹칩니다." => "The device overlaps a course trap.",
            _ => reason
        };
        internal static string TrapHelp => UiLanguage.T(
            "평평한 상판에 놓으세요. 주황은 예고, 빨강은 발동, 민트색은 휴식입니다.",
            "Place on a flat deck. Orange warns, red triggers and mint is safe.");
        internal static string TerrainHelp => UiLanguage.T("왼쪽에서 조각을 고르세요. 빈 맵은 ‘새 맵’을 누르세요.", "Choose a piece on the left, or start a new map.");
        internal static string StructureHelp => UiLanguage.T("경사로와 계단은 화살표 쪽으로 2m 상승합니다. 벽과 난간은 평평한 상판에 놓으세요.", "Ramps and stairs rise 2 m. Put walls on flat decks.");
        internal static string DecorHelp => UiLanguage.T("체크포인트는 평평한 상판에만 놓으세요. 나머지 장식은 공중에도 놓을 수 있어요.", "Checkpoints need a flat deck. Decorations may float.");
        internal static string DeviceHelp => UiLanguage.T("왼쪽에서 장치를 고르세요. ‘F5 주행’으로 직접 달려 보세요.", "Choose a device on the left. Press F5 to try it.");
        internal static string Empty => UiLanguage.T("빈 맵", "Empty map");
        internal static string Template => UiLanguage.T("구름 조립 라인", "Cloud line");
        internal static string Festival => UiLanguage.T("하늘 축제길", "Sky festival");
        internal const string Sky = "Sky Factory";
        internal static string LobbyTip => UiLanguage.T("선택한 코스와 장치가 모두에게 전송됩니다. 변경 후 다시 준비해 주세요.", "Your selection is shared with everyone. Ready up again after changes.");
        internal static string DeviceLabel(PlacedDevice device) => device.Kind == DeviceKind.TeleportPortal
            ? UiLanguage.English ? $"Portal pair    Entry {device.Position.Y:0.#}m → Exit {device.Exit.Y:0.#}m"
            : $"포털 한 쌍    입구 {device.Position.Y:0.#}m → 출구 {device.Exit.Y:0.#}m"
            : BuildText.Names[(int)device.Kind];

        private static readonly string[] EnglishTiles =
        {
            "Plaza", "Deck", "Bridge", "Step", "Start", "Finish", "Ramp", "Stairs", "Truss", "Piston",
            "Flag", "Sign", "Pinwheel", "Balloon", "Wall", "Railing", "Checkpoint", "Rotor bridge", "Shuttle train", "Falling tower"
        };

        internal static string TileLabel(CourseTile tile) => tile.IsTrap ? MapTrapText.Name(tile.Kind) : UiLanguage.English ? EnglishTiles[(int)tile.Kind] : tile.Label;

        internal static string MotionAction(TileKind kind) => kind switch
        {
            TileKind.Tower => UiLanguage.T("R   붕괴 시점 변경", "R   Shift collapse timing"),
            TileKind.Train => UiLanguage.T("R   선로 방향 변경", "R   Turn the track"),
            _ => UiLanguage.T("R   다리 방향 변경", "R   Turn the bridge")
        };

        internal static string Position(CourseTile tile) => tile.IsKinetic ?
            $"{TileLabel(tile)}    X {tile.X}    Z {tile.Z}    {UiLanguage.T("높이", "Height")} {tile.Height} m    ·    {MotionAction(tile.Kind)}" :
            UiLanguage.English ?
            (tile.IsIncline ? $"{TileLabel(tile)}    X {tile.X}    Z {tile.Z}    Height {tile.Height} → {tile.Height + tile.Rise} m    ·    R to rotate" :
            $"{TileLabel(tile)}    X {tile.X}    Z {tile.Z}    Height {tile.Height} m    ·    Click to confirm") :
            tile.IsIncline ? $"{tile.Label}    X {tile.X}    Z {tile.Z}    높이 {tile.Height} → {tile.Height + tile.Rise} m    ·    R로 회전" :
            $"{tile.Label}    X {tile.X}    Z {tile.Z}    높이 {tile.Height} m    ·    좌클릭으로 확정";
        internal static string[] DeviceHints => UiLanguage.English ? DeviceHintsEn : DeviceHintsKo;
        private static readonly string[] DeviceHintsEn =
        {
            "Shuttle",
            "Spin",
            "Link portals",
            "Collapse",
            "Launch",
            "Slide",
            "Gust",
            "Move riders",
            "Fire",
            "Detonate",
            "Spin riders",
            "Swing",
            "Punch",
            "Crush",
            "Shock",
            "Boost",
            "Trip",
            "Pull",
            "Respawn",
            "Vanish",
            "Pulse",
            "Spin",
            "Slow",
            "Bounce",
            "Push"
        };
        private static readonly string[] DeviceHintsKo =
        {
            "빈틈을 왕복", "상판 위에서 회전", "입구와 출구 연결", "빈틈에 놓으면 붕괴", "앞으로 솟구치기", "관성으로 미끄러지기",
            "바람으로 밀어내기", "앞으로 강제 이동", "주기적으로 발사", "밟으면 폭발", "탑승자와 함께 회전", "좌우로 왕복 타격",
            "주기적으로 전진 타격", "압착 기절", "감전 기절", "진행 방향 가속", "밟으면 미끄러짐",
            "중심으로 흡입", "접촉하면 복귀", "주기적 소멸", "빔이 켜질 때 타격", "회전 톱날",
            "끈적한 감속", "충돌 방향 반발", "왕복 밀어내기"
        };
        internal static string[] TileHints => UiLanguage.English ? TileHintsEn : TileHintsKo;
        private static readonly string[] TileHintsEn =
        {
            "10 × 10 m",
            "6 × 8 m",
            "2 × 10 m",
            "4 × 4 m",
            "Move start",
            "Move finish",
            "Ramp +2 m",
            "Stairs +2 m",
            "Long bridge",
            "Fixed",
            "Route mark",
            "R to turn",
            "Windmill",
            "Decoration",
            "2.8 m",
            "1.1 m",
            "Checkpoint",
            "32 × 32 m  /  spin",
            "8 × 46 m  /  shuttle",
            "10 × 10 m  /  drop",
            "Stick and pull", "Freeze in place", "Tap jump to pop", "Zigzag", "Headwind", "Pull to center",
            "Airborne only", "Erupt upward", "Triple bounce", "Orbit", "Side transfer", "Heavy impact"
        };
        private static readonly string[] TileHintsKo =
        {
            "10 × 10 m", "6 × 8 m", "2 × 10 m", "4 × 4 m", "출발 광장 옮기기", "결승 광장 옮기기",
            "4 × 8 m  ·  2m 상승", "4 × 6 m  ·  2m 상승", "4 × 12 m  ·  긴 다리", "2 × 2 m  ·  고정",
            "경로 표시", "R로 방향 전환", "회전 날개", "하늘 장식",
            "높이 2.8 m", "높이 1.1 m", "4 × 2 m  ·  복귀점",
            "32 × 32 m  ·  회전", "8 × 46 m  ·  왕복", "10 × 10 m  ·  붕괴",
            "붙었다가 튕기기", "잠시 정지", "점프 연타로 탈출", "좌우 흔들기", "강한 맞바람", "중앙으로 흡입",
            "공중에서 급강하", "위로 분출", "세 번 튀기기", "회전시키기", "옆길로 밀기", "강하게 날리기"
        };
        internal static readonly string[] Keys = { "1", "2", "3", "4", "5", "6" };
    }
}
