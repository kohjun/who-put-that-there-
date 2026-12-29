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
                    actuator.localPosition = Vector3.up * (solid ? .34f : 2.8f);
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
