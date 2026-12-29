using System;
using System.Numerics;

namespace WhoPutThatThere
{
    public static class PendulumLogic
    {
        public const float Height = .82f, Radius = .72f;
        private const double Radians = Math.PI / 180;

        public static float Swing(in DeviceSpec spec, int tick) =>
            (float)(60 * Math.Sin(tick * (double)spec.AngularSpeed * Radians / RoomSession.TickRate));

        private static Vector3 Ball(Vector3 forward, in DeviceSpec spec, int tick)
        {
            double angle = Swing(spec, tick) * Radians;
            return forward * (float)(spec.ArmLength * Math.Sin(angle)) +
                   Vector3.UnitY * (Height + spec.ArmLength * (float)(1 - Math.Cos(angle)));
        }

        public static bool TryStrike(in PlacedDevice device, in DeviceSpec spec, int tick,
            Vector3 start, ref RunnerPose pose, out float hitTime)
        {
            hitTime = 0;
            var relative = pose.Position - device.Position;
            float reach = spec.ArmLength + Radius + .38f;
            if (Math.Abs(relative.X) > reach + Math.Abs(pose.Position.X - start.X) ||
                Math.Abs(relative.Z) > reach + Math.Abs(pose.Position.Z - start.Z)) return false;
            Vector3 forward = DeviceEffects.Forward(device.Rotation);
            Vector3 before = Ball(forward, spec, Math.Max(0, tick - 1));
            Vector3 now = Ball(forward, spec, tick);
            if (!DeviceImpact.SweptBall(before + device.Position - start, now - relative,
                Radius, out hitTime)) return false;
            float direction = Vector3.Dot(now - before, forward);
            DeviceImpact.Strike(forward * Math.Sign(direction == 0 ? spec.AngularSpeed : direction), spec, ref pose);
            return true;
        }
    }
}
