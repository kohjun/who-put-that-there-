using System;
using System.Collections.Generic;
using System.IO;
using System.Net.Sockets;

namespace WhoPutThatThere
{
    // 방 수명과 권한을 관리한다. 씬과 Unity 시간에 의존하지 않아 실제 소켓으로 독립 시험할 수 있다.
    public sealed partial class RoomSession : IDisposable
    {
        public const int Capacity = 16;
        public const int TickRate = 30;
        public const int SnapshotInterval = 2;
        public RoomPlayer[] Players { get; } = new RoomPlayer[Capacity];
        public int Count { get; private set; }
        public RoomState State { get; private set; }
        public bool IsHost { get; private set; }
        public int LocalSlot { get; private set; } = -1;
        public int Port => transport?.Port ?? 0;
        public string Message { get; private set; }
        public int[] Standings { get; private set; } = Array.Empty<int>();
        public int RaceId { get; private set; }
        public int SnapshotTick { get; private set; }
        public RoomTiming Timing { get; } = new RoomTiming();
        public int FinishCount { get; private set; }

        public int ReadyCount
        {
            get
            {
                int ready = 0;
                foreach (var player in Players)
                    if (player != null && player.Ready) ++ready;
                return ready;
            }
        }

        public bool CanStart => IsHost && State == RoomState.Lobby && Count >= 2 && ReadyCount == Count;

        public string JoinCode { get; private set; } = string.Empty;
        public bool IsOnline => JoinCode.Length != 0;
        private IRoomTransport transport;
        private readonly Dictionary<int, double> lastSeen = new Dictionary<int, double>();
        private readonly MemoryStream output = new MemoryStream(2048);
        private readonly BinaryWriter writer;
        private readonly MemoryStream incoming = new MemoryStream(2048);
        private readonly BinaryReader packetReader;
        private string nickname;
        private int color;
        private bool requestedReady;
        private int publishedFinishes;
        private double now, heartbeat;

        public RoomSession(int seed) : this() => random = new Random(seed);

        public RoomSession()
        {
            writer = new BinaryWriter(output, RoomProtocol.Utf8, true);
            packetReader = new BinaryReader(incoming, RoomProtocol.Utf8, true);
            skyField = field;
            specs = localSpecs;
            for (int i = 0; i < specs.Length; i++) specs[i] = DeviceSpec.Default((DeviceKind)i);
        }

        public byte SelectedOutfit { get; private set; }

        public bool SelectOutfit(byte style)
        {
            if (Busy || State != RoomState.Menu || !RoomOutfit.IsValid(style)) return false;
            SelectedOutfit = style;
            return true;
        }

        public void Host(string name, int shade, int port) => Open(true, name, shade, port);
        public void Join(string name, int shade, int port) => Open(false, name, shade, port);

        private void Open(bool host, string name, int shade, int port)
        {
            if (Busy || State != RoomState.Menu) return;
            nickname = name?.Trim();
            color = shade;
            if (!RoomProtocol.ValidName(nickname) || shade < 0 || shade >= Capacity)
            {
                Message = "닉네임은 한글, 영숫자, 공백, - 또는 _ 로 1~12자까지 입력하세요.";
                return;
            }
            if ((port < 1024 || port > 65535) && !(host && port == 0))
            {
                Message = "포트는 1024~65535 사이로 입력하세요.";
                return;
            }
            try
            {
                transport = host ? LoopbackTransport.Listen(port) : LoopbackTransport.Connect(port);
            }
            catch (SocketException)
            {
                Leave(host ? "방을 열 수 없습니다. 다른 포트를 선택하세요." : "연결할 수 없습니다. 방과 포트를 확인하세요.");
                return;
            }

            Attach(host);
        }

        // UGS 초기화와 릴레이 연결은 Unity 어댑터에서 완료한다. 이후에는 같은 방 규칙을 쓴다.
        public void OpenOnline(IRoomTransport link, bool host, string code, string name, int shade)
        {
            if (Busy || State != RoomState.Menu || link == null || !RoomInvite.TryRead(code, out code) ||
                !RoomProtocol.ValidName(name?.Trim()) || (uint)shade >= Capacity)
            {
                link?.Dispose();
                Message = "닉네임 또는 방 정보를 확인하세요.";
                return;
            }
            nickname = name.Trim();
            color = shade;
            JoinCode = code;
            transport = link;
            Attach(host);
        }

