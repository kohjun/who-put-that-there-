using System;
using System.Numerics;

namespace WhoPutThatThere
{
    public static class CannonLogic
    {
        public const float Height = .9f, Radius = .34f;

        // 포탄을 따로 생성·전송하지 않는다. 사정거리 끝에서 회수한 다음 재장전한다.
        public static bool Shot(in DeviceSpec spec, int tick, out float distance, out int nextShot)
        {
            float muzzle = spec.Depth * .5f;
            int flight = DeviceEffects.Ticks((spec.Travel - muzzle) / spec.Speed);
            int period = flight + DeviceEffects.Ticks(spec.Cooldown);
            int age = tick % period;
            nextShot = tick - age + period;
            distance = Math.Min(spec.Travel, muzzle + age * spec.Speed / RoomSession.TickRate);
            return age <= flight;
        }

        public static bool TryStrike(in PlacedDevice device, in DeviceSpec spec, int tick,
            Vector3 start, ref RunnerPose pose, out int nextShot, out float hitTime)
        {
            hitTime = 0;
            if (!Shot(spec, tick, out float distance, out nextShot)) return false;
            float previous = spec.Depth * .5f;
            if (tick > 0 && distance > previous) Shot(spec, tick - 1, out previous, out _);
            Vector3 forward = DeviceEffects.Forward(device.Rotation);
            Vector3 at = device.Position + Vector3.UnitY * Height;
            if (!DeviceImpact.SweptBall(at + forward * previous - start,
                at + forward * distance - pose.Position, Radius, out hitTime)) return false;
            DeviceImpact.Strike(forward, spec, ref pose);
            return true;
        }
    }
}
