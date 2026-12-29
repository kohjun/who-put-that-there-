using UnityEngine;

namespace WhoPutThatThere
{
    public sealed class ConveyorView : DeviceView
    {
        [SerializeField] private Transform chevrons;
        private DeviceSpec settings;
        private float modelLength;

        public void ConfigureBelt(Transform arrows, float length)
        {
            chevrons = arrows;
            modelLength = length;
        }

        protected override void Prepare(DeviceSpec spec, int owner, bool exit, bool preview) => settings = spec;

        protected override void SetSurface(bool solid, bool shaking, int tick)
        {
            float phase = ConveyorLogic.Phase(tick, settings);
            for (int i = 0; i < chevrons.childCount; ++i)
            {
                var arrow = chevrons.GetChild(i);
                float z = Mathf.Repeat(phase + (i + .5f) / chevrons.childCount, 1) - .5f;
                arrow.localPosition = Vector3.forward * (z * modelLength);
                arrow.localScale = Vector3.one * Mathf.Clamp01((.5f - Mathf.Abs(z)) * 10);
            }
        }
    }
}
