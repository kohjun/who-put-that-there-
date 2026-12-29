using System;
using System.Globalization;

namespace WhoPutThatThere
{
    // Steam은 초대 전달만 맡는다. 방 생성, 인증과 참가는 사용자가 기존 메뉴에서 실행한다.
    public interface ISteamLobby
    {
        bool OverlayEnabled { get; }
        void CreatePrivate(Action<ulong> done);
        void Join(ulong lobby, Action<ulong> done);
        void SetMemberCode(ulong lobby, string code);
        string OwnerCode(ulong lobby);
        void ShowFriends(ulong lobby);
        void Leave(ulong lobby);
    }

    public sealed class SteamParty : IDisposable
    {
        public const string IdFile = "WpttSteamAppId.txt";
        public static readonly string DataKey = "wptt_" + RoomProtocol.Version.ToString("X8");
        private const int Timeout = 12;
        private readonly ISteamLobby api;
        private ulong pending, active;
        private string sharedCode;
        private int generation;
        private bool reading, disposed;
        private double deadline, nextRead, hideNotice;
        public bool Offered => pending != 0;
        public bool Busy { get; private set; }
        public string Notice { get; private set; }
        public bool CanInvite => !disposed && api.OverlayEnabled;

        public SteamParty(ISteamLobby api) => this.api = api ?? throw new ArgumentNullException(nameof(api));

        public static bool TryAppId(string value, out uint id)
        {
            id = 0;
            // 예제 앱과 연결되는 실수를 방지한다.
            string digits = value?.Trim();
            if (string.IsNullOrEmpty(digits) || digits[0] == '0' ||
                !uint.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out uint parsed) ||
                parsed == 0 || parsed == 480 || parsed == uint.MaxValue) return false;
            id = parsed;
            return true;
        }

        // Steam 클라이언트가 넘겨 주는 비공개 로비 번호만 허용한다. 실제 코드와 사용자명은 인자로 받지 않는다.
        public static bool TryLaunch(string[] args, out ulong lobby)
        {
            lobby = 0;
            if (args == null) return false;
            ulong found = 0;
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] != "+connect_lobby") continue;
                if (found != 0 || ++i == args.Length || !ulong.TryParse(args[i], NumberStyles.None,
                    CultureInfo.InvariantCulture, out found) || found == 0) return false;
            }
            lobby = found;
            return found != 0;
        }

        private static bool HostOpen(RoomSession room) =>
            room != null && room.State == RoomState.Lobby && room.IsOnline && room.IsHost &&
            room.Count < RoomSession.Capacity;

        private static bool InMenu(RoomSession room) => room != null && room.State == RoomState.Menu && !room.Busy;

        public void Offer(ulong lobby, double now)
        {
            if (disposed || lobby == 0 || active != 0 || Busy) return;
            pending = lobby;
            Notice = null;
            deadline = now + 120;
        }

        public void Invite(RoomSession room, double now)
        {
            if (disposed || Busy || !HostOpen(room)) return;
            if (!CanInvite)
            {
                Notice = "Steam 오버레이를 확인하세요.";
                hideNotice = now + 5;
                return;
            }
            Notice = null;
            if (active != 0 && !reading && sharedCode == room.JoinCode)
            {
                api.ShowFriends(active);
                return;
            }
            Reset();
            int request = generation;
            sharedCode = room.JoinCode;
            Busy = true;
            deadline = now + Timeout;
            api.CreatePrivate(lobby =>
            {
                if (!Current(request, lobby)) return;
                if (!HostOpen(room) || room.JoinCode != sharedCode || !CanInvite)
                {
                    api.Leave(lobby);
                    Reset();
                    return;
                }
                active = lobby;
                Busy = false;
                // 멤버에게만 보이는 값으로 전달하고 공개 상태나 실행 인자에는 쓰지 않는다.
                api.SetMemberCode(lobby, sharedCode);
                api.ShowFriends(lobby);
            });
        }

        public void ReadInvite(RoomSession room, double now)
        {
            if (disposed || Busy || !Offered || !InMenu(room)) return;
            if (now >= deadline) { Reset("초대가 만료됐어요."); return; }
            ulong expected = pending;
            Reset();
            int request = generation;
            Busy = reading = true;
            deadline = now + Timeout;
            api.Join(expected, lobby =>
            {
                if (!Current(request, lobby)) return;
                if (lobby != expected || !InMenu(room))
                {
                    api.Leave(lobby);
                    Reset();
                    return;
                }
                active = lobby;
                nextRead = 0;
            });
        }

        private bool Current(int request, ulong lobby)
        {
            // 다른 방에 들어간 뒤 도착한 응답은 즉시 정리한다.
            if (disposed || request != generation || !Busy)
            {
                if (lobby != 0 && lobby != active) api.Leave(lobby);
                return false;
            }
            if (lobby != 0) return true;
            Reset("Steam 초대에 실패했어요. 참가 코드를 사용하세요.");
            return false;
        }

        // 초대 수락 후에도 참가 코드 입력란만 채운다. Steam의 멤버 데이터가 뒤늦게 도착할 수 있다.
        public string Poll(RoomSession room, double now)
        {
            if (disposed) return null;
            if (Notice != null)
            {
                if (hideNotice == 0) hideNotice = now + 5;
                if (now >= hideNotice) Notice = null;
            }
            if (sharedCode != null && (!HostOpen(room) || room.JoinCode != sharedCode) ||
                reading && !InMenu(room) || Offered && room != null && !InMenu(room))
                Reset();
            else if ((Busy || Offered) && now >= deadline)
                Reset("초대가 만료됐어요. 다시 요청하세요.");
            else if (reading && active != 0 && now >= nextRead)
            {
                nextRead = now + .25;
                if (RoomInvite.TryRead(api.OwnerCode(active), out string code))
                {
                    Reset();
                    return code;
                }
            }
            return null;
        }

        private void Reset(string message = null)
        {
            generation++;
            if (active != 0) api.Leave(active);
            active = pending = 0;
            sharedCode = null;
            Busy = reading = false;
            hideNotice = 0;
            Notice = message;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            Reset();
        }
    }
}
