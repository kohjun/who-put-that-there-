using System;

namespace WhoPutThatThere
{
    // 복귀 지점, 일시 알림, 보호 시간은 서로 독립적이다. 방장이 보낸 스냅샷만 읽으며 판정은 바꾸지 않는다.
    internal sealed class RecoveryStatus
    {
        internal enum Notice { None, Saved, Start, Checkpoint }
        internal Notice Message { get; private set; }
        internal bool AtCheckpoint => checkpoint >= 0;
        internal int? Height { get; private set; }
        internal int SecondsLeft { get; private set; }
        internal float Fraction { get; private set; }

        private RoomPlayer player;
        private int race, checkpoint, respawns, clearAt;

        internal static bool HasCheckpoint(CourseLayout course)
        {
            if (course == null) return false;
            foreach (var tile in course.Tiles)
                if (tile.Kind == TileKind.Checkpoint) return true;
            return false;
        }

        internal void Refresh(RoomPlayer runner, int raceId, int tick, int protectionTicks, CourseLayout course = null)
        {
            if (race != raceId || runner != player)
            {
                race = raceId;
                player = runner;
                checkpoint = -1;
                Height = null;
                respawns = 0;
                Message = Notice.None;
            }
            if (respawns != runner.Respawns || checkpoint != runner.CheckpointIndex)
            {
                checkpoint = runner.CheckpointIndex;
                Height = course != null && (uint)checkpoint < course.Tiles.Count &&
                    course.Tiles[checkpoint].Kind == TileKind.Checkpoint ? course.Tiles[checkpoint].Height : null;
                Message = respawns == runner.Respawns && AtCheckpoint ? Notice.Saved :
                    AtCheckpoint ? Notice.Checkpoint : Notice.Start;
                respawns = runner.Respawns;
                clearAt = tick + 2 * RoomSession.TickRate;
            }
            if (tick >= clearAt) Message = Notice.None;

            int left = Math.Clamp(runner.ProtectedUntil - tick, 0, protectionTicks);
            SecondsLeft = (left + RoomSession.TickRate - 1) / RoomSession.TickRate;
            Fraction = protectionTicks > 0 ? (float)left / protectionTicks : 0;
        }
    }
}
