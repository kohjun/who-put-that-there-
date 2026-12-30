using System;
using System.Numerics;

namespace WhoPutThatThere
{
    // 시각 모델과 판정이 공통 틱에서 같은 주기와 위치를 얻는다.
    internal static class FactoryHazards
    {
        internal const float LaserHalfWidth = .41f;
        internal const float EdgeRadius = .25f;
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

        // 세로로 겹치는 시간 구간과 수평 원판 안에 있는 구간이 동시에 존재해야 톱날에 맞는다.
        private static bool ClipDisc(Vector3 from, Vector3 to, float radius, ref float entry, float leave)
        {
            double x = from.X, z = from.Z, radiusSquared = (double)radius * radius;
            bool inside = x * x + z * z <= radiusSquared;
            if (entry == 0 && inside)
            {
                // 이미 밟고 있으면 기존처럼 현재 위치를 쓴다. 재사용 대기 직후 빠져나간 경우에는 다시 치지 않는다.
                entry = 1;
                return leave == 1 && (double)to.X * to.X + (double)to.Z * to.Z <= radiusSquared;
            }
            double dx = to.X - x, dz = to.Z - z;
            double lengthSquared = dx * dx + dz * dz;
            if (lengthSquared == 0) return inside;

            // 원의 경계에 스치거나 긴 선분으로 통과할 때의 오차를 줄이도록 double로 계산한다.
            double cross = x * dz - z * dx;
            double discriminant = lengthSquared * radiusSquared - cross * cross;
            if (discriminant < 0) return false;
            double root = Math.Sqrt(discriminant);
            double toward = -(x * dx + z * dz);
            entry = Math.Max(entry, (float)((toward - root) / lengthSquared));
            return entry <= leave && entry <= (float)((toward + root) / lengthSquared);
        }

        public static bool TryStrike(in PlacedDevice device, in DeviceSpec spec, int tick, in RunnerPose start,
            ref RunnerPose pose, out float time)
        {
            var forward = DeviceEffects.Forward(device.Rotation);
            var from = Local(start.Position - device.Position, forward);
            var to = Local(pose.Position - device.Position, forward);
            float halfX = spec.Width * .5f + EdgeRadius, halfZ = spec.Depth * .5f + EdgeRadius;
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
                    halfX = LaserHalfWidth;
                    halfZ = spec.Travel * .5f;
                    top = .65f;
                    direction = Vector3.Cross(Vector3.UnitY, forward) * (from.X < 0 ? -1 : 1);
                    break;
                case DeviceKind.Crusher:
                    if (!Active(spec, tick, out _)) return false;
                    halfX -= EdgeRadius;
                    halfZ -= EdgeRadius;
                    top = 2.4f;
                    break;
                case DeviceKind.Saw:
                    if (!DeviceEffects.Clip(from.Y, to.Y, low, .42f, ref time, ref end) ||
                        !ClipDisc(from, to, halfX, ref time, end)) return false;
                    // 선분이 원판을 완전히 통과해도 진입한 쪽의 회전 접선으로 튕긴다.
                    var offset = Vector3.Lerp(start.Position - device.Position, pose.Position - device.Position, time);
                    offset.Y = 0;
                    if (offset.LengthSquared() < .0001f) offset = forward;
                    direction = Vector3.Cross(Vector3.UnitY, Vector3.Normalize(offset)) * Math.Sign(spec.AngularSpeed);
                    DeviceImpact.Strike(direction, spec, ref pose);
                    return true;
                case DeviceKind.Bumper:
                    break;
                default: return false;
            }

            if (!DeviceEffects.Clip(from.X, to.X, -halfX, halfX, ref time, ref end) ||
                !DeviceEffects.Clip(from.Z, to.Z, -halfZ, halfZ, ref time, ref end) ||
                !DeviceEffects.Clip(from.Y, to.Y, low, top, ref time, ref end)) return false;
            if (device.Kind is DeviceKind.Punch or DeviceKind.MovingWall or DeviceKind.Bumper)
            {
                // 기존 정면 여유 폭은 유지하고, 네 귀퉁이는 실제 접촉 원호만 남긴다.
                if (!DeviceImpact.RoundCorners(from, to, halfX, halfZ, EdgeRadius, ref time, end, out var normal))
                    return false;
                if (device.Kind == DeviceKind.Bumper)
                    direction = Vector3.Cross(Vector3.UnitY, forward) * normal.X + forward * normal.Z;
            }
            // 이미 접촉 중이던 주자가 경계 밖으로 빠져나간 틱에는 재타격하지 않는다.
            if (time == 0 && end < 1) return false;
            if (device.Kind == DeviceKind.Crusher)
            {
                pose.Planar = Vector3.Zero;
                pose.Vertical = -12;
                pose.Grounded = false;
            }
            if (device.Kind == DeviceKind.Bumper)
            {
                float normal = Vector3.Dot(pose.Planar, direction);
                // 접선 속도와 다른 장치가 더 강하게 밀어낸 바깥쪽 속도는 보존한다.
                pose.Planar += direction * (Math.Max(spec.Force, Math.Abs(normal)) - normal - spec.Force);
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
