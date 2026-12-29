using UnityEngine;

namespace WhoPutThatThere
{
    // 지도와 저장 목록의 축척을 같게 계산한다. 위층 숨김을 바꿔도 지도 중심은 움직이지 않는다.
    internal static class CourseMiniMap
    {
        internal static Vector3 Draw(Rect area, CourseLayout course, float ceiling = float.PositiveInfinity)
        {
            if (course == null) return default;
            bool paint = Event.current.type == EventType.Repaint;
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
                    if (tile.Height > ceiling || tile.IsProp || tile.IsGate) continue;
                    var color = Color.Lerp(new Color32(87, 143, 208, 255), Color.white, tile.Height / 200f);
                    Mark(Point(tile.X, tile.Z), Mathf.Max(1, tile.Width * ratio), Mathf.Max(1, tile.Depth * ratio), color);
                }
                float dot = area.width > 100 ? 7 : 3;
                foreach (var tile in course.Tiles)
                {
                    if (tile.Height > ceiling || !tile.IsGate && tile.Kind != TileKind.Checkpoint) continue;
                    Mark(Point(tile.X, tile.Z), dot, dot, tile.Kind == TileKind.Start ? Color.green :
                        tile.Kind == TileKind.Finish ? Color.yellow : Color.cyan);
                }
                foreach (var device in course.Devices)
                {
                    var p = device.Position;
                    if (p.Y <= ceiling) Mark(Point(p.X, p.Z), dot * .6f, dot * .6f, new Color(1, .4f, .35f));
                    var e = device.Exit;
                    if (device.Kind == DeviceKind.TeleportPortal && e.Y <= ceiling)
                        Mark(Point(e.X, e.Z), dot * .6f, dot * .6f, Color.magenta);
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
            var rect = new Rect(w - 226, 148, 200, 190);
            Vector3 where = CourseMiniMap.Draw(rect, course, build.Ceiling);
            Text(w - 236, 338, 220, 36, "지도 클릭으로 시점 이동", 16, Paper);
            if (Event.current.type == EventType.MouseDown && Event.current.button == 0 && rect.Contains(Event.current.mousePosition))
            {
                where.y = build.LayerHeight;
                build.CenterView(where, 23);
                Event.current.Use();
            }
        }
    }
}
