using UnityEngine;

namespace WhoPutThatThere
{
    // 정의 에셋에는 원본 수치와 프리팹만 보관한다. 소유자와 발동 상태는 경기마다 따로 관리한다.
    public sealed class DeviceDefinition : ScriptableObject
    {
        public const string ResourceFolder = "Devices";
        public DeviceSpec Spec;
        public DeviceView Prefab;

        public static DeviceDefinition Load(DeviceKind kind) =>
            Resources.Load<DeviceDefinition>(ResourceFolder + "/" + kind);
    }
}
