using UnityEngine;

namespace WhoPutThatThere
{
    public sealed class PendulumView : DeviceView
    {
        [SerializeField] private Transform pivot, cable, weight, post;
        private DeviceSpec settings;

        public void ConfigureSwing(Transform axle, Transform chain, Transform ball, Transform support)
        {
            pivot = axle;
            cable = chain;
            weight = ball;
            post = support;
        }

        protected override void Prepare(DeviceSpec spec, int owner, bool exit, bool preview)
        {
            settings = spec;
            float height = PendulumLogic.Height + spec.ArmLength;
            pivot.localPosition = Vector3.up * height;
            post.localScale = new Vector3(1, height, 1);
            cable.localScale = new Vector3(1, spec.ArmLength, 1);
            weight.localPosition = Vector3.down * spec.ArmLength;
        }

        protected override void SetSurface(bool solid, bool shaking, int tick) =>
            pivot.localRotation = Quaternion.Euler(-PendulumLogic.Swing(settings, tick), 0, 0);
    }
}
