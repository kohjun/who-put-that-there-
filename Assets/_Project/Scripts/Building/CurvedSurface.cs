using UnityEngine;

namespace WhoPutThatThere
{
    internal sealed partial class CourseTileMesh
    {
        // 띠와 흰색 표식은 상판을 나눠 칠한다. 돌출 장식이나 겹치는 삼각형을 넣지 않아
        // 렌더러와 정적 MeshCollider가 메시 한 벌을 그대로 공유할 수 있다.
        private static readonly float[] Band = { -1, -.92f, -.86f, -.04f, .04f, .86f, .92f, 1 };
        private static readonly Vector3 BaseDrop = Vector3.down * .68f;

        private static Vector3 Track(CourseTile tile, int i, float side)
        {
            var p = CurvedPath.Row(tile, i, side);
            return new Vector3(p.x, p.y, p.z);
        }

        private void SideLip(Vector3 a, Vector3 b, int paint)
        {
            var lower = Vector3.down * .43f;
            Quad(paint, a, a + lower, b + lower, b);
            Quad(Ink, a + lower, a + BaseDrop, b + BaseDrop, b + lower);
        }

        private void Trackway(CourseTile tile)
        {
            int count = CurvedPath.Count(tile.Kind);
            for (int i = 0; i < count; ++i)
            {
                for (int j = 0; j < Band.Length - 1; ++j)
                {
                    int color = j switch
                    {
                        0 or 6 => Rim, 1 or 5 => Mark,
                        3 when (i / (tile.Kind == TileKind.Spiral ? 3 : 5)) % 2 == 0 => Mark,
                        _ => Top
                    };
                    var a = Track(tile, i, Band[j]);
                    var b = Track(tile, i + 1, Band[j]);
                    var c = Track(tile, i + 1, Band[j + 1]);
                    var d = Track(tile, i, Band[j + 1]);
                    Quad(color, a, b, c, d);
                    if (i == 0) SideLip(d, a, Rim);
                    if (i == count - 1) SideLip(b, c, Rim);
                }
                var left = Track(tile, i, -1);
                var right = Track(tile, i, 1);
                var nextLeft = Track(tile, i + 1, -1);
                var nextRight = Track(tile, i + 1, 1);
                SideLip(left, nextLeft, i % 8 == 0 ? Mark : Rim);
                SideLip(nextRight, right, i % 8 == 0 ? Mark : Rim);
                Quad(Ink, right + BaseDrop, nextRight + BaseDrop, nextLeft + BaseDrop, left + BaseDrop);
            }
        }

        private void FanFace(int color, Vector3 center, Vector3 a, Vector3 b)
        {
            int n = points.Count;
            points.Add(center); points.Add(a); points.Add(b);
            faces[color].Add(n); faces[color].Add(n + 1); faces[color].Add(n + 2);
        }

        private static Vector3 Radial(CourseTile tile, int i)
        {
            var p = CurvedPath.Row(tile, i, .25f);
            return new Vector3(p.x, 0, p.z);
        }

        private void Island(CourseTile tile)
        {
            for (int i = 0; i < CurvedPath.Sections; ++i)
            {
                var a = Radial(tile, i);
                var b = Radial(tile, i + 1);
                FanFace(Top, Vector3.zero, a * 3.38f, b * 3.38f);
                Quad(Mark, a * 3.38f, a * 3.5f, b * 3.5f, b * 3.38f);
                Quad((i & 7) < 2 ? Mark : Rim, a * 3.5f, a * 4, b * 4, b * 3.5f);
                SideLip(a * 4, b * 4, (i & 7) < 2 ? Mark : Rim);
                FanFace(Ink, BaseDrop, b * 4 + BaseDrop, a * 4 + BaseDrop);
            }
        }
    }
}
