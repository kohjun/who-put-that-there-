using System.Numerics;

namespace WhoPutThatThere
{
    internal static class JumpPadLogic
    {
        // 진입 속도와 관계없이 설정한 방향과 높이로 발사한다.
        public static void Launch(Vector3 forward, in DeviceSpec spec, ref RunnerPose pose)
        {
            pose.Planar = forward * spec.Force;
            pose.Vertical = spec.Lift;
            pose.Velocity = pose.Planar + Vector3.UnitY * pose.Vertical;
            pose.Grounded = pose.UsedDive = false;
            pose.Ledge = pose.Dive = pose.Recovery = pose.Buffer = pose.Coyote = 0f;
        }
    }
}
