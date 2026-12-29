using System;
using System.Numerics;

namespace WhoPutThatThere
{
    internal static class TurntableLogic
    {
        public static Vector3 Velocity(Vector3 offset, in DeviceSpec spec)
        {
            // 선속도 근사 시 매 틱 반지름이 커진다. 한 틱 회전한 점과의 차이를 쓴다.
            float radius = spec.Width * .5f;
            if (offset.X * offset.X + offset.Z * offset.Z > radius * radius) return Vector3.Zero;
            double angle = spec.AngularSpeed * Math.PI / (180 * RoomSession.TickRate);
            float c = (float)(Math.Cos(angle) - 1);
            float s = (float)Math.Sin(angle);
            return new Vector3(offset.X * c + offset.Z * s, 0, offset.Z * c - offset.X * s) *
                RoomSession.TickRate;
        }
    }
}
