using System.Numerics;

namespace WhoPutThatThere
{
    internal static class ConveyorLogic
    {
        public static Vector3 Velocity(int rotation, in DeviceSpec spec) =>
            DeviceEffects.Forward(rotation) * spec.Speed;

        // 움직이는 화살표의 속도도 실제 운반 속도에 맞춘다.
        public static float Phase(int tick, in DeviceSpec spec) =>
            (float)(((double)tick * spec.Speed / (RoomSession.TickRate * spec.Depth)) % 1);
    }
}
