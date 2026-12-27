namespace WhoPutThatThere.Tools
{
    // 기존 Mono 검사와 같은 테스트와 프로세스별 방 시나리오를 .NET에서도 실행한다.
    internal static class CiChecks
    {
        public static int Main(string[] args) =>
            args.Length == 0 ? LogicTestRunner.Main() : RoomSmoke.Main(args);
    }
}
