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
                    DrawGroundAxis(lab, 26, 382, true, tile);
                    DrawGroundAxis(lab, 126, 382, false, tile);
                }
                else Text(26, 380, 196, 38, lab.Tool < 0 ?
                    UiLanguage.T("방향키로 크기 조절", "Arrow keys resize") :
                    UiLanguage.T("광장 위치 변경", "Move the plaza"), 16, Muted);
                return;
            }

            if (lab.GetShape(out var shape)) DrawShapePanel(lab, shape, 259);
            else
            {
                Text(30, 291, 188, 31, UiLanguage.T("1~3으로 조각 선택", "Choose a tile with 1–3"), 16, Ink);
                Text(30, 329, 188, 31, UiLanguage.T("R로 길 방향 변경", "R to rotate"), 15, Muted);
            }
        }

        // 배치 전의 붓과 놓은 조각은 같은 조작부와 범위 제한을 사용한다.
        private void DrawShapePanel(WorkshopControls lab, CourseTile tile, float y)
        {
            DrawGroundAxis(lab, 26, y, true, tile);
            DrawGroundAxis(lab, 126, y, false, tile);
            int bend = ShapeStep(y + 40, Copy.BendLabel(tile), tile.Bend, tile.MinBend, tile.MaxBend);
            if (bend != 0) lab.Bend(bend);
            if (tile.Kind == TileKind.RoundIsland)
                Text(26, y + 80, 196, 35, Copy.IslandForm(tile), 16, Muted);
            else
            {
                int rise = ShapeStep(y + 80, $"{UiLanguage.T("상승", "Rise")}  {tile.Rise} m",
                    tile.Rise, tile.MinRise, tile.MaxRise);
                if (rise != 0) lab.Lift(rise);
            }
            if (Chip(26, y + 120, 196, 35, UiLanguage.T("모양 초기화", "Reset shape"), Well,
                tile.HasShapeSettings, 16)) lab.ResetShape();
        }

        private int ShapeStep(float y, string label, int value, int min, int max)
        {
            bool less = Chip(26, y, 36, 35, "−", Well, value > min, 20);
            Text(62, y, 124, 35, label, 16, Ink);
            bool more = Chip(186, y, 36, 35, "+", Well, value < max, 20);
            return less ? -1 : more ? 1 : 0;
        }

        private void DrawGroundAxis(WorkshopControls lab, float x, float y, bool width, CourseTile tile)
        {
            int value = width ? tile.Breadth : tile.Length;
            int min = width ? tile.MinBreadth : tile.MinLength;
            int max = width ? tile.MaxBreadth : tile.MaxLength;
            string axis = width ? UiLanguage.T("가로", "Width") : UiLanguage.T("세로", "Depth");
            bool less = Chip(x, y, 26, 35, "−", Well, value > min, 20);
            Text(x + 26, y - 1, 44, 17, axis, 14, Muted);
            Text(x + 26, y + 16, 44, 19, $"{value} m", 14, Ink);
            bool more = Chip(x + 70, y, 26, 35, "+", Well, value < max, 20);
            if (!less && !more) return;
            int delta = less ? -2 : 2;
            lab.Resize(width ? delta : 0, width ? 0 : delta);
        }

        // 도구 아이콘, 미니맵, 다중 선택 외곽선은 실제 충돌 메시와 같은 단면을 쓴다.
        internal static Vector3 ShapePoint(CourseTile tile, int index, float side)
        {
            var (x, y, z) = CurvedPath.Row(tile, index, side);
            var forward = PlayerMotor.ToUnity(DeviceEffects.Forward(tile.Rotation));
            return new Vector3(tile.X + forward.z * x + forward.x * z, tile.Height + y,
                tile.Z - forward.x * x + forward.z * z);
        }

        private static void ShapeIcon(CourseTile tile, Vector2 center, float radius)
        {
            float scale = radius * 1.8f / Mathf.Max(tile.Width, tile.Depth);
            if (tile.Kind == TileKind.RoundIsland) DrawIsland(tile, center, scale, Teal);
            else DrawRoad(tile, center, scale, Teal, true);
        }

        internal static void DrawIsland(CourseTile tile, Vector2 center, float scale, Color color)
        {
            // 대칭인 한 사분면의 단면을 가로 띠로 채운다. 작은 미니맵에서는 겹치는 줄을 줄인다.
            int quarter = CurvedPath.Count(tile.Kind) / 4;
            int step = scale * tile.Depth < 10 ? 4 : 1;
            bool turned = (tile.Rotation & 1) != 0;
            Color saved = GUI.color;
            GUI.color = color;
            var previous = CurvedPath.Row(tile, 0, 1);
            for (int i = step; i <= quarter; i += step)
            {
                var p = CurvedPath.Row(tile, i, 1);
                float span = Mathf.Max(1, (previous.x + p.x) * scale);
                float low = Mathf.Max(0, p.z * scale);
                float high = Mathf.Max(low + 1, previous.z * scale);
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    float start = sign < 0 ? -high : low;
                    var strip = turned ? new Rect(center.x + start, center.y - span / 2, high - low, span) :
                        new Rect(center.x - span / 2, center.y + start, span, high - low);
                    GUI.DrawTexture(strip, Texture2D.whiteTexture);
                }
                previous = p;
            }
            GUI.color = saved;
        }

        internal static void DrawRoad(CourseTile tile, Vector2 center, float scale, Color color, bool guide)
        {
            int count = CurvedPath.Count(tile.Kind);
            int step = !guide || scale < 2 ? 8 : 4;
            float width = Mathf.Max(1, scale * CurvedPath.LaneHalf(tile) * 2);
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
                Vector2 previous = ScreenPoint(ShapePoint(tile, 0, 1));
                for (int i = 1; i <= CurvedPath.Count(tile.Kind); ++i)
                {
                    var next = ScreenPoint(ShapePoint(tile, i, 1));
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
