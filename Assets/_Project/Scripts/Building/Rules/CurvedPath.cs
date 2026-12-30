using System;

namespace WhoPutThatThere
{
    // 조각 치수, 곡률과 상승량을 편집기, 호스트, 렌더 메시와 충돌체가 공유한다.
    internal static class CurvedPath
    {
        internal const float Tau = 2 * MathF.PI;
        internal const int Sections = 64;
        private const int Quarter = Sections / 4;
        private static readonly float[] centers = new float[Sections + 1];
        private static readonly (float x, float z)[,] island = new (float, float)[15, Quarter + 1];

        static CurvedPath()
        {
            for (int i = 1; i < Sections; ++i)
            {
                float a = i * Tau / Sections;
                centers[i] = 2.45f * MathF.Sin(a) * (1 - MathF.Cos(a));
            }
            // 초타원 한 사분면을 표로 만들고 대칭 복사한다. 축의 끝점은 오차 없이 스냅된다.
            for (int k = 0; k < 15; k++)
            {
                float power = MathF.Pow(2, k / 7f);
                island[k, 0] = (0, 1);
                island[k, Quarter] = (1, 0);
                for (int i = 1; i < Quarter; ++i)
                {
                    float x = MathF.Sin(i * Tau / Sections), z = MathF.Cos(i * Tau / Sections);
                    float r = k == 7 ? 1 : MathF.Pow(MathF.Pow(x, power) + MathF.Pow(z, power), -1f / power);
                    island[k, i] = (x * r, z * r);
                }
            }
        }

        internal static int Count(TileKind kind) => kind == TileKind.Spiral ? Sections + 16 : Sections;

        internal static float LaneHalf(CourseTile tile) => tile.Kind == TileKind.Curve
            ? 2.45f * (tile.Breadth / 12f)
            : Math.Min(tile.Breadth / 8f, Math.Min(tile.Bend - 1.5f, Math.Min(tile.Breadth, tile.Length) * .5f - tile.Bend));

        private static float Offset(CourseTile tile, int index)
        {
            // 가장 큰 굽이에서도 도로 바깥쪽이 예약한 폭을 벗어나지 않게 한다.
            float scale = Math.Clamp(tile.Bend / 6f, -1.11f, 1.11f);
            return centers[index] * scale * (tile.Breadth / 12f);
        }

        private static float CurveX(CourseTile tile, float row)
        {
            int i = Math.Clamp((int)row, 0, Sections - 1);
            float first = Offset(tile, i);
            return first + (Offset(tile, i + 1) - first) * (row - i);
        }

        internal static (float x, float y, float z) Row(CourseTile tile, int index, float across)
        {
            if (tile.Kind == TileKind.RoundIsland)
            {
                int i = index % Sections;
                int folded = i % (2 * Quarter);
                var p = island[tile.Bend + 7, Math.Min(folded, 2 * Quarter - folded)];
                float x = i >= 2 * Quarter ? -p.x : p.x;
                float z = i > Quarter && i < 3 * Quarter ? -p.z : p.z;
                return (x * tile.Breadth * .5f * across, 0, z * tile.Length * .5f * across);
            }
            if (tile.Kind == TileKind.Curve)
            {
                float t = index / (float)Sections;
                return (Offset(tile, index) + LaneHalf(tile) * across, tile.Rise * t, tile.Length * (t - .5f));
            }
            float r = tile.Bend - across * LaneHalf(tile);
            int j = index - 8;
            if (j <= 0) return (-r, 0, j * tile.Length / 16f);
            if (j >= Sections) return (-r, tile.Rise, (j - Sections) * tile.Length / 16f);
            float a = j * Tau / Sections;
            return (-r * MathF.Cos(a), tile.Rise * j / (float)Sections, r * MathF.Sin(a));
        }

        internal static bool Covers(CourseTile tile, float dx, float dz)
        {
            if (tile.Kind != TileKind.Spiral) return Supports(tile, dx, dz, 0, 0);
            if ((tile.Rotation & 1) != 0) (dx, dz) = (-dz, dx);
            if (tile.Rotation >= 2) dx = -dx;
            float half = LaneHalf(tile);
            if (Math.Abs(dx + tile.Bend) <= half && Math.Abs(dz) <= tile.Length * .5f) return true;
            // 원 대신 실제 64각형의 해당 변에 투영한다.
            float sector = Tau / Sections;
            float angle = MathF.Atan2(Math.Abs(dz), Math.Abs(dx));
            float projection = MathF.Sqrt(dx * dx + dz * dz) * MathF.Cos(angle % sector - sector * .5f);
            return Math.Abs(projection / MathF.Cos(sector * .5f) - tile.Bend) <= half + .00001f;
        }

        internal static bool Supports(CourseTile tile, float dx, float dz, float halfX, float halfZ)
        {
            if (!tile.IsShaped) return true;
            if (tile.Kind == TileKind.Spiral) return false;
            if ((tile.Rotation & 1) != 0) (dx, dz, halfX, halfZ) = (-dz, dx, halfZ, halfX);
            if (tile.Rotation >= 2) { dx = -dx; dz = -dz; }
            if (tile.Kind == TileKind.RoundIsland)
            {
                // 볼록하고 두 축에 대칭이다. 가장 먼 모서리가 속한 현 하나만 검사하면 된다.
                float u = (Math.Abs(dx) + halfX) * 2 / tile.Breadth;
                float v = (Math.Abs(dz) + halfZ) * 2 / tile.Length;
                int i = Math.Min(Quarter - 1, (int)(MathF.Atan2(u, v) * Sections / Tau));
                var a = island[tile.Bend + 7, i];
                var b = island[tile.Bend + 7, i + 1];
                return (u - a.x) * (a.z - b.z) + (v - a.z) * (b.x - a.x) <= .000001f;
            }
            float back = ((dz - halfZ) / tile.Length + .5f) * Sections;
            float front = ((dz + halfZ) / tile.Length + .5f) * Sections;
            float lane = LaneHalf(tile);
            if (back < 0 || front > Sections || Math.Abs(dx - CurveX(tile, back)) + halfX > lane ||
                Math.Abs(dx - CurveX(tile, front)) + halfX > lane) return false;
            // 네 모서리가 걸쳐 있어도 중간의 굽이가 밖으로 나갈 수 있다.
            for (int i = (int)Math.Ceiling(back); i < front; ++i)
                if (Math.Abs(dx - Offset(tile, i)) + halfX > lane) return false;
            return true;
        }
    }
}
