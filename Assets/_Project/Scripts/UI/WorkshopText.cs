namespace WhoPutThatThere
{
    internal static class WorkshopText
    {
        internal static string Kinetic(int index) =>
            UiLanguage.English ? KineticCourses.EnglishName(index) : KineticCourses.Name(index);

        private static readonly string[] ChallengesKo = {
            "등반 96m    " + ChallengeCourses.Name(0), "낙하 96m    " + ChallengeCourses.Name(1),
            "5레인    " + ChallengeCourses.Name(2)
        };
        private static readonly string[] ChallengesEn = {
            "Up 96m    " + ChallengeCourses.EnglishName(0), "Down 96m    " + ChallengeCourses.EnglishName(1),
            "5 lanes    " + ChallengeCourses.EnglishName(2)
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
        internal static string MapSummary(CourseLayout map, bool dirty)
        {
            string tiles = map.IsCustom ? map.Tiles.Count.ToString() : UiLanguage.T("기본", "stock");
            return UiLanguage.English ?
                $"Tiles {tiles}    Devices {map.Devices.Count}" + (dirty ? "    Unsaved edits" : "") :
                $"조각 {tiles}    장치 {map.Devices.Count}" + (dirty ? "    저장 안 됨" : "");
        }

        internal static string GroupCount(int tiles, int devices) =>
            UiLanguage.English ? $"Tiles {tiles}    Devices {devices}" : $"조각 {tiles}    장치 {devices}";

        internal static string Neutral => UiLanguage.T("맵 장치", "Map device");
        internal static string Testing => UiLanguage.T("테스트 주행", "Test run");
        internal static string TestKeys => UiLanguage.T("F5 또는 Esc   편집하기       T   다시 출발       Space   점프", "F5 or Esc   Edit       T   Restart       Space   Jump");
        internal static string Complete => UiLanguage.T("완주!  F5로 돌아가 새 맵에서 맵 코드 복사", "Finished!  Press F5, then choose Copy map code under New.");
        internal static string EraseTip => UiLanguage.T("지울 조각이나 장치를 클릭하세요. 출발과 결승은 옮길 수 있어요.", "Click a device to remove it.");
        internal static string GroupHelp => UiLanguage.T("편집할 조각이나 장치를 선택하세요.", "Select pieces or devices to edit.");
        internal static string DragHelp => UiLanguage.T("조각과 장치의 중심을 감싸세요.    버튼을 놓으면 확정    Esc 취소", "Release to select objects. Esc cancels.");
        internal static string DragGroundHelp => UiLanguage.T("지형과 구조물의 중심을 감싸세요.    버튼을 놓으면 확정    Esc 취소", "Release to select terrain. Esc cancels.");
        internal static string Protected => UiLanguage.T("출발과 결승은 지형 탭에서 자유롭게 옮길 수 있어요.", "Move both plazas under Terrain.");
        internal static string Pick => UiLanguage.T("    클릭 또는 드래그로 선택", "    Click or drag to select");
        internal static string SelectKeys => UiLanguage.T("드래그 선택    Shift 추가    Alt 바닥만    M 이동    C 복사    N 반복    R 회전    Del 삭제    Esc 취소", "Drag   Select    Shift   Add    Alt   Floors    M   Move    C   Copy    N   Repeat    R   Rotate    Del   Delete    Esc   Cancel");
        internal static string PositionHelp => UiLanguage.T("미리보기가 초록색이면 클릭하여 확정하세요.", "Click when the preview turns green.");
        internal static string TransformKeys => UiLanguage.T("좌클릭   확정     우클릭 또는 Esc   취소     R   회전     PgUp PgDn   높이     WASD   이동     휠   확대", "Click to confirm   Esc to cancel   R to rotate   PgUp PgDn for height   WASD to move");
        internal static string CopyKeys => UiLanguage.T("마우스 첫 복사 위치    − + 개수    PgUp PgDn 높이    R 회전    좌클릭 모두 놓기    Esc 취소", "Move first copy    − + count    PgUp PgDn height    R rotate    Click to confirm    Esc cancel");
        internal static string DeviceCopyKeys => UiLanguage.T("첫 복사 위치의 상판을 가리키세요.    − + 개수    R 회전    좌클릭 모두 놓기    Esc 취소", "Choose the first deck    − + count    R rotate    Click to confirm    Esc cancel");
        internal static string Transform(bool copy, int dx, int dz, int turn, int dy, int copies) => UiLanguage.English ?
            (copies > 1 ? $"{copies} copies    X {dx * .5f}m   Z {dz * .5f}m   Height {dy}m each    Turn {turn * 90}°" :
            $"{(copy ? "Copy" : "Move")}   X {dx * .5f} m   Z {dz * .5f} m   Turn {turn * 90}°   Height {dy} m") :
            copies > 1 ?
            $"복사본 {copies}개    간격 X {dx * .5f}m    Z {dz * .5f}m    높이 {dy}m씩    회전 {turn * 90}°" :
            $"{(copy ? "복사" : "이동")}    X {dx * .5f} m    Z {dz * .5f} m    회전 {turn * 90}°    높이 변화 {dy} m";
        internal static string Connected => UiLanguage.T("연결    ", "Connected    ");
        internal static string MoveGate => UiLanguage.T("원하는 위치에 광장을 배치하세요.", "Choose a new plaza location.");
        internal static string Remove => UiLanguage.T("    클릭하여 삭제", "    Click to delete");
        internal static string Place => UiLanguage.T("좌클릭   놓기     우클릭   취소     R   회전     X   지우개     Ctrl+Z   실행 취소", "    Click to place");
        internal static string Camera => UiLanguage.T("F 비행   WASD 이동   Space 상승   Z 하강   휠 드래그 시점", "WASD   Move      Wheel   Zoom      F   Flight");
        internal static string KineticHelp => UiLanguage.T(
            "움직이는 범위를 비우고 장치와 복귀점은 고정 지형에 놓으세요.",
            "Leave the full path clear. Use fixed ground for devices and checkpoints.");
        internal static string MotionKeys => UiLanguage.T(
            "1~3  조각 선택     좌클릭  배치     R  방향 또는 타이밍     우클릭  취소     F5  주행",
            "1–3   Pick     Click   Place     R   Direction or timing     Right click   Cancel     F5   Test");
        internal static string InvalidCode => UiLanguage.T(
            "WPTT4-, WPTT5-, WPTT6-, WPTT7-, WPTT8- 또는 WPTT9-로 시작하는 전체 맵 코드를 복사하세요.",
            "Copy the entire WPTT4-, WPTT5-, WPTT6-, WPTT7-, WPTT8- or WPTT9- map code.");
        internal static string PlacementError(string reason) => !UiLanguage.English ? reason : reason switch
        {
            "움직이는 지형은 최대 12개까지 놓을 수 있습니다." => $"Up to {CourseLayout.MaxKineticTiles} moving tiles per map.",
            "움직이는 지형의 작동 범위가 겹칩니다." => "Leave the whole moving area clear of other pieces.",
            "조각의 크기, 높이 또는 맵 경계를 확인하세요." => "Check tile size, height and course limits.",
            "벽, 난간, 체크포인트는 한 상판에 높이와 길이를 맞춰 놓으세요." => "Place this piece on one fixed flat surface.",
            "코스 함정은 한 개의 평평한 고정 상판 위에 놓으세요." => "Place the trap on one flat, fixed deck.",
            "코스 함정과 장치의 작동 범위가 겹칩니다." => "The device overlaps a course trap.",
            "다른 층으로 넘어가는 장치가 있습니다. 바닥과 장치를 함께 선택하세요." => "Select the deck and device together to keep them on the same floor.",
            string detail when detail.StartsWith("기존 장치 ") => "A device no longer fits. Move it before changing the deck.",
            _ => reason
        };
        internal static string TrapHelp => UiLanguage.T(
            "평평한 상판에 놓으세요. 주황은 예고, 빨강은 발동, 민트색은 휴식입니다.",
            "Place on a flat deck. Orange warns, red triggers and mint is safe.");
        internal static string TerrainHelp => UiLanguage.T("Tab 키로 원형 섬, 곡선 도로, 나선 경사로 보기", "Press Tab for round islands, curved roads and spiral ramps.");
        internal static string ShapeHelp => UiLanguage.T("곡면 조각을 고르세요. 평평한 상판에만 장치를 놓을 수 있습니다.",
            "Choose a shape. Devices need a flat deck.");
        internal static string ShapeDetail(CourseTile tile) => tile.Rise > 0
            ? $"{tile.Breadth} × {tile.Length} m    +{tile.Rise} m" : $"{tile.Breadth} × {tile.Length} m";
        internal static string ShapeRule(CourseTile tile) => tile.Rise > 0
            ? UiLanguage.T("장치 설치 불가", "No devices on ramps")
            : UiLanguage.T("장치는 상판 안에", "Keep devices on deck");
        private static string BendName(TileKind kind) => kind switch
        {
            TileKind.RoundIsland => UiLanguage.T("둥글기", "Roundness"),
            TileKind.Curve => UiLanguage.T("곡률", "Bend"),
            _ => UiLanguage.T("반지름", "Radius")
        };
        internal static string BendLabel(CourseTile tile) => $"{BendName(tile.Kind)}  {tile.Bend}" +
            (tile.Kind == TileKind.Spiral ? " m" : "");
        internal static string IslandForm(CourseTile tile) => tile.Bend > 0 ? UiLanguage.T("둥근 사각형", "Rounded rectangle") :
            tile.Bend < 0 ? UiLanguage.T("마름모형", "Diamond") :
            tile.Breadth == tile.Length ? UiLanguage.T("원형", "Circle") : UiLanguage.T("타원형", "Ellipse");
        internal static string ShapeKeys(CourseTile tile) =>
            UiLanguage.T("방향키 크기    K/L ", "Arrow keys resize    K/L ") + BendName(tile.Kind) +
            (tile.Kind == TileKind.RoundIsland ? "" : UiLanguage.T("    U/I 상승", "    U/I rise")) +
            UiLanguage.T("    PgUp/PgDn 높이    R 회전    Backspace 초기화    ", "    PgUp/PgDn height    R rotate    Backspace reset    ") +
            ShapeRule(tile);
        internal static string StructureHelp => UiLanguage.T("경사로와 계단은 화살표 쪽으로 2m 상승합니다. 벽과 난간은 평평한 상판에 놓으세요.", "Ramps and stairs rise 2 m. Put walls on flat decks.");
        internal static string DecorHelp => UiLanguage.T("체크포인트는 평평한 상판에만 놓으세요. 나머지 장식은 공중에도 놓을 수 있어요.", "Checkpoints need a flat deck. Decorations may float.");
        internal static string DeviceHelp => UiLanguage.T("설치할 장치를 선택하세요.", "Choose a device to place.");
        internal static string Empty => UiLanguage.T("빈 맵", "Empty map");
        internal static string Template => UiLanguage.T("구름 조립 라인", "Cloud line");
        internal static string Festival => UiLanguage.T("하늘 축제길", "Sky festival");
        internal const string Sky = "Sky Factory";
        internal static string DeviceLabel(PlacedDevice device) => device.Kind == DeviceKind.TeleportPortal
            ? UiLanguage.English ? $"Portal pair    Entry {device.Position.Y:0.#}m    Exit {device.Exit.Y:0.#}m"
            : $"포털 한 쌍    입구 {device.Position.Y:0.#}m    출구 {device.Exit.Y:0.#}m"
            : BuildText.Names[(int)device.Kind];

        private static readonly string[] EnglishTiles =
        {
            "Plaza", "Deck", "Bridge", "Step", "Start", "Finish", "Ramp", "Stairs", "Truss", "Piston",
            "Flag", "Sign", "Pinwheel", "Balloon", "Wall", "Railing", "Checkpoint", "Rotor bridge", "Shuttle train", "Falling tower"
        };

        internal static string TileLabel(CourseTile tile)
        {
            if (tile.IsTrap) return MapTrapText.Name(tile.Kind);
            if (!UiLanguage.English) return tile.Label;
            return tile.Kind switch
            {
                TileKind.RoundIsland => "Round island",
                TileKind.Curve => "Curved road",
                TileKind.Spiral => "Spiral ramp",
                _ => EnglishTiles[(int)tile.Kind]
            };
        }

        internal static string MotionAction(TileKind kind) => kind switch
        {
            TileKind.Tower => UiLanguage.T("R   붕괴 시점 변경", "R   Shift collapse timing"),
            TileKind.Train => UiLanguage.T("R   선로 방향 변경", "R   Turn the track"),
            _ => UiLanguage.T("R   다리 방향 변경", "R   Turn the bridge")
        };

        internal static string Position(CourseTile tile) => tile.IsKinetic ?
            $"{TileLabel(tile)}    X {tile.X}    Z {tile.Z}    {UiLanguage.T("높이", "Height")} {tile.Height} m    {MotionAction(tile.Kind)}" :
            UiLanguage.English ?
            (tile.IsIncline ? $"{TileLabel(tile)}    X {tile.X}    Z {tile.Z}    Height {tile.Height} to {tile.Height + tile.Rise} m    R to rotate" :
            $"{TileLabel(tile)}    X {tile.X}    Z {tile.Z}    Height {tile.Height} m    Click to confirm") :
            tile.IsIncline ? $"{tile.Label}    X {tile.X}    Z {tile.Z}    높이 {tile.Height}~{tile.Height + tile.Rise} m    R로 회전" :
            $"{tile.Label}    X {tile.X}    Z {tile.Z}    높이 {tile.Height} m    좌클릭으로 확정";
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
            "32 × 32 m    spin",
            "8 × 46 m    shuttle",
            "10 × 10 m    drop",
            "Stick and pull", "Freeze in place", "Tap jump to pop", "Zigzag", "Headwind", "Pull to center",
            "Airborne only", "Erupt upward", "Triple bounce", "Orbit", "Side transfer", "Heavy impact",
            "8 × 8 m", "12 × 16 m", "16 × 16 m    +6 m"
        };
        private static readonly string[] TileHintsKo =
        {
            "10 × 10 m", "6 × 8 m", "2 × 10 m", "4 × 4 m", "출발 광장 옮기기", "결승 광장 옮기기",
            "4 × 8 m    2m 상승", "4 × 6 m    2m 상승", "4 × 12 m    긴 다리", "2 × 2 m    고정",
            "경로 표시", "R로 방향 전환", "회전 날개", "하늘 장식",
            "높이 2.8 m", "높이 1.1 m", "4 × 2 m    복귀점",
            "32 × 32 m    회전", "8 × 46 m    왕복", "10 × 10 m    붕괴",
            "붙었다가 튕기기", "잠시 정지", "점프 연타로 탈출", "좌우 흔들기", "강한 맞바람", "중앙으로 흡입",
            "공중에서 급강하", "위로 분출", "세 번 튀기기", "회전시키기", "옆길로 밀기", "강하게 날리기",
            "8 × 8 m", "12 × 16 m", "16 × 16 m    +6 m"
        };
        internal static readonly string[] Keys = { "1", "2", "3", "4", "5", "6" };
    }
}
