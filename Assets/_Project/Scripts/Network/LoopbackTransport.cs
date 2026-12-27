using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;

namespace WhoPutThatThere
{
    /// <summary>같은 PC에서만 쓰는 TCP 전송 계층. 모든 호출과 이벤트는 Poll을 부르는 스레드에 속한다.</summary>
    public sealed class LoopbackTransport : IRoomTransport
    {
        private const int MaxPeers = 20;
        private const int MaxPayload = 4096;
        private const int HeaderSize = 2;

        private sealed class Peer
        {
            public readonly int Id;
            public readonly Socket Socket;
            public readonly byte[] Header = new byte[HeaderSize];
            public readonly byte[] Outbox = new byte[32 * 1024];
            public byte[] Body;
            public int Read;
            public int Pending;
            public bool Ready;
            public bool Closing;
            public long CloseDeadline;

            public Peer(int id, Socket socket)
            {
                Id = id;
                Socket = socket;
                Socket.Blocking = false;
                Socket.NoDelay = true;
            }
        }

        private readonly List<Peer> peers = new List<Peer>(MaxPeers);
        private readonly Socket listener;
        private int nextId = 1;
        private bool disposed;
        private bool polling;

        public int Port { get; }
        public event Action<int> Connected;
        public event Action<int, byte[]> Received;
        public event Action<int> Disconnected;

        private LoopbackTransport(int port, Socket listener = null)
        {
            Port = port;
            this.listener = listener;
        }

        public static LoopbackTransport Listen(int port)
        {
            var endpoint = new IPEndPoint(IPAddress.Loopback, port);
            var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            try
            {
                socket.Blocking = false;
                socket.Bind(endpoint);
                socket.Listen(MaxPeers);
                return new LoopbackTransport(((IPEndPoint)socket.LocalEndPoint).Port, socket);
            }
            catch
            {
                socket.Dispose();
                throw;
            }
        }

        public static LoopbackTransport Connect(int port)
        {
            if (port == 0) throw new ArgumentOutOfRangeException(nameof(port));
            var endpoint = new IPEndPoint(IPAddress.Loopback, port);
            var transport = new LoopbackTransport(port);
            var socket = new Socket(AddressFamily.InterNetwork, SocketType.Stream, ProtocolType.Tcp);
            try
            {
                var host = new Peer(0, socket);
                transport.peers.Add(host);
                try { socket.Connect(endpoint); }
                catch (SocketException ex)
                {
                    // 즉시 실패해도 호출자가 이벤트를 구독한 뒤 Poll에서 한 번만 알린다.
                    host.Closing = !IsPending(ex.SocketErrorCode);
                }
                return transport;
            }
            catch
            {
                socket.Dispose();
                throw;
            }
        }

        private static bool IsPending(SocketError error) =>
            error == SocketError.WouldBlock || error == SocketError.InProgress ||
            error == SocketError.AlreadyInProgress;

        // 두 바이트 길이(상위 바이트 먼저) 다음에 본문이 온다. 버퍼가 꽉 차면 호출자에게 거절을 알린다.
        public bool Send(int peer, byte[] payload)
        {
            if (payload == null || payload.Length == 0 || payload.Length > MaxPayload) return false;
            foreach (var link in peers)
            {
                if (link.Id != peer) continue;
                int end = link.Pending + HeaderSize + payload.Length;
                if (!link.Ready || link.Closing || end > link.Outbox.Length) return false;
                link.Outbox[link.Pending] = (byte)(payload.Length >> 8);
                link.Outbox[link.Pending + 1] = (byte)(payload.Length & 255);
                Buffer.BlockCopy(payload, 0, link.Outbox, link.Pending + HeaderSize, payload.Length);
                link.Pending = end;
                return true;
            }
            return false;
        }

        public void Close(int peer)
        {
            foreach (var link in peers)
            {
                if (link.Id != peer || link.Closing) continue;
                // 입장 거절 사유 등 마지막 응답을 보낼 시간을 주되 느린 상대를 무한정 기다리지 않는다.
                link.Closing = true;
                link.CloseDeadline = Stopwatch.GetTimestamp() + Stopwatch.Frequency;
                return;
            }
        }

        public void Poll()
        {
            if (disposed || polling) return;
            polling = true;
            try
            {
                if (listener != null) AcceptPeers();
                for (int i = 0; !disposed && i < peers.Count;)
                {
                    var link = peers[i];
                    if (Pump(link))
                    {
                        i++;
                        continue;
                    }
                    if (disposed) return;
                    peers.RemoveAt(i);
                    link.Socket.Dispose();
                    Disconnected?.Invoke(link.Id);
                }
            }
            finally { polling = false; }
        }

        private void AcceptPeers()
        {
            // 한 프레임의 신규 연결 처리량과 전체 소켓 수를 모두 제한한다.
            for (int i = 0; i < MaxPeers && listener.Poll(0, SelectMode.SelectRead); i++)
            {
                Socket socket = null;
                try
                {
                    socket = listener.Accept();
                    if (peers.Count == MaxPeers) continue;
                    peers.Add(new Peer(nextId++, socket));
                    socket = null; // 이제 peers가 소켓을 관리한다.
                }
                catch (SocketException) { break; }
                finally { socket?.Dispose(); }
            }
        }

        private bool Pump(Peer link)
        {
            if (!link.Ready)
            {
                if (link.Closing) return false;
                if (link.Id == 0)
                {
                    try
                    {
                        if (link.Socket.Poll(0, SelectMode.SelectError)) return false;
                        if (!link.Socket.Poll(0, SelectMode.SelectWrite)) return true;
                        if ((int)link.Socket.GetSocketOption(SocketOptionLevel.Socket, SocketOptionName.Error) != 0)
                            return false;
                    }
                    catch (SocketException) { return false; }
                }
                link.Ready = true;
                Connected?.Invoke(link.Id);
            }

            // TCP는 헤더와 본문을 임의로 나눠 전달한다. 완성된 프레임만 넘기고 나머지는 다음 Poll로 넘긴다.
            for (int i = 0; i < 64 && !disposed && !link.Closing; i++)
            {
                byte[] target = link.Body ?? link.Header;
                int read = link.Socket.Receive(target, link.Read, target.Length - link.Read,
                    SocketFlags.None, out SocketError error);
                if (IsPending(error)) break;
                if (error != SocketError.Success || read == 0) return false;
                link.Read += read;
                if (link.Read != target.Length) continue;
                link.Read = 0;
                if (link.Body == null)
                {
                    int size = (target[0] << 8) | target[1];
                    if (size == 0 || size > MaxPayload) return false;
                    link.Body = new byte[size];
                }
                else
                {
                    link.Body = null;
                    Received?.Invoke(link.Id, target);
                }
            }
            if (disposed) return false;

            if (link.Pending > 0)
            {
                int sent = link.Socket.Send(link.Outbox, 0, link.Pending, SocketFlags.None, out SocketError error);
                if (error == SocketError.Success)
                {
                    link.Pending -= sent;
                    if (link.Pending > 0)
                        Buffer.BlockCopy(link.Outbox, sent, link.Outbox, 0, link.Pending);
                }
                else if (!IsPending(error)) return false;
            }
            return !link.Closing || (link.Pending > 0 && Stopwatch.GetTimestamp() < link.CloseDeadline);
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            listener?.Dispose();
            foreach (var link in peers) link.Socket.Dispose();
            peers.Clear();
        }
    }
}
