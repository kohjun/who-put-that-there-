using UnityEngine;
using static WhoPutThatThere.MultiplayerHud;

namespace WhoPutThatThere
{
    // 지도와 저장 목록의 축척을 같게 계산한다. 위층 숨김을 바꿔도 지도 중심은 움직이지 않는다.
    internal static class CourseMiniMap
    {
        internal static Vector3 Draw(Rect area, CourseLayout course, float ceiling = float.PositiveInfinity,
            bool single = false, Vector3? focus = null)
        {
            if (course == null) return default;
            bool paint = Event.current.type == EventType.Repaint;
            if (!paint && Event.current.type != EventType.MouseDown) return default;
            var layers = new LayerFilter(ceiling, single);
            Vector2 min = new Vector2(-23, -5), max = new Vector2(17, 115);
            if (course.IsCustom)
            {
                min = Vector2.positiveInfinity;
                max = Vector2.negativeInfinity;
                foreach (var tile in course.Tiles)
                {
                    var half = new Vector2(tile.Width, tile.Depth) / 2;
                    var at = new Vector2(tile.X, tile.Z);
                    min = Vector2.Min(min, at - half);
                    max = Vector2.Max(max, at + half);
                }
            }
            var center = (min + max) / 2;
            float ratio = Mathf.Min(area.width / (max.x - min.x + 4), area.height / (max.y - min.y + 4));
            Vector2 Point(float x, float z) => area.center + new Vector2(x - center.x, center.y - z) * ratio;
            void Mark(Vector2 point, float width, float height, Color tint)
            {
                GUI.color = tint;
                GUI.DrawTexture(new Rect(point.x - width / 2, point.y - height / 2, width, height), Texture2D.whiteTexture);
            }

            if (paint)
            {
                Color old = GUI.color;
                foreach (var tile in course.Tiles)
                {
                    if (!layers.Contains(tile.Height) || tile.IsGate || tile.Kind == TileKind.Checkpoint) continue;
                    if (tile.IsKinetic)
                    {
                        // 분홍 테두리는 주행 중 이동할 수 있는 전체 영역이다. 가운데는 안전한 고정 바닥처럼 채우지 않는다.
                        var point = Point(tile.X, tile.Z);
                        float width = Mathf.Max(1, tile.Width * ratio), height = Mathf.Max(1, tile.Depth * ratio);
                        Mark(point, width, height, new Color32(255, 143, 210, 255));
                        if (width > 5 && height > 5) Mark(point, width - 3, height - 3, Ink);
                        continue;
                    }
                    var color = Color.Lerp(new Color32(87, 143, 208, 255), Color.white, tile.Height / 200f);
                    if (tile.IsShaped)
                    {
                        var at = Point(tile.X, tile.Z);
                        GUI.color = Color.white;
                        if (tile.Kind == TileKind.RoundIsland)
                        {
                            float r = Mathf.Max(.5f, 4 * ratio);
                            GUI.DrawTexture(new Rect(at.x - r, at.y - r, 2 * r, 2 * r), Texture2D.whiteTexture,
                                ScaleMode.StretchToFill, true, 0, color, 0, r);
                        }
                        else BuildHud.DrawRoad(tile, at, ratio, color, false);
                        continue;
                    }
                    if (tile.IsProp && area.width < 100) continue;
                    Mark(Point(tile.X, tile.Z), Mathf.Max(1, tile.Width * ratio), Mathf.Max(1, tile.Depth * ratio),
                        tile.IsProp ? new Color32(255, 186, 81, 255) : color);
                }
                float dot = area.width > 100 ? 7 : 3;
                foreach (var tile in course.Tiles)
                {
                    if (!layers.Contains(tile.Height) || !tile.IsGate && tile.Kind != TileKind.Checkpoint) continue;
                    Mark(Point(tile.X, tile.Z), dot, dot, tile.Kind == TileKind.Start ? Color.green :
                        tile.Kind == TileKind.Finish ? Color.yellow : Color.cyan);
                }
                foreach (var device in course.Devices)
                {
                    var p = device.Position;
                    if (layers.Contains(p.Y)) Mark(Point(p.X, p.Z), dot * .6f, dot * .6f, new Color(1, .4f, .35f));
                    var e = device.Exit;
                    if (device.Kind == DeviceKind.TeleportPortal && layers.Contains(e.Y))
                        Mark(Point(e.X, e.Z), dot * .6f, dot * .6f, Color.magenta);
                }
                if (focus.HasValue)
                {
                    var point = Point(focus.Value.x, focus.Value.z);
                    if (area.Contains(point))
                    {
                        Mark(point, 15, 3, Color.black);
                        Mark(point, 3, 15, Color.black);
                        Mark(point, 13, 1, Color.white);
                        Mark(point, 1, 13, Color.white);
                    }
                }
                GUI.color = old;
            }
            Vector2 offset = (Event.current.mousePosition - area.center) / ratio;
            return new Vector3(center.x + offset.x, 0, center.y - offset.y);
        }
    }

    internal sealed partial class BuildHud
    {
        private bool mapOpen;

        private void DrawMiniMap(CourseLayout course)
        {
            Box(w - 236, 138, 220, 240, Ink, 16);
            var rect = new Rect(w - 226, 148, 200, 166);
            Vector3 where = CourseMiniMap.Draw(rect, course, build.Ceiling, build.SingleLayer, build.ViewCenter);
            var level = build.Lab.CurrentLevel;
            Text(w - 236, 318, 220, 27, UiLanguage.English ?
                $"{build.LayerHeight} m   Tiles {level.Tiles}   Devices {level.Devices}" :
                $"{build.LayerHeight} m   조각 {level.Tiles}   장치 {level.Devices}", 15, Mint);
            string tip = build.Lab.Tab == WorkshopControls.Palette.Kinetic
                ? UiLanguage.T("분홍색은 이동 경로", "Pink shows the path")
                : UiLanguage.T("지도 클릭으로 시점 이동", "Click the map to pan");
            Text(w - 236, 345, 220, 27, tip, 14, Paper);
            if (Event.current.type == EventType.MouseDown && Event.current.button == 0 && rect.Contains(Event.current.mousePosition))
            {
                where.y = build.LayerHeight;
                build.CenterView(where, 23);
                Event.current.Use();
            }
        }
    }
}
