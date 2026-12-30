using UnityEngine;

namespace WhoPutThatThere
{
    /// <summary>입력 장치에 의존하지 않는 한 단계의 이동 명령. 방향은 월드 좌표다.</summary>
    public readonly struct PlayerCommand
    {
        public readonly Vector3 Direction;
        public readonly bool Sprint;
        public readonly bool JumpPressed;
        public readonly bool DivePressed;
        public readonly bool RescuePressed, ShovePressed;

        public PlayerCommand(Vector3 direction, bool sprint, bool jumpPressed, bool divePressed,
            bool rescuePressed = false, bool shovePressed = false)
        {
            direction.y = 0f;
            Direction = Vector3.ClampMagnitude(direction, 1f);
            Sprint = sprint;
            JumpPressed = jumpPressed;
            DivePressed = divePressed;
            RescuePressed = rescuePressed;
            ShovePressed = shovePressed;
        }
    }
}
