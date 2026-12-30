using UnityEngine;

namespace WhoPutThatThere
{
    // 연결 중과 연결 후에 같은 자리를 사용한다. 해상도별 배율은 MultiplayerHud가 한 번만 적용한다.
    internal static class RoomLayout
    {
        internal const float Width = 1056, Height = 680;
        internal const float TitleHeight = 636;
        internal static readonly Rect TitleStage = new Rect(36, 36, 480, 564);
        internal static Rect TitleMode(int index) => index == 0
            ? new Rect(536, 36, 484, 108)
            : new Rect(536, 60 + index * 100, 484, 84);

        internal const float FieldSplit = 378;
        internal static readonly Rect Robot = new Rect(764, 36, 256, 382);
        internal static readonly Rect Course = new Rect(36, 110, 984, 48);
        internal static readonly Rect Match = new Rect(36, 164, 984, 48);
        internal static readonly Rect Stage = new Rect(36, 222, 480, 340);

        // 8명까지는 이름을 한 열로 넓게 보여 주고 이후 두 열을 쓴다. 퇴장한 자리는 건너뛴다.
        internal static Rect Seat(int index, bool singleColumn = false) =>
            new Rect(530 + index / 8 * 248, 260 + index % 8 * 38, singleColumn ? 490 : 242, 36);

        internal static Rect Lineup(bool paged) => paged
            ? new Rect(40, 270, 472, 208) : new Rect(40, 226, 472, 252);

        internal static Rect StageName(int column, float stand, bool compact = false)
        {
            float width = compact ? stand - 8 : Mathf.Max(148, stand - 8);
            float x = Mathf.Clamp(40 + stand * (column + .5f) - width * .5f, 40, 512 - width);
            return new Rect(x, !compact && stand < 148 ? 483 + column % 2 * 23 : 492, width, 23);
        }

        internal static Rect Official(int index) =>
            new Rect(36 + index % 3 * 330, 77 + index / 3 * 45, 324, 39);

        private const int Special = KineticCourses.Count + ChallengeCourses.Count;
        internal const int CourseCount = Special + OfficialCourses.Count;

        // 메뉴를 그릴 때 지형을 생성하지 않는다. 선택했을 때만 같은 번호로 지형을 만든다.
        internal readonly struct Choice
        {
            private readonly int row;
            private int Index => row < KineticCourses.Count ? row :
                row < Special ? row - KineticCourses.Count : row - Special;
            private CourseTheme Theme => (CourseTheme)(Index + 1);
            internal Choice(int row) { this.row = row; }
            internal TileKind Trap => (TileKind)((int)(row < KineticCourses.Count ? TileKind.Vortex :
                row < Special ? TileKind.Downdraft : TileKind.Taffy) + Index);
            internal string Name => row < KineticCourses.Count ?
                UiLanguage.T(KineticCourses.Name(Index), KineticCourses.EnglishName(Index)) :
                row < Special ? UiLanguage.T(ChallengeCourses.Name(Index), ChallengeCourses.EnglishName(Index)) :
                UiLanguage.T(OfficialCourses.Name(Theme), OfficialCourses.EnglishName(Theme));
            internal CourseLayout Create() => row < KineticCourses.Count ? KineticCourses.Create(Index) :
                row < Special ? ChallengeCourses.Create(Index) : OfficialCourses.Create(Theme);
        }

        // 화면 전환 때 잠깐 보일 뿐인 로딩 표시에는 깜박임이나 무한 반복 동작을 넣지 않는다.
        internal static void Placeholder(Rect area)
        {
            MultiplayerHud.Panel(area.x, area.y, area.width, area.height, MultiplayerHud.Well, 10);
        }
    }
}
