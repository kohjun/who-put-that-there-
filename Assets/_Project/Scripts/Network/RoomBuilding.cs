using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;

namespace WhoPutThatThere
{
    public sealed partial class RoomSession
    {
        public const double BuildDuration = 30;
        private readonly Random random = new Random();
        private readonly DeviceSpec[] localSpecs = new DeviceSpec[DeviceSpec.Count];
        private DeviceSpec[] specs;
        private readonly List<PlacedDevice> devices = new List<PlacedDevice>(MaxDevices);
        private BuildField field = new BuildField();
        private double deadline;

        public IReadOnlyList<PlacedDevice> Devices => devices;
        public int[] TriggerTicks { get; } = new int[MaxDevices];
        public double BuildRemaining => State == RoomState.Building ? Math.Max(0, deadline - now) : 0;
        public bool BuildPending { get; private set; }
        public string BuildMessage { get; private set; } = string.Empty;
        public int BuiltCount
        {
            get
            {
                int count = 0;
                foreach (var player in Players)
                    if (player != null && player.Built) count++;
                return count;
            }
        }

        public DeviceSpec Spec(DeviceKind kind) => specs[(int)kind];

        public void ConfigureBuild(BuildField map, DeviceSpec[] definitions)
        {
            if (State != RoomState.Menu) throw new InvalidOperationException();
            if (map == null) throw new ArgumentNullException(nameof(map));
            if (definitions == null || definitions.Length != DeviceSpec.Count)
                throw new ArgumentException("장치 정의 수를 확인하세요.", nameof(definitions));
            for (int i = 0; i < definitions.Length; ++i)
                if (!definitions[i].Valid((DeviceKind)i)) throw new ArgumentException("장치 설정을 확인하세요.");
            skyField = field = map;
            Array.Copy(definitions, localSpecs, definitions.Length);
        }

        private void ClearBuild(bool keepDevices = false, bool loadPreset = false)
        {
            if (!keepDevices)
            {
                devices.Clear();
                if (loadPreset && Layout != null) devices.AddRange(Layout.Devices);
            }
            Array.Fill(TriggerTicks, -1);
            foreach (var player in Players)
            {
                if (player == null) continue;
                player.Cards = Array.Empty<DeviceKind>();
                player.Built = false;
            }
            BuildPending = false;
            BuildMessage = string.Empty;
        }

        private void BeginBuild()
        {
            ClearBuild(Round > 1, true);
            State = RoomState.Building;
            deadline = now + BuildDuration;
            SendRoster();
            for (int i = 0; i < Capacity; i++)
            {
                var player = Players[i];
                if (player == null) continue;
                // 각 플레이어의 덱을 독립적으로 섞고 본인에게만 세 장을 보낸다.
                var pool = (DeviceKind[])Enum.GetValues(typeof(DeviceKind));
                player.Cards = new DeviceKind[3];
                for (int card = 0; card < 3; card++)
                {
                    int pick = random.Next(card, pool.Length);
                    player.Cards[card] = pool[pick];
                    pool[pick] = pool[card];
                }
                if (i == 0) continue;
                Begin(Packet.Deal);
                writer.Write(RaceId);
                foreach (var kind in player.Cards) writer.Write((byte)kind);
                foreach (var spec in specs) RoomProtocol.WriteSpec(writer, spec);
                Send(player.Peer, output.ToArray());
            }
        }

        // 카드 선택은 바꿀 수 있다. 설치 요청이 승인되는 순간에만 소유권과 횟수를 확정한다.
        public bool CanPlace(DeviceKind kind, float x, float z, int rotation, float exitX, float exitZ,
            out PlacedDevice placement, out string reason)
        {
            var request = Request(kind, x, z, rotation, exitX, exitZ);
            return CheckRequest(LocalSlot, request, float.IsNaN(exitX) && float.IsNaN(exitZ),
                out placement, out reason);
        }

        private static PlacedDevice Request(DeviceKind kind, float x, float z, int rotation,
            float exitX, float exitZ) => new PlacedDevice
        {
            Kind = kind, Position = new Vector3(x, 0, z), Rotation = rotation,
            Exit = new Vector3(exitX, 0, exitZ)
        };

        private bool CheckRequest(int slot, PlacedDevice request, bool entryOnly,
            out PlacedDevice result, out string reason)
        {
            request.Owner = IsLab ? -1 : slot;
            request.Round = Round;
            result = request;
            reason = "지금은 설치할 수 없습니다.";
            if (State != RoomState.Building || BuildRemaining <= 0 || slot < 0 ||
                Players[slot] == null || Players[slot].Built) return false;
            if (IsLab && devices.Count >= MaxPresetDevices)
            {
                reason = $"기본 장치는 최대 {MaxPresetDevices}개까지 배치할 수 있습니다.";
                return false;
            }
            reason = "받은 카드 중 하나를 선택하세요.";
            if (Array.IndexOf(Players[slot].Cards, request.Kind) < 0) return false;
            return field.Validate(request, specs, devices, entryOnly, out result, out reason);
        }

        public void Place(DeviceKind kind, float x, float z, int rotation, float exitX, float exitZ) =>
            SubmitBuild(false, Request(kind, x, z, rotation, exitX, exitZ));

        public void SkipBuild() => SubmitBuild(true, default);

