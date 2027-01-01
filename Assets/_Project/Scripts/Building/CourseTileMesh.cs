using System.Collections.Generic;
using UnityEngine;

namespace WhoPutThatThere
{
    // 같은 모양은 메시를 공유한다. 윗판, 테두리, 기계, 표식의 네 색을 한 렌더러로 묶는다.
    internal sealed partial class CourseTileMesh
    {
        private const int Top = 0, Rim = 1, Ink = 2, Mark = 3;
        private readonly List<Vector3> points = new List<Vector3>();
        private readonly List<int>[] faces = { new List<int>(), new List<int>(), new List<int>(), new List<int>() };

        public Mesh Make(CourseTile tile, CourseTheme theme = CourseTheme.Sky,
            CourseProfile profile = CourseProfile.Standard, byte pattern = 0)
        {
            var kind = tile.Kind;
            if (!tile.IsProp && !tile.IsKinetic)
                PreparePrint(tile, theme, pattern);
            if (tile.IsShaped)
            {
                // 렌더러와 MeshCollider가 한 메시를 공유하는 구간은 법선만 둥글게 잇는다.
                List<Vector2> uv = null;
                if (kind == TileKind.RoundIsland) Island(tile);
                else uv = Trackway(tile);
                return Finish("Workshop" + kind, uv, theme == CourseTheme.Bubble);
            }
            if (tile.IsKinetic) Guideway(tile);
            else if (tile.IsTrap) TrapSocket(kind);
            else if (tile.IsBarrier) Barrier(tile);
            else if (tile.IsDecoration) Decoration(kind, theme, profile);
            else if (theme != CourseTheme.Sky)
            {
                DistrictFloor(tile, theme, profile, pattern);
                if ((pattern & CourseSeams.Plinth) != 0) Plinth(theme, profile);
                if ((pattern & CourseSeams.Gallery) != 0) GalleryFrame(tile, theme);
                return Finish("Workshop" + theme + kind);
            }
            else if (tile.IsIncline) Incline(tile, profile, pattern);
            else
            {
                Flat(tile, profile, pattern);
                Splices(tile, pattern);
                if (kind == TileKind.Truss) Truss(tile);
                if (kind == TileKind.Piston) Piston();
            }
            return Finish("Workshop" + kind);
        }

        // 바닥 무늬보다 위에 놓이는 중립 함정의 받침. 발과 설치 광선은 원래 발판에 닿는다.
        private void TrapSocket(TileKind kind)
        {
            Disc(Ink, Vector3.up * .078f, Vector3.right, Vector3.back, .78f, 20, .078f);
            Disc(Rim, Vector3.up * .112f, Vector3.right, Vector3.back, .71f, 20, .035f);
            Disc(Top, Vector3.up * .135f, Vector3.right, Vector3.back, .59f, 20, .025f);
            Disc(Ink, Vector3.up * .15f, Vector3.right, Vector3.back, .46f, 16, .017f);
            for (int i = 0; i < 8; i++)
            {
                var bolt = Quaternion.Euler(0, 45 * i, 0) * new Vector3(0, .13f, .645f);
                Disc(Mark, bolt, Vector3.right, Vector3.back, .041f, 6, .02f);
            }
            // 판정과 같은 로컬 축으로 밀려날 방향을 새긴다. 좌우 교대 장치에는 두 표식을 쓴다.
            if (kind == TileKind.Taffy || kind == TileKind.Jet || kind == TileKind.Switch ||
                kind == TileKind.Geyser || kind == TileKind.Wreck) Arrow(Vector3.forward);
            if (kind == TileKind.Neon || kind == TileKind.Popcorn)
            {
                Arrow(Vector3.left);
                Arrow(Vector3.right);
            }

            void Arrow(Vector3 direction)
            {
                var across = Vector3.Cross(direction, Vector3.up);
                var p = direction * .694f + Vector3.up * .16f;
                for (int side = -1; side <= 1; side += 2)
                    Rail(Mark, p + across * (.139f * side), direction * .086f - across * (.14f * side),
                        direction * .052f + across * (.032f * side), .042f);
            }
        }

        private void Guideway(CourseTile tile)
        {
            if (tile.Kind != TileKind.Train)
            {
                // 설치 미리보기에도 같은 작동 면적을 쓴다. 실제 주행 시에는 전용 모형이 대체한다.
                Block(Top, 0, 0, 0, tile.Breadth, tile.Length, .35f, .35f);
                return;
            }
            for (int i = -11; i <= 11; ++i)
            {
                Block(Ink, 0, -7.32f, i * 2, 7.6f, .5f, .4f, .12f);
                Block(Mark, 0, -7.31f, i * 2, 1.6f, .28f, .08f, .08f);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                Block(Rim, side * 2.85f, -7, 0, .48f, 46, .34f, .08f);
                Block(Top, side * 2.85f, -7.66f, 0, .69f, 46, .31f, .1f);
                // 열차 바퀴가 구르는 -7m 접선 아래에만 침목 볼트와 대각 브레이스를 넣는다.
                for (int tie = -11; tie <= 11; ++tie)
                {
                    var bolt = new Vector3(side * 3.432f, -7.25f, tie * 2);
                    Disc(Top, bolt, Vector3.right, Vector3.back, .144f, 6, .075f);
                    Disc(Ink, bolt + Vector3.up * .006f, Vector3.right, Vector3.back, .064f, 6);
                    if (tie == 11) break;
                    var beam = new Vector3(side * 2.96f, -7.5f, tie * 2 + 1);
                    Rail(tie % 2 == 0 ? Rim : Mark, beam,
                        new Vector3(0, tie % 2 == 0 ? .204f : -.204f, .987f), Vector3.up * .069f, .19f);
                }
            }
        }

