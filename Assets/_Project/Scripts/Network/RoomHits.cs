using System;

namespace WhoPutThatThere
{
    public sealed partial class RoomSession
    {
        // 설치 번호는 한 경기 동안 고정된다. 장치마다 이번 라운드에 점수를 준 상대 슬롯을 기록한다.
        public const int RecoveryTicks = 2 * TickRate, FinishWindow = 90;
        private readonly ushort[] hitTargets = new ushort[MaxDevices];

        internal void RecordHit(int device, int target, int tick)
        {
            if (!IsHost || !IsMatch || State != RoomState.Racing || (uint)device >= devices.Count ||
                (uint)target >= Capacity || Players[target]?.Done != false) return;
            var victim = Players[target];
            if (victim.ProtectedUntil > 0 && tick <= victim.ProtectedUntil) return;
            int owner = devices[device].Owner;
            if ((uint)owner >= Capacity || owner == target || Players[owner] == null) return;
            ushort bit = (ushort)(1 << target);
            if ((hitTargets[device] & bit) != 0) return;
            hitTargets[device] |= bit;

            // 먼저 완주해도 남겨 둔 함정은 계속 유효하다. 누적 순위와 선두 보너스는 정산 때 한 번만 바꾼다.
            // 새 장치로 같은 상대에게 연속으로 적중한 경우에만 보너스. 복귀하면 연쇄는 끊긴다.
            bool chain = Options.Combos && owner == victim.LastHitOwner && tick >= victim.LastHitAt &&
                tick - victim.LastHitAt <= Options.ComboSeconds * TickRate;
            victim.LastHitAt = tick;
            victim.LastHitOwner = owner;
            var player = Players[owner];
            int previous = player.HitPoints;
            player.HitPoints = Math.Min(Math.Clamp(Scores.HitCap, 0, ushort.MaxValue),
                player.HitPoints + Math.Clamp(Scores.Hit, 0, ushort.MaxValue) +
                (chain ? Math.Clamp(Scores.Combo, 0, ushort.MaxValue) : 0));
            Report?.Hit(devices[device].Kind, chain, player.HitPoints - previous);
        }
    }
}
