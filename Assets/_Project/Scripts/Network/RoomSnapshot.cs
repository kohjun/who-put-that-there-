using System;
using System.IO;
using System.Numerics;

namespace WhoPutThatThere
{
    public sealed partial class RoomSession
    {
        // 직전 스냅샷에 의존하지 않는다. 비트가 꺼진 항목은 수신 시 기본값으로 되돌린다.
        [Flags]
        private enum Fields : ushort
        {
            Respawns = 1, Falls = 2, Finished = 4, Eliminated = 8,
            Warps = 16, LastDevice = 32, Grounded = 64, UsedDive = 128,
            Velocity = 256, Planar = 512, Vertical = 1024, Coyote = 2048,
            Buffer = 4096, Stun = 8192, Dive = 16384, Recovery = 32768
        }

        [Flags]
        private enum Traversal : byte
        {
            Ledge = 1, AirJumpUsed = 2, Trap = 4, TrapCooldown = 8, Pushed = 16, Contact = 32, ActionCooldown = 64
        }

        internal const int ReboundTicks = TickRate * 3 / 5;

        private void WriteSnapshot()
        {
            // 장치 8개당 1바이트. 발동한 장치만 틱을 덧붙인다.
            // 560개 전부 발동하고 16명 모두 함정에 걸려도 상한은 13 + 70 + 2240 + 16 × 107 + 1 = 4036바이트다.
            for (int start = 0; start < devices.Count; start += 8)
            {
                int count = Math.Min(8, devices.Count - start);
                int mask = 0;
                for (int j = 0; j < count; ++j)
                {
                    int index = start + j;
                    int at = TriggerTicks[index];
                    if (at < 0) continue;
                    // 판정·소리·복귀에 쓰는 세 종류는 유지한다. 외장 반동이 끝난 틱은 더 보내지 않는다.
                    if (SnapshotTick - at >= ReboundTicks &&
                        devices[index].Kind is not (DeviceKind.Mine or DeviceKind.FakeFloor or DeviceKind.Lava))
                        TriggerTicks[index] = -1;
                    else mask |= 1 << j;
                }
                writer.Write((byte)mask);
                for (int j = 0; j < count; ++j)
                    if ((mask & (1 << j)) != 0) writer.Write(TriggerTicks[start + j]);
            }

            foreach (var player in Players)
                if (player != null) WriteRunner(player);
            writer.Write(CheerClock.Encode(CheerTick, SnapshotTick));
        }

        private void ReadSnapshot(BinaryReader reader)
        {
            for (int start = 0; start < devices.Count; start += 8)
            {
                int count = Math.Min(8, devices.Count - start);
                int mask = reader.ReadByte();
                if ((mask >> count) != 0) throw new InvalidDataException();
                for (int j = 0; j < count; ++j)
                    TriggerTicks[start + j] = (mask & (1 << j)) != 0 ? ReadCount(reader) : -1;
            }

            foreach (var player in Players)
                if (player != null) ReadRunner(reader, player);
            CheerTick = CheerClock.Decode(reader.ReadByte(), SnapshotTick);
        }

