using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace WhoPutThatThere
{
    // 한 번의 편집을 검증이 끝난 코스 한 벌로 취급한다. 포털 양쪽과 바닥 변경도 한 번에 되돌린다.
    public sealed class CourseWorkshop
    {
        private const int HistoryLimit = 40;
        private readonly RoomSession room;
        private readonly List<CourseLayout> history = new List<CourseLayout>();
        private readonly List<CourseLayout> future = new List<CourseLayout>();
        private int savedDepth;

        public bool Dirty => history.Count != savedDepth;
        public bool CanUndo => history.Count != 0;
        public bool CanRedo => future.Count != 0;
        public CourseWorkshop(RoomSession session) => room = session;

        // 클립보드 공유 전에 지금 지형과 장치로 직접 완주했는지 확인한다.
        // 이름을 바꿔 저장해도 통과 기록을 유지하고, 실행 취소로 같은 맵으로 돌아오면 다시 공유할 수 있다.
        private const string CodePrefix = "WPTT4-";
        private byte[] cleared;

        private byte[] Contents()
        {
            var copy = room.Layout.Clone();
            copy.Name = "완주";
            return CourseCodec.Encode(copy);
        }

        public void RecordClear()
        {
            if (room.IsLab && room.State == RoomState.Racing && room.Players[0].FinishPlace > 0)
                cleared = Contents();
        }

        public bool TryExport(out string code)
        {
            code = null;
            if (!room.IsLab || cleared == null || !cleared.SequenceEqual(Contents())) return false;
            code = CodePrefix + Convert.ToBase64String(CourseCodec.Encode(room.Layout));
            return true;
        }

        public static bool TryReadCode(string text, out CourseLayout map)
        {
            map = null;
            if (string.IsNullOrEmpty(text) || text.Length > CodePrefix.Length + (CourseCodec.MaxBytes + 2) / 3 * 4 + 8)
                return false;
            text = text.Trim();
            if (!text.StartsWith(CodePrefix, StringComparison.Ordinal)) return false;
            try
            {
                map = CourseCodec.Decode(Convert.FromBase64String(text.Substring(CodePrefix.Length)));
                return true;
            }
            catch (Exception ex) when (ex is FormatException || ex is InvalidDataException)
            {
                return false;
            }
        }

        public void Remember(CourseLayout before)
        {
            // 되돌린 상태에서 새로 편집하면 이전 분기의 저장 지점도 사라진다.
            if (savedDepth > history.Count) savedDepth = -1;
            future.Clear();
            if (history.Count == HistoryLimit)
            {
                history.RemoveAt(0);
                if (savedDepth >= 0) --savedDepth;
            }
            history.Add(before);
        }

        public bool Change(CourseLayout layout, out string reason, bool loaded = false)
        {
            // 이전 버전에서 저장한 표시용 높이는 불러올 때 실제 지형으로 복구한다.
            if (!loaded && layout?.IsCustom == true && layout.Devices.Count > 0 &&
                (!room.TryPreviewLayout(layout, out var resolved, out reason) ||
                 !layout.KeepsDeviceLayers(resolved, out reason))) return false;
            var previous = room.Layout.Clone();
            if (!room.SetLabLayout(layout, out reason)) return false;
            Remember(previous);
            if (loaded) savedDepth = history.Count;
            return true;
        }

        public bool Undo(out string reason) => Restore(history, future, "되돌릴 변경이 없습니다.", out reason);
        public bool Redo(out string reason) => Restore(future, history, "다시 실행할 변경이 없습니다.", out reason);

        private bool Restore(List<CourseLayout> source, List<CourseLayout> target, string empty, out string reason)
        {
            reason = empty;
            if (source.Count == 0) return false;
            int last = source.Count - 1;
            var current = room.Layout;
            if (!room.SetLabLayout(source[last], out reason)) return false;
            target.Add(current.Clone());
            source.RemoveAt(last);
            return true;
        }

        public bool Save(CourseLibrary library, int slot, string name, bool replace, out string reason)
        {
            var snapshot = room.Layout.Clone();
            snapshot.Name = name?.Trim();
            if (!snapshot.Validate(out reason) || !library.Save(slot, snapshot, replace, out reason)) return false;
            room.Layout.Name = snapshot.Name;
            savedDepth = history.Count;
            return true;
        }
    }
}