        private void Attach(bool host)
        {
            Message = string.Empty;
            IsHost = host;
            transport.Connected += Connected;
            transport.Received += Receive;
            transport.Disconnected += Disconnected;
            if (host)
            {
                LocalSlot = 0;
                Players[0] = new RoomPlayer { Name = nickname, Color = color, Outfit = SelectedOutfit, Ready = true };
                Count = 1;
                State = RoomState.Lobby;
            }
            else
            {
                lastSeen[0] = now;
                State = RoomState.Connecting;
            }
        }

        public void Leave(string reason = "")
        {
            CancelOpening();
            transport?.Dispose();
            transport = null;
            lastSeen.Clear();
            field = skyField;
            IsLab = false;
            Layout = null;
            Power = LandmarkPower.Wings;
            ClearBuild();
            specs = localSpecs;
            Options = MatchOptions.Default;
            Array.Clear(Players, 0, Players.Length);
            Standings = Array.Empty<int>();
            State = RoomState.Menu;
            IsHost = IsMatch = false;
            Report = null;
            JoinCode = string.Empty;
            Round = 0;
            deadline = 0;
            LocalSlot = -1;
            Count = RaceId = 0;
            ResetRoundRecords();
            now = heartbeat = 0;
            Message = reason;
        }

        public void Dispose()
        {
            Leave();
            packetReader.Dispose();
            incoming.Dispose();
            writer.Dispose();
            output.Dispose();
        }

        public void Poll(double elapsed)
        {
            if (Busy)
            {
                serviceElapsed += elapsed;
                if (serviceElapsed >= ServiceTimeout)
                    Leave("인터넷 방 연결 시간이 초과되었습니다. 인터넷과 서비스 설정을 확인하세요.");
                return;
            }
            if (transport == null) return;
            now += elapsed;
            AdvanceMatch();
            try { transport.Poll(); }
            catch (InvalidOperationException e) when (IsOnline) { Leave(e.Message); }
            catch (SocketException) { Leave("통신 오류가 발생했습니다."); }

            if (transport == null || now < heartbeat) return;
            heartbeat = now + 1;
            SyncBuildClock();
            foreach (var pair in lastSeen)
            {
                bool pending = IsHost ? SlotOf(pair.Key) < 0 : State == RoomState.Connecting;
                if (now - pair.Value > (pending ? (IsOnline ? 15 : 5) : 12))
                    transport.Close(pair.Key);
                else if (!pending)
                    Send(pair.Key, new[] { (byte)Packet.Heartbeat });
            }
        }

        private void Connected(int peer)
        {
            lastSeen[peer] = now;
            if (IsHost) return;
            Begin(Packet.Hello);
            writer.Write(RoomProtocol.Version);
            writer.Write(nickname);
            writer.Write((byte)color);
            writer.Write(SelectedOutfit);
            Send(0, output.ToArray());
        }

        private void Disconnected(int peer)
        {
            lastSeen.Remove(peer);
            if (!IsHost)
            {
                Leave(State != RoomState.Connecting ? "방장과 연결이 끊겼습니다." :
                    IsOnline ? "온라인 방 연결을 확인하세요." : "방에 연결하지 못했습니다. 포트를 확인하세요.");
                return;
            }
            int slot = SlotOf(peer);
            if (slot < 0) return;
            // 스냅샷 사이에 완주하고 퇴장하면 기존 명단으로 등수를 먼저 알린 후 슬롯을 비운다.
            if (State == RoomState.Racing && Count > 2 && Players[slot].FinishPlace > publishedFinishes)
                SendRoster(slot);
            if (State == RoomState.Racing && IsMatch)
            {
                // 참가자 명단에서는 즉시 빼되, 이미 정해진 순위·함정 귀속과 선두 기준은 남긴다.
                departures ??= new ScoreRules.Entry[Capacity];
                departures[slot] = new ScoreRules.Entry(Players[slot]);
            }
            Players[slot] = null;
            Count--;
            if (Count == 1 && State != RoomState.Lobby) ReturnToLobby();
            else
            {
                SendRoster();
                CheckBuildEnd();
            }
        }

        private int SlotOf(int peer)
        {
            for (int i = 1; i < Capacity; ++i)
                if (Players[i]?.Peer == peer) return i;
            return -1;
        }

        private void Begin(Packet kind)
        {
            output.SetLength(0);
            writer.Write((byte)kind);
        }

        private void Send(int peer, byte[] bytes)
        {
            if (!transport.Send(peer, bytes)) transport.Close(peer);
        }

        private void Broadcast(byte[] bytes)
        {
            for (int i = 1; i < Capacity; ++i)
                if (Players[i] != null) Send(Players[i].Peer, bytes);
        }

