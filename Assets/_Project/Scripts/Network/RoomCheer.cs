using System.IO;

namespace WhoPutThatThere
{
    // 한 방에 한 개뿐인 응원 발판이다. 현재 틱을 기준으로 한 나이만 전송해
    // 직전 스냅샷을 받지 못해도 발동 시점과 다시 밟을 수 있는 시점을 복원한다.
    internal static class CheerClock
    {
        internal const int Duration = 5 * RoomSession.TickRate;
        internal const int Recharge = 8 * RoomSession.TickRate;
        internal const int Ready = -1;

        internal static bool Available(int started, int tick) =>
            started == Ready || tick - started >= Recharge;

        internal static bool Active(int started, int tick) =>
            started >= 0 && tick >= started && tick - started < Duration;

        internal static byte Encode(int started, int tick) =>
            Available(started, tick) ? byte.MaxValue : checked((byte)(tick - started));

        internal static int Decode(byte elapsed, int tick)
        {
            if (elapsed == byte.MaxValue) return Ready;
            if (elapsed >= Recharge || elapsed >= tick) throw new InvalidDataException();
            return tick - elapsed;
        }
    }

    public sealed partial class RoomSession
    {
        internal LandmarkPower Power { get; private set; } = LandmarkPower.Wings;
        internal LandmarkClock MachineClock => new LandmarkClock(Power, CheerTick);
        internal int CheerTick { get; private set; } = CheerClock.Ready;

        internal bool Cheer(int tick)
        {
            if (!IsHost || State != RoomState.Racing || tick <= SnapshotTick ||
                !CheerClock.Available(CheerTick, tick)) return false;
            CheerTick = tick;
            Report?.Cheer();
            return true;
        }
    }
}
