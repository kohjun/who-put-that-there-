using System.Globalization;

namespace WhoPutThatThere
{
    // 같은 PC에서 실행한 두 창의 첫 연습만 시작한다. 준비·입장·이동은 일반 방과 같은 경로를 쓴다.
    public sealed class LocalPair
    {
        public const string JoinArgument = "-wpttLocalJoin";
        public const string OnlineGuestArgument = "-wpttOnlineGuest";

        public const string LagArgument = "-wpttRelayLag";
#if UNITY_EDITOR
        public static bool SimulateRelayLag { get; set; }
#endif
        public static bool IsLaggedGuest(string[] arguments)
        {
            int flag = System.Array.IndexOf(arguments, LagArgument);
            return flag >= 0 && flag == System.Array.LastIndexOf(arguments, LagArgument) && IsOnlineGuest(arguments);
        }

        // 명령행에는 참가 코드를 싣지 않는다. 인터넷 탭만 열고 직접 참가를 기다린다.
        public static bool IsOnlineGuest(string[] arguments)
        {
            int index = System.Array.IndexOf(arguments, OnlineGuestArgument);
            return index >= 0 && index == System.Array.LastIndexOf(arguments, OnlineGuestArgument) &&
                System.Array.IndexOf(arguments, JoinArgument) < 0;
        }

        public const string HostName = "호스트";
        public const string ClientName = "클라이언트";
        public const int HostColor = 0, ClientColor = 7;

        private readonly RoomSession room;
        private readonly bool withDevices;
        private double remaining = 45;
        public bool Waiting { get; private set; }

        public static bool TryReadPort(string[] arguments, out int port)
        {
            port = 0;
            int index = System.Array.IndexOf(arguments, JoinArgument);
            if (index < 0 || index + 1 >= arguments.Length ||
                System.Array.LastIndexOf(arguments, JoinArgument) != index ||
                !int.TryParse(arguments[index + 1], NumberStyles.None, CultureInfo.InvariantCulture, out int value) ||
                value < 1024 || value > 65535) return false;
            port = value;
            return true;
        }

        public LocalPair(RoomSession session, int port, bool withDevices = false)
        {
            room = session;
            this.withDevices = withDevices;
            if (room.State != RoomState.Menu) return;
            // 방장이 0을 넘기면 운영체제가 빈 포트를 할당한다. 열린 소켓을 유지한 채 참가자를 실행한다.
            if (port == 0) room.Host(HostName, HostColor, 0);
            else room.Join(ClientName, ClientColor, port);
            Waiting = room.State == RoomState.Lobby || room.State == RoomState.Connecting;
        }

        public void Advance(double seconds)
        {
            if (!Waiting) return;
            remaining -= seconds;
            if (room.State == RoomState.Connecting && remaining > 0) return;
            if (room.State == RoomState.Lobby && !room.IsOnline)
            {
                if (!room.IsHost)
                {
                    if (!room.Players[room.LocalSlot].Ready) room.ToggleReady();
                }
                else if (room.Count == 2 && room.CanStart)
                {
                    // 모드 선택은 방장에게만 있다. 참가자는 수동 접속과 같은 카드 패킷을 기다린다.
                    if (withDevices) room.StartRace();
                    else room.StartLocalPractice();
                }
                else if (remaining > 0 && room.Count <= 2) return;
            }
            // 대기실에 다시 돌아오면 이후 경기는 방장이 직접 고른다.
            Waiting = false;
        }
    }
}
