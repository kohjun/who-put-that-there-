using System;
using System.IO;
using System.Linq;

namespace WhoPutThatThere
{
    public sealed partial class RoomSession
    {
        public const int MaxPresetDevices = CourseCodec.MaxDevices;
        public CourseLayout Layout { get; private set; }
        public bool IsLab { get; private set; }

        private BuildField skyField;

        public bool CanUseLayout(CourseLayout source, out string reason) =>
            ResolveCourse(source, specs, out _, out _, out reason);

        // 미리보기에도 저장될 높이와 중립 소유권을 그대로 돌려준다. 현재 코스는 건드리지 않는다.
        internal bool TryPreviewLayout(CourseLayout source, out CourseLayout preview, out string reason) =>
            ResolveCourse(source, specs, out preview, out _, out reason, editing: true);

        // 지형 변경과 모든 장치 재검사가 끝난 뒤에만 기존 맵을 바꾼다. 저장된 소유자·높이는 신뢰하지 않는다.
        private bool ResolveCourse(CourseLayout source, DeviceSpec[] definitions, out CourseLayout resolved,
            out BuildField map, out string reason, bool editing = false)
        {
            reason = string.Empty;
            resolved = null;
            map = skyField;
            if (source != null)
            {
                if (!source.Validate(out reason)) return false;
                if (source.Devices.Count > MaxPresetDevices)
                {
                    reason = $"기본 장치는 최대 {MaxPresetDevices}개까지 배치할 수 있습니다.";
                    return false;
                }
                if (source.IsCustom) map = source.CreateField();
                var copy = source.Clone();
                copy.Devices.Clear();
                foreach (var request in source.Devices)
                {
                    if (!map.ValidateBase(request, definitions, copy.Devices, false, out var placed, out reason))
                    {
                        reason = $"기존 장치 {copy.Devices.Count + 1}번을 확인하세요. {reason}";
                        return false;
                    }
                    placed.Owner = -1;
                    placed.Round = 0;
                    int mask = map.RibbonMask(placed, definitions[(int)placed.Kind]);
                    // 저장 파일과 되돌리기에서만 기존 위치를 복원한다. 묶음 이동·복사는 새 배치다.
                    if (mask != 0 && editing && (Layout == null || !Layout.Devices.Contains(placed)))
                    {
                        reason = BuildField.RibbonConflict;
                        return false;
                    }
                    copy.HiddenRibbons |= mask;
                    copy.Devices.Add(placed);
                }
                resolved = copy;
            }
            return true;
        }

        private bool ApplyCourse(CourseLayout source, DeviceSpec[] definitions, out string reason, bool keepLayers = false)
        {
            if (!ResolveCourse(source, definitions, out var resolved, out var map, out reason, keepLayers)) return false;
            // 레이아웃과 판정장을 바꾸기 직전에 한 번만 검사한다. 거부 시 현재 맵과 이력을 그대로 유지한다.
            if (keepLayers && source?.IsCustom == true && !source.KeepsDeviceLayers(resolved, out reason)) return false;
            specs = definitions;
            field = map;
            Layout = resolved;
            Power = LandmarkRule.For(resolved);
            return true;
        }

        // 대기실에서 맵을 바꾸면 기존 준비 승인을 취소한다. 늦게 도착한 이전 맵의 준비 요청도 무시한다.
        public bool SelectCourse(CourseLayout layout, out string reason)
        {
            reason = "대기실에서 방장만 코스를 선택할 수 있습니다.";
            if (!IsHost || State != RoomState.Lobby) return false;
            var previous = Layout;
            if (!ApplyCourse(layout, localSpecs, out reason)) return false;
            // 같은 슬롯을 연속해서 선택해도 준비가 다시 취소되거나 동일한 맵이 중복 전송되지 않는다.
            if (previous == null ? Layout == null : Layout != null && previous.Name == Layout.Name &&
                previous.Theme == Layout.Theme && previous.IsCustom == Layout.IsCustom && previous.Tiles.SequenceEqual(Layout.Tiles) &&
                previous.Devices.SequenceEqual(Layout.Devices))
            {
                Layout = previous;
                return true;
            }
            InvalidateReady();
            SendCourse();
            SendRoster();
            return true;
        }

        // 신뢰·순서 보장 전송을 사용한다. 방 전체에 한 번, 이후 참가자에게는 첫 명단 직전에만 보낸다.
        private void SendCourse(int? joiningPeer = null)
        {
            Begin(Packet.Course);
            if (Layout != null) writer.Write(CourseCodec.Encode(Layout));
            if (joiningPeer.HasValue) Send(joiningPeer.Value, output.ToArray());
            else Broadcast(output.ToArray());
        }

        private void ReadCourse(BinaryReader reader)
        {
            if (State != RoomState.Lobby && State != RoomState.Connecting) throw new InvalidDataException();
            CourseLayout layout = null;
            if (reader.BaseStream.Position != reader.BaseStream.Length)
            {
                int size = (int)(reader.BaseStream.Length - reader.BaseStream.Position);
                if (size > CourseCodec.MaxBytes) throw new InvalidDataException();
                layout = CourseCodec.Decode(reader.ReadBytes(size));
            }
            if (!ApplyCourse(layout, specs, out _)) throw new InvalidDataException();
        }

        public bool StartLab(CourseLayout layout, out string reason)
        {
            reason = "방을 나간 뒤 장치 실험실을 열 수 있습니다.";
            if (Busy || State != RoomState.Menu) return false;
            if (!ApplyCourse(layout ?? new CourseLayout(), localSpecs, out reason)) return false;
            Message = string.Empty;
            IsHost = IsLab = true;
            LocalSlot = 0;
            Count = 1;
            Players[0] = new RoomPlayer { Name = "테스터", Color = 0, Outfit = SelectedOutfit, Ready = true };
            Standings = new[] { 0 };
            SetLabPlaying(false);
            return true;
        }

        public bool SetLabLayout(CourseLayout layout, out string reason) => SetLabLayout(layout, out reason, false);

        internal bool SetLabLayout(CourseLayout layout, out string reason, bool keepLayers)
        {
            reason = "편집 모드에서 코스를 변경하세요.";
            if (!IsLab || State != RoomState.Building || layout == null) return false;
            if (!ApplyCourse(layout, localSpecs, out reason, keepLayers)) return false;
            devices.Clear();
            devices.AddRange(Layout.Devices);
            BuildMessage = string.Empty;
            return true;
        }

        public bool RemoveLabDevice(int index)
        {
            if (!IsLab || State != RoomState.Building || (uint)index >= devices.Count) return false;
            if (Layout.HiddenRibbons != 0)
            {
                // 참조도 교체해 마지막 간섭 장치가 사라진 프레임에 지형을 복구한다.
                var next = Layout.Clone();
                next.Devices.RemoveAt(index);
                return SetLabLayout(next, out _, true);
            }
            devices.RemoveAt(index);
            Layout.Devices.RemoveAt(index);
            BuildMessage = string.Empty;
            return true;
        }

        // 네트워크 연결 없이 실제 호스트의 장치 판정과 모터를 사용한다. 다시 달릴 때마다 발동 시계를 비운다.
        public void SetLabPlaying(bool playing)
        {
            if (!IsLab) return;
            RaceId++;
            ResetRoundRecords();
            Players[0].Reset();
            ClearBuild(loadPreset: true);
            State = playing ? RoomState.Racing : RoomState.Building;
            deadline = playing ? 0 : double.PositiveInfinity;
            if (!playing) Players[0].Cards = (DeviceKind[])Enum.GetValues(typeof(DeviceKind));
        }
    }
}
