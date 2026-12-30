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
        private const string CodePrefix = "WPTT4-", ThemePrefix = "WPTT5-", MotionPrefix = "WPTT6-", TrapPrefix = "WPTT7-", ShapePrefix = "WPTT8-";
        private static string Prefix(CourseLayout map) =>
            map.Tiles.Exists(t => t.IsShaped) ? ShapePrefix :
            map.Tiles.Exists(t => t.IsTrap) ? TrapPrefix :
            map.Tiles.Exists(t => t.IsKinetic) ? MotionPrefix :
            map.Theme == CourseTheme.Sky ? CodePrefix : ThemePrefix;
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
            code = Prefix(room.Layout) + Convert.ToBase64String(CourseCodec.Encode(room.Layout));
            return true;
        }

        public static bool TryReadCode(string text, out CourseLayout map)
        {
            map = null;
            if (string.IsNullOrEmpty(text) || text.Length > CodePrefix.Length + (CourseCodec.MaxBytes + 2) / 3 * 4 + 8)
                return false;
            text = text.Trim();
            if (text.Length <= CodePrefix.Length) return false;
            string prefix = text.Substring(0, CodePrefix.Length);
            if (prefix != CodePrefix && prefix != ThemePrefix && prefix != MotionPrefix && prefix != TrapPrefix && prefix != ShapePrefix) return false;
            try
            {
                var decoded = CourseCodec.Decode(Convert.FromBase64String(text.Substring(CodePrefix.Length)));
                if (prefix != Prefix(decoded)) return false;
                map = decoded;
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

        // 전체 묶음에 대해 지형·지지면·장치 충돌을 한 번에 검사한다. 실패한 위치도 빨간 윤곽선으로 표시한다.
        internal bool PreviewGroup(CourseSelection selection, bool copy, int copies, int dxHalf, int dzHalf,
            int turns, int dy, LayerFilter layers, out CourseLayout preview, out string reason)
        {
            preview = null;
            reason = "편집 모드에서 구간을 선택하세요.";
            if (!room.IsLab || room.State != RoomState.Building) return false;
            var source = room.Layout;
            if (!selection.Compose(source, copy, copies, dxHalf, dzHalf, turns, dy, layers, out preview, out reason) ||
                !room.TryPreviewLayout(preview, out var resolved, out reason) ||
                !preview.KeepsDeviceLayers(resolved, out reason)) return false;
            if (copies > 1 && source.IsCustom)
            {
                // 반복 배치에서는 기존 발판도, 새 장치의 높이 간격도 바뀌면 안 된다.
                for (int i = 0; i < preview.Devices.Count; ++i)
                {
                    var requested = preview.Devices[i];
                    var placed = resolved.Devices[i];
                    if (requested.Position.Y == placed.Position.Y &&
                        (requested.Kind != DeviceKind.TeleportPortal || requested.Exit.Y == placed.Exit.Y)) continue;
                    reason = "반복 간격과 받침 높이가 다릅니다. 바닥과 장치를 함께 선택하세요.";
                    return false;
                }
            }
            preview = resolved;
            return true;
        }

        public bool Change(CourseLayout layout, out string reason, bool loaded = false)
        {
            // 이전 버전에서 저장한 표시용 높이는 불러올 때 실제 지형으로 복구한다.
            var previous = room.Layout;
            if (!room.SetLabLayout(layout, out reason, !loaded)) return false;
            Remember(previous.Clone());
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
