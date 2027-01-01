using System;
using System.Collections.Generic;

namespace WhoPutThatThere
{
    // 호스트는 입력이 비면 마지막 방향을 최대 3틱 더 사용한다. 이 동안에는 확인 순번이
    // 멈춰도 캡슐은 전진한다. 이미 지난 구간을 직진 예측에 두 번 더하지 않는다.
    internal struct RoomReplay
    {
        private MoveInput confirmed;
        private int overlap, steadyTicks;

        internal int Repeated(int elapsed, int ack, MoveInput last, Queue<MoveInput> pending,
            in RunnerPose pose, bool interrupted)
        {
            var previous = confirmed;
            if (last.Sequence != 0) confirmed = last;
            int received = ack - previous.Sequence;
            // 순번이 잘린 기록, 제어권을 잃은 주자, 방향 전환과 단발 버튼은 원래대로 전부 재생한다.
            if (interrupted || previous.Sequence == 0 || ack != confirmed.Sequence || received < 0 ||
                elapsed <= 0 || elapsed > RoomSession.TickRate / 2 || pending.Count < 2 ||
                pending.Peek().Sequence != ack + 1 || !Straight(previous, confirmed) ||
                !pose.Grounded || pose.Stun > 0 || pose.TrapTicks > 0 || pose.Ledge > 0 ||
                pose.Dive > 0 || pose.Recovery > 0 || pose.Buffer > 0 ||
                pose.Planar.X * confirmed.X + pose.Planar.Z * confirmed.Z < .1f)
                return Reset();

            int extra = elapsed - received;
            if (extra != 0)
            {
                // 수신이 재개돼 여러 명령이 한꺼번에 확인되면 그만큼 즉시 뺀다.
                overlap = Math.Clamp(overlap + extra, 0, RoomPlayer.HeldTicks);
                steadyTicks = 0;
            }
            else if (overlap > 0 && (steadyTicks += elapsed) >= 4 * RoomSession.SnapshotInterval)
            {
                // 6틱까지 묶여 온 입력이 다시 확인되기 전에 겹침을 풀면 앞뒤로 한 걸음씩 튄다.
                // 네 번의 정상 스냅샷 주기마다 한 틱만 풀고 추가 확인이 오면 위에서 즉시 차감한다.
                --overlap;
                steadyTicks = 0;
            }

            if (overlap == 0) return 0;
            foreach (var command in pending)
                if (!Straight(confirmed, command)) return Reset();
            // 대기열은 유지한다. 이번 스냅샷에서만 겹치는 앞부분을 빼고 최신 입력은 항상 살려 둔다.
            return Math.Min(overlap, pending.Count - 1);
        }

        private static bool Straight(MoveInput a, MoveInput b) =>
            a.X == b.X && a.Z == b.Z && a.Buttons == b.Buttons && (a.Buttons & ~MoveButtons.Sprint) == 0;

        private int Reset() => overlap = steadyTicks = 0;
    }
}
