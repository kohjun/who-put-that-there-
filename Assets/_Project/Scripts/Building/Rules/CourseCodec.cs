using System;
using System.IO;
using System.Numerics;
using System.Text;

namespace WhoPutThatThere
{
    // 저장 파일과 방 전송이 같은 형식을 사용한다. 외부 파일에서 타입, 경로, 소유권은 읽지 않는다.
    public static class CourseCodec
    {
        public const int MaxDevices = 160;
        public const int MaxBytes = 3600; // 형식 3의 최대 크기는 한글 20자, 조각 160개, 포털 160쌍에서 3269바이트다.
        private const uint Magic = 0x54545057; // WPTT
        private const byte LegacyFormat = 1, FestivalFormat = 2, Format = 3;
        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);

        private static bool NeedsFormat3(CourseTile tile) => tile.Kind > TileKind.Balloon || tile.Resized ||
            tile.Height + tile.Rise > 3 || tile.IsGate && tile.Height != 0;

        public static byte[] Encode(CourseLayout layout)
        {
            if (layout == null) throw new InvalidDataException("저장할 코스가 없습니다.");
            if (!layout.Validate(out string reason)) throw new InvalidDataException(reason);
            if (layout.Devices.Count > MaxDevices) throw new InvalidDataException("장치가 너무 많습니다.");

            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream, Utf8, true);
            writer.Write(Magic);
            // 새 조각이 없는 맵은 원래 형식과 바이트 단위로 호환되게 보관한다.
            byte format = layout.Tiles.Exists(NeedsFormat3) ||
                layout.Devices.Exists(d => d.Kind > DeviceKind.IceFloor) ? Format :
                layout.Tiles.Exists(t => t.Kind > TileKind.Finish) ? FestivalFormat : LegacyFormat;
            writer.Write(format);
            writer.Write(layout.IsCustom);
            var name = Utf8.GetBytes(layout.Name);
            writer.Write((byte)name.Length);
            writer.Write(name);
            writer.Write((byte)layout.Tiles.Count);
            foreach (var tile in layout.Tiles)
            {
                writer.Write((byte)tile.Kind);
                writer.Write((sbyte)tile.X);
                writer.Write((byte)tile.Z);
                writer.Write((sbyte)tile.Height);
                writer.Write((byte)tile.Rotation);
                if (format == Format) writer.Write(tile.SizeCode);
            }
            writer.Write((byte)layout.Devices.Count);
            foreach (var device in layout.Devices)
            {
                CheckKind(device);
                writer.Write((byte)device.Kind);
                writer.Write((byte)device.Rotation);
                WritePoint(writer, device.Position);
                if (device.Kind == DeviceKind.TeleportPortal) WritePoint(writer, device.Exit);
            }
            if (stream.Length > MaxBytes) throw new InvalidDataException("코스 데이터가 너무 큽니다.");
            return stream.ToArray();
        }

        public static CourseLayout Decode(byte[] bytes)
        {
            if (bytes == null || bytes.Length > MaxBytes) throw new InvalidDataException("코스 크기를 확인하세요.");
            try
            {
                using var stream = new MemoryStream(bytes, false);
                using var reader = new BinaryReader(stream, Utf8);
                uint magic = reader.ReadUInt32();
                byte format = reader.ReadByte();
                if (magic != Magic || format < LegacyFormat || format > Format)
                    throw new InvalidDataException("지원하지 않는 코스 형식입니다.");
                byte custom = reader.ReadByte();
                int length = reader.ReadByte();
                if (custom > 1 || length > CourseLayout.MaxNameLength * 3) throw new InvalidDataException();
                var layout = new CourseLayout { IsCustom = custom == 1, Name = Utf8.GetString(reader.ReadBytes(length)) };
                int count = reader.ReadByte();
                if (count > CourseLayout.MaxTiles) throw new InvalidDataException();
                for (int i = 0; i < count; ++i)
                {
                    var tile = new CourseTile
                    {
                        Kind = (TileKind)reader.ReadByte(), X = reader.ReadSByte(), Z = reader.ReadByte(),
                        Height = reader.ReadSByte(), Rotation = reader.ReadByte()
                    };
                    if (format == Format)
                    {
                        // 상·하위 4비트는 각각 길이와 폭을 2m 단위로 보관한다. 0은 원래 크기다.
                        byte size = reader.ReadByte();
                        tile = tile.Sized((size & 15) * 2, (size >> 4) * 2);
                        if (tile.SizeCode != size) throw new InvalidDataException("조각의 크기 표현을 확인하세요.");
                    }
                    else if (NeedsFormat3(tile) || format == LegacyFormat && tile.Kind > TileKind.Finish)
                        throw new InvalidDataException("이 코스 버전에서는 사용할 수 없는 조각입니다.");
                    layout.Tiles.Add(tile);
                }
                if (!layout.Validate(out string reason)) throw new InvalidDataException(reason);

                count = reader.ReadByte();
                if (count > MaxDevices) throw new InvalidDataException();
                for (int i = 0; i < count; ++i)
                {
                    var device = new PlacedDevice
                    {
                        Kind = (DeviceKind)reader.ReadByte(), Rotation = reader.ReadByte(), Owner = -1
                    };
                    CheckKind(device);
                    if (format < Format && device.Kind > DeviceKind.IceFloor)
                        throw new InvalidDataException("이 코스 버전에서는 사용할 수 없는 장치입니다.");
                    device.Position = ReadPoint(reader);
                    if (device.Kind == DeviceKind.TeleportPortal) device.Exit = ReadPoint(reader);
                    layout.Devices.Add(device);
                }
                if (stream.Position != stream.Length) throw new InvalidDataException();
                return layout;
            }
            catch (Exception error) when (error is EndOfStreamException || error is DecoderFallbackException)
            {
                throw new InvalidDataException("손상된 코스 데이터입니다.", error);
            }
        }

        private static void CheckKind(PlacedDevice device)
        {
            if ((int)device.Kind >= DeviceSpec.Count || (uint)device.Rotation >= 4)
                throw new InvalidDataException("장치 종류나 회전을 확인하세요.");
        }

        // X와 Z는 0.5m 격자다. Y는 표시용으로 보존하되 실제 적용 전에 설치 규칙으로 다시 구한다.
        private static void CheckPoint(Vector3 point)
        {
            if (!(point.X >= BuildField.Left && point.X <= BuildField.Right &&
                  point.Z >= BuildField.NearZ && point.Z <= BuildField.FarZ &&
                  point.X % BuildField.Grid == 0 && point.Z % BuildField.Grid == 0) ||
                float.IsNaN(point.Y) || float.IsInfinity(point.Y))
                throw new InvalidDataException("맵의 장치 좌표가 올바르지 않습니다.");
        }

        private static void WritePoint(BinaryWriter writer, Vector3 point)
        {
            CheckPoint(point);
            writer.Write((sbyte)(point.X / BuildField.Grid));
            writer.Write((byte)(point.Z / BuildField.Grid));
            writer.Write(point.Y);
        }

        private static Vector3 ReadPoint(BinaryReader reader)
        {
            float x = reader.ReadSByte() * BuildField.Grid;
            float z = reader.ReadByte() * BuildField.Grid;
            var point = new Vector3(x, reader.ReadSingle(), z);
            CheckPoint(point);
            return point;
        }
    }
}