        private void Receive(int peer, byte[] bytes)
        {
            try
            {
                if (bytes.Length == 0 || bytes.Length > RoomOutbox.MaxPayload) throw new InvalidDataException();
                if (bytes[0] == (byte)Packet.Snapshot || bytes[0] == (byte)Packet.Input)
                {
                    // 숫자만 담는 고빈도 메시지에 한해 세션당 하나의 판독기를 재사용한다.
                    // 이전 패킷의 끝부분이 짧은 패킷에 섞이지 않게 길이까지 초기화한다.
                    incoming.SetLength(0);
                    incoming.Write(bytes, 0, bytes.Length);
                    incoming.Position = 0;
                    Dispatch(peer, packetReader);
                }
                else
                {
                    using var reader = new BinaryReader(new MemoryStream(bytes, false), RoomProtocol.Utf8);
                    Dispatch(peer, reader);
                }
                if (transport != null && State != RoomState.Connecting && (!IsHost || SlotOf(peer) >= 0))
                    lastSeen[peer] = now;
            }
            catch (Exception e) when (e is IOException || e is InvalidDataException ||
                                      e is ArgumentException || e is FormatException)
            {
                if (IsHost) transport.Close(peer);
                else Leave("호환되지 않는 방 데이터입니다.");
            }
        }

        private void Dispatch(int peer, BinaryReader reader)
        {
            var kind = (Packet)reader.ReadByte();
            if (kind != Packet.Heartbeat)
            {
                if (IsHost) ReadClient(peer, kind, reader);
                else ReadHost(kind, reader);
            }
            if (reader.BaseStream.Position != reader.BaseStream.Length) throw new InvalidDataException();
        }

        private void ReadClient(int peer, Packet kind, BinaryReader r)
        {
            int slot = SlotOf(peer);
            if (slot < 0 && kind == Packet.Hello)
            {
                if (r.ReadInt32() != RoomProtocol.Version)
                {
                    // 구 버전의 남은 필드는 형식이 다르다. 거절 후 같은 연결을 다시 닫지 않는다.
                    r.BaseStream.Position = r.BaseStream.Length;
                    Reject(peer, "게임 버전이 다릅니다.");
                    return;
                }
                string name = r.ReadString().Trim();
                int shade = r.ReadByte();
                byte outfit = r.ReadByte();
                if (r.BaseStream.Position != r.BaseStream.Length) throw new InvalidDataException();
                if (!RoomOutfit.IsValid(outfit))
                {
                    Reject(peer, "로봇 꾸미기 정보가 잘못됐습니다.");
                    return;
                }
                if (!RoomProtocol.ValidName(name) || shade >= Capacity) { Reject(peer, "이름 또는 색상이 잘못됐습니다."); return; }
                if (State != RoomState.Lobby) { Reject(peer, "이미 레이스가 시작됐습니다."); return; }
                if (Count >= Capacity) { Reject(peer, "방이 가득 찼습니다."); return; }

                int free = Array.IndexOf(Players, null);
                while (Array.Exists(Players, p => p?.Color == shade)) shade = (shade + 1) % Capacity;
                Players[free] = new RoomPlayer { Name = name, Color = shade, Outfit = outfit, Peer = peer };
                Count++;
                // 장치 설정은 한 방에서 고정이다. 가장 큰 코스와 합치지 않고 접속 때 한 번만 보낸다.
                Begin(Packet.Definitions);
                foreach (var spec in specs) RoomProtocol.WriteSpec(writer, spec);
                Send(peer, output.ToArray());
                if (Layout != null) SendCourse(peer);
                SendRoster();
                return;
            }
            if (slot < 0) throw new InvalidDataException();
            var player = Players[slot];
            if (kind == Packet.Gesture) { ReadGesture(slot, r); return; }
            if (kind == Packet.BuildRequest) { ReadBuildRequest(slot, r); return; }
            if (kind == Packet.Ready)
            {
                int lobby = r.ReadInt32();
                bool ready = r.ReadBoolean();
                if (State != RoomState.Lobby || lobby != RaceId || ready == player.Ready) return;
                player.Ready = ready;
                SendRoster();
                return;
            }
            if (kind != Packet.Input) throw new InvalidDataException();
            int race = r.ReadInt32();
            var input = new MoveInput(r.ReadInt32(), r.ReadSingle(), r.ReadSingle(), (MoveButtons)r.ReadByte());
            if (State == RoomState.Racing && race == RaceId && !player.Done && !player.Enqueue(input))
                throw new InvalidDataException();
        }

