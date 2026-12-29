namespace WhoPutThatThere
{
    internal static class WorkshopText
    {
        internal static readonly string[] Tints = { "기본", "민트", "하늘", "노랑", "주황", "빨강", "보라", "흰색" };
        internal const string Lab = "장치 실험실";
        internal const string Editor = "맵 만들기";
        internal const string Neutral = "맵 장치";
        internal const string Testing = "테스트 주행";
        internal const string TestKeys = "F5 / Esc   편집으로 돌아가기       T   다시 출발       Space   점프";
        internal const string Complete = "완주!  F5 → 새 맵 → 맵 코드 복사    ·    T 다시 도전";
        internal const string EraseTip = "지울 조각이나 장치를 클릭하세요. 출발과 결승은 옮길 수 있어요.";
        internal const string GroupHelp = "클릭하거나 드래그해서 선택하세요. Shift로 추가하고 Alt로 바닥만 고를 수 있어요.";
        internal const string DragHelp = "조각과 장치의 중심을 감싸세요.   ·   버튼을 놓으면 확정   /   Esc 취소";
        internal const string DragGroundHelp = "지형과 구조물의 중심을 감싸세요.   ·   버튼을 놓으면 확정   /   Esc 취소";
        internal const string Protected = "출발과 결승은 지형 탭에서 자유롭게 옮길 수 있어요.";
        internal const string Pick = "   ·   클릭·드래그로 선택   /   Shift로 추가";
        internal const string SelectKeys = "드래그 선택    Shift 추가    Alt 바닥만    M 이동    C 복사    N 반복    R 회전    Del 삭제    Esc 취소";
        internal const string PositionHelp = "미리보기가 초록색이면 클릭하여 확정하세요.";
        internal const string TransformKeys = "좌클릭   확정     우클릭 / Esc   취소     R   회전     PageUp / PageDown   높이     WASD   이동     휠   확대";
        internal const string CopyKeys = "마우스 첫 복사 위치    − / + 개수    PgUp / Dn 높이    R 회전    좌클릭 모두 놓기    Esc 취소";
        internal const string DeviceCopyKeys = "첫 복사 위치의 상판을 가리키세요.    − / + 개수    R 회전    좌클릭 모두 놓기    Esc 취소";
        internal static string Transform(bool copy, int dx, int dz, int turn, int dy, int copies) => copies > 1 ?
            $"복사본 {copies}개    ·    간격 X {dx * .5f}m    Z {dz * .5f}m    높이 {dy}m씩    ·    회전 {turn * 90}°" :
            $"{(copy ? "복사" : "이동")}    X {dx * .5f} m    Z {dz * .5f} m    회전 {turn * 90}°    높이 변화 {dy} m";
        internal const string Connected = "연결   ·   ";
        internal const string MoveGate = "원하는 위치에 광장을 배치하세요.";
        internal const string Remove = "   ·   클릭하여 삭제";
        internal const string Place = "좌클릭   놓기     우클릭   취소     R   회전     X   지우개     Ctrl+Z   실행 취소";
        internal const string Camera = "F 비행   WASD 이동   Space/Z 상하   휠 드래그 시점";
        internal const string TerrainHelp = "왼쪽에서 조각을 고르세요. 빈 맵은 ‘새 맵’을 누르세요.";
        internal const string StructureHelp = "경사로와 계단은 화살표 쪽으로 2m 상승합니다. 벽과 난간은 평평한 상판에 놓으세요.";
        internal const string DecorHelp = "체크포인트는 평평한 상판에만 놓으세요. 나머지 장식은 공중에도 놓을 수 있어요.";
        internal const string DeviceHelp = "왼쪽에서 장치를 고르세요. ‘F5 주행’으로 직접 달려 보세요.";
        internal const string Empty = "빈 맵";
        internal const string Template = "구름 조립 라인";
        internal const string Festival = "하늘 축제길";
        internal const string Sky = "Sky Factory";
        internal const string LobbyTip = "선택한 코스와 장치가 모두에게 전송됩니다. 변경 후 다시 준비해 주세요.";
        internal static string DeviceLabel(PlacedDevice device) => device.Kind == DeviceKind.TeleportPortal
            ? $"포털 한 쌍    입구 {device.Position.Y:0.#}m → 출구 {device.Exit.Y:0.#}m"
            : BuildText.Names[(int)device.Kind];

        internal static string Position(CourseTile tile) =>
            tile.IsIncline ? $"{tile.Label}    X {tile.X}    Z {tile.Z}    높이 {tile.Height} → {tile.Height + tile.Rise} m    ·    R로 회전" :
            $"{tile.Label}    X {tile.X}    Z {tile.Z}    높이 {tile.Height} m    ·    좌클릭으로 확정";
        internal static readonly string[] DeviceHints =
        {
            "빈틈을 왕복", "상판 위에서 회전", "입구와 출구 연결", "빈틈에 놓으면 붕괴", "앞으로 솟구치기", "관성으로 미끄러지기",
            "바람으로 밀어내기", "앞으로 강제 이동", "주기적으로 발사", "밟으면 폭발", "탑승자와 함께 회전", "좌우로 왕복 타격",
            "주기적으로 전진 타격", "압착 기절", "감전 기절", "진행 방향 가속", "밟으면 미끄러짐",
            "중심으로 흡입", "접촉하면 복귀", "주기적 소멸", "빔이 켜질 때 타격", "회전 톱날",
            "끈적한 감속", "충돌 방향 반발", "왕복 밀어내기"
        };
        internal static readonly string[] TileHints =
        {
            "10 × 10 m", "6 × 8 m", "2 × 10 m", "4 × 4 m", "출발 광장 옮기기", "결승 광장 옮기기",
            "4 × 8 m  ·  2m 상승", "4 × 6 m  ·  2m 상승", "4 × 12 m  ·  긴 다리", "2 × 2 m  ·  고정",
            "경로 표시", "R로 방향 전환", "회전 날개", "하늘 장식",
            "높이 2.8 m", "높이 1.1 m", "4 × 2 m  ·  복귀점"
        };
        internal static readonly string[] Keys = { "1", "2", "3", "4", "5", "6" };
    }
}