        private void WriteRunner(RoomPlayer player)
        {
            var pose = player.Pose;
            Fields fields = 0;
            if (player.Respawns != 0) fields |= Fields.Respawns;
            if (player.Falls != 0) fields |= Fields.Falls;
            if (player.FinishPlace != 0) fields |= Fields.Finished;
            if (player.Eliminated) fields |= Fields.Eliminated;
            if (player.Warps != 0) fields |= Fields.Warps;
            if (player.LastDevice >= 0) fields |= Fields.LastDevice;
            if (pose.Grounded) fields |= Fields.Grounded;
            if (pose.UsedDive) fields |= Fields.UsedDive;
            if (pose.Velocity != Vector3.Zero) fields |= Fields.Velocity;
            if (pose.Planar != Vector3.Zero) fields |= Fields.Planar;
            if (pose.Vertical != 0) fields |= Fields.Vertical;
            if (pose.Coyote != 0) fields |= Fields.Coyote;
            if (pose.Buffer != 0) fields |= Fields.Buffer;
            if (pose.Stun != 0) fields |= Fields.Stun;
            if (pose.Dive != 0) fields |= Fields.Dive;
            if (pose.Recovery != 0) fields |= Fields.Recovery;

            writer.Write((ushort)fields);
            writer.Write(player.Acknowledged);
            writer.Write((ushort)player.HitPoints);
            writer.Write((byte)(player.CheckpointIndex + 1));
            writer.Write((ushort)player.ProtectedUntil);
            Traversal traversal = 0;
            if (pose.Ledge != 0) traversal |= Traversal.Ledge;
            if (pose.AirJumpUsed) traversal |= Traversal.AirJumpUsed;
            if (pose.TrapTicks > 0) traversal |= Traversal.Trap;
            else if (pose.TrapCooldown > 0) traversal |= Traversal.TrapCooldown;
            if (pose.TrapPushed) traversal |= Traversal.Pushed;
            if (player.Contact.Ticks > 0) traversal |= Traversal.Contact;
            if (player.ActionCooldown > 0) traversal |= Traversal.ActionCooldown;
            writer.Write((byte)traversal);
            if ((traversal & Traversal.Trap) != 0)
            {
                writer.Write((byte)pose.TrapIndex);
                writer.Write((byte)pose.TrapTicks);
            }
            else if ((traversal & Traversal.TrapCooldown) != 0) writer.Write((byte)pose.TrapCooldown);
            if ((traversal & Traversal.Contact) != 0)
            {
                var c = player.Contact;
                writer.Write((byte)(c.Actor | (c.Shove ? 16 : 0)));
                writer.Write((byte)c.Trap);
                writer.Write((byte)c.Ticks);
            }
            if ((traversal & Traversal.ActionCooldown) != 0) writer.Write((byte)player.ActionCooldown);
            if ((traversal & Traversal.Ledge) != 0) RoomProtocol.WriteFloat(writer, pose.Ledge);
            if ((fields & Fields.Respawns) != 0) writer.Write(player.Respawns);
            if ((fields & Fields.Falls) != 0) writer.Write(player.Falls);
            if ((fields & Fields.Finished) != 0) writer.Write((byte)player.FinishPlace);
            if ((fields & Fields.Eliminated) != 0) RoomProtocol.WriteCause(writer, player.EliminatedBy);
            if ((fields & Fields.Warps) != 0) writer.Write(player.Warps);
            if ((fields & Fields.LastDevice) != 0)
            {
                writer.Write((ushort)player.LastDevice);
                writer.Write(player.LastDeviceTick);
            }

            RoomProtocol.WriteVector(writer, pose.Position);
            RoomProtocol.WriteFloat(writer, pose.Yaw);
            if ((fields & Fields.Velocity) != 0) RoomProtocol.WriteVector(writer, pose.Velocity);
            if ((fields & Fields.Planar) != 0) RoomProtocol.WriteVector(writer, pose.Planar);
            if ((fields & Fields.Vertical) != 0) RoomProtocol.WriteFloat(writer, pose.Vertical);
            if ((fields & Fields.Coyote) != 0) RoomProtocol.WriteFloat(writer, pose.Coyote);
            if ((fields & Fields.Buffer) != 0) RoomProtocol.WriteFloat(writer, pose.Buffer);
            if ((fields & Fields.Stun) != 0) RoomProtocol.WriteFloat(writer, pose.Stun);
            if ((fields & Fields.Dive) != 0) RoomProtocol.WriteFloat(writer, pose.Dive);
            if ((fields & Fields.Recovery) != 0) RoomProtocol.WriteFloat(writer, pose.Recovery);
        }

