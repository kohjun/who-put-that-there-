using UnityEngine;
using Copy = WhoPutThatThere.WorkshopText;
using static WhoPutThatThere.MultiplayerHud;

namespace WhoPutThatThere
{
    internal sealed partial class BuildHud
    {
        private void DrawGroundPanel(WorkshopControls lab)
        {
            // 6개 기본 조각의 단축키와 페이지 버튼 자리를 유지한다.
            if (lab.FirstTool == 0)
            {
                if (lab.GetSizeTarget(out var tile))
                {
                    DrawGroundAxis(lab, 26, true, tile.Breadth);
                    DrawGroundAxis(lab, 126, false, tile.Length);
                }
                else Text(26, 380, 196, 38, lab.Tool < 0 ?
                    UiLanguage.T("방향키로 크기 조절", "Arrow keys resize") :
                    UiLanguage.T("광장 위치 변경", "Move the plaza"), 16, Muted);
                return;
            }

            if (Event.current.type != EventType.Repaint) return;
            Box(26, 259, 196, 155, Paper, 13);
            if (lab.Tool < 0)
            {
                Text(30, 291, 188, 31, UiLanguage.T("1~3으로 조각 선택", "Choose a tile with 1–3"), 16, Ink);
                Text(30, 329, 188, 31, UiLanguage.T("R로 길 방향 변경", "R to rotate"), 15, Muted);
            }
            else
            {
                var shape = CourseTile.At(lab.TileAt(lab.Tool), 0, 0, 0, lab.BrushRotation);
                ShapeIcon(shape, new Vector2(124, 311), 44);
                Text(30, 358, 188, 25, Copy.ShapeDetail(shape.Kind), 16, Ink);
                Text(30, 383, 188, 24, Copy.ShapeRule(shape.Kind), 15, Muted);
            }
        }

        private void DrawGroundAxis(WorkshopControls lab, float x, bool width, int value)
        {
            string axis = width ? UiLanguage.T("가로", "Width") : UiLanguage.T("세로", "Depth");
            bool less = Chip(x, 382, 26, 35, "−", Well, value > 2, 20);
            Text(x + 26, 381, 44, 17, axis, 14, Muted);
            Text(x + 26, 398, 44, 19, $"{value} m", 14, Ink);
            bool more = Chip(x + 70, 382, 26, 35, "+", Well, value < CourseTile.MaxSpan, 20);
            if (!less && !more) return;
            int delta = less ? -2 : 2;
            lab.Resize(width ? delta : 0, width ? 0 : delta);
        }

        // 도구 아이콘, 미니맵, 다중 선택 외곽선은 실제 충돌 메시와 같은 단면을 쓴다.
        internal static Vector3 ShapePoint(CourseTile tile, int index, float side)
        {
            var (x, y, z) = CurvedPath.Row(tile.Kind, index, side);
            var forward = PlayerMotor.ToUnity(DeviceEffects.Forward(tile.Rotation));
            return new Vector3(tile.X + forward.z * x + forward.x * z, tile.Height + y,
                tile.Z - forward.x * x + forward.z * z);
        }

        private static void ShapeIcon(CourseTile tile, Vector2 center, float radius)
        {
            if (tile.Kind == TileKind.RoundIsland)
            {
                Dot(center + Vector2.up * (radius * .1f), radius * .88f, Teal);
                Dot(center - Vector2.up * (radius * .12f), radius * .88f, Mint);
                return;
            }
            DrawRoad(tile, center, radius / 10.5f, Teal, true);
        }

        internal static void DrawRoad(CourseTile tile, Vector2 center, float scale, Color color, bool guide)
        {
            int count = CurvedPath.Count(tile.Kind);
            int step = !guide || scale < 2 ? 8 : 4;
            float width = Mathf.Max(1, scale * (tile.Kind == TileKind.Curve ? CurvedPath.HalfLane * 2 : 4));
            Vector2 start = default, last = default;
            for (int i = 0; i <= count; i += step)
            {
                var p = ShapePoint(tile, i, 0);
                var next = center + new Vector2(p.x - tile.X, tile.Z - p.z) * scale;
                if (i == 0) start = next;
                else Line(last, next, color, width);
                last = next;
            }
            if (!guide) return;
            Dot(start, width * .48f, Mint);
            Dot(last, width * .48f, Gold);
        }

        private void TraceShape(CourseTile tile, Color tint)
        {
            if (tile.Kind == TileKind.RoundIsland)
            {
                var center = new Vector3(tile.X, tile.Height, tile.Z);
                Vector2 previous = ScreenPoint(center + Vector3.right * 4);
                for (int i = 1; i <= 24; ++i)
                {
                    float a = CurvedPath.Tau * i / 24;
                    var next = ScreenPoint(center + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 4);
                    Line(previous, next, tint, 3);
                    previous = next;
                }
                return;
            }
            int count = CurvedPath.Count(tile.Kind);
            Vector2 left = default, right = default;
            for (int i = 0; i <= count; i += 4)
            {
                var a = ScreenPoint(ShapePoint(tile, i, -1));
                var b = ScreenPoint(ShapePoint(tile, i, 1));
                if (i > 0)
                {
                    Line(left, a, tint, 3);
                    Line(right, b, tint, 3);
                }
                if (i == 0 || i == count) Line(a, b, tint, 3);
                left = a;
                right = b;
            }
            Arrow(ScreenPoint(ShapePoint(tile, 0, 0)), ScreenPoint(ShapePoint(tile, 8, 0)), tint);
        }
    }
}
