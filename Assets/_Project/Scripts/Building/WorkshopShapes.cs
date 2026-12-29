using UnityEngine;

namespace WhoPutThatThere
{
    // 메시와 상판의 기준은 모두 회전하기 전 +Z다. 새 조각도 네 가지 공용 재질을 쓴다.
    internal sealed partial class CourseTileMesh
    {
        private void Incline(CourseTile tile)
        {
            float w = tile.Width, d = tile.Depth;
            int first = points.Count;
            Block(Rim, 0, -.23f, 0, w - .04f, d, .38f, .1f);
            Block(Ink, 0, -.61f, 0, w - .26f, d - .1f, .15f, .12f);
            if (tile.Kind == TileKind.Ramp)
            {
                Block(Top, 0, 0, 0, w, d, .24f, .13f);
                for (int i = -1; i <= 1; ++i) Chevron(0, i * 2.35f, .92f);
                for (int side = -1; side <= 1; side += 2)
                    Stripe(Mark, side * (w / 2 - .26f), 0, .14f, d - .65f);
            }
            for (int i = first; i < points.Count; ++i)
            {
                var p = points[i];
                p.y += tile.SurfaceHeight(p.x, p.z);
                points[i] = p;
            }
            if (tile.Kind != TileKind.Stairs) return;

            // 발이 걸리지 않도록 판정은 매끈한 경사다. 각 디딤판의 중앙은 판정 면에 맞춘다.
            const int steps = 10;
            float run = d / steps;
            for (int i = 0; i < steps; ++i)
            {
                float z = (i + .5f) * run - d * .5f;
                float y = tile.SurfaceHeight(0, z);
                Block(Top, 0, y, z, w, run, .36f, .06f);
                Block(i % 2 == 0 ? Mark : Rim, 0, y + .008f, z - .21f, w - .2f, .12f, .09f, .03f);
                Block(Ink, 0, y + .01f, z, .24f, .16f, .035f, .03f);
            }
        }

        private void Truss(CourseTile tile)
        {
            float edge = tile.Width * .5f - .18f;
            for (int side = -1; side <= 1; side += 2)
            {
                Block(Ink, side * edge, -2.07f, 0, .26f, tile.Depth - .15f, .26f, .07f);
                for (int j = 0; j < 8; ++j)
                {
                    float z = j * 1.45f - 5.075f;
                    int start = points.Count;
                    Block(Mark, 0, .1f, 0, .18f, 1.95f, .2f, .04f);
                    TransformFrom(start, new Vector3(side * edge, -1.5f, z),
                        Quaternion.Euler(j % 2 == 0 ? 40 : -40, 0, 0));
                }
                Stripe(Rim, side * 1.44f, 0, .1f, 11.25f);
                Chevron(0, side * 3.4f, .86f);
            }
        }

        private void Piston()
        {
            Block(Ink, 0, -.96f, 0, 1.35f, 1.35f, 2.45f, .38f);
            for (int i = 0; i < 4; ++i)
                Block(i == 3 ? Rim : Mark, 0, -1.22f - .54f * i, 0, 1.62f, 1.62f, .22f, .4f);
            Block(Rim, 0, -3.3f, 0, 1.09f, 1.09f, .45f, .3f);
        }

        private void TransformFrom(int start, Vector3 offset, Quaternion turn)
        {
            for (int i = start; i < points.Count; ++i) points[i] = offset + turn * points[i];
        }

        private void Decoration(TileKind kind)
        {
            Block(Ink, 0, .09f, 0, .84f, .84f, .19f, .2f);
            Block(Mark, 0, .19f, 0, .69f, .69f, .1f, .17f);
            switch (kind)
            {
                case TileKind.Flag:
                    Block(Ink, -.22f, 2.62f, 0, .11f, .11f, 2.45f, .025f);
                    Block(Mark, -.22f, 2.77f, 0, .23f, .23f, .22f, .06f);
                    Block(Top, .32f, 2.5f, 0, 1.12f, .12f, .76f, .035f);
                    for (int j = 0; j < 4; ++j)
                        Block(Rim, -.085f + j * .27f, j % 2 == 0 ? 2.48f : 2.12f, 0, .26f, .14f, .36f, .016f);
                    break;
                case TileKind.Sign:
                    Block(Ink, 0, 1.25f, 0, .16f, .16f, 1.1f, .035f);
                    // 표지판 윗면의 화살표는 주행 카메라와 편집 카메라 양쪽에서 보인다.
                    int start = points.Count;
                    Block(Ink, 0, 0, 0, 1.82f, 1.82f, .16f, .2f);
                    Block(Top, 0, .04f, 0, 1.68f, 1.68f, .06f, .17f);
                    Block(Rim, 0, .075f, -.23f, .28f, .88f, .05f, .03f);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        int a = points.Count;
                        Block(Rim, 0, .075f, 0, .92f, .25f, .05f, .04f);
                        TransformFrom(a, new Vector3(side * .28f, 0, .27f), Quaternion.Euler(0, side * 42, 0));
                    }
                    TransformFrom(start, Vector3.up * 1.35f, Quaternion.Euler(-48, 0, 0));
                    break;
                case TileKind.Pinwheel:
                    Block(Ink, 0, 2.08f, .13f, .15f, .15f, 1.95f, .04f);
                    Block(Mark, 0, 2.19f, .03f, .24f, .54f, .24f, .06f);
                    break;
                case TileKind.Balloon:
                    Balloon();
                    break;
            }
        }

        internal static readonly Vector3 Hub = new Vector3(0, 2.06f, -.27f);
        internal Mesh MakeRotor()
        {
            for (int i = 0; i < 4; i++)
            {
                int start = points.Count;
                Block(i % 2 == 0 ? Top : Rim, .14f, .85f, 0, .36f, .14f, .79f, .06f);
                Block(Mark, .14f, .77f, -.08f, .35f, .04f, .14f, .015f);
                TransformFrom(start, Vector3.zero, Quaternion.Euler(0, 0, 90 * i));
            }
            Block(Ink, 0, .17f, 0, .34f, .33f, .34f, .09f);
            Block(Mark, 0, .1f, -.18f, .2f, .09f, .2f, .04f);
            return Finish("WorkshopRotor");
        }

        private void Balloon()
        {
            Block(Ink, 0, 1.26f, 0, .046f, .046f, 1.1f, .01f);
            Block(Rim, 0, 1.48f, 0, .62f, .62f, .4f, .1f);
            Block(Mark, 0, 1.54f, 0, .69f, .69f, .14f, .1f);
            for (int i = -1; i <= 1; i += 2)
                Block(Ink, i * .23f, 2.08f, 0, .05f, .05f, .54f, .01f);
            // 열기구의 단면을 따라 12개의 색띠를 연결한다.
            float[] radii = { .001f, .32f, .83f, .95f, .81f, .46f, .001f };
            float[] heights = { 1.97f, 2f, 2.64f, 3.12f, 3.59f, 3.9f, 4f };
            for (int i = 0; i < 12; ++i)
            {
                var a = Quaternion.Euler(0, i * 30, 0) * Vector3.forward;
                var b = Quaternion.Euler(0, (i + 1) * 30, 0) * Vector3.forward;
                for (int j = 0; j < heights.Length - 1; ++j)
                {
                    var bottom = Vector3.up * heights[j];
                    var top = Vector3.up * heights[j + 1];
                    Quad(j == 0 ? Ink : i % 2 == 0 ? Top : Mark, bottom + a * radii[j], bottom + b * radii[j],
                        top + b * radii[j + 1], top + a * radii[j + 1]);
                }
            }
        }
    }
}
