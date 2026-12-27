using System;

namespace WhoPutThatThere
{
    public static class IceFloorLogic
    {
        // 모터가 지상에서 방향을 바꿀 때와 입력을 놓았을 때의 관성을 따로 조정한다.
        public static float Rate(float baseRate, bool moving, float steering, float braking) =>
            baseRate * Math.Clamp(moving ? steering : braking, 0f, 1f);
    }
}
