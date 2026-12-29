using System;
using System.Collections.Generic;

namespace WhoPutThatThere
{
    // 호스트가 확정한 라운드별 내역이다. 총점과 항목의 계산 경로를 하나로 유지한다.
    public struct ScoreBreakdown
    {
        public int Base, Hit, Trap, Leader, Solo, Self;
        public int Total => Base + Hit + Trap + Leader + Solo + Self;
    }

    [Serializable]
    public sealed class ScoreRules
    {
        public int First = 100;
        public int Second = 80;
        public int Third = 60;
        public int OtherFinish = 40;
        public int Failed = 0;
        public int Hit = 5;
        public int HitCap = 30;
        // 설치 코인 대전에서 같은 상대에게 같은 종류로 얻는 최대 점수. 0이면 종류별 상한을 끈다.
        public int HitKindCap = 15;
        public int Combo = 5;
        public int Trap = 20;
        public int TrapCap = 60;
        public int LeaderBonus = 30;
        public int SoleBonus = 50;
        public int SelfPenalty = -10;
        public float CreditSeconds = 5f;

        // 이번 적중에 실제로 줄 수 있는 점수만 계산한다. 총 상한으로 이미 깎인 타격은 반복 제한으로 세지 않는다.
        internal int HitAward(int total, int sameKind, bool creditBuild, bool chain, out bool repeatLimited)
        {
            int value = Math.Clamp(Hit, 0, ushort.MaxValue) + (chain ? Math.Clamp(Combo, 0, ushort.MaxValue) : 0);
            int available = Math.Max(0, Math.Clamp(HitCap, 0, ushort.MaxValue) - total);
            int award = Math.Min(value, available);
            int remaining = creditBuild && HitKindCap > 0 ? Math.Max(0, HitKindCap - sameKind) : award;
            repeatLimited = remaining < award;
            return Math.Min(award, remaining);
        }

        // 라운드 참가자의 정산 또는 퇴장 직전 상태다. 빈 슬롯은 default로 둔다.
        public readonly struct Entry
        {
            public readonly bool Present;
            public readonly int Score, FinishPlace, EliminatedBy, HitPoints;

            public Entry(int score, int finishPlace = 0, int eliminatedBy = -1, int hitPoints = 0)
            {
                Present = true;
                Score = score;
                FinishPlace = finishPlace;
                EliminatedBy = eliminatedBy;
                HitPoints = hitPoints;
            }

            internal Entry(RoomPlayer player) : this(player.Score, player.FinishPlace,
                player.Eliminated ? player.EliminatedBy : -1, player.HitPoints) { }
        }

        /// <summary>호스트가 라운드 종료 시 한 번 호출한다.</summary>
        public void Settle(RoomPlayer[] players, IReadOnlyList<PlacedDevice> devices) =>
            Settle(players, devices, null);

        // 퇴장 전 확정된 완주와 탈락은 보너스 판정에만 쓴다. 현재 방에 남은 사람만 점수를 받는다.
        internal void Settle(RoomPlayer[] players, IReadOnlyList<PlacedDevice> devices, Entry[] departures)
        {
            var entries = departures ?? new Entry[players.Length];
            for (int i = 0; i < players.Length; ++i)
            {
                var player = players[i];
                if (player != null) entries[i] = new Entry(player);
            }

            var points = Evaluate(entries, devices);
            for (int i = 0; i < players.Length; ++i)
            {
                var player = players[i];
                if (player == null) continue;
                player.Breakdown = points[i];
                player.Score += player.RoundScore;
            }
        }

        public int[] Calculate(Entry[] entries, IReadOnlyList<PlacedDevice> devices)
        {
            var details = Evaluate(entries, devices);
            var totals = new int[entries.Length];
            for (int i = 0; i < totals.Length; ++i) totals[i] = details[i].Total;
            return totals;
        }

        private ScoreBreakdown[] Evaluate(Entry[] entries, IReadOnlyList<PlacedDevice> devices)
        {
            int best = int.MinValue;
            int finishers = 0;
            foreach (var entry in entries)
            {
                if (!entry.Present) continue;
                best = Math.Max(best, entry.Score);
                if (entry.FinishPlace > 0) ++finishers;
            }

            var points = new ScoreBreakdown[entries.Length];
            for (int i = 0; i < entries.Length; ++i)
            {
                var entry = entries[i];
                if (!entry.Present) continue;
                points[i].Hit = Math.Clamp(entry.HitPoints, 0, Math.Clamp(HitCap, 0, ushort.MaxValue));
                if (entry.FinishPlace > 0)
                {
                    points[i].Base = entry.FinishPlace switch
                    {
                        1 => First,
                        2 => Second,
                        3 => Third,
                        _ => OtherFinish
                    };
                    if (finishers == 1) points[i].Solo = SoleBonus;
                    continue;
                }

                points[i].Base = Failed;
                // 피해자 한 명당 최종 귀속 장치 하나만 집계한다. 만료·무관한 추락은 -1이다.
                int device = entry.EliminatedBy;
                if ((uint)device >= devices.Count) continue;
                int owner = devices[device].Owner;
                if ((uint)owner >= entries.Length || !entries[owner].Present) continue;
                if (owner == i)
                {
                    points[i].Self = SelfPenalty;
                    continue;
                }

                // 기본 함정 점수만 제한한다. 선두는 이번 라운드 점수를 더하기 전에 결정한다.
                points[owner].Trap = Math.Min(TrapCap, points[owner].Trap + Trap);
                if (best != 0 && entry.Score == best) points[owner].Leader += LeaderBonus;
            }

            return points;
        }

        public static int[] Ranking(RoomPlayer[] players)
        {
            int count = 0;
            foreach (var player in players)
                if (player != null) ++count;

            // 최대 16명이다. 앞 슬롯부터 삽입하고 동점일 때는 순서를 유지한다.
            var order = new int[count];
            int used = 0;
            for (int i = 0; i < players.Length; ++i)
            {
                if (players[i] == null) continue;
                int at = used++;
                while (at > 0 && players[order[at - 1]].Score < players[i].Score)
                {
                    order[at] = order[at - 1];
                    --at;
                }
                order[at] = i;
            }
            return order;
        }
    }
}
