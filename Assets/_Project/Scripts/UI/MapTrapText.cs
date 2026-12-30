namespace WhoPutThatThere
{
    // 맵에 고정된 함정의 명칭과 대응법. 별도 입력을 안내할 때는 패드의 점프 버튼도 지원한다.
    internal static class MapTrapText
    {
        internal static string Name(TileKind kind)
        {
            if (!UiLanguage.English)
            {
                var tile = new CourseTile { Kind = kind };
                return tile.IsTrap ? tile.Label : string.Empty;
            }
            return kind switch
            {
                TileKind.Taffy => "Taffy Pull",
                TileKind.ClockLock => "Time Lock",
                TileKind.Bubble => "Bubble Cage",
                TileKind.Neon => "Neon Shock",
                TileKind.Jet => "Jet Blast",
                TileKind.Magnet => "Magnet Coil",
                TileKind.Downdraft => "Downdraft",
                TileKind.Geyser => "Lava Geyser",
                TileKind.Popcorn => "Popcorn Burst",
                TileKind.Vortex => "Whirlpool",
                TileKind.Switch => "Track Switch",
                TileKind.Wreck => "Wrecking Ball",
                _ => string.Empty
            };
        }

        internal static string Rescue(TileKind kind) => kind switch
        {
            TileKind.Taffy => UiLanguage.T("당겨 떼기", "Pull free"),
            TileKind.ClockLock => UiLanguage.T("시간 해제", "Unfreeze"),
            TileKind.Bubble => UiLanguage.T("터뜨려 구조", "Pop & pull"),
            TileKind.Neon => UiLanguage.T("전류 차단", "Ground charge"),
            TileKind.Jet => UiLanguage.T("순풍 보내기", "Tailwind"),
            TileKind.Magnet => UiLanguage.T("내 쪽으로 견인", "Tow back"),
            TileKind.Downdraft => UiLanguage.T("상승 기류", "Updraft"),
            TileKind.Geyser => UiLanguage.T("분출 제동", "Cool the jet"),
            TileKind.Popcorn => UiLanguage.T("튕김 멈추기", "Stop bouncing"),
            TileKind.Vortex => UiLanguage.T("밖으로 빼내기", "Lift out"),
            TileKind.Switch => UiLanguage.T("선로 되돌리기", "Reverse track"),
            TileKind.Wreck => UiLanguage.T("기절 풀기", "Revive"),
            _ => string.Empty
        };

        internal static string Shove(TileKind kind) => kind switch
        {
            TileKind.Taffy => UiLanguage.T("새총 발사", "Slingshot"),
            TileKind.ClockLock => UiLanguage.T("정지 연장", "Extend freeze"),
            TileKind.Bubble => UiLanguage.T("방울째 밀기", "Shove bubble"),
            TileKind.Neon => UiLanguage.T("옆으로 감전", "Side shock"),
            TileKind.Jet => UiLanguage.T("역풍 강화", "Headwind"),
            TileKind.Magnet => UiLanguage.T("자력 반발", "Repel"),
            TileKind.Downdraft => UiLanguage.T("급강하", "Slam down"),
            TileKind.Geyser => UiLanguage.T("추가 분출", "Blast higher"),
            TileKind.Popcorn => UiLanguage.T("사선으로 튕기기", "Bounce away"),
            TileKind.Vortex => UiLanguage.T("회전 던지기", "Spin throw"),
            TileKind.Switch => UiLanguage.T("선로 가속", "Rail boost"),
            TileKind.Wreck => UiLanguage.T("이중 타격", "Double hit"),
            _ => string.Empty
        };

        // 가까운 다른 층의 표식보다 현재 지지면의 함정을 우선한다.
        internal static TileKind Nearby(CourseLayout layout, in RunnerPose pose, int tick)
        {
            if (layout == null || pose.TrapCooldown > 0) return default;
            float nearest = 25f;
            TileKind kind = default;
            foreach (var tile in layout.Tiles)
            {
                if (!tile.IsTrap || System.Math.Abs(pose.Position.Y - tile.Height) > 2.5f) continue;
                float dx = pose.Position.X - tile.X, dz = pose.Position.Z - tile.Z;
                float distance = dx * dx + dz * dz;
                if (distance >= nearest || !(MapTrapRules.Warning(tile.Kind, tick) ||
                    MapTrapRules.Active(tile.Kind, tick))) continue;
                nearest = distance;
                kind = tile.Kind;
            }
            return kind;
        }

        internal static string Avoid(TileKind kind) => kind switch
        {
            TileKind.Bubble => UiLanguage.T("방울은 뛰어넘고, 갇히면 점프 연타!", "Jump over it. Trapped? Tap jump!"),
            TileKind.Taffy => UiLanguage.T("엿가락을 뛰어넘어 발을 지키세요", "Jump over the sticky patch"),
            TileKind.ClockLock => UiLanguage.T("시계판을 뛰어넘으세요", "Jump over the dial"),
            TileKind.Popcorn => UiLanguage.T("폭죽이 멎은 틈에 지나가세요", "Cross when the popping stops"),
            _ => Hint(kind)
        };

        internal static string Hint(TileKind kind) => kind switch
        {
            TileKind.Taffy => UiLanguage.T("발이 붙었어요! 튕길 때를 대비하세요", "Brace for the slingshot!"),
            TileKind.ClockLock => UiLanguage.T("시간이 멈췄어요! 다음엔 뛰어넘어요", "Frozen! Jump over the dial next time"),
            TileKind.Bubble => UiLanguage.T("점프 연타로 방울을 터뜨리세요!", "Tap jump repeatedly to pop free!"),
            TileKind.Neon => UiLanguage.T("전격이 꺼진 틈에 건너세요", "Cross when the charge fades"),
            TileKind.Jet => UiLanguage.T("바람이 멎을 때 건너세요", "Wait for a break in the wind"),
            TileKind.Magnet => UiLanguage.T("자석의 붉은 원을 피하세요", "Stay outside the magnetic ring"),
            TileKind.Downdraft => UiLanguage.T("점프하지 말고 걸어서 지나가세요", "Walk through without jumping"),
            TileKind.Geyser => UiLanguage.T("분출이 멎은 뒤 건너세요", "Cross between eruptions"),
            TileKind.Popcorn => UiLanguage.T("연속으로 튀어요! 착지점을 보세요", "Watch where the next bounce lands"),
            TileKind.Vortex => UiLanguage.T("회전판 바깥쪽으로 돌아가세요", "Take the outside path"),
            TileKind.Switch => UiLanguage.T("옆으로 밀려요! 선로 끝을 조심하세요", "Mind the edge on the side track"),
            TileKind.Wreck => UiLanguage.T("철거 추가 지나간 뒤 건너세요", "Cross after the ball swings past"),
            _ => string.Empty
        };
    }
}
