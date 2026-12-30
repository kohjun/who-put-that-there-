namespace WhoPutThatThere
{
    internal enum PrizeKind { None, Traps, Comeback, Self, Solo, First, Last }

    // 마지막 라운드의 정산 패킷을 양쪽에서 똑같이 읽는다. 특전이나 추가 점수는 없다.
    internal readonly struct SpecialPrize
    {
        internal readonly int Slot, Value;
        internal readonly PrizeKind Kind;

        private SpecialPrize(int slot, PrizeKind kind, int value)
        {
            Slot = slot;
            Kind = kind;
            Value = value;
        }

        // 동점은 호스트의 최종 순위를 따른다. 이미 수상한 한 명 때문에 차점자가
        // 최다 득점자로 표시되지 않도록 먼저 전체 후보의 최댓값을 구한다.
        internal static SpecialPrize Pick(RoomPlayer[] players, int[] order, SpecialPrize previous = default)
        {
            for (var kind = PrizeKind.Traps; kind <= PrizeKind.Last; kind++)
            {
                if (kind == previous.Kind) continue;
                int best = 0, winner = -1;
                foreach (int slot in order)
                {
                    var p = players[slot];
                    var b = p.Breakdown;
                    int value = kind switch
                    {
                        PrizeKind.Traps => b.Hit + b.Trap + b.Leader,
                        PrizeKind.Comeback => Passed(p, players, order),
                        PrizeKind.Self => -b.Self,
                        PrizeKind.Solo => b.Solo,
                        PrizeKind.First => p.FinishPlace == 1 ? 1 : 0,
                        PrizeKind.Last => p.FinishPlace > 1 ? p.FinishPlace : 0,
                        _ => 0
                    };
                    if (value <= 0 || value < best || (value == best && winner >= 0)) continue;
                    best = value;
                    winner = previous.Kind != PrizeKind.None && slot == previous.Slot ? -1 : slot;
                }
                if (winner >= 0) return new SpecialPrize(winner, kind, kind == PrizeKind.Self ? -best : best);
            }
            return default;
        }

        private static int Passed(RoomPlayer player, RoomPlayer[] players, int[] order)
        {
            int before = player.Score - player.RoundScore, passed = 0;
            foreach (int slot in order)
            {
                var rival = players[slot];
                if (rival.Score - rival.RoundScore > before && rival.Score < player.Score) passed++;
            }
            return passed;
        }
    }
}
