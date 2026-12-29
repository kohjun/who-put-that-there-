using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Unity.Networking.Transport;
using Unity.Networking.Transport.Relay;
using Unity.Networking.Transport.Utilities;
using StatusCode = Unity.Networking.Transport.Error.StatusCode;
using SendResult = WhoPutThatThere.RoomOutbox.Result;

namespace WhoPutThatThere
{
    /// <summary>Unity Relay의 DTLS 연결 위에 순서가 보장되는 방 메시지 채널을 구성한다.</summary>
    public sealed partial class RelayRoomTransport : IRoomTransport
    {
        private const int BindTimeoutSeconds = 15;
        private const int ReliableWindow = 128;

        private sealed class Peer
        {
            public int Id;
            public NetworkConnection Connection;
            public RoomOutbox Outbox;
            public int FragmentSize;
            public long CloseAt;
        }

        public bool IsHost { get; }
        public string JoinCode { get; }
        public int Port => 0;
        public event Action<int> Connected;
        public event Action<int, byte[]> Received;
        public event Action<int> Disconnected;

        private NetworkDriver driver;
        private NetworkPipeline pipeline;
        private readonly List<Peer> peers = new List<Peer>(RoomSession.Capacity - 1);
        private int nextId = 1;
        private bool polling, disposed, firstUpdatePending;

        private RelayRoomTransport(bool host, string code)
        {
            IsHost = host;
            JoinCode = code;
        }

        private void InitializeDriver(RelayServerData server)
        {
            var settings = new NetworkSettings();
            try
            {
                settings.WithRelayParameters(ref server);
#if UNITY_EDITOR || WPTT_LOCAL_PLAYER
                // 테스트 두 창의 송신에만 한 번씩 적용한다. 실제 배포 빌드에는 시뮬레이터 설정이 없다.
#if UNITY_EDITOR
                bool simulate = LocalPair.SimulateRelayLag;
#else
                bool simulate = LocalPair.IsLaggedGuest(Environment.GetCommandLineArgs());
#endif
                if (simulate)
                    settings.WithNetworkSimulatorParameters(sendDelayMS: 100, sendJitterMS: 20, sendPacketLossPercent: 1);
#endif
                settings.WithNetworkConfigParameters(receiveQueueCapacity: 512, sendQueueCapacity: 512);
                settings.WithFragmentationStageParameters(RoomOutbox.MaxPayload);
                settings.WithReliableStageParameters(windowSize: ReliableWindow);
                driver = NetworkDriver.Create(settings);
            }
            finally { settings.Dispose(); }

            // 16명분 상태가 한 데이터그램보다 클 수 있으므로 먼저 분할한 뒤 조각별로 순서를 보장한다.
            pipeline = driver.CreatePipeline(typeof(FragmentationPipelineStage), typeof(ReliableSequencedPipelineStage));
            if (IsHost)
            {
                if (driver.Bind(NetworkEndpoint.AnyIpv4) != 0 || driver.Listen() != 0)
                    throw new InvalidOperationException("Relay 호스트를 시작할 수 없습니다.");
            }
            else
            {
                var connection = driver.Connect();
                if (!connection.IsCreated) throw new InvalidOperationException("Relay 호스트에 연결할 수 없습니다.");
                peers.Add(new Peer { Id = 0, Connection = connection });
            }
        }

        private async Task WaitForRelayAsync(CancellationToken token)
        {
            // 할당이 유효하고 실제 Relay 바인딩이 끝난 뒤에만 참가 코드를 공개한다.
            var time = Stopwatch.StartNew();
            while (time.Elapsed.TotalSeconds < BindTimeoutSeconds)
            {
                token.ThrowIfCancellationRequested();
                UpdateDriver();
                var status = driver.GetRelayConnectionStatus();
                if (status == RelayConnectionStatus.Established)
                {
                    // 이 업데이트의 연결 이벤트를 첫 Poll 전에 지우지 않는다.
                    firstUpdatePending = true;
                    return;
                }
                if (status != RelayConnectionStatus.NotEstablished)
                    throw new InvalidOperationException("Relay 할당이 유효하지 않습니다.");
                await Task.Yield();
            }
            throw new TimeoutException();
        }

        private static bool IsDriverError(Exception error) =>
            error is InvalidOperationException or ArgumentException or UnityEngine.UnityException;

        private void UpdateDriver()
        {
            try { driver.ScheduleUpdate().Complete(); }
            catch (Exception error) when (IsDriverError(error))
            {
                throw new InvalidOperationException("Relay 연결을 갱신하지 못했습니다.", error);
            }
            // UDP 소켓 복구가 실패한 경우다. 수신 큐가 잠깐 찬 경우는 신뢰 채널이 복구한다.
            if (driver.ReceiveErrorCode == (int)StatusCode.NetworkSocketError)
                throw new InvalidOperationException("Relay 통신이 중단됐습니다. 인터넷 연결을 확인하세요.");
        }

        public void Poll()
        {
            if (disposed || polling) return;
            polling = true;
            try
            {
                if (!firstUpdatePending) UpdateDriver();
                firstUpdatePending = false;
                if (driver.GetRelayConnectionStatus() != RelayConnectionStatus.Established)
                    throw new InvalidOperationException("Relay 연결이 끊겼습니다. 방을 다시 열거나 새 코드로 참가하세요.");

                if (IsHost) Accept();
                for (int i = 0; !disposed && i < peers.Count;)
                {
                    Peer peer = peers[i];
                    if (Pump(peer))
                    {
                        i++;
                        continue;
                    }
                    if (disposed) return;
                    peers.RemoveAt(i);
                    driver.Disconnect(peer.Connection);
                    Disconnected?.Invoke(peer.Id);
                }
            }
            finally { polling = false; }
        }

