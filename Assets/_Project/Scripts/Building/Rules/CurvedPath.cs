using System;

namespace WhoPutThatThere
{
    // 저장하는 값은 조각 종류와 변환뿐이다. 모든 참가자가 같은 단면을 이어 상판과 충돌체를 만든다.
    internal static class CurvedPath
    {
        internal const float Tau = 2 * MathF.PI, HalfLane = 2.45f;
        internal const int Sections = 64;
        private static readonly float[] centers = Sample();
        private static readonly float Inradius = 4 * MathF.Cos(MathF.PI / Sections);

        private static float[] Sample()
        {
            var result = new float[Sections + 1];
            for (int i = 1; i < Sections; ++i)
            {
                float a = i * Tau / Sections;
                result[i] = 2.45f * MathF.Sin(a) * (1 - MathF.Cos(a));
            }
            return result;
        }

        internal static float CurveX(float z)
        {
            float scaled = Math.Clamp((z + 8) * 4, 0, Sections);
            int i = Math.Min((int)scaled, Sections - 1);
            return centers[i] + (centers[i + 1] - centers[i]) * (scaled - i);
        }

        internal static int Count(TileKind kind) => kind == TileKind.Spiral ? Sections + 16 : Sections;

        internal static (float x, float y, float z) Row(TileKind kind, int index, float across)
        {
            if (kind == TileKind.Curve)
                return (centers[index] + HalfLane * across, 0, index * .25f - 8);
            float r = 5 - across * 2;
            int j = index - 8;
            if (j <= 0) return (-r, 0, j);
            if (j >= Sections) return (-r, 6, j - Sections);
            float a = j * Tau / Sections;
            return (-r * MathF.Cos(a), 6f * j / Sections, r * MathF.Sin(a));
        }

        internal static bool Covers(CourseTile tile, float dx, float dz)
        {
            if (tile.Kind != TileKind.Spiral) return Supports(tile.Kind, tile.Rotation, dx, dz, 0, 0);
            if ((tile.Rotation & 1) != 0) (dx, dz) = (-dz, dx);
            if (tile.Rotation >= 2) dx = -dx;
            float radiusSq = dx * dx + dz * dz;
            return dx >= -7 && dx <= -3 || radiusSq >= 9 && radiusSq <= 49;
        }

        // 호스트와 미리보기가 함께 쓰는 설치 판정. 회전을 되돌린 후 장치 밑면 전체를 비교한다.
        internal static bool Supports(TileKind kind, int rotation, float dx, float dz, float halfX, float halfZ)
        {
            if (kind == TileKind.RoundIsland)
            {
                float u = Math.Abs(dx) + halfX, v = Math.Abs(dz) + halfZ;
                // 64각형의 내접원 안에서만 허용한다.
                return u * u + v * v <= Inradius * Inradius;
            }
            if (kind != TileKind.Curve) return kind != TileKind.Spiral;
            if ((rotation & 1) != 0) (dx, dz, halfX, halfZ) = (-dz, dx, halfZ, halfX);
            if (rotation >= 2) { dx = -dx; dz = -dz; }
            float back = dz - halfZ, front = dz + halfZ;
            if (back < -8 || front > 8 || Math.Abs(dx - CurveX(back)) + halfX > HalfLane ||
                Math.Abs(dx - CurveX(front)) + halfX > HalfLane) return false;
            // 네 모서리가 걸쳐 있어도 중간의 굽이가 밖으로 나갈 수 있다.
            for (int i = (int)Math.Ceiling((back + 8) * 4); i < (front + 8) * 4; ++i)
                if (Math.Abs(dx - centers[i]) + halfX > HalfLane) return false;
            return true;
        }
    }
}
