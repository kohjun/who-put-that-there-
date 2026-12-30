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
        public const int MaxBytes = 3600; // 형식 4는 한글 20자, 조각 160개, 포털 160쌍이 3589바이트다.
        private const uint Magic = 0x54545057; // WPTT
        private const byte LegacyFormat = 1, FestivalFormat = 2, SizeFormat = 3, Format = 4, ThemeFormat = 5,
            MotionFormat = 6, TrapFormat = 7, ShapeFormat = 8;
        private static readonly UTF8Encoding Utf8 = new UTF8Encoding(false, true);

        private static bool NeedsFormat3(CourseTile tile) => tile.Kind > TileKind.Balloon || tile.Resized ||
            tile.Height + tile.Rise > 3 || tile.IsGate && tile.Height != 0;

        private static bool OldBounds(Vector3 p) =>
            p.X >= BuildField.Left && p.X <= BuildField.Right && p.Z >= BuildField.NearZ && p.Z <= BuildField.FarZ;

        private static bool NeedsFormat4(PlacedDevice device) => device.Kind > DeviceKind.Pendulum ||
            !OldBounds(device.Position) || device.Kind == DeviceKind.TeleportPortal && !OldBounds(device.Exit);

        public static byte[] Encode(CourseLayout layout)
        {
            if (layout == null) throw new InvalidDataException("저장할 코스가 없습니다.");
            if (!layout.Validate(out string reason)) throw new InvalidDataException(reason);
            if (layout.Devices.Count > MaxDevices) throw new InvalidDataException("장치가 너무 많습니다.");

            using var stream = new MemoryStream();
            using var writer = new BinaryWriter(stream, Utf8, true);
            writer.Write(Magic);
            // 새 조각이 없는 맵은 원래 형식과 바이트 단위로 호환되게 보관한다.
            byte format = layout.Tiles.Exists(t => t.IsShaped) ? ShapeFormat :
                layout.Tiles.Exists(t => t.IsTrap) ? TrapFormat :
                layout.Tiles.Exists(t => t.IsKinetic) ? MotionFormat : layout.Theme != CourseTheme.Sky ? ThemeFormat :
                layout.RequiresVerticalFormat() || layout.Devices.Exists(NeedsFormat4) ? Format :
                layout.Tiles.Exists(NeedsFormat3) || layout.Devices.Exists(d => d.Kind > DeviceKind.IceFloor) ? SizeFormat :
                layout.Tiles.Exists(t => t.Kind > TileKind.Finish) ? FestivalFormat : LegacyFormat;
            writer.Write(format);
            writer.Write(layout.IsCustom);
            if (format >= ThemeFormat) writer.Write((byte)layout.Theme);
            var name = Utf8.GetBytes(layout.Name);
            writer.Write((byte)name.Length);
            writer.Write(name);
            writer.Write((byte)layout.Tiles.Count);
            foreach (var tile in layout.Tiles)
            {
                writer.Write((byte)tile.Kind);
                if (format >= Format)
                {
                    writer.Write((short)tile.X);
                    writer.Write((short)tile.Z);
                    writer.Write((byte)(tile.Height - CourseLayout.MinHeight));
                    writer.Write((byte)(tile.Rotation | tile.Tint << 2));
                }
                else
                {
                    writer.Write((sbyte)tile.X);
                    writer.Write((byte)tile.Z);
                    writer.Write((sbyte)tile.Height);
                    writer.Write((byte)tile.Rotation);
                }
                if (format >= SizeFormat) writer.Write(tile.SizeCode);
            }
            bool wide = format >= Format && layout.IsCustom;
            writer.Write((byte)layout.Devices.Count);
            foreach (var device in layout.Devices)
            {
                CheckKind(device);
                writer.Write((byte)device.Kind);
                writer.Write((byte)device.Rotation);
                WritePoint(writer, device.Position, wide);
                if (device.Kind == DeviceKind.TeleportPortal) WritePoint(writer, device.Exit, wide);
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
                if (magic != Magic || format < LegacyFormat || format > ShapeFormat)
                    throw new InvalidDataException("지원하지 않는 코스 형식입니다.");
                byte custom = reader.ReadByte();
                var theme = format >= ThemeFormat ? (CourseTheme)reader.ReadByte() : CourseTheme.Sky;
                if (format >= ThemeFormat && (custom != 1 || format == ThemeFormat && theme == CourseTheme.Sky || theme > CourseTheme.Scrap))
                    throw new InvalidDataException("지원하지 않는 코스 테마입니다.");
                int length = reader.ReadByte();
                if (custom > 1 || length > CourseLayout.MaxNameLength * 3) throw new InvalidDataException();
                var layout = new CourseLayout { Theme = theme, IsCustom = custom == 1, Name = Utf8.GetString(reader.ReadBytes(length)) };
                int count = reader.ReadByte();
                if (count > CourseLayout.MaxTiles) throw new InvalidDataException();
                for (int i = 0; i < count; ++i)
                {
                    var tile = new CourseTile { Kind = (TileKind)reader.ReadByte() };
                    if (format >= Format)
                    {
                        tile.X = reader.ReadInt16();
                        tile.Z = reader.ReadInt16();
                        tile.Height = reader.ReadByte() + CourseLayout.MinHeight;
                        int style = reader.ReadByte();
                        tile.Rotation = style & 3;
                        tile.Tint = style >> 2; // 상위 예약 비트는 InBounds에서 거절한다.
                    }
                    else
                    {
                        tile.X = reader.ReadSByte();
                        tile.Z = reader.ReadByte();
                        tile.Height = reader.ReadSByte();
                        tile.Rotation = reader.ReadByte();
                    }
                    if (format >= SizeFormat)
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
                if ((format == ShapeFormat) != layout.Tiles.Exists(t => t.IsShaped))
                    throw new InvalidDataException("곡면 지형과 맵 버전이 일치하지 않습니다.");
                if (format < ShapeFormat && (format == TrapFormat) != layout.Tiles.Exists(t => t.IsTrap))
                    throw new InvalidDataException("코스 형식과 코스 함정을 확인하세요.");
                if (format < TrapFormat && (format == MotionFormat) != layout.Tiles.Exists(t => t.IsKinetic))
                    throw new InvalidDataException("코스 형식과 움직이는 지형을 확인하세요.");
                if (!layout.Validate(out string reason)) throw new InvalidDataException(reason);

                if (format < Format && layout.RequiresVerticalFormat())
                    throw new InvalidDataException("이 코스 버전에서 지원하지 않는 위치 또는 층입니다.");

                bool wide = format >= Format && layout.IsCustom;
                count = reader.ReadByte();
                if (count > MaxDevices) throw new InvalidDataException();
                for (int i = 0; i < count; ++i)
                {
                    var device = new PlacedDevice
                    {
                        Kind = (DeviceKind)reader.ReadByte(), Rotation = reader.ReadByte(), Owner = -1
                    };
                    CheckKind(device);
                    if (format < SizeFormat && device.Kind > DeviceKind.IceFloor ||
                        format < Format && device.Kind > DeviceKind.Pendulum)
                        throw new InvalidDataException("이 코스 버전에서는 사용할 수 없는 장치입니다.");
                    device.Position = ReadPoint(reader, wide);
                    if (device.Kind == DeviceKind.TeleportPortal) device.Exit = ReadPoint(reader, wide);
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

        // 새 사용자 코스의 장치는 0.5m 단위 부호 있는 세 정수로 기록한다.
        // 기존 슬롯과 Sky Factory는 실수 높이(.35m 등)를 그대로 보관한다.
        private static void CheckPoint(Vector3 point, bool wide)
        {
            bool valid = wide ? point.X >= CourseLayout.MinX && point.X <= CourseLayout.MaxX &&
                point.Z >= CourseLayout.MinZ && point.Z <= CourseLayout.MaxZ &&
                point.Y >= CourseLayout.MinHeight && point.Y <= CourseLayout.MaxHeight && point.Y % BuildField.Grid == 0 :
                OldBounds(point) && !float.IsNaN(point.Y) && !float.IsInfinity(point.Y);
            if (!valid || point.X % BuildField.Grid != 0 || point.Z % BuildField.Grid != 0)
                throw new InvalidDataException("맵의 장치 좌표가 올바르지 않습니다.");
        }

        private static void WritePoint(BinaryWriter writer, Vector3 point, bool wide)
        {
            CheckPoint(point, wide);
            if (wide)
            {
                writer.Write((short)(point.X / BuildField.Grid));
                writer.Write((short)(point.Y / BuildField.Grid));
                writer.Write((short)(point.Z / BuildField.Grid));
            }
            else
            {
                writer.Write((sbyte)(point.X / BuildField.Grid));
                writer.Write((byte)(point.Z / BuildField.Grid));
                writer.Write(point.Y);
            }
        }

        private static Vector3 ReadPoint(BinaryReader reader, bool wide)
        {
            Vector3 point;
            if (wide)
                point = new Vector3(reader.ReadInt16(), reader.ReadInt16(), reader.ReadInt16()) * BuildField.Grid;
            else
            {
                float x = reader.ReadSByte() * BuildField.Grid;
                float z = reader.ReadByte() * BuildField.Grid;
                point = new Vector3(x, reader.ReadSingle(), z);
            }
            CheckPoint(point, wide);
            return point;
        }
    }
}
