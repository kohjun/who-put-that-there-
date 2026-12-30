using UnityEngine;
using static WhoPutThatThere.MultiplayerHud;

namespace WhoPutThatThere
{
    // 3D 미리보기를 지원하지 않는 환경에서도 같은 공간에 태엽 로고를 표시한다.
    internal static class WindupBadge
    {
        internal static void Draw(Rect area)
        {
            Panel(area.x, area.y, area.width, area.height, Showroom.Sky, 18);
            DrawMark(area.center.x - 92, area.center.y - 40, 184, Showroom.Sky);
        }

        internal static void DrawMark(float x, float y, float size, Color? surface = null)
        {
            if (Event.current.type != EventType.Repaint) return;
            float u = size / 48;
            void Shape(float dx, float dy, float w, float h, Color color, float radius) =>
                Panel(x + dx * u, y + dy * u, w * u, h * u, color, radius * u);

            Shape(20, 10, 8, 13, Ink, 2);
            Shape(21, 10, 6, 13, Gold, 2);
            foreach (int side in Sides)
            {
                Shape(15 + side * 7, 0, 18, 18, Ink, 9);
                Shape(16 + side * 7, 1, 16, 16, Gold, 8);
                Shape(20 + side * 7, 5, 8, 8, surface ?? Well, 4);
            }
            Shape(1, 18, 46, 30, Ink, 11);
            Shape(2, 21, 44, 26, Coral, 10);
            Shape(2, 19, 44, 26, Gold, 10);
            Shape(8, 25, 32, 16, Ink, 6);
            Shape(15, 29, 4, 8, Paper, 2);
            Shape(29, 29, 4, 8, Paper, 2);
        }

        private static readonly int[] Sides = { -1, 1 };
    }
}
