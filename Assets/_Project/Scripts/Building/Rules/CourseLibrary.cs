using System;
using System.IO;
using System.Numerics;

namespace WhoPutThatThere
{
    // 슬롯 번호만 파일명에 쓴다. 방에서 받은 코스는 직접 저장을 선택하기 전까지 메모리에만 둔다.
    public sealed class CourseLibrary
    {
        public const int Slots = 6;
        private readonly string folder;
        public CourseLibrary(string dataPath) => folder = Path.Combine(dataPath, "Courses");

        private string FileFor(int slot)
        {
            if ((uint)slot >= Slots) throw new ArgumentOutOfRangeException(nameof(slot));
            return Path.Combine(folder, $"Course{slot + 1}.wptt");
        }

        public bool Exists(int slot) => File.Exists(FileFor(slot));

        public bool Read(int slot, out CourseLayout layout, out string error)
        {
            layout = null;
            try
            {
                using var stream = File.OpenRead(FileFor(slot));
                if (stream.Length <= 0 || stream.Length > CourseCodec.MaxBytes) throw new InvalidDataException();
                using var reader = new BinaryReader(stream);
                layout = CourseCodec.Decode(reader.ReadBytes((int)stream.Length));
                error = string.Empty;
                return true;
            }
            catch (Exception ex) when (ex is IOException || ex is InvalidDataException || ex is UnauthorizedAccessException)
            {
                error = "맵을 읽을 수 없습니다. 파일 버전과 내용을 확인하세요.";
                return false;
            }
        }

        public bool Save(int slot, CourseLayout layout, bool replace, out string error)
        {
            string path = FileFor(slot);
            string staging = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                var bytes = CourseCodec.Encode(layout);
                Directory.CreateDirectory(folder);
                File.WriteAllBytes(staging, bytes);
                // 저장 실패 시 기존 파일을 지우지 않는다. 다른 창이 먼저 만든 슬롯도 보호한다.
                if (replace && File.Exists(path)) File.Replace(staging, path, null);
                else File.Move(staging, path);
                error = string.Empty;
                return true;
            }
            catch (Exception ex) when (ex is IOException || ex is InvalidDataException || ex is UnauthorizedAccessException)
            {
                error = "저장할 수 없습니다. 맵 이름과 슬롯, 쓰기 권한을 확인하세요.";
                try { File.Delete(staging); }
                catch (Exception cleanup) when (cleanup is IOException || cleanup is UnauthorizedAccessException) { }
                return false;
            }
        }

        // 원본의 첫 세 점프 구간과 분기점에서 여섯 가지 작동 방식을 바로 시험할 수 있다.
        public static CourseLayout Showcase()
        {
            var course = new CourseLayout { Name = "장치 실험실" };
            void Add(DeviceKind kind, int x, int z, int exitX = 0, int exitZ = 0) =>
                course.Devices.Add(new PlacedDevice
                {
                    Kind = kind, Owner = -1, Position = new Vector3(x, 0, z), Exit = new Vector3(exitX, 0, exitZ)
                });
            Add(DeviceKind.JumpPad, -1, 11);
            Add(DeviceKind.RotatingHammer, 1, 20);
            Add(DeviceKind.IceFloor, 0, 28);
            Add(DeviceKind.TeleportPortal, -11, 33, -11, 64);
            Add(DeviceKind.MovingPlatform, 4, 38);
            Add(DeviceKind.FakeFloor, 4, 44);
            return course;
        }
    }
}
