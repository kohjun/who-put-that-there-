using System;

namespace WhoPutThatThere
{
    internal enum CourseProfile : byte { Standard, Ascent, Descent, Sprint, Transit }

    // 코스 이름을 바꾸거나 복제해도 마스코트의 모습과 실제 효과가 한 쌍을 이룬다.
    internal enum LandmarkPower : byte
    {
        None, Wings, Spring, Pause, Bubble, Comet, Chute, Magnet, Moon, Plunge, Rush, Brake, Depart, Brace
    }

    internal static class LandmarkRule
    {
        internal static CourseProfile ProfileFor(CourseLayout layout)
        {
            // 편집기로 섞어 쓴 기계가 실제로 없는 능력을 켜지 않도록 종류까지 맞춘다.
            // 저장 파일은 두 관문의 존재만 보장하며 배열 순서는 보장하지 않는다.
            CourseTile start = default, end = default;
            foreach (var tile in layout.Tiles)
            {
                if (tile.Kind == TileKind.Start) start = tile;
                if (tile.Kind == TileKind.Finish) end = tile;
                if ((layout.Theme, tile.Kind) is (CourseTheme.Clockwork, TileKind.Rotor)
                    or (CourseTheme.Express, TileKind.Train) or (CourseTheme.Midnight, TileKind.Tower))
                    return CourseProfile.Transit;
            }
            if (!start.IsGate || !end.IsGate) return CourseProfile.Standard;
            int climb = end.Height - start.Height;
            int high = layout.Theme == CourseTheme.Sky ? 12 : 64;
            if (climb >= high && layout.Theme is CourseTheme.Sky or CourseTheme.Clockwork) return CourseProfile.Ascent;
            if (climb <= -high && layout.Theme is CourseTheme.Sky or CourseTheme.Scrap) return CourseProfile.Descent;
            if (layout.Theme == CourseTheme.Candy &&
                Math.Max(Math.Abs(start.X - end.X), Math.Abs(start.Z - end.Z)) >= 192) return CourseProfile.Sprint;
            return CourseProfile.Standard;
        }

        // 이동 지형은 코스 전체에서 변한다. 반경 밖의 탑승자에게도 원인을 표시한다.
        internal static bool ShowNotice(LandmarkPower power, int start, int tick, bool inRange) =>
            CheerClock.Active(start, tick) && (inRange ||
                power is LandmarkPower.Brake or LandmarkPower.Depart or LandmarkPower.Brace);

        internal static LandmarkPower For(CourseLayout layout)
        {
            if (layout == null || !layout.IsCustom) return LandmarkPower.Wings;
            return (layout.Theme, ProfileFor(layout)) switch
            {
                (CourseTheme.Candy, CourseProfile.Sprint) => LandmarkPower.Rush,
                (CourseTheme.Candy, _) => LandmarkPower.Spring,
                (CourseTheme.Clockwork, CourseProfile.Ascent) => LandmarkPower.Moon,
                (CourseTheme.Clockwork, CourseProfile.Transit) => LandmarkPower.Brake,
                (CourseTheme.Clockwork, _) => LandmarkPower.Pause,
                (CourseTheme.Bubble, _) => LandmarkPower.Bubble,
                (CourseTheme.Midnight, CourseProfile.Transit) => LandmarkPower.Brace,
                (CourseTheme.Midnight, _) => LandmarkPower.Comet,
                (CourseTheme.Express, CourseProfile.Transit) => LandmarkPower.Depart,
                (CourseTheme.Express, _) => LandmarkPower.Chute,
                (CourseTheme.Scrap, CourseProfile.Descent) => LandmarkPower.Plunge,
                (CourseTheme.Scrap, _) => LandmarkPower.Magnet,
                _ => LandmarkPower.None
            };
        }
    }

    // 기계에만 적용되는 시계다. 5초의 양 끝에서 원래 위상에 만나며, 과거 틱을
    // 재현할 때도 적산 없이 계산한다. 최대 변화율이 1보다 작아 역행하지 않는다.
    internal readonly struct LandmarkClock
    {
        private readonly LandmarkPower power;
        private readonly int start;
        internal LandmarkClock(LandmarkPower power, int start)
        {
            this.power = power;
            this.start = start;
        }

        internal float Offset(KineticKind kind, int tick)
        {
            if (power == LandmarkPower.None || !CheerClock.Active(start, tick)) return 0;
            float peak = (kind, power) switch
            {
                (KineticKind.Train, LandmarkPower.Depart) => .78f,
                (KineticKind.Rotor, LandmarkPower.Brake) => -.95f,
                (KineticKind.Tower, LandmarkPower.Brace) => -.85f,
                _ => 0
            };
            float u = (tick - start) / (float)CheerClock.Duration;
            return peak * RoomSession.TickRate * 4 * u * (1 - u);
        }
    }
}
