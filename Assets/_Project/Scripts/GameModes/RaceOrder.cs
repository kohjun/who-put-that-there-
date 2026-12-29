namespace WhoPutThatThere
{
    public static class RaceOrder
    {
        // Sky Factory는 +Z 방향으로 진행한다. 진행 표시만 계산하며 완주 순위는 호스트 판정을 쓴다.
        public static int Position(RoomSession room, int slot) =>
            Position(room.Players, slot, room.FinishCount, room.Layout);

        public static int Position(RoomPlayer[] players, int slot) => Position(players, slot, 0);

        private static int Position(RoomPlayer[] players, int slot, int finished, CourseLayout map = null)
        {
            if ((uint)slot >= players.Length) return 0;
            var self = players[slot];
            if (self == null || self.Eliminated) return 0;
            if (self.FinishPlace > 0) return self.FinishPlace;

            var axis = System.Numerics.Vector3.UnitZ;
            if (map?.IsCustom == true)
            {
                var start = default(CourseTile);
                var end = default(CourseTile);
                foreach (var tile in map.Tiles)
                {
                    if (tile.Kind == TileKind.Start) start = tile;
                    else if (tile.Kind == TileKind.Finish) end = tile;
                }
                // 수직·역방향 코스에서도 출발-결승 축에 투영한다. 실제 순위는 결승 통과로 확정한다.
                axis = new System.Numerics.Vector3(end.X - start.X, end.Height - start.Height, end.Z - start.Z);
            }
            int ahead = 0;
            for (int i = 0; i < players.Length; ++i)
            {
                var other = players[i];
                if (other == null || other.Eliminated || slot == i) continue;
                // 완주 후 퇴장한 슬롯 때문에 이미 확정된 등수를 재사용하지 않는다.
                if (other.FinishPlace > 0)
                {
                    finished = System.Math.Max(finished, other.FinishPlace);
                    continue;
                }
                float difference = System.Numerics.Vector3.Dot(other.Pose.Position - self.Pose.Position, axis);
                if (difference > 0 || (difference == 0 && i < slot)) ++ahead;
            }
            return 1 + finished + ahead;
        }
    }
}
