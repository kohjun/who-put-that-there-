using UnityEngine;
using static WhoPutThatThere.MultiplayerHud;

namespace WhoPutThatThere
{
    // 저장 창이나 방장의 맵 선택 창을 열었을 때만 디스크에서 목록을 읽는다.
    internal sealed class CourseShelf
    {
        internal const int PageSize = 6;
        internal int First { get; private set; }
        internal void Turn(int delta) => First = (First + PageSize * delta + CourseLibrary.Slots) % CourseLibrary.Slots;
        private readonly CourseLayout[] maps = new CourseLayout[CourseLibrary.Slots];
        internal readonly string[] Labels = new string[CourseLibrary.Slots];
        internal readonly bool[] Available = new bool[CourseLibrary.Slots];
        internal readonly string[] Numbers = new string[CourseLibrary.Slots];

        internal CourseShelf(CourseLibrary library)
        {
            for (int i = 0; i < CourseLibrary.Slots; ++i)
            {
                string name = UiLanguage.T("빈 슬롯", "Empty slot");
                if (library.Exists(i))
                {
                    Available[i] = library.Read(i, out maps[i], out _);
                    name = Available[i] ? maps[i].Name : UiLanguage.T("읽을 수 없는 맵", "Unreadable map");
                }
                Numbers[i] = (i + 1).ToString("00");
                Labels[i] = name;
            }
        }

        // 번호·지도·이름은 한 버튼 위의 표시다. 작은 지도를 눌러도 같은 슬롯을 선택한다.
        internal Rect DrawPreview(Rect row, int index)
        {
            if (Available[index] && Event.current.type == EventType.Repaint)
                CourseMiniMap.Draw(new Rect(row.x + 42, row.y + 4, 42, row.height - 8), maps[index]);
            return new Rect(row.x + 96, row.y, row.width - 110, row.height);
        }

        internal bool DrawSlot(Rect row, int index, MultiplayerHud hud)
        {
            bool clicked = hud.Button(row.x, row.y, row.width, row.height, string.Empty, Well, Available[index]);
            var name = DrawPreview(row, index);
            hud.Text(row.x, row.y, 42, row.height, Numbers[index], 16, Muted);
            hud.Text(name.x, name.y, name.width, name.height, Labels[index], 18, Available[index] ? Paper : Muted, true);
            return clicked;
        }
    }
}
