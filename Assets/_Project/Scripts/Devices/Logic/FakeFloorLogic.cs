namespace WhoPutThatThere
{
    internal static class FakeFloorLogic
    {
        // 한 번 받은 발동 틱으로 흔들림, 충돌체 소실, 복구를 모두 계산한다.
        public static void Evaluate(in DeviceSpec spec, int trigger, int tick, out bool solid, out bool shaking)
        {
            int elapsed = tick - trigger;
            int delay = DeviceEffects.Ticks(spec.Delay);
            shaking = trigger >= 0 && elapsed >= 0 && elapsed < delay;
            solid = trigger < 0 || elapsed < delay || elapsed - delay >= DeviceEffects.Ticks(spec.Restore);
        }
    }
}
