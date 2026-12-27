namespace WhoPutThatThere
{
    internal static class MovingPlatformLogic
    {
        // 설치 지점에서 시작해 Travel만큼 전진한 뒤 같은 속도로 돌아온다.
        public static float Offset(in DeviceSpec spec, int tick)
        {
            double cycle = spec.Travel * 2.0;
            double distance = ((double)tick * spec.Speed / RoomSession.TickRate) % cycle;
            return (float)(distance <= spec.Travel ? distance : cycle - distance);
        }
    }
}