        private void Flat(CourseTile tile, CourseProfile profile, byte pattern)
        {
            var kind = tile.Kind;
            float w = tile.Width, d = tile.Depth;
            Mould(Top, w - .076f, d - .076f, 0, .54f, .255f);
            Mould(Rim, w, d, -.526f, .254f, .24f);
            Block(Ink, 0, -.78f, 0, w - .4f, d - .4f, .205f, .22f);
            SkyFrame(w, d, profile);
            DistrictTrim(tile, CourseTheme.Sky, profile);
            if (kind == TileKind.Finish) Arch(CourseTheme.Sky, profile);
            else
            {
                if (kind == TileKind.Plaza && d >= 4) Chevron(0, d * .5f - 1.35f, w < 4 ? .65f : 1);
                if (!tile.IsGate) LandingLips(w, d, pattern);
                for (int side = -1; side <= 1; side += 2)
                {
                    Stripe(Rim, side * (w / 2 - .21f), 0, .14f, d - 1.5f);
                    if (!tile.IsGate) continue;
                    Stripe(Ink, side * 4, -2.2f, .19f, 8);
                    for (int i = 0; i < 4; i++)
                    for (int j = 0; j < 2; j++)
                        Stripe(Mark, side * (1 + 2 * j), -1.55f * i - .48f, .93f, .11f);
                }
            }
        }

        private Mesh Finish(string name, List<Vector2> uv = null, bool smooth = false)
        {
            var mesh = new Mesh { name = name };
            mesh.SetVertices(points);
            mesh.subMeshCount = faces.Length;
            for (int i = 0; i < faces.Length; i++) mesh.SetTriangles(faces[i], i);
            Seal(mesh, uv ?? Projection(), smooth);
            return mesh;
        }

        private void Arch(CourseTheme theme, CourseProfile profile)
        {
            for (int i = 0; i < 16; i++)
            {
                float x = i - 7.5f, z = i % 2 - .5f;
                Stripe(Ink, x, z, 1, 1);
                Stripe(Mark, x, -z, 1, 1);
            }

            for (int side = -1; side <= 1; side += 2)
            {
                float x = side * 8.35f;
                Block(Rim, x, 5.8f, 0, .9f, .9f, 6.35f, .13f);
                Block(Ink, x, .58f, 0, 1.2f, 1.2f, 1.12f, .22f);
                Block(Mark, x, 6.2f, 0, 1, 1, .7f, .23f);
                Chevron(side * 3.6f, -4, 1);
            }
            Block(Rim, 0, 5.8f, 0, 16, .82f, 1.18f, .14f);
            FinishCrest(theme, profile);
            for (int i = -5; i <= 5; ++i)
                Block(i % 2 == 0 ? Mark : Ink, i * 1.36f, 5.34f, -.43f, 1.1f, .2f, .4f, .04f);
        }

        private void Chevron(float x, float z, float scale)
        {
            for (int side = -1; side <= 1; side += 2)
                Stripe(Rim, x + side * .48f * scale, z, 1.17f * scale, .31f * scale, side * 30);
        }

        private void Stripe(int color, float x, float z, float width, float depth, float yaw = 0)
        {
            var p = new Vector3(x, .018f, z);
            var turn = Quaternion.Euler(0, yaw, 0);
            Vector3 a = turn * Vector3.right * (width / 2), b = turn * Vector3.forward * (depth / 2);
            Quad(color, p - a - b, p - a + b, p + a + b, p + a - b);
        }

        // 장난감의 모서리를 깎아 빛을 받는 면을 만든다. 발판의 충돌 크기는 전체 사각형이다.
        private void Block(int color, float x, float y, float z, float width, float depth, float thickness, float bevel)
        {
            float l = x - width / 2, r = x + width / 2;
            float b = z - depth / 2, f = z + depth / 2;
            var ring = new[]
            {
                new Vector3(l + bevel, y, b), new Vector3(l, y, b + bevel),
                new Vector3(l, y, f - bevel), new Vector3(l + bevel, y, f),
                new Vector3(r - bevel, y, f), new Vector3(r, y, f - bevel),
                new Vector3(r, y, b + bevel), new Vector3(r - bevel, y, b)
            };
            var down = Vector3.down * thickness;
            int first = points.Count;
            points.AddRange(ring);
            foreach (var v in ring) points.Add(v + down);
            for (int i = 2; i < 8; ++i)
            {
                faces[color].Add(first); faces[color].Add(first + i - 1); faces[color].Add(first + i);
                faces[color].Add(first + 8); faces[color].Add(first + 8 + i); faces[color].Add(first + 7 + i);
            }
            for (int i = 0; i < ring.Length; ++i)
            {
                var a = ring[i];
                var c = ring[(i + 1) % ring.Length];
                Quad(color, a, a + down, c + down, c);
            }
        }

        private void Quad(int color, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            int i = points.Count;
            points.Add(a); points.Add(b); points.Add(c); points.Add(d);
            faces[color].Add(i); faces[color].Add(i + 1); faces[color].Add(i + 2);
            faces[color].Add(i); faces[color].Add(i + 2); faces[color].Add(i + 3);
        }
    }
}
