using System;
using System.Numerics;

namespace WhoPutThatThere
{
    internal static class RotatingHammerLogic
    {
        // 망치 모델과 기본 플레이어 캡슐의 치수(m).
        private const float PivotHeight = 0.85f;
        private const float ShaftRadius = 0.15f;
        private const float HeadRadius = 0.45f;
        private const float BodyRadius = 0.38f;
        private const float BodyHeight = 1.7f;
        private const double Radians = Math.PI / 180;

        public static float Yaw(float initial, float speed, int tick)
        {
            double angle = (initial + (double)tick * speed / RoomSession.TickRate) % 360.0;
            return (float)(angle < 0 ? angle + 360.0 : angle);
        }

        public static bool TryStrike(in PlacedDevice device, in DeviceSpec spec, int tick,
            Vector3 start, ref RunnerPose pose, out float hitTime)
        {
            hitTime = 0f;
            Vector3 end = pose.Position - device.Position;
            Vector3 delta = pose.Position - start;
            float extent = spec.ArmLength + HeadRadius + BodyRadius;
            if (Math.Abs(end.X) > extent + Math.Abs(delta.X) ||
                Math.Abs(end.Z) > extent + Math.Abs(delta.Z)) return false;

            double yaw = Yaw(device.Rotation * 90, spec.AngularSpeed, tick) * Radians;
            double sweep = tick > 0 ? spec.AngularSpeed * Radians / RoomSession.TickRate : 0;
            // 망치와 함께 회전하는 좌표계에서 볼 때는 플레이어의 회전 반경으로도
            // 상대 속도를 제한할 수 있다. 긴 망치의 축 근처에서 지나치게 잘게 나누지 않는다.
            Vector3 from = end - delta;
            double radius = Math.Sqrt(Math.Max(from.X * from.X + from.Z * from.Z,
                end.X * end.X + end.Z * end.Z));
            double maxTravel = delta.Length() + Math.Abs(sweep) * Math.Min(radius, spec.ArmLength);
            double time = 0;

            // 두 틱 사이를 연속 검사한다. 현재 간격을 상대 이동 거리의 상한으로 나누면
            // 그 시간까지는 캡슐이 회전하는 자루나 머리에 닿을 수 없다.
            for (int pass = 0; pass <= 32; ++pass)
            {
                // 거의 평행한 이동으로 반복 한도에 닿아도 현재 틱의 겹침은 확인한다.
                if (pass == 32) time = 1;
                Vector3 feet = end - delta * (float)(1 - time);
                double angle = yaw - sweep * (1 - time);
                float sin = (float)Math.Sin(angle);
                float cos = (float)Math.Cos(angle);
                float gap = Separation(feet, sin, cos, spec.ArmLength);
                if (gap <= 0.001f)
                {
                    hitTime = (float)time;
                    Vector3 tangent = new Vector3(cos, 0f, -sin) * Math.Sign(spec.AngularSpeed);
                    pose.Planar += tangent * spec.Force;
                    pose.Vertical += spec.Lift;
                    pose.Velocity = pose.Planar + Vector3.UnitY * pose.Vertical;
                    pose.Stun = Math.Max(pose.Stun, spec.Stun);
                    pose.Dive = pose.Recovery = pose.Coyote = pose.Buffer = 0f;
                    // 수평 타격은 다음 틱에도 발판과 함께 이동한다. 실제로 떴을 때만 접촉을 끊는다.
                    if (pose.Vertical > 0f) pose.Grounded = false;
                    return true;
                }
                if (gap > maxTravel * (1 - time)) break;
                time += gap / maxTravel;
            }
            return false;
        }

        private static float Separation(Vector3 feet, float sin, float cos, float length)
        {
            float along = feet.X * sin + feet.Z * cos;
            float side = feet.X * cos - feet.Z * sin;
            float low = feet.Y + BodyRadius;
            float high = feet.Y + BodyHeight - BodyRadius;
            float y = PivotHeight - Math.Clamp(PivotHeight, low, high);
            float lateral = side * side + y * y;
            float shaft = along - Math.Clamp(along, 0f, length);
            float head = along - length;
            return Math.Min(
                (float)Math.Sqrt(lateral + shaft * shaft) - ShaftRadius,
                (float)Math.Sqrt(lateral + head * head) - HeadRadius) - BodyRadius;
        }
    }
}
