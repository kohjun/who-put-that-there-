using UnityEngine;

namespace WhoPutThatThere
{
    // 발동부 하나를 가진 기계들. 별도 코루틴 없이 설치 미리보기와 네트워크 재생이 동일하다.
    public sealed class FactoryView : DeviceView
    {
        [SerializeField] private DeviceKind machine;
        [SerializeField] private Transform actuator;
        private DeviceSpec settings;

        public void ConfigureMachine(DeviceKind kind, Transform part)
        {
            machine = kind;
            actuator = part;
        }

        protected override void Prepare(DeviceSpec spec, int owner, bool exit, bool preview)
        {
            settings = spec;
            if (machine == DeviceKind.Laser)
            {
                actuator.localScale = new Vector3(1, 1, spec.Travel);
                actuator.localPosition = Vector3.up * .55f;
            }
        }

        protected override void SetSurface(bool solid, bool shaking, int tick)
        {
            switch (machine)
            {
                case DeviceKind.Punch:
                    bool retract = DeviceStrokes.Returning(settings, tick, out float offset);
                    actuator.localPosition = Vector3.up * .85f + Vector3.forward * offset;
                    SetIndicator(!retract, DeviceStrokes.PrimingPunch(settings, offset));
                    break;
                case DeviceKind.Crusher:
                    // 작동 직전에 살짝 들어 올려 힘을 모으고 판정 틱에만 바닥으로 내리친다.
                    float height = .34f;
                    bool armed = DeviceStrokes.Charging(settings, tick, out float windup);
                    SetIndicator(solid, armed);
                    if (!solid)
                    {
                        // 판정이 끝나면 머리 위로 비킨 뒤 남은 행정을 끝낸다. 타격 직전에는
                        // 살짝 들어 올렸다 내려오되 마지막 안전 틱까지 통과 높이를 남긴다.
                        int duration = DeviceEffects.Ticks(settings.Delay);
                        int rest = DeviceEffects.Ticks(settings.Restore);
                        int off = tick % (duration + rest) - duration;
                        float rise = Mathf.SmoothStep(2.34f, 2.8f, off / (float)Mathf.Min(rest, 6));
                        float drop = Mathf.SmoothStep(0, 1, (windup - .74f) / .26f);
                        height = rise + .26f * Mathf.SmoothStep(0, 1, windup) - .52f * drop;
                    }
                    actuator.localPosition = Vector3.up * height;
                    break;
                case DeviceKind.Laser:
                case DeviceKind.ElectricFloor:
                    if (machine == DeviceKind.Laser)
                        SetIndicator(solid, !solid && DeviceStrokes.Charging(settings, tick, out _));
                    if (actuator.gameObject.activeSelf != solid) actuator.gameObject.SetActive(solid);
                    break;
                case DeviceKind.BlackHole:
                    actuator.localRotation = Quaternion.Euler(0, RotatingHammerLogic.Yaw(0, -112, tick), 0);
                    break;
            }
        }
    }
}
