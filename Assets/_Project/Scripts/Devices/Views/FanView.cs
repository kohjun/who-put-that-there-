using UnityEngine;

namespace WhoPutThatThere
{
    public sealed class FanView : DeviceView
    {
        [SerializeField] private Transform blades;
        private float speed;

        public void ConfigureBlades(Transform rotor) => blades = rotor;

        protected override void Prepare(DeviceSpec spec, int owner, bool exit, bool preview) => speed = spec.Speed;

        protected override void SetSurface(bool solid, bool shaking, int tick)
        {
            blades.localRotation = Quaternion.Euler(0, 0, RotatingHammerLogic.Yaw(0, speed * 68, tick));
        }
    }
}
