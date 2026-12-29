namespace WhoPutThatThere
{
    public sealed partial class RoomSession
    {
        // 설치 번호는 한 경기 동안 고정된다. 장치마다 이번 라운드에 점수를 준 상대 슬롯을 기록한다.
        public const int RecoveryTicks = 2 * TickRate, FinishWindow = 90;
        private readonly ushort[] hitTargets = new ushort[MaxDevices];
        // 설치자·상대·종류마다 이미 지급한 점수. 복귀와 콤보 종료 시에는 유지하고 새 라운드에만 비운다.
        private readonly ushort[] kindAwards = new ushort[Capacity * Capacity * DeviceSpec.Count];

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
            var kind = devices[device].Kind;
            int index = (owner * Capacity + target) * DeviceSpec.Count + (int)kind;
            int award = Scores.HitAward(player.HitPoints, kindAwards[index], CreditBuild, chain, out bool limited);
            kindAwards[index] += (ushort)award;
            player.HitPoints += award;
            Report?.Hit(kind, chain, award, limited);
        }
    }
}
