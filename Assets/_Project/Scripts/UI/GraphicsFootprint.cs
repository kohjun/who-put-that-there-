using System.Globalization;
using UnityEngine;
using UnityEngine.Profiling;

namespace WhoPutThatThere
{
    // F10으로 복사하거나 측정 구간이 끝날 때에만 조회한다. 둘 다 전체 프로세스 기준이다.
    // 드라이버 할당량과 텍스처 사용량에는 교집합이 있으므로 합산하지 않는다.
    internal readonly struct GraphicsFootprint
    {
        internal readonly string Driver, Textures;

        internal static GraphicsFootprint Capture() =>
            new(Profiler.GetAllocatedMemoryForGraphicsDriver(), Texture.currentTextureMemory);

        internal GraphicsFootprint(long driverBytes, ulong textureBytes)
        {
            static string MiB(ulong value) => value == 0 ? "NA" :
                (value / 1048576.0).ToString("F2", CultureInfo.InvariantCulture);
            Driver = MiB(driverBytes > 0 ? (ulong)driverBytes : 0);
            Textures = MiB(textureBytes);
        }

        internal string Append(string snapshot)
        {
            if (string.IsNullOrEmpty(snapshot)) return snapshot;
            return snapshot.Insert(snapshot.IndexOf('\n'), "\tdriver_mib\ttextures_mib") +
                $"\t{Driver}\t{Textures}";
        }
    }
}
