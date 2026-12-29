using System.IO;
using System.Numerics;
using System.Text;

namespace WhoPutThatThere
{
    internal enum Packet : byte { Hello, Reject, Roster, Ready, Input, Snapshot, Heartbeat, Deal, BuildRequest, Accepted, Denied, Clock, Course, Definitions, Gesture }

    // TCP 프레임 안에서는 고정 순서의 little-endian 필드를 사용한다.
    internal static class RoomProtocol
    {
        public const int Version = 0x57501400;
        public static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);

        public static bool ValidName(string name)
        {
            if (string.IsNullOrWhiteSpace(name) || name.Length > 12) return false;
            foreach (char c in name)
                if (!char.IsLetterOrDigit(c) && c != ' ' && c != '-' && c != '_') return false;
            return true;
        }

        // 설치 코인 대전은 장치 순번 255를 넘을 수 있다. 65535는 장치 귀속이 없는 경우다.
        public static void WriteCause(BinaryWriter writer, int index) =>
            writer.Write(index < 0 ? ushort.MaxValue : (ushort)index);

        public static int ReadCause(BinaryReader reader)
        {
            ushort value = reader.ReadUInt16();
            return value == ushort.MaxValue ? -1 : value;
        }

        public static void WriteSpec(BinaryWriter w, DeviceSpec spec)
        {
            w.Write(spec.Width);
            w.Write(spec.Depth);
            w.Write(spec.Travel);
            w.Write(spec.Speed);
            w.Write(spec.ArmLength);
            w.Write(spec.AngularSpeed);
            w.Write(spec.Force);
            w.Write(spec.Lift);
            w.Write(spec.Stun);
            w.Write(spec.Cooldown);
            w.Write(spec.Delay);
            w.Write(spec.Restore);
            w.Write(spec.Steering);
            w.Write(spec.Braking);
        }

        public static DeviceSpec ReadSpec(BinaryReader r) => new DeviceSpec
        {
            Width = ReadFloat(r),
            Depth = ReadFloat(r),
            Travel = ReadFloat(r),
            Speed = ReadFloat(r),
            ArmLength = ReadFloat(r),
            AngularSpeed = ReadFloat(r),
            Force = ReadFloat(r),
            Lift = ReadFloat(r),
            Stun = ReadFloat(r),
            Cooldown = ReadFloat(r),
            Delay = ReadFloat(r),
            Restore = ReadFloat(r),
            Steering = ReadFloat(r),
            Braking = ReadFloat(r),
        };

        // Unity Mono의 BinaryWriter.Write(float)는 호출마다 임시 배열을 만든다.
        // 같은 32비트 패턴을 정수로 쓰면 좌표의 정밀도와 little-endian 형식을 그대로 유지한다.
        internal static void WriteFloat(BinaryWriter w, float value) =>
            w.Write(System.BitConverter.SingleToInt32Bits(value));

        internal static void WriteVector(BinaryWriter w, Vector3 value)
        {
            WriteFloat(w, value.X);
            WriteFloat(w, value.Y);
            WriteFloat(w, value.Z);
        }

        internal static Vector3 ReadVector(BinaryReader r) => new Vector3(ReadFloat(r), ReadFloat(r), ReadFloat(r));

        internal static float ReadFloat(BinaryReader r)
        {
            float value = r.ReadSingle();
            if (float.IsNaN(value) || float.IsInfinity(value)) throw new InvalidDataException();
            return value;
        }
    }
}
