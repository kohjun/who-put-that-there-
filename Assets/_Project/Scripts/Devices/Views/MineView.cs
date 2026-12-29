using UnityEngine;

namespace WhoPutThatThere
{
    public sealed class MineView : DeviceView
    {
        [SerializeField] private Transform button, burst;

        public void ConfigureMine(Transform fuse, Transform flash)
        {
            button = fuse;
            burst = flash;
        }

        protected override void Prepare(DeviceSpec spec, int owner, bool exit, bool preview) =>
            burst.localScale = Vector3.one * spec.ArmLength;

        protected override void SetSurface(bool solid, bool shaking, int tick)
        {
            if (solid != button.gameObject.activeSelf) button.gameObject.SetActive(solid);
            bool flash = !solid && shaking;
            if (flash != burst.gameObject.activeSelf) burst.gameObject.SetActive(flash);
            if (solid) button.localScale = Vector3.one * (shaking ? 1.1f + .14f * Mathf.Sin(tick * 2f) : 1);
        }
    }
}
