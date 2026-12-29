namespace WhoPutThatThere
{
    internal static class WorkshopText
    {
        internal const string Lab = "장치 실험실";
        internal const string Editor = "맵 만들기";
        internal const string Neutral = "맵 장치";
        internal const string Testing = "테스트 주행";
        internal const string TestKeys = "F5 / Esc   편집으로 돌아가기       T   다시 출발       Space   점프";
        internal const string Complete = "완주!   F5로 편집하거나 T로 다시 도전하세요.";
        internal const string EraseTip = "장치 또는 바닥을 클릭하세요. 출발과 결승은 옮길 수 있어요.";
        internal const string GroupHelp = "지형과 장치를 선택하세요. Shift를 누르면 여러 개를 함께 편집할 수 있어요.";
        internal const string Protected = "출발과 결승은 지형 탭에서 좌우로 옮길 수 있어요.";
        internal const string Pick = "   ·   클릭하여 선택   /   Shift로 추가하거나 해제";
        internal const string SelectKeys = "클릭   선택     Shift   추가·해제     Alt   바닥 우선     M   이동     C   복사     R   회전     Del   삭제     Esc   도구 닫기";
        internal const string PositionHelp = "미리보기가 초록색이면 클릭하여 확정하세요.";
        internal const string TransformKeys = "좌클릭   확정     우클릭 / Esc   취소     R   회전     PageUp / PageDown   높이     WASD   이동     휠   확대";
        internal static string Transform(bool copy, int dx, int dz, int turn, int dy) =>
            $"{(copy ? "복사" : "이동")}    X {dx * .5f} m    Z {dz * .5f} m    회전 {turn * 90}°    높이 변화 {dy} m";
        internal const string MoveGate = "광장 위에서 원하는 가로 위치를 클릭하세요.";
        internal const string Remove = "   ·   클릭하여 삭제";
        internal const string Place = "좌클릭   놓기     우클릭   취소     R   회전     X   지우개     Ctrl+Z   실행 취소";
        internal const string Camera = "WASD   이동      Q / E   시점 회전      휠   확대";
        internal const string TerrainHelp = "왼쪽에서 조각을 고르세요. 빈 맵은 ‘새 맵’을 누르세요.";
        internal const string DeviceHelp = "왼쪽에서 장치를 고르세요. ‘F5 주행’으로 직접 달려 보세요.";
        internal const string Empty = "빈 맵";
        internal const string Template = "구름 조립 라인";
        internal const string Sky = "Sky Factory";
        internal const string LobbyTip = "선택한 코스와 장치가 모두에게 전송됩니다. 변경 후 다시 준비해 주세요.";
        internal static string Position(CourseTile tile) =>
            $"{tile.Label}    X {tile.X}    Z {tile.Z}    높이 {tile.Height} m    ·    좌클릭으로 확정";
        internal static readonly string[] DeviceHints =
        {
            "빈틈을 왕복", "상판 위에서 회전", "입구와 출구 연결", "빈틈에 놓으면 붕괴", "앞으로 솟구치기", "관성으로 미끄러지기"
        };
        internal static readonly string[] TileHints =
        {
            "10 × 10 m", "6 × 8 m", "2 × 10 m", "4 × 4 m", "출발 광장 옮기기", "결승 광장 옮기기"
        };
        internal static readonly string[] Keys = { "1", "2", "3", "4", "5", "6" };
    }
}