        private void Reject(int peer, string reason)
        {
            Begin(Packet.Reject);
            writer.Write(reason);
            Send(peer, output.ToArray());
            transport.Close(peer);
        }

        private void SendRoster(int departingSlot = -1)
        {
            publishedFinishes = FinishCount;
            Begin(Packet.Roster);
            writer.Write((byte)0); // 수신자별 슬롯만 교체한다.
            writer.Write((byte)State);
            writer.Write(RaceId);
            writer.Write((byte)Round);
            writer.Write(IsMatch);
            WriteOptions();
            writer.Write((float)Remaining);
            writer.Write((byte)Count);
            for (int i = 0; i < Capacity; ++i)
            {
                var p = Players[i];
                if (p == null) continue;
                writer.Write((byte)i);
                writer.Write(p.Name);
                writer.Write((byte)p.Color);
                writer.Write(p.Outfit);
                writer.Write(p.Ready);
                WriteStanding(p);
            }
            // 순위와 동점 처리는 방장이 확정한다. 점수와 명단이 바뀌는 순간에만 전송한다.
            Standings = ScoreRules.Ranking(Players);
            foreach (int slot in Standings) writer.Write((byte)slot);
            byte[] data = output.ToArray();
            for (int i = 1; i < Capacity; ++i)
            {
                if (Players[i] == null || i == departingSlot) continue;
                data[1] = (byte)i;
                Send(Players[i].Peer, data);
            }
        }

        private void ReadHost(Packet kind, BinaryReader r)
        {
            if (kind == Packet.Definitions)
            {
                if (State != RoomState.Connecting || specs != localSpecs) throw new InvalidDataException();
                specs = ReadDefinitions(r);
                return;
            }
            if (kind != Packet.Reject && specs == localSpecs) throw new InvalidDataException();
            if (kind == Packet.Gesture) { ReadGesture(-1, r); return; }
            if (kind == Packet.Course) { ReadCourse(r); return; }
            if (kind == Packet.Reject) { Leave(r.ReadString()); return; }
            if (kind == Packet.Deal || kind == Packet.Accepted || kind == Packet.Denied || kind == Packet.Clock)
            {
                ReadBuildUpdate(kind, r);
                return;
            }
            if (kind == Packet.Roster)
            {
                int local = r.ReadByte();
                var state = (RoomState)r.ReadByte();
                int race = r.ReadInt32();
                int round = r.ReadByte();
                IsMatch = r.ReadBoolean();
                var options = ReadOptions(r);
                if (state != RoomState.Lobby && !options.Equals(Options)) throw new InvalidDataException();
                Options = options;
                deadline = now + RoomProtocol.ReadFloat(r);
                int count = r.ReadByte();
                if (local < 1 || local >= Capacity || count < 2 || count > Capacity ||
                    round > Options.Rounds || state < RoomState.Lobby || state > RoomState.FinalResult)
                    throw new InvalidDataException();
                if (state == RoomState.Lobby || race != RaceId) ResetRoundRecords();
                int seen = 0;
                for (int i = 0; i < count; ++i)
                {
                    int slot = r.ReadByte();
                    if (slot >= Capacity || (seen & (1 << slot)) != 0) throw new InvalidDataException();
                    seen |= 1 << slot;
                    var p = Players[slot] ??= new RoomPlayer();
                    if (state == RoomState.Lobby || race != RaceId) p.Reset();
                    p.Name = r.ReadString();
                    p.Color = r.ReadByte();
                    p.Outfit = r.ReadByte();
                    p.Ready = r.ReadBoolean();
                    ReadStanding(r, p, state);
                    FinishCount = Math.Max(FinishCount, p.FinishPlace);
                    // 색상은 충돌 때문에 바뀔 수 있지만 개인 장식은 참가 요청과 같아야 한다.
                    if (!RoomProtocol.ValidName(p.Name) || p.Color >= Capacity || !RoomOutfit.IsValid(p.Outfit) ||
                        (slot == local && p.Outfit != SelectedOutfit)) throw new InvalidDataException();
                }
                for (int i = 0; i < Capacity; ++i)
                    if ((seen & (1 << i)) == 0) Players[i] = null;
                if (Players[0] == null || Players[local] == null) throw new InvalidDataException();
                Standings = new int[count];
                for (int i = 0; i < count; i++)
                {
                    int slot = r.ReadByte();
                    if (slot >= Capacity || (seen & (1 << slot)) == 0) throw new InvalidDataException();
                    seen &= ~(1 << slot);
                    Standings[i] = slot;
                }
                if (state == RoomState.Lobby && (State != RoomState.Lobby || race != RaceId))
                    requestedReady = Players[local].Ready;
                if (state == RoomState.Lobby || race != RaceId)
                    ClearBuild(round > 1, state == RoomState.Building);
                Round = round;
                if (state != RoomState.Building) BuildPending = false;
                LocalSlot = local;
                RaceId = race;
                Count = count;
                State = state;
                return;
            }
            if (kind != Packet.Snapshot || State != RoomState.Racing || r.ReadInt32() != RaceId)
                throw new InvalidDataException();
            int tick = r.ReadInt32();
            if (tick <= SnapshotTick) throw new InvalidDataException();
            SnapshotTick = tick;
            deadline = now + RoomProtocol.ReadFloat(r);
            ReadSnapshot(r);
            Timing.Snapshot(Players[LocalSlot].Acknowledged, now);
        }

