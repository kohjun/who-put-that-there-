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
                    actuator.localPosition = Vector3.up * .85f +
                        Vector3.forward * MovingPlatformLogic.Offset(settings, tick);
                    break;
                case DeviceKind.Crusher:
                    // 작동 직전에 살짝 들어 올려 힘을 모으고 판정 틱에만 바닥으로 내리친다.
                    float height = .34f;
                    if (!solid)
                    {
                        int pause = DeviceEffects.Ticks(settings.Restore);
                        int period = pause + DeviceEffects.Ticks(settings.Delay);
                        float windup = 1 - (period - tick % period) /
                            (float)Mathf.Min(pause, DeviceStrokes.WarningTicks);
                        height = 2.8f + .21f * Mathf.SmoothStep(0, 1, windup);
                    }
                    actuator.localPosition = Vector3.up * height;
                    break;
                case DeviceKind.ElectricFloor:
                case DeviceKind.Laser:
                    if (actuator.gameObject.activeSelf != solid) actuator.gameObject.SetActive(solid);
                    break;
                case DeviceKind.BlackHole:
                    actuator.localRotation = Quaternion.Euler(0, RotatingHammerLogic.Yaw(0, -112, tick), 0);
                    break;
            }
        }
    }
}