        private void Accept()
        {
            while (!disposed)
            {
                var connection = driver.Accept();
                if (!connection.IsCreated) break;
                if (peers.Count >= RoomSession.Capacity - 1)
                {
                    driver.Disconnect(connection);
                    continue;
                }
                var peer = new Peer { Id = nextId++, Connection = connection };
                peers.Add(peer);
                ConnectPeer(peer);
            }
        }

        private void ConnectPeer(Peer peer)
        {
            // 연결 직후 Hello 패킷을 보낼 수 있도록 이벤트보다 먼저 대기열을 준비한다.
            peer.FragmentSize = driver.GetMaxSupportedMessageSize(peer.Connection) - driver.MaxHeaderSize(pipeline);
            if (peer.FragmentSize <= 0)
            {
                Close(peer.Id);
                return;
            }
            peer.Outbox = new RoomOutbox(payload => Transmit(peer, payload));
            Connected?.Invoke(peer.Id);
        }

        private bool Pump(Peer peer)
        {
            // 종료된 연결에는 재전송하지 않지만 종료 직전 수신된 거절 사유까지 읽는다.
            if (peer.CloseAt != 0 && Stopwatch.GetTimestamp() >= peer.CloseAt) return false;
            if (peer.Outbox != null && driver.GetConnectionState(peer.Connection) == NetworkConnection.State.Connected &&
                !peer.Outbox.Flush()) return false;
            while (!disposed)
            {
                var kind = driver.PopEventForConnection(peer.Connection, out var reader, out var channel);
                if (kind == NetworkEvent.Type.Empty)
                    return driver.GetConnectionState(peer.Connection) != NetworkConnection.State.Disconnected;
                if (kind == NetworkEvent.Type.Disconnect) return false;
                if (peer.CloseAt != 0) continue;

                if (kind == NetworkEvent.Type.Connect && peer.Outbox == null)
                {
                    ConnectPeer(peer);
                }
                else if (kind == NetworkEvent.Type.Data)
                {
                    if (peer.Outbox == null || channel != pipeline || reader.Length <= 0 ||
                        reader.Length > RoomOutbox.MaxPayload)
                    {
                        Close(peer.Id);
                        continue;
                    }
                    var payload = new byte[reader.Length];
                    reader.ReadBytes(payload.AsSpan());
                    if (reader.HasFailedReads) return false;
                    Received?.Invoke(peer.Id, payload);
                }
            }
            return false;
        }

        public bool Send(int peer, byte[] payload)
        {
            if (disposed) return false;
            foreach (var link in peers)
                if (link.Id == peer)
                    return link.CloseAt == 0 && link.Outbox != null && link.Outbox.Send(payload);
            return false;
        }

        private SendResult Transmit(Peer peer, byte[] payload)
        {
            try
            {
                var connection = peer.Connection;
                int code = driver.BeginSend(pipeline, connection, out var writer, payload.Length);
                if (code == (int)StatusCode.NetworkSendQueueFull) return SendResult.Busy;
                if (code != (int)StatusCode.Success) return SendResult.Failed;

                // BeginSend가 확보한 버퍼는 반드시 한 번만 EndSend 또는 AbortSend로 돌려준다.
                bool fragmented = payload.Length > peer.FragmentSize;
                int before = 0;
                bool written = false;
                try
                {
                    if (fragmented) before = driver.GetConnectionStatistics(connection).Reliable.PacketsSent;
                    written = writer.WriteBytes(payload.AsSpan());
                }
                finally { if (!written) driver.AbortSend(writer); }
                if (!written) return SendResult.Failed;

                int sent = driver.EndSend(writer);
                if (sent == payload.Length) return SendResult.Sent;
                if (sent != (int)StatusCode.NetworkSendQueueFull) return SendResult.Failed;

                // UTP 2.7.5는 큰 메시지의 모든 조각을 신뢰 채널에 저장한 뒤에도
                // 하위 UDP 큐 포화를 보고할 수 있다. 이 경우 재전송은 UTP에 맡겨 중복을 막는다.
                if (fragmented)
                {
                    int accepted = unchecked(driver.GetConnectionStatistics(connection).Reliable.PacketsSent - before);
                    int fragments = (payload.Length + peer.FragmentSize - 1) / peer.FragmentSize;
                    if (accepted == fragments) return SendResult.Sent;
                }
                return SendResult.Busy;
            }
            catch (Exception error) when (IsDriverError(error))
            {
                return SendResult.Failed;
            }
        }

        public void Close(int peer)
        {
            // 거절 사유를 전송하고 재전송할 시간을 잠시 준다. 추가 입력은 즉시 차단한다.
            foreach (var link in peers)
                if (link.Id == peer && link.CloseAt == 0)
                    link.CloseAt = Stopwatch.GetTimestamp() + Stopwatch.Frequency / 2;
        }

        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            try
            {
                if (!driver.IsCreated) return;
                foreach (var link in peers)
                    driver.Disconnect(link.Connection);
                // 마지막 Disconnect 이벤트 안에서 Dispose가 호출되면 목록이 이미 비어 있을 수 있다.
                if (driver.Bound) driver.ScheduleUpdate().Complete();
            }
            catch (Exception error) when (IsDriverError(error))
            {
                UnityEngine.Debug.LogWarning("Relay 종료 알림을 보내지 못했습니다.");
            }
            finally
            {
                peers.Clear();
                Connected = null;
                Received = null;
                Disconnected = null;
                if (driver.IsCreated) driver.Dispose();
            }
        }
    }
}
