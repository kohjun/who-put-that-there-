using UnityEngine;

namespace WhoPutThatThere
{
    public sealed class HammerView : DeviceView
    {
        [SerializeField] private Transform arm;
        [SerializeField] private Transform head;
        [SerializeField] private Transform direction;

        public void ConfigureArm(Transform handle, Transform mallet, Transform indicator)
        {
            arm = handle;
            head = mallet;
            direction = indicator;
        }

        protected override void Prepare(DeviceSpec spec, int owner, bool exit, bool preview)
        {
            // 받침대의 너비와 독립적으로 손잡이만 늘리고 타격부의 반경은 유지한다.
            arm.localScale = new Vector3(1, 1, spec.ArmLength);
            head.localPosition = arm.localPosition + Vector3.forward * spec.ArmLength;
            direction.localRotation = Quaternion.Euler(0, spec.AngularSpeed < 0 ? -90 : 90, 0);
        }
    }
}
