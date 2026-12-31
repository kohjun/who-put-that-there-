using System;
using System.IO;

namespace WhoPutThatThere
{
    public sealed partial class RoomSession
    {
        public const int MaxRounds = 5;
        // 최대 560개. 전원 5라운드 내내 최저가 장치만 사더라도 설치 한도를 따로 둘 필요가 없다.
        public const int MaxDevices = MaxPresetDevices + Capacity * MaxRounds *
            (MatchOptions.MaxCredits / MatchOptions.MinCredits);
        public const int RaceDuration = 600;
        public const double CountdownDuration = 3, ResultsDuration = 7;

        public RoomReport Report { get; private set; }
        public int Round { get; private set; }
        public bool IsMatch { get; private set; }
        public double Remaining => Math.Max(0, deadline - now);
        public ScoreRules Scores { get; set; } = new ScoreRules();
        private ScoreRules.Entry[] departures;

        private void ResetRoundRecords()
        {
            Timing.Reset();
            CheerTick = CheerClock.Ready;
            SnapshotTick = FinishCount = publishedFinishes = 0;
            departures = null;
            Array.Clear(hitTargets, 0, hitTargets.Length);
            Array.Clear(kindAwards, 0, kindAwards.Length);
        }

        // 관전 카메라는 각 창에서 선택하지만 관전 가능 여부는 호스트의 완주·탈락 기록에 따른다.
        public int SpectatorTarget(int current, int direction)
        {
            if (State != RoomState.Racing || LocalSlot < 0 || Players[LocalSlot]?.Done != true) return -1;
            bool hasTarget = (uint)current < Capacity;
            if (hasTarget && direction == 0 && Players[current]?.Done == false) return current;
            int from = hasTarget ? current : LocalSlot;
            int step = direction < 0 ? -1 : 1;
            for (int offset = 1; offset <= Capacity; ++offset)
            {
                int slot = (from + step * offset + Capacity) % Capacity;
                if (Players[slot]?.Done == false) return slot;
            }
            return -1;
        }

        public void StartMatch()
        {
            if (CanStart) BeginRound(true, 1);
        }

        public void Rematch()
        {
            if (IsHost && Count >= 2 && State == RoomState.FinalResult) BeginRound(true, 1);
        }

        public void StartLocalPractice()
        {
            if (CanStart && !IsOnline) BeginRound(false, 1, true);
        }

        private void BeginRound(bool match, int round, bool withoutDevices = false)
        {
            if (round == 1) Report = match ? new RoomReport() : null;
            Report?.BeginBuild(Options.UseCredits ? Count * Options.Credits : 0, Power);
            IsMatch = match;
            Round = round;
            RaceId++;
            ResetRoundRecords();
            foreach (var player in Players)
            {
                if (player == null) continue;
                player.Reset();
                if (round == 1) player.Score = 0;
            }
            if (withoutDevices)
            {
                // 빈 Sky Factory에서 조작을 바로 확인할 때만 설치 단계를 건너뛴다.
                ClearBuild();
                deadline = 0;
                State = RoomState.Racing;
                SendRoster();
                return;
            }
            BeginBuild();
        }

        // 호스트의 시계를 한 번만 읽어 전이한다. 장치 선택을 포함한 설치 시간과 레이스 시간은 방의 옵션을 따른다.
        private void AdvanceMatch()
        {
            if (!IsHost) return;
            if (State == RoomState.Building) CheckBuildEnd();
            else if (State == RoomState.Countdown && Remaining <= 0)
            {
                State = RoomState.Racing;
                Report?.Start(now, Count);
                deadline = now + Options.RaceSeconds;
                SendRoster();
            }
            else if (State == RoomState.Racing && IsMatch)
            {
                foreach (var p in Players)
                {
                    if (p == null || p.Done) continue;
                    if (Remaining > 0) return;
                    // 시간 초과는 최근 장치에 의한 추락과 구별한다.
                    p.TimedOut = p.Eliminated = true;
                }
                Scores.Settle(Players, devices, departures);
                departures = null;
                State = RoomState.RoundResult;
                deadline = now + ResultsDuration;
                SendRoster();
            }
            else if (State == RoomState.RoundResult && Remaining <= 0)
            {
                if (Round < Options.Rounds) BeginRound(true, Round + 1);
                else
                {
                    State = RoomState.FinalResult;
                    deadline = 0;
                    SendRoster();
                }
            }
        }

        // 정산 패킷에만 점수 내역을 싣는다. 참가자의 설정이 달라도 호스트의 정산을 그대로 표시한다.
        private static bool Settled(RoomState state) =>
            state == RoomState.RoundResult || state == RoomState.FinalResult;

        private void WriteStanding(RoomPlayer player)
        {
            writer.Write(player.Score);
            writer.Write((byte)player.FinishPlace);
            writer.Write(player.Eliminated);
            RoomProtocol.WriteCause(writer, player.EliminatedBy);
            if (!Settled(State)) return;
            writer.Write(player.TimedOut);
            var breakdown = player.Breakdown;
            writer.Write((ushort)breakdown.Hit);
            writer.Write(breakdown.Base);
            writer.Write(breakdown.Trap);
            writer.Write(breakdown.Leader);
            writer.Write(breakdown.Solo);
            writer.Write(breakdown.Self);
        }

        private void ReadStanding(BinaryReader reader, RoomPlayer player, RoomState state)
        {
            player.Score = reader.ReadInt32();
            player.FinishPlace = reader.ReadByte();
            player.Eliminated = reader.ReadBoolean();
            player.EliminatedBy = RoomProtocol.ReadCause(reader);
            player.TimedOut = Settled(state) && reader.ReadBoolean();
            if (player.FinishPlace > Capacity || player.EliminatedBy < -1 || player.EliminatedBy >= devices.Count ||
                (player.Eliminated && player.FinishPlace != 0) ||
                (player.TimedOut && (!player.Eliminated || player.EliminatedBy >= 0)) ||
                (!player.Eliminated && player.EliminatedBy >= 0))
                throw new InvalidDataException();

            player.Breakdown = !Settled(state) ? default : new ScoreBreakdown
            {
                Hit = reader.ReadUInt16(), Base = reader.ReadInt32(), Trap = reader.ReadInt32(), Leader = reader.ReadInt32(),
                Solo = reader.ReadInt32(), Self = reader.ReadInt32()
            };
            if (Settled(state)) player.HitPoints = player.Breakdown.Hit;
        }
    }
}
