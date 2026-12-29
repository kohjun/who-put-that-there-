using System.IO;

namespace WhoPutThatThere
{
    internal enum RobotGesture : byte { Idle, Wave, Cheer, Bow, Victory, Defeat }

    public sealed partial class RoomSession
    {
        internal const float GestureDuration = 1.75f;
        internal const float GestureInterval = 2f;

        internal RobotGesture Gesture(int slot, out float elapsed)
        {
            elapsed = (float)now;
            if ((uint)slot >= Capacity || Players[slot] == null) return RobotGesture.Idle;
            var p = Players[slot];
            // 준비 상태 변경으로 명단을 다시 받을 때도 같은 방/단계의 동작은 끝까지 재생한다.
            double age = now - p.GestureAt;
            if (p.Expression == RobotGesture.Idle || p.GestureRace != RaceId || p.GestureState != State ||
                age < 0 || age >= GestureDuration) return RobotGesture.Idle;
            elapsed = (float)age;
            return p.Expression;
        }

        // 슬롯은 연결로 확정한다. 지연 도착한 이전 방/라운드의 동작은 적용하지 않는다.
        internal bool TryGesture(RobotGesture gesture) =>
            CanPerform(LocalSlot, gesture) && PublishGesture(LocalSlot, gesture);

        private bool CanPerform(int slot, RobotGesture gesture) =>
            !IsLab && (State == RoomState.Lobby || State == RoomState.Racing) &&
            slot >= 0 && slot < Capacity && Players[slot] != null && !Players[slot].Done &&
            IsSelectable(gesture) && now >= Players[slot].NextGesture;

        private static bool IsSelectable(RobotGesture value) =>
            value == RobotGesture.Wave || value == RobotGesture.Cheer || value == RobotGesture.Bow;

        private bool PublishGesture(int slot, RobotGesture gesture)
        {
            Players[slot].NextGesture = now + GestureInterval;
            Begin(Packet.Gesture);
            writer.Write((byte)gesture);
            writer.Write(RaceId);
            writer.Write((byte)State);
            if (IsHost)
            {
                RecordGesture(slot, gesture);
                writer.Write((byte)slot);
                Broadcast(output.ToArray());
            }
            else Send(0, output.ToArray());
            return true;
        }

        private void ReadGesture(int sender, BinaryReader reader)
        {
            var value = (RobotGesture)reader.ReadByte();
            int race = reader.ReadInt32();
            var phase = (RoomState)reader.ReadByte();
            int slot = IsHost ? sender : reader.ReadByte();
            if (!IsSelectable(value) || (phase != RoomState.Lobby && phase != RoomState.Racing) ||
                (uint)slot >= Capacity || reader.BaseStream.Position != reader.BaseStream.Length)
                throw new InvalidDataException();
            if (race != RaceId || phase != State || Players[slot] == null) return;
            if (!IsHost) RecordGesture(slot, value);
            else if (CanPerform(slot, value)) PublishGesture(slot, value);
        }

        private void RecordGesture(int slot, RobotGesture gesture)
        {
            var player = Players[slot];
            player.Expression = gesture;
            player.GestureAt = now;
            player.GestureRace = RaceId;
            player.GestureState = State;
        }
    }
}
