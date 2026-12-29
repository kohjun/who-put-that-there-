using System;
using System.Numerics;

namespace WhoPutThatThere
{
    // 시각 모델과 판정이 공통 틱에서 같은 주기와 위치를 얻는다.
    internal static class FactoryHazards
    {
        internal const float PunchRadius = .76f;
        public static bool Active(in DeviceSpec spec, int tick, out bool warning)
        {
            int duration = DeviceEffects.Ticks(spec.Delay);
            int phase = tick % (duration + DeviceEffects.Ticks(spec.Restore));
            warning = phase < duration && duration - phase <= Math.Min(12, duration / 3);
            return phase < duration;
        }

        public static Vector3 Pull(in DeviceSpec spec, Vector3 offset)
        {
            if (offset.Y < -.15f || offset.Y > 2f) return Vector3.Zero;
            offset.Y = 0;
            float distance = offset.Length();
            if (distance < .001f || distance >= spec.ArmLength) return Vector3.Zero;
            float pull = spec.Speed * (1f - .65f * distance / spec.ArmLength);
            return -offset * Math.Min(RoomSession.TickRate, pull / distance);
        }

        public static bool Strikes(DeviceKind kind) => kind switch
        {
            DeviceKind.RotatingHammer or DeviceKind.Mine or DeviceKind.Cannon or DeviceKind.Pendulum or
            DeviceKind.Punch or DeviceKind.Crusher or DeviceKind.ElectricFloor or DeviceKind.Banana or
            DeviceKind.Laser or DeviceKind.Saw or DeviceKind.Bumper or DeviceKind.MovingWall => true,
            _ => false
        };

        // 장치 로컬 좌표의 전방이 Z다. 움직이는 장벽은 직전 틱의 중심까지 함께 이동시켜 검사한다.
        private static Vector3 Local(Vector3 delta, Vector3 forward) =>
            new Vector3(delta.X * forward.Z - delta.Z * forward.X, delta.Y, Vector3.Dot(delta, forward));

        public static bool TryStrike(in PlacedDevice device, in DeviceSpec spec, int tick, in RunnerPose start,
            ref RunnerPose pose, out float time)
        {
            var forward = DeviceEffects.Forward(device.Rotation);
            var from = Local(start.Position - device.Position, forward);
            var to = Local(pose.Position - device.Position, forward);
            float halfX = spec.Width * .5f + .25f, halfZ = spec.Depth * .5f + .25f;
            float low = -.15f, top = 1.4f;
            time = 0;
            float end = 1;
            var direction = forward;
            switch (device.Kind)
            {
                case DeviceKind.Punch:
                case DeviceKind.MovingWall:
                    float was = MovingPlatformLogic.Offset(spec, Math.Max(0, tick - 1));
                    float now = MovingPlatformLogic.Offset(spec, tick);
                    from.Z -= was;
                    to.Z -= now;
                    if (device.Kind == DeviceKind.Punch)
                    {
                        // 주먹은 뻗을 때만 타격한다. 복귀 중에는 통과할 수 있다.
                        if (now < was) return false;
                        halfZ = PunchRadius;
                        top = 1.25f;
                    }
                    else if (now < was) direction = -forward;
                    break;
                case DeviceKind.Laser:
                    if (!Active(spec, tick, out _)) return false;
                    from.Z -= spec.Travel * .5f;
                    to.Z -= spec.Travel * .5f;
                    halfX = .41f;
                    halfZ = spec.Travel * .5f;
                    top = .65f;
                    direction = Vector3.Cross(Vector3.UnitY, forward) * (from.X < 0 ? -1 : 1);
                    break;
                case DeviceKind.Crusher:
                    if (!Active(spec, tick, out _)) return false;
                    halfX -= .25f;
                    halfZ -= .25f;
                    top = 2.4f;
                    break;
                case DeviceKind.Saw:
                    // 톱니는 낮은 원형 영역에만 닿으며 회전 방향의 접선으로 날린다.
                    var offset = pose.Position - device.Position;
                    offset.Y = 0;
                    float radius = spec.Width * .5f + .25f;
                    if (offset.LengthSquared() > radius * radius || to.Y < low || to.Y > .42f) return false;
                    if (offset.LengthSquared() < .0001f) offset = forward;
                    direction = Vector3.Cross(Vector3.UnitY, Vector3.Normalize(offset)) * Math.Sign(spec.AngularSpeed);
                    time = 1;
                    DeviceImpact.Strike(direction, spec, ref pose);
                    return true;
                case DeviceKind.Bumper:
                    // 입사 방향의 수직 성분을 반사하고 벽과 평행한 성분은 유지한다.
                    if (from.Z < 0) direction = -forward;
                    break;
                default: return false;
            }

            if (!DeviceEffects.Clip(from.X, to.X, -halfX, halfX, ref time, ref end) ||
                !DeviceEffects.Clip(from.Z, to.Z, -halfZ, halfZ, ref time, ref end) ||
                !DeviceEffects.Clip(from.Y, to.Y, low, top, ref time, ref end)) return false;
            if (device.Kind == DeviceKind.Crusher)
            {
                pose.Planar = Vector3.Zero;
                pose.Vertical = -12;
                pose.Grounded = false;
            }
            if (device.Kind == DeviceKind.Bumper)
            {
                float normal = Vector3.Dot(pose.Planar, direction);
                pose.Planar += direction * (Math.Max(spec.Force, -normal) - normal - spec.Force);
            }
            DeviceImpact.Strike(direction, spec, ref pose);
            return true;
        }

        public static void GroundEffect(in PlacedDevice device, in DeviceSpec spec, ref RunnerPose pose)
        {
            var forward = DeviceEffects.Forward(device.Rotation);
            switch (device.Kind)
            {
                case DeviceKind.Banana:
                    // R로 껍질 방향을 정한다. 미끄러질 때 몸은 반대로 돌고 다이빙을 취소한다.
                    pose.Yaw = (pose.Yaw + 180f) % 360f;
                    pose.Planar *= .5f;
                    DeviceImpact.Strike(forward, spec, ref pose);
                    break;
                case DeviceKind.ElectricFloor:
                    pose.Planar = Vector3.Zero;
                    DeviceImpact.Strike(Vector3.Zero, spec, ref pose);
                    break;
                case DeviceKind.SpeedPad:
                    pose.Planar = forward * spec.Force;
                    pose.Velocity = pose.Planar + Vector3.UnitY * pose.Vertical;
                    break;
            }
        }
    }
}
