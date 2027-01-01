using System.Collections.Generic;
using UnityEngine;

namespace WhoPutThatThere
{
    internal sealed partial class CourseTileMesh
    {
        // 띠와 흰색 표식은 상판을 나눠 칠한다. 돌출 장식이나 겹치는 삼각형을 넣지 않아
        // 렌더러와 정적 MeshCollider가 메시 한 벌을 그대로 공유할 수 있다.
        private static readonly float[] Band = { -1, -.92f, -.86f, -.04f, .04f, .86f, .92f, 1 };
        private static readonly Vector3 BaseDrop = Vector3.down * .68f;

        // 재질과 UV 때문에 갈라진 이음매의 법선을 메시 생성 시 한 번만 평균화한다.
        // 정점·삼각형·주행면 높이는 그대로이므로 충돌 메시의 정밀도와 순서도 유지된다.
        private void SmoothShoulders(Mesh mesh)
        {
            var normals = mesh.normals;
            var sums = new Dictionary<Vector3, Vector3>(points.Count);
            for (int i = 0; i < points.Count; ++i)
            {
                sums.TryGetValue(points[i], out var sum);
                sums[points[i]] = sum + normals[i];
            }
            for (int i = 0; i < points.Count; ++i)
            {
                var sum = sums[points[i]];
                if (sum.sqrMagnitude > .0001f) normals[i] = sum.normalized;
            }
            mesh.normals = normals;
        }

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

        // 위쪽 폭은 설치·점프 판정 그대로 둔다. 아래쪽만 중심선 쪽으로 접고 밝은
        // 어깨를 남겨, 아래층에서 봐도 도로가 어느 방향으로 빠져나가는지 알 수 있게 한다.
        private void ProfiledLip(Vector3 a, Vector3 b, Vector3 insetA, Vector3 insetB, bool rib)
        {
            var upper = Vector3.down * .16f;
            var middle = Vector3.down * .38f;
            var shoe = Vector3.down * .54f;
            Quad(rib ? Mark : Rim, a, a + upper, b + upper, b);
            var u = a + middle + insetA * .24f;
            var v = b + middle + insetB * .24f;
            Quad(Rim, a + upper, u, v, b + upper);
            Quad(rib ? Rim : Ink, u, a + insetA + shoe, b + insetB + shoe, v);
            Quad(Ink, a + insetA + shoe, a + insetA + BaseDrop, b + insetB + BaseDrop, b + insetB + shoe);
        }

        private List<Vector2> Trackway(CourseTile tile)
        {
            int count = CurvedPath.Count(tile.Kind);
            // 측면과 밑판의 정점은 기존 투영을 쓴다. 윗면만 경로의 누적 길이와 폭으로 펼친다.
            // 나선의 같은 XZ를 두 번 지나더라도 경사와 무늬가 함께 이어진다.
            var rows = new int[count, Band.Length - 1];
            for (int i = 0; i < count; ++i)
            {
                for (int j = 0; j < Band.Length - 1; ++j)
                {
                    int color = j switch
                    {
                        0 or 6 => Rim, 1 or 5 => Mark,
                        // 중앙은 시선을 가로막지 않도록 진입과 진출에만 표식을 남긴다.
                        3 when i < 2 || i >= count - 2 => Mark,
                        _ => Top
                    };
                    var a = Track(tile, i, Band[j]);
                    var b = Track(tile, i + 1, Band[j]);
                    var c = Track(tile, i + 1, Band[j + 1]);
                    var d = Track(tile, i, Band[j + 1]);
                    rows[i, j] = points.Count;
                    Quad(color, a, b, c, d);
                    if (i == 0) SideLip(d, a, Rim);
                    if (i == count - 1) SideLip(b, c, Rim);
                }
                var left = Track(tile, i, -1);
                var right = Track(tile, i, 1);
                var nextLeft = Track(tile, i + 1, -1);
                var nextRight = Track(tile, i + 1, 1);
                const float fold = .064f;
                var inset = i == 0 ? Vector3.zero : (right - left) * fold;
                var ahead = i + 1 == count ? Vector3.zero : (nextRight - nextLeft) * fold;
                bool rib = i % 8 < 2;
                ProfiledLip(left, nextLeft, inset, ahead, rib);
                ProfiledLip(nextRight, right, -ahead, -inset, rib);
                Quad(Ink, right + BaseDrop - inset, nextRight + BaseDrop - ahead,
                    nextLeft + BaseDrop + ahead, left + BaseDrop + inset);
            }

            var uv = Projection();
            float half = CurvedPath.LaneHalf(tile);
            float v = offsetZ;
            var previous = Track(tile, 0, 0);
            for (int i = 0; i < count; i++)
            {
                var next = Track(tile, i + 1, 0);
                float end = v + Vector3.Distance(previous, next) * printZ;
                for (int j = 0; j < Band.Length - 1; j++)
                {
                    int first = rows[i, j];
                    float left = offsetX + Band[j] * half * printX;
                    float right = offsetX + Band[j + 1] * half * printX;
                    uv[first] = new Vector2(left, v);
                    uv[first + 1] = new Vector2(left, end);
                    uv[first + 2] = new Vector2(right, end);
                    uv[first + 3] = new Vector2(right, v);
                }
                v = end;
                previous = next;
            }
            return uv;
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
                ProfiledLip(a * 4, b * 4, a * -.25f, b * -.25f, (i & 7) < 2);
                FanFace(Ink, BaseDrop, b * 3.75f + BaseDrop, a * 3.75f + BaseDrop);
            }
        }
    }
}