        private void ReadRunner(BinaryReader reader, RoomPlayer player)
        {
            var fields = (Fields)reader.ReadUInt16();
            player.Acknowledged = ReadCount(reader);
            player.HitPoints = reader.ReadUInt16();
            int checkpoint = reader.ReadByte() - 1;
            if (checkpoint >= 0 && (Layout == null || checkpoint >= Layout.Tiles.Count ||
                Layout.Tiles[checkpoint].Kind != TileKind.Checkpoint)) throw new InvalidDataException();
            player.CheckpointIndex = checkpoint;
            player.ProtectedUntil = reader.ReadUInt16();
            var traversal = (Traversal)reader.ReadByte();
            const Traversal trapBits = Traversal.Trap | Traversal.TrapCooldown;
            const Traversal known = Traversal.Ledge | Traversal.AirJumpUsed | trapBits |
                Traversal.Pushed | Traversal.Contact | Traversal.ActionCooldown;
            if ((traversal & ~known) != 0 ||
                (traversal & trapBits) == trapBits) throw new InvalidDataException();
            TileKind trap = default;
            int trapIndex = 0, trapTicks = 0, cooldown = 0;
            if ((traversal & Traversal.Trap) != 0)
            {
                trapIndex = reader.ReadByte();
                trapTicks = reader.ReadByte();
                if (Layout == null || trapIndex >= Layout.Tiles.Count || !Layout.Tiles[trapIndex].IsTrap)
                    throw new InvalidDataException();
                trap = Layout.Tiles[trapIndex].Kind;
                if (trapTicks == 0 || trapTicks > MapTrapRules.Duration(trap)) throw new InvalidDataException();
            }
            else if ((traversal & Traversal.TrapCooldown) != 0)
            {
                cooldown = reader.ReadByte();
                if (cooldown == 0 || cooldown > MapTrapRules.Immunity) throw new InvalidDataException();
            }
            bool pushed = (traversal & Traversal.Pushed) != 0;
            if (pushed && trap != TileKind.Bubble) throw new InvalidDataException();
            player.Contact = default;
            if ((traversal & Traversal.Contact) != 0)
            {
                int source = reader.ReadByte();
                int actor = source & 15;
                var kind = (TileKind)reader.ReadByte();
                int ticks = reader.ReadByte();
                bool shove = (source & 16) != 0;
                bool valid = CourseTile.IsTrapKind(kind) || (shove && kind == TrapContact.Body);
                if (source >= 32 || Players[actor] == player || !valid ||
                    ticks == 0 || ticks > TrapInteraction.SignalTicks) throw new InvalidDataException();
                // 입력자가 직전에 나간 경우, 이미 적용된 물리는 보존하고 연결선만 생략한다.
                if (Players[actor] != null)
                    player.Contact = new TrapContact(actor, kind, shove, ticks);
            }
            player.ActionCooldown = 0;
            if ((traversal & Traversal.ActionCooldown) != 0)
            {
                player.ActionCooldown = reader.ReadByte();
                if (player.ActionCooldown == 0 || player.ActionCooldown > TrapInteraction.ShoveCooldown)
                    throw new InvalidDataException();
            }
            float ledge = (traversal & Traversal.Ledge) != 0 ? RoomProtocol.ReadFloat(reader) : 0;
            if (ledge < -1 || ledge > 5) throw new InvalidDataException();
            player.Respawns = (fields & Fields.Respawns) != 0 ? ReadCount(reader) : 0;
            player.Falls = (fields & Fields.Falls) != 0 ? ReadCount(reader) : 0;
            player.FinishPlace = (fields & Fields.Finished) != 0 ? reader.ReadByte() : 0;
            player.Eliminated = (fields & Fields.Eliminated) != 0;
            player.EliminatedBy = player.Eliminated ? RoomProtocol.ReadCause(reader) : -1;
            player.Warps = (fields & Fields.Warps) != 0 ? ReadCount(reader) : 0;
            bool touched = (fields & Fields.LastDevice) != 0;
            player.LastDevice = touched ? reader.ReadUInt16() : -1;
            player.LastDeviceTick = touched ? ReadCount(reader) : 0;
            if (player.FinishPlace > Capacity || player.EliminatedBy < -1 ||
                player.EliminatedBy >= devices.Count || player.LastDevice >= devices.Count)
                throw new InvalidDataException();
            FinishCount = Math.Max(FinishCount, player.FinishPlace);

            var pose = new RunnerPose
            {
                Trap = trap, TrapPushed = pushed, TrapIndex = trapIndex, TrapTicks = trapTicks, TrapCooldown = cooldown,
                Ledge = ledge,
                AirJumpUsed = (traversal & Traversal.AirJumpUsed) != 0,
                Grounded = (fields & Fields.Grounded) != 0,
                UsedDive = (fields & Fields.UsedDive) != 0,
                Position = RoomProtocol.ReadVector(reader),
                Yaw = RoomProtocol.ReadFloat(reader)
            };
            if ((fields & Fields.Velocity) != 0) pose.Velocity = RoomProtocol.ReadVector(reader);
            if ((fields & Fields.Planar) != 0) pose.Planar = RoomProtocol.ReadVector(reader);
            if ((fields & Fields.Vertical) != 0) pose.Vertical = RoomProtocol.ReadFloat(reader);
            if ((fields & Fields.Coyote) != 0) pose.Coyote = RoomProtocol.ReadFloat(reader);
            if ((fields & Fields.Buffer) != 0) pose.Buffer = RoomProtocol.ReadFloat(reader);
            if ((fields & Fields.Stun) != 0) pose.Stun = RoomProtocol.ReadFloat(reader);
            if ((fields & Fields.Dive) != 0) pose.Dive = RoomProtocol.ReadFloat(reader);
            if ((fields & Fields.Recovery) != 0) pose.Recovery = RoomProtocol.ReadFloat(reader);
            player.Pose = pose;
        }

        private static int ReadCount(BinaryReader reader)
        {
            int value = reader.ReadInt32();
            if (value < 0) throw new InvalidDataException();
            return value;
        }
    }
}
