using System;
using System.Numerics;

namespace WhoPutThatThere
{
    internal static class MineLogic
    {
        // 발동한 틱에는 예고만 하고 이후 한 틱에 전원을 검사해 처리 순서에 따른 차이를 없앤다.
        public static bool Armed(in DeviceSpec spec, int trigger, int tick) =>
            trigger < 0 || tick < trigger ||
            tick - trigger >= DeviceEffects.Ticks(spec.Delay) + DeviceEffects.Ticks(spec.Cooldown);

        public static bool Blast(in DeviceSpec spec, int trigger, int tick) =>
            trigger >= 0 && tick - trigger == DeviceEffects.Ticks(spec.Delay);

        public static void Evaluate(in DeviceSpec spec, int trigger, int tick, out bool raised, out bool flashing)
        {
            int elapsed = tick - trigger;
            int delay = DeviceEffects.Ticks(spec.Delay);
            raised = Armed(spec, trigger, tick) || elapsed < delay;
            flashing = trigger >= 0 && elapsed >= 0 && elapsed < delay + Math.Min(6, DeviceEffects.Ticks(spec.Cooldown));
        }

        public static bool TryStrike(in PlacedDevice device, in DeviceSpec spec, ref RunnerPose pose)
        {
            var offset = pose.Position - device.Position;
            if (offset.Y < -.15f || offset.LengthSquared() > spec.ArmLength * spec.ArmLength) return false;
            offset.Y = 0;
            var direction = offset.LengthSquared() < .0001f
                ? DeviceEffects.Forward(device.Rotation) : Vector3.Normalize(offset);
            DeviceImpact.Strike(direction, spec, ref pose);
            return true;
        }
    }
}
