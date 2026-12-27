using UnityEngine;

namespace WhoPutThatThere
{
    /// <summary>바닥 콜라이더나 그 부모에 붙인다. 일반 바닥은 컴포넌트 없이 두면 된다.</summary>
    [DisallowMultipleComponent]
    public sealed class PlayerSurface : MonoBehaviour
    {
        [Tooltip("방향 전환과 가속 배율. 얼음은 0.15 권장.")]
        [SerializeField, Range(0f, 1f)] private float steering = 0.15f;
        [Tooltip("입력을 놓았을 때의 감속 배율. 얼음은 0.06 권장.")]
        [SerializeField, Range(0f, 1f)] private float braking = 0.06f;

        public float Steering => steering;
        public float Braking => braking;
    }
}
