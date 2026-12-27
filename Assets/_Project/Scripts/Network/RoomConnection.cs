using System;
using System.Threading;
using System.Threading.Tasks;

namespace WhoPutThatThere
{
    // UGS 요청은 호출 도중 취소를 지원하지 않을 수 있다. 현재 요청의 결과만 방에 연결한다.
    public sealed partial class RoomSession
    {
        public const double ServiceTimeout = 45;
        private CancellationTokenSource opening;
        private double serviceElapsed;
        public bool Busy => opening != null;
        public string ConnectionStatus { get; private set; } = string.Empty;

        public async Task ConnectOnlineAsync(bool host, string name, int shade,
            Func<CancellationToken, Action<string>, Task<(IRoomTransport Link, string Code)>> open)
        {
            if (Busy || State != RoomState.Menu) return;
            if (!RoomProtocol.ValidName(name?.Trim()) || (uint)shade >= Capacity)
            {
                Message = "닉네임과 색상을 확인하세요. 한글, 영숫자, 공백, - 또는 _ 로 1~12자까지 입력하세요.";
                return;
            }
            Message = string.Empty;
            using var request = new CancellationTokenSource();
            opening = request;
            serviceElapsed = 0;
            void Report(string status)
            {
                if (opening == request) ConnectionStatus = status;
            }

            try
            {
                var result = await open(request.Token, Report);
                if (opening != request)
                {
                    result.Link?.Dispose();
                    return;
                }
                opening = null;
                ConnectionStatus = string.Empty;
                OpenOnline(result.Link, host, result.Code, name, shade);
            }
            catch (Exception error)
            {
                // 취소된 이전 요청은 새 방의 메시지와 연결을 건드리지 않는다.
                if (opening != request) return;
                Message = error switch
                {
                    InvalidOperationException => error.Message,
                    OperationCanceledException or TimeoutException => "인터넷 방 연결 시간이 초과되었습니다. 다시 시도하세요.",
                    _ => "온라인 연결 실패. Unity Services 설정과 인터넷 연결을 확인하세요."
                };
            }
            finally
            {
                if (opening == request)
                {
                    opening = null;
                    ConnectionStatus = string.Empty;
                }
            }
        }

        private void CancelOpening()
        {
            var request = opening;
            opening = null;
            ConnectionStatus = string.Empty;
            request?.Cancel();
        }
    }
}