        private void SubmitBuild(bool skip, PlacedDevice request)
        {
            if (State != RoomState.Building || BuildPending || Players[LocalSlot].Built) return;
            BuildMessage = string.Empty;
            if (IsLab)
            {
                if (skip) return;
                if (CheckRequest(0, request, false, out var placed, out string reason))
                {
                    devices.Add(placed);
                    Layout.Devices.Add(placed);
                }
                else BuildMessage = reason;
                return;
            }
            if (IsHost)
            {
                ResolveBuild(LocalSlot, skip, request);
                return;
            }
            BuildPending = true;
            Begin(Packet.BuildRequest);
            writer.Write(RaceId);
            writer.Write(skip);
            if (!skip)
            {
                writer.Write((byte)request.Kind);
                writer.Write(request.Rotation);
                writer.Write(request.Position.X);
                writer.Write(request.Position.Z);
                writer.Write(request.Exit.X);
                writer.Write(request.Exit.Z);
            }
            Send(0, output.ToArray());
        }

        private void ReadBuildRequest(int slot, BinaryReader reader)
        {
            int race = reader.ReadInt32();
            bool skip = reader.ReadBoolean();
            PlacedDevice request = default;
            if (!skip)
            {
                var kind = (DeviceKind)reader.ReadByte();
                int rotation = reader.ReadInt32();
                request = Request(kind, reader.ReadSingle(), reader.ReadSingle(), rotation,
                    reader.ReadSingle(), reader.ReadSingle());
            }
            // 형식이 잘못된 패킷이 이미 승인된 장치를 남기지 않도록 상태를 바꾸기 전에 검사한다.
            if (reader.BaseStream.Position != reader.BaseStream.Length) throw new InvalidDataException();
            if (race == RaceId && State == RoomState.Building) ResolveBuild(slot, skip, request);
        }

        private void ResolveBuild(int slot, bool skip, PlacedDevice request)
        {
            if (Players[slot].Built || BuildRemaining <= 0) return;
            PlacedDevice placed = default;
            // 네트워크 입력에는 높이와 소유자가 없다. 직전 요청이 예약한 면적까지 포함해 재검사한다.
            if (!skip && !CheckRequest(slot, request, false, out placed, out string reason))
            {
                if (slot == 0) BuildMessage = reason;
                else
                {
                    Begin(Packet.Denied);
                    writer.Write(RaceId);
                    writer.Write(reason);
                    Send(Players[slot].Peer, output.ToArray());
                }
                return;
            }

            Players[slot].Built = true;
            Begin(Packet.Accepted);
            writer.Write(RaceId);
            writer.Write((byte)slot);
            writer.Write(skip);
            if (!skip)
            {
                devices.Add(placed);
                writer.Write((byte)placed.Kind);
                writer.Write((byte)placed.Rotation);
                RoomProtocol.WriteVector(writer, placed.Position);
                RoomProtocol.WriteVector(writer, placed.Exit);
            }
            Broadcast(output.ToArray());
            CheckBuildEnd();
        }

        private void CheckBuildEnd()
        {
            if (!IsHost || State != RoomState.Building) return;
            if (BuildRemaining > 0 && BuiltCount < Count) return;
            State = IsMatch ? RoomState.Countdown : RoomState.Racing;
            deadline = IsMatch ? now + CountdownDuration : 0;
            SendRoster();
        }

        private void SyncBuildClock()
        {
            if (!IsHost || State != RoomState.Building) return;
            Begin(Packet.Clock);
            writer.Write(RaceId);
            writer.Write((float)BuildRemaining);
            Broadcast(output.ToArray());
        }

        private static DeviceSpec[] ReadDefinitions(BinaryReader reader)
        {
            var definitions = new DeviceSpec[DeviceSpec.Count];
            for (int i = 0; i < definitions.Length; ++i)
            {
                definitions[i] = RoomProtocol.ReadSpec(reader);
                if (!definitions[i].Valid((DeviceKind)i)) throw new InvalidDataException();
            }
            return definitions;
        }

        private void ReadBuildUpdate(Packet kind, BinaryReader r)
        {
            if (State != RoomState.Building || r.ReadInt32() != RaceId) throw new InvalidDataException();
            switch (kind)
            {
                case Packet.Deal:
                    if (Players[LocalSlot].Cards.Length != 0) throw new InvalidDataException();
                    var cards = new DeviceKind[3];
                    for (int i = 0; i < cards.Length; i++)
                    {
                        cards[i] = (DeviceKind)r.ReadByte();
                        if ((int)cards[i] >= DeviceSpec.Count || Array.IndexOf(cards, cards[i], 0, i) >= 0)
                            throw new InvalidDataException();
                    }
                    // 다른 방의 설정을 로컬 설정에 덮어쓰지 않는다. 검증을 마친 전체 묶음만 사용한다.
                    var received = ReadDefinitions(r);
                    Players[LocalSlot].Cards = cards;
                    specs = received;
                    // 설치 마감은 직전 명단의 시각을 따른다. 카드 수신 지연만큼 다시 늘리지 않는다.
                    break;
                case Packet.Clock:
                    deadline = now + RoomProtocol.ReadFloat(r);
                    break;
                case Packet.Denied:
                    BuildMessage = r.ReadString();
                    BuildPending = false;
                    break;
                case Packet.Accepted:
                    int slot = r.ReadByte();
                    if (slot >= Capacity || Players[slot] == null || Players[slot].Built)
                        throw new InvalidDataException();
                    Players[slot].Built = true;
                    if (slot == LocalSlot) BuildPending = false;
                    if (r.ReadBoolean()) break;
                    var placed = new PlacedDevice
                    {
                        Owner = slot, Round = Round, Kind = (DeviceKind)r.ReadByte(), Rotation = r.ReadByte(),
                        Position = RoomProtocol.ReadVector(r), Exit = RoomProtocol.ReadVector(r)
                    };
                    if ((int)placed.Kind >= DeviceSpec.Count || placed.Rotation > 3 || devices.Count >= MaxDevices)
                        throw new InvalidDataException();
                    devices.Add(placed);
                    break;
                default: throw new InvalidDataException();
            }
        }
    }
}
