using System;

namespace WhoPutThatThere
{
    /// <summary>순서가 보장된 메시지 단위 전송. 이벤트는 Poll에서만 전달하며 참가자가 보는 호스트 ID는 0이다.</summary>
    public interface IRoomTransport : IDisposable
    {
        int Port { get; }
        event Action<int> Connected;
        event Action<int, byte[]> Received;
        event Action<int> Disconnected;

        void Poll();
        bool Send(int peer, byte[] payload);
        void Close(int peer);
    }
}
