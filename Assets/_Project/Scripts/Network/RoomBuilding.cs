using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;

namespace WhoPutThatThere
{
    public sealed partial class RoomSession
    {
        public const int BuildDuration = 30;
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
                player.Credits = CreditBuild ? Options.Credits : 0;
            }
            BuildPending = false;
            BuildMessage = string.Empty;
        }

        private void BeginBuild()
        {
            ClearBuild(Round > 1, true);
            State = RoomState.Building;
            deadline = now + (IsMatch ? Options.BuildSeconds : BuildDuration);
            SendRoster();
            for (int i = 0; i < Capacity; i++)
            {
                var player = Players[i];
                if (player == null) continue;
                // 실험실처럼 모든 장치를 열거나, 카드전과 연습에선 세 장씩 따로 섞어 배부한다.
                var pool = (DeviceKind[])Enum.GetValues(typeof(DeviceKind));
                player.Cards = CreditBuild ? pool : new DeviceKind[3];
                if (!CreditBuild)
                {
                    for (int card = 0; card < player.Cards.Length; card++)
                    {
                        int pick = random.Next(card, pool.Length);
                        player.Cards[card] = pool[pick];
                        pool[pick] = pool[card];
                    }
                }
                if (i == 0) continue;
                Begin(Packet.Deal);
                writer.Write(RaceId);
                foreach (var kind in player.Cards) writer.Write((byte)kind);
                Send(player.Peer, output.ToArray());
            }
        }

        // 카드 선택은 바꿀 수 있다. 설치 요청이 승인되는 순간에만 소유권과 횟수를 확정한다.
        public bool CanPlace(DeviceKind kind, float x, float z, int rotation, float exitX, float exitZ,
            out PlacedDevice placement, out string reason, float y = 0, float exitY = 0)
        {
            var request = Request(kind, x, z, rotation, exitX, exitZ, y, exitY);
            return CheckRequest(LocalSlot, request, float.IsNaN(exitX) && float.IsNaN(exitZ),
                out placement, out reason);
        }

        private static PlacedDevice Request(DeviceKind kind, float x, float z, int rotation,
            float exitX, float exitZ, float y, float exitY) => new PlacedDevice
        {
            Kind = kind, Position = new Vector3(x, y, z), Rotation = rotation,
            Exit = new Vector3(exitX, exitY, exitZ)
        };

        private bool CheckRequest(int slot, PlacedDevice request, bool entryOnly,
            out PlacedDevice result, out string reason, bool exact = false)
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
            reason = "사용할 수 없는 장치입니다.";
            if ((int)request.Kind >= DeviceSpec.Count || Array.IndexOf(Players[slot].Cards, request.Kind) < 0 ||
                devices.Count >= MaxDevices) return false;
            if (CreditBuild && Players[slot].Credits < DeviceCost(request.Kind))
            {
                reason = "남은 설치 코인이 부족합니다.";
                return false;
            }
            // Y는 쌓인 층을 고르는 단서다. 실제 높이는 호스트의 지형만 신뢰한다.
            if (!float.IsFinite(request.Position.Y) || !float.IsFinite(request.Exit.Y)) return false;
            return field.Validate(request, specs, devices, entryOnly, out result, out reason, exact && Layout?.IsCustom == true);
        }

        // 평면 좌표만 넘기는 기존 호출도 먼저 지형을 조회해 정확한 층을 지정한다.
        public void Place(DeviceKind kind, float x, float z, int rotation, float exitX, float exitZ)
        {
            CanPlace(kind, x, z, rotation, exitX, exitZ, out var preview, out _);
            Place(kind, x, z, rotation, exitX, exitZ, preview.Position.Y, preview.Exit.Y);
        }

        public void Place(DeviceKind kind, float x, float z, int rotation, float exitX, float exitZ, float y, float exitY) =>
            SubmitBuild(false, Request(kind, x, z, rotation, exitX, exitZ, y, exitY));

        public void SkipBuild() => SubmitBuild(true, default);

        private void SubmitBuild(bool skip, PlacedDevice request)
        {
            if (State != RoomState.Building || BuildPending || Players[LocalSlot].Built) return;
            BuildMessage = string.Empty;
            if (IsLab)
            {
                if (skip) return;
                if (CheckRequest(0, request, false, out var placed, out string reason, true))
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
                writer.Write(request.Position.Y);
                writer.Write(request.Exit.Y);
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
                    reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle(), reader.ReadSingle());
            }
            // 형식이 잘못된 패킷이 이미 승인된 장치를 남기지 않도록 상태를 바꾸기 전에 검사한다.
            if (reader.BaseStream.Position != reader.BaseStream.Length) throw new InvalidDataException();
            if (race == RaceId && State == RoomState.Building) ResolveBuild(slot, skip, request);
        }

        private void ResolveBuild(int slot, bool skip, PlacedDevice request)
        {
            if (Players[slot].Built || BuildRemaining <= 0) return;
            PlacedDevice placed = default;
            // 네트워크 입력에는 소유자가 없다. 직전 요청이 예약한 면적까지 포함해 재검사한다.
            if (!skip && !CheckRequest(slot, request, false, out placed, out string reason, true))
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

            RecordApproval(Players[slot], skip, placed.Kind);
            Begin(Packet.Accepted);
            writer.Write(RaceId);
            writer.Write((byte)slot);
            writer.Write(skip);
            if (!skip)
            {
                devices.Add(placed);
                Report?.Place(placed.Kind, CreditBuild ? DeviceCost(placed.Kind) : 0);
                writer.Write((byte)placed.Kind);
                writer.Write((byte)placed.Rotation);
                RoomProtocol.WriteVector(writer, placed.Position);
                RoomProtocol.WriteVector(writer, placed.Exit);
            }
            Broadcast(output.ToArray());
            CheckBuildEnd();
        }

        // 방장과 참가자는 순서가 보장된 승인에서만 잔액을 갱신한다. 포털 미리보기와 거절은 무료다.
        private void RecordApproval(RoomPlayer player, bool skip, DeviceKind kind)
        {
            if (CreditBuild && !skip)
            {
                int cost = DeviceCost(kind);
                if (player.Credits < cost) throw new InvalidDataException();
                player.Credits -= cost;
            }
            player.Built = skip || !CreditBuild || player.Credits < MatchOptions.MinCredits;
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
                    var cards = new DeviceKind[CreditBuild ? DeviceSpec.Count : 3];
                    for (int i = 0; i < cards.Length; i++)
                    {
                        cards[i] = (DeviceKind)r.ReadByte();
                        if ((int)cards[i] >= DeviceSpec.Count || Array.IndexOf(cards, cards[i], 0, i) >= 0)
                            throw new InvalidDataException();
                    }
                    Players[LocalSlot].Cards = cards;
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
                    if (slot == LocalSlot) BuildPending = false;
                    if (r.ReadBoolean())
                    {
                        RecordApproval(Players[slot], true, default);
                        break;
                    }
                    var placed = new PlacedDevice
                    {
                        Owner = slot, Round = Round, Kind = (DeviceKind)r.ReadByte(), Rotation = r.ReadByte(),
                        Position = RoomProtocol.ReadVector(r), Exit = RoomProtocol.ReadVector(r)
                    };
                    if ((int)placed.Kind >= DeviceSpec.Count || placed.Rotation > 3 || devices.Count >= MaxDevices)
                        throw new InvalidDataException();
                    RecordApproval(Players[slot], false, placed.Kind);
                    devices.Add(placed);
                    break;
                default: throw new InvalidDataException();
            }
        }
    }
}
