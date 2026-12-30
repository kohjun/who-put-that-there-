using System.Numerics;

namespace WhoPutThatThere
{
    /// <summary>한 틱을 끝낸 뒤 재시뮬레이션에 필요한 상태. 전송 방식과는 독립적이다.</summary>
    public struct RunnerPose
    {
        public Vector3 Position;
        public float Yaw;

        // Velocity는 실제 변위에서 얻는 연출용 속도다. 충돌 전의 수평·수직 속도도 보존한다.
        public Vector3 Velocity;
        public Vector3 Planar;
        public float Vertical;

        public float Coyote;
        public float Buffer;
        public float Stun;
        public float Dive;
        public float Recovery;
        // 양수는 매달림 잔여 시간, 음수는 다시 잡을 수 있을 때까지의 대기 시간이다.
        public float Ledge;
        public bool AirJumpUsed;
        public bool Grounded;
        public bool UsedDive;

        // 중립 함정의 위치와 회전은 이미 받은 맵의 조각 번호로 복원한다.
        public TileKind Trap;
        public int TrapIndex;
        public int TrapTicks;
        public int TrapCooldown;
        public bool TrapPushed;
    }
}
