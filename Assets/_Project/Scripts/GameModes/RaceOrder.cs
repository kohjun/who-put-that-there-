namespace WhoPutThatThere
{
    public static class RaceOrder
    {
        // Sky Factory는 +Z 방향으로 진행한다. 진행 표시만 계산하며 완주 순위는 호스트 판정을 쓴다.
        public static int Position(RoomSession room, int slot) =>
            Position(room.Players, slot, room.FinishCount);

        public static int Position(RoomPlayer[] players, int slot) => Position(players, slot, 0);

        private static int Position(RoomPlayer[] players, int slot, int finished)
        {
            if ((uint)slot >= players.Length) return 0;
            var self = players[slot];
            if (self == null || self.Eliminated) return 0;
            if (self.FinishPlace > 0) return self.FinishPlace;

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
                float difference = other.Pose.Position.Z - self.Pose.Position.Z;
                if (difference > 0 || (difference == 0 && i < slot)) ++ahead;
            }
            return 1 + finished + ahead;
        }
    }
}
