using UnityEngine;

namespace WhoPutThatThere
{
    public sealed class CannonView : DeviceView
    {
        [SerializeField] private Transform projectile;
        private DeviceSpec settings;

        public void ConfigureShot(Transform shot) => projectile = shot;

        protected override void Prepare(DeviceSpec spec, int owner, bool exit, bool preview) => settings = spec;

        protected override void SetSurface(bool solid, bool shaking, int tick)
        {
            bool active = CannonLogic.Shot(settings, tick, out float distance, out int next);
            SetIndicator(active, next - tick <= DeviceStrokes.WarningTicks);
            if (active != projectile.gameObject.activeSelf) projectile.gameObject.SetActive(active);
            if (active) projectile.localPosition = new Vector3(0, CannonLogic.Height, distance);
        }
    }
}
