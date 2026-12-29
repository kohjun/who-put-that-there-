using System;
using System.Threading;
using System.Threading.Tasks;
using Unity.Networking.Transport.Relay;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;

namespace WhoPutThatThere
{
    public sealed partial class RelayRoomTransport
    {
        // 초기화·로그인은 서비스 자체의 단일 작업이다. 사용자가 취소 후 다시 눌러도 중복 로그인하지 않는다.
        private static Task initializing, signingIn;

        public static Task<RelayRoomTransport> CreateAsync(CancellationToken cancellationToken = default) =>
            OpenAsync(true, null, cancellationToken);

        public static Task<RelayRoomTransport> JoinAsync(string code, CancellationToken cancellationToken = default) =>
            OpenAsync(false, code, cancellationToken);

        private static Task Initialize()
        {
            if (UnityServices.State == ServicesInitializationState.Initialized) return Task.CompletedTask;
            if (initializing != null && !initializing.IsCompleted) return initializing;
            var options = new InitializationOptions();
#if WPTT_LOCAL_PLAYER && UNITY_STANDALONE && !UNITY_EDITOR
            // 같은 PC의 에디터와 참가자 창에서 익명 인증 토큰을 공유하지 않는다.
            if (LocalPair.IsOnlineGuest(Environment.GetCommandLineArgs())) options.SetProfile("wptt-pair-guest");
#endif
            return initializing = UnityServices.InitializeAsync(options);
        }

        private static Task SignIn()
        {
            if (AuthenticationService.Instance.IsAuthorized) return Task.CompletedTask;
            if (signingIn != null && !signingIn.IsCompleted) return signingIn;
            return signingIn = AuthenticationService.Instance.SignInAnonymouslyAsync();
        }

        // 인터넷 방을 명시적으로 선택한 경우에만 UGS를 초기화한다.
        internal static async Task<RelayRoomTransport> OpenAsync(bool host, string code, CancellationToken token,
            Action<string> report = null, string isolatedProfile = null)
        {
            token.ThrowIfCancellationRequested();
            if (!host && !RoomInvite.TryRead(code, out code))
                throw new InvalidOperationException("참가 코드의 영문과 숫자를 확인하세요.");
            if (!RoomInvite.HasProject(Application.cloudProjectId))
                throw new InvalidOperationException("이 빌드에는 Unity Cloud 연결이 없습니다. 방장에게 UGS 빌드 ZIP을 받아 주세요.");

            var failure = "Unity 서비스 초기화에 실패했습니다. 프로젝트 연결과 인터넷을 확인하세요.";
            RelayRoomTransport room = null;
            try
            {
                report?.Invoke("Unity Gaming Services를 시작하고 있어요.");
                // 같은 에디터에서 두 참가자를 검증할 때도 기본 로그인 상태나 토큰은 바꾸지 않는다.
                var separate = isolatedProfile == null ? null : UnityServices.CreateServices();
                if (separate == null) await Initialize();
                else await separate.InitializeAsync(new InitializationOptions().SetProfile(isolatedProfile));
                token.ThrowIfCancellationRequested();

                report?.Invoke("익명 플레이어 인증을 확인하고 있어요.");
                failure = "플레이어 인증에 실패했습니다. 인터넷과 Unity Authentication 설정을 확인하세요.";
                if (separate == null) await SignIn();
                else await separate.GetAuthenticationService().SignInAnonymouslyAsync();
                token.ThrowIfCancellationRequested();

                var relayService = separate == null ? RelayService.Instance : separate.GetRelayService();
                RelayServerData server;
                if (host)
                {
                    report?.Invoke("Relay 서버를 선택하고 방을 만들고 있어요.");
                    failure = "온라인 방을 만들지 못했습니다. Relay 설정과 인터넷을 확인하세요.";
                    var allocation = await relayService.CreateAllocationAsync(RoomSession.Capacity - 1);
                    token.ThrowIfCancellationRequested();
                    report?.Invoke("참가 코드를 발급받고 있어요.");
                    failure = "참가 코드를 발급받지 못했습니다. 다시 방을 만들어 주세요.";
                    code = await relayService.GetJoinCodeAsync(allocation.AllocationId);
                    token.ThrowIfCancellationRequested();
                    if (!RoomInvite.TryRead(code, out code)) throw new InvalidOperationException();
                    server = AllocationUtils.ToRelayServerData(allocation, "dtls");
                }
                else
                {
                    report?.Invoke("참가 코드로 친구의 방을 찾고 있어요.");
                    failure = "온라인 방에 참가하지 못했습니다. 참가 코드와 남은 자리를 확인하세요.";
                    var allocation = await relayService.JoinAllocationAsync(code);
                    token.ThrowIfCancellationRequested();
                    server = AllocationUtils.ToRelayServerData(allocation, "dtls");
                }
                report?.Invoke("Relay 보안 연결을 확인하고 있어요.");
                failure = "Relay 연결에 실패했습니다. 네트워크의 UDP 허용 여부를 확인하세요.";
                if (server.IsSecure != 1 || server.IsWebSocket != 0) throw new InvalidOperationException();
                room = new RelayRoomTransport(host, code);
                room.InitializeDriver(server);
                await room.WaitForRelayAsync(token);
                token.ThrowIfCancellationRequested();
                return room;
            }
            catch (Exception error)
            {
                room?.Dispose();
                token.ThrowIfCancellationRequested();
                // 서비스 응답에 포함된 코드·인증 정보는 화면이나 로그로 전달하지 않는다.
                if (error is RelayServiceException relay)
                    failure = relay.Reason switch
                    {
                        RelayExceptionReason.JoinCodeNotFound or RelayExceptionReason.AllocationNotFound
                            or RelayExceptionReason.Gone =>
                            "참가 코드가 유효하지 않거나 방이 닫혔습니다. 새 코드를 확인하세요.",
                        RelayExceptionReason.InactiveProject or RelayExceptionReason.Forbidden =>
                            "Unity Cloud 프로젝트 연결과 Relay 활성화 상태를 확인하세요.",
                        RelayExceptionReason.Unauthorized => "인증을 확인할 수 없습니다. 인터넷 연결을 확인하고 다시 시도하세요.",
                        RelayExceptionReason.PaymentRequired => "프로젝트 소유자가 Relay 사용량과 결제 설정을 확인해야 합니다.",
                        RelayExceptionReason.RateLimited => "접속 요청이 너무 많습니다. 잠시 후 다시 시도하세요.",
                        RelayExceptionReason.NoSuitableRelay or RelayExceptionReason.ServiceUnavailable =>
                            "현재 사용할 수 있는 Relay 서버가 없습니다. 잠시 후 다시 시도하세요.",
                        RelayExceptionReason.NetworkError or RelayExceptionReason.RequestTimeOut
                            or RelayExceptionReason.GatewayTimeout =>
                            "Relay 응답이 없습니다. 인터넷 연결을 확인하고 다시 시도하세요.",
                        _ => failure
                    };
                throw new InvalidOperationException(failure);
            }
        }
    }
}
