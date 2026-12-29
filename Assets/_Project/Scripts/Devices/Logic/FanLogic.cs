using System;
using System.Numerics;

namespace WhoPutThatThere
{
    internal static class FanLogic
    {
        // 바람은 지상과 공중의 로봇 모두에게 같은 방향으로 작용한다.
        public static Vector3 Velocity(in PlacedDevice device, in DeviceSpec spec, in RunnerPose pose)
        {
            Vector3 offset = pose.Position - device.Position;
            Vector3 forward = DeviceEffects.Forward(device.Rotation);
            float distance = Vector3.Dot(offset, forward);
            float side = offset.X * forward.Z - offset.Z * forward.X;
            return distance >= 0 && distance <= spec.Travel && Math.Abs(side) <= spec.Width * .5f &&
                   offset.Y >= -.15f && offset.Y <= 1.8f ? forward * spec.Speed : Vector3.Zero;
        }
    }
}
