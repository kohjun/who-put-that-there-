using System.Numerics;

namespace WhoPutThatThere
{
    internal static class TeleportPortalLogic
    {
        public static void Transit(in PlacedDevice device, ref RunnerPose pose)
        {
            // 설치 검증에서 지면과 여유 공간을 확보한 출구다. 입구의 운동량은 넘기지 않는다.
            pose = new RunnerPose { Position = device.Exit + Vector3.UnitY * 0.1f, Yaw = pose.Yaw };
        }
    }
}
