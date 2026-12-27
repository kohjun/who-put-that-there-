namespace WhoPutThatThere
{
    // 저장 창이나 방장의 맵 선택 창을 열었을 때만 디스크에서 목록을 읽는다.
    internal sealed class CourseShelf
    {
        internal readonly string[] Labels = new string[CourseLibrary.Slots];
        internal readonly bool[] Available = new bool[CourseLibrary.Slots];

        internal CourseShelf(CourseLibrary library)
        {
            for (int i = 0; i < CourseLibrary.Slots; ++i)
            {
                string name = "빈 슬롯";
                if (library.Exists(i))
                {
                    Available[i] = library.Read(i, out var course, out _);
                    name = Available[i] ? course.Name : "읽을 수 없는 맵";
                }
                Labels[i] = $"{i + 1}    {name}";
            }
        }
    }
}
