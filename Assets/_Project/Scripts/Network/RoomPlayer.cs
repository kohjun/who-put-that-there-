using System;
using System.Collections.Generic;

namespace WhoPutThatThere
{
    public enum RoomState { Menu, Connecting, Lobby, Building, Countdown, Racing, RoundResult, FinalResult }

    [Flags]
    public enum MoveButtons : byte { None = 0, Sprint = 1, Jump = 2, Dive = 4, Reset = 8, Rescue = 32, Shove = 64 }

    // 클라이언트가 보낼 수 있는 것은 이동 방향과 버튼뿐이다. 위치와 틱 길이는 호스트가 정한다.
    public readonly struct MoveInput
    {
        public readonly int Sequence;
        public readonly float X, Z;
        public readonly MoveButtons Buttons;

        public MoveInput(int sequence, float x, float z, MoveButtons buttons)
        {
            Sequence = sequence;
            X = x;
            Z = z;
            Buttons = buttons;
        }
    }

    public sealed class RoomPlayer
    {
        public string Name { get; internal set; }
        public int Color { get; internal set; }
        public byte Outfit { get; internal set; }
        public bool Ready { get; internal set; }
        public DeviceKind[] Cards { get; internal set; } = Array.Empty<DeviceKind>();
        public bool Built { get; internal set; }
        public int Credits { get; internal set; }
        public int CheckpointIndex { get; internal set; } = -1;
        public int HitPoints { get; internal set; }
        public int ProtectedUntil { get; internal set; }
        public int Score { get; internal set; }
        public ScoreBreakdown Breakdown { get; internal set; }
        public int RoundScore => Breakdown.Total;
        public int EliminatedBy { get; internal set; } = -1;
        public bool Eliminated { get; internal set; }
        public bool TimedOut { get; internal set; }
        public bool Done => Eliminated || FinishPlace > 0;
        public int FinishPlace { get; internal set; }
        public int Falls { get; internal set; }
        public int Respawns { get; internal set; }
        public int Warps { get; internal set; }
        public int LastDevice { get; internal set; } = -1;
        public int LastDeviceTick { get; internal set; }
        public RunnerPose Pose { get; internal set; }
        public int Acknowledged { get; internal set; }

        internal TrapContact Contact;
        internal int ActionCooldown;
        internal RobotGesture Expression;
        internal RoomState GestureState;
        internal int GestureRace;
        internal double GestureAt, NextGesture;
        internal int LastHitOwner = -1;
        internal int LastHitAt;
        internal int Peer;
        private readonly Queue<MoveInput> inputs = new Queue<MoveInput>();
        private MoveInput previous;
        private int missed;
        private int catchUpCooldown;
        private int received;

        internal bool Enqueue(MoveInput input)
        {
            const MoveButtons allowed = MoveButtons.Sprint | MoveButtons.Jump | MoveButtons.Dive |
                MoveButtons.Reset | MoveButtons.Rescue | MoveButtons.Shove;
            if (input.Sequence != received + 1 || inputs.Count >= 60 ||
                !(Math.Abs(input.X) <= 1 && Math.Abs(input.Z) <= 1) ||
                (input.Buttons & ~allowed) != 0) return false;
            received = input.Sequence;
            inputs.Enqueue(input);
            return true;
        }

        // 한 틱에 명령 하나만 처리한다. 저프레임에서 한 번에 도착할 수 있는 0.2초 분량의
        // 방향 전환은 보존하고, 그보다 오래된 이동은 단발 입력 직전까지 따라잡는다.
        private const int RecentTicks = RoomSession.TickRate / 5;

        internal const int HeldTicks = 3;

        public MoveInput Consume()
        {
            if (catchUpCooldown > 0) --catchUpCooldown;
            if (inputs.Count == 0)
            {
                if (++missed > HeldTicks) return default;
                return new MoveInput(Acknowledged, previous.X, previous.Z, previous.Buttons & MoveButtons.Sprint);
            }

            missed = 0;
            var input = inputs.Dequeue();
            // 전송 지연 뒤 같은 방향의 달리기만 한꺼번에 도착하면, 확인 순번을 한 번에
            // 여러 틱 앞당길수록 참가자의 미확인 이동 거리도 그만큼 갑자기 짧아진다.
            // 한 구간에 여분 한 틱만 정리한다. 0.2초를 넘긴 기록, 새 방향과 단발 동작은
            // 종전 규칙으로 바로 처리하므로 이 제한 때문에 점프가 밀리지 않는다.
            bool uniform = inputs.Count > 2 && SameRun(previous, input);
            if (uniform)
            {
                foreach (var next in inputs)
                    if (!SameRun(input, next)) { uniform = false; break; }
            }
            while (inputs.Count > 2 && (input.Buttons & ~MoveButtons.Sprint) == 0)
            {
                // 별도 틱의 점프와 다이빙 등을 합치면 모터가 한쪽만 실행하게 된다.
                if (uniform)
                {
                    if (inputs.Count < RecentTicks && catchUpCooldown > 0) break;
                    catchUpCooldown = RoomSession.SnapshotInterval;
                }
                var next = inputs.Peek();
                if (inputs.Count < RecentTicks &&
                    (next.Buttons != input.Buttons || next.X != input.X || next.Z != input.Z)) break;
                input = inputs.Dequeue();
            }
            previous = input;
            Acknowledged = input.Sequence;
            return input;
        }

        private static bool SameRun(MoveInput a, MoveInput b) =>
            a.X == b.X && a.Z == b.Z && a.Buttons == b.Buttons &&
            (a.Buttons & ~MoveButtons.Sprint) == 0 && (a.X != 0 || a.Z != 0);

        internal void Reset()
        {
            FinishPlace = Falls = Respawns = Acknowledged = missed = received = catchUpCooldown = 0;
            LastDevice = -1;
            EliminatedBy = -1;
            CheckpointIndex = -1;
            HitPoints = ProtectedUntil = 0;
            LastHitOwner = -1;
            LastHitAt = 0;
            Breakdown = default;
            Eliminated = TimedOut = false;
            LastDeviceTick = Warps = 0;
            Contact = default;
            ActionCooldown = 0;
            Pose = default;
            previous = default;
            inputs.Clear();
        }
    }
}