        public void ToggleReady()
        {
            if (State != RoomState.Lobby || IsHost) return;
            Begin(Packet.Ready);
            writer.Write(RaceId); // 이전 대기실에서 늦게 도착한 준비 요청은 적용하지 않는다.
            // 명단 응답을 기다리는 중에도 연속 클릭은 직전에 요청한 값을 기준으로 반전한다.
            requestedReady = !requestedReady;
            writer.Write(requestedReady);
            Send(0, output.ToArray());
        }

        public void StartRace()
        {
            if (CanStart) BeginRound(false, 1);
        }

        public void ReturnToLobby()
        {
            if (IsLab || !IsHost || State < RoomState.Building) return;
            IsMatch = false;
            Report = null;
            deadline = Round = 0;
            ClearBuild();
            State = RoomState.Lobby;
            ResetRoundRecords();
            foreach (var p in Players)
            {
                if (p == null) continue;
                p.Reset();
                p.Score = 0;
                p.Ready = p == Players[LocalSlot];
            }
            SendRoster();
        }

        public void Submit(MoveInput input)
        {
            if (State != RoomState.Racing || IsHost || Players[LocalSlot].Done) return;
            Timing.Input(input.Sequence, now);
            Begin(Packet.Input);
            writer.Write(RaceId);
            writer.Write(input.Sequence);
            RoomProtocol.WriteFloat(writer, input.X);
            RoomProtocol.WriteFloat(writer, input.Z);
            writer.Write((byte)input.Buttons);
            Send(0, output.ToArray());
        }

        public void SetResult(int slot, RunnerPose pose, bool fell, bool reset, bool finished, int tick = -1)
        {
            if (!IsHost || State != RoomState.Racing) return;
            var p = Players[slot];
            if (p == null) return;
            p.Pose = pose;
            if (p.Done) return;
            if (fell) p.Falls++;
            else if (reset && !IsMatch) p.CheckpointIndex = -1;
            else if (!finished) SaveCheckpoint(p, pose);
            if (fell && EliminationRace)
            {
                p.Eliminated = true;
                int age = (tick < 0 ? SnapshotTick : tick) - p.LastDeviceTick;
                if (p.LastDevice >= 0 && age >= 0 && age <= Scores.CreditSeconds * TickRate)
                    p.EliminatedBy = p.LastDevice;
            }
            else if (fell || (!IsMatch && reset))
            {
                p.Respawns++;
                Report?.Respawn();
                p.LastHitOwner = -1;
                // 방의 재도전 보호 설정은 대전에만 적용한다. 연습과 실험실은 기존 2초를 유지한다.
                int protection = IsMatch ? Options.RecoverySeconds * TickRate : RecoveryTicks;
                p.ProtectedUntil = fell && tick > 0 && protection > 0
                    ? (int)Math.Min(ushort.MaxValue, (long)tick + protection) : 0;
                p.LastDevice = -1;
                p.LastDeviceTick = 0;
            }
            else if (finished)
            {
                p.FinishPlace = ++FinishCount;
                Report?.Finish(now);
                if (IsMatch && Options.ShortFinish && FinishCount == 1)
                    deadline = Math.Min(deadline, now + Options.FinishLimit(Layout));
            }
        }

        public void Publish(int tick)
        {
            if (!IsHost || State != RoomState.Racing || tick <= SnapshotTick) return;
            SnapshotTick = tick;
            publishedFinishes = FinishCount;
            if (IsLab) return;
            Begin(Packet.Snapshot);
            writer.Write(RaceId);
            writer.Write(tick);
            RoomProtocol.WriteFloat(writer, (float)Remaining);
            WriteSnapshot();
            Broadcast(output.ToArray());
        }
    }
}
