using System.Collections.Generic;

namespace WhoPutThatThere
{
    // 한 번의 편집을 검증이 끝난 코스 한 벌로 취급한다. 포털 양쪽과 바닥 변경도 한 번에 되돌린다.
    public sealed class CourseWorkshop
    {
        private readonly RoomSession room;
        private readonly List<CourseLayout> history = new List<CourseLayout>();
        public bool Dirty { get; private set; }
        public bool CanUndo => history.Count != 0;
        public CourseWorkshop(RoomSession session) => room = session;

        public void Remember(CourseLayout before)
        {
            if (history.Count == 40) history.RemoveAt(0);
            history.Add(before);
            Dirty = true;
        }

        public bool Change(CourseLayout layout, out string reason, bool loaded = false)
        {
            var previous = room.Layout.Clone();
            if (!room.SetLabLayout(layout, out reason)) return false;
            Remember(previous);
            Dirty = !loaded;
            return true;
        }

        public bool Undo(out string reason)
        {
            reason = "되돌릴 변경이 없습니다.";
            if (!CanUndo || !room.SetLabLayout(history[history.Count - 1], out reason)) return false;
            history.RemoveAt(history.Count - 1);
            Dirty = true;
            return true;
        }

        public bool Save(CourseLibrary library, int slot, string name, bool replace, out string reason)
        {
            var snapshot = room.Layout.Clone();
            snapshot.Name = name?.Trim();
            if (!snapshot.Validate(out reason) || !library.Save(slot, snapshot, replace, out reason)) return false;
            room.Layout.Name = snapshot.Name;
            Dirty = false;
            return true;
        }
    }
}
