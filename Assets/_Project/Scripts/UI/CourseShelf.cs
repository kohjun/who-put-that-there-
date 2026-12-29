namespace WhoPutThatThere
{
    // 저장 창이나 방장의 맵 선택 창을 열었을 때만 디스크에서 목록을 읽는다.
    internal sealed class CourseShelf
    {
        internal const int PageSize = 6;
        internal int First { get; private set; }
        internal void Turn(int delta) => First = (First + PageSize * delta + CourseLibrary.Slots) % CourseLibrary.Slots;
        internal readonly CourseLayout[] Maps = new CourseLayout[CourseLibrary.Slots];
        internal readonly string[] Labels = new string[CourseLibrary.Slots];
        internal readonly bool[] Available = new bool[CourseLibrary.Slots];

        internal CourseShelf(CourseLibrary library)
        {
            for (int i = 0; i < CourseLibrary.Slots; ++i)
            {
                string name = UiLanguage.T("빈 슬롯", "Empty slot");
                if (library.Exists(i))
                {
                    Available[i] = library.Read(i, out Maps[i], out _);
                    name = Available[i] ? Maps[i].Name : UiLanguage.T("읽을 수 없는 맵", "Unreadable map");
                }
                Labels[i] = $"{i + 1}    {name}";
            }
        }
    }
}
