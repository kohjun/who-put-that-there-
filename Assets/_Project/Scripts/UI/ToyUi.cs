using UnityEngine;
using static WhoPutThatThere.MultiplayerHud;

namespace WhoPutThatThere
{
    // 창과 계기판은 배경에서 분리하고, 버튼의 외곽선은 해당 화면에서만 켠다.
    internal static class ToyUi
    {
        internal static readonly Color Blue = new Color32(74, 165, 225, 255);
        internal static readonly Color Apricot = new Color32(243, 135, 40, 255);
        internal static readonly Color Lilac = new Color32(187, 166, 255, 255);
        internal static readonly Color Sea = new Color32(42, 174, 167, 255);
        internal static readonly Color Edge = new Color32(64, 105, 145, 255);

        internal static Rect Inset(Rect r, float edge, float top, float bottom) =>
            Rect.MinMaxRect(r.xMin + edge, r.yMin + top, r.xMax - edge, r.yMax - bottom);

        // 이름표 충돌 예약은 가장 바깥쪽 Panel 한 번으로 충분하다.
        internal static void Paint(Rect r, Color tint, float radius)
        {
            if (Event.current.type != EventType.Repaint || r.width <= 0 || r.height <= 0) return;
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, tint, 0, radius);
        }

        internal static void Window(float x, float y, float w, float h)
        {
            if (Event.current.type != EventType.Repaint) return;
            var rect = new Rect(x, y, w, h);
            Panel(x, y, w, h, Ink, 22);
            Paint(Inset(rect, 4, 4, 4), Blue, 18);
            Paint(Inset(rect, 4, 4, 9), Paper, 18);
            Paint(Inset(rect, 7, 7, 9), Cloud, 16);
        }

        internal static void Gauge(float x, float y, float width, float height, Color color, float radius)
        {
            if (Event.current.type != EventType.Repaint) return;
            float stroke = height < 48 ? 2 : 3;
            Panel(x, y, width, height, Ink, radius);
            if (color == Ink) return;
            Paint(Inset(new Rect(x, y, width, height), stroke, stroke, stroke + 1), color, radius - stroke);
        }

        internal static void Bezel(Rect frame, float radius, float thickness = 3)
        {
            Paint(Inset(frame, -thickness, -thickness, -thickness), Ink, radius + thickness);
        }

        internal static void Field(Rect area, bool focused)
        {
            if (focused) Paint(Inset(area, -3, -3, -3), Gold, 14);
            Paint(area, focused ? Ink : Edge, 11);
            Paint(Inset(area, 2, 2, 2), Well, 9);
            Paint(Inset(area, 2, 5, 2), Paper, 9);
        }

        internal static Color Rim(Color color)
        {
            if (color == Gold) return Apricot;
            if (color == Well) return Blue;
            if (color == Mint) return Sea;
            if (color == Coral) return new Color32(228, 80, 99, 255);
            return new Color32(161, 201, 227, 255);
        }
    }

    // 각 화면에서 현재 가리킨 버튼과 마지막으로 누른 버튼만 기억한다.
    // 입력 좌표, 글자와 아이콘을 고정하고 윗면과 받침의 두께만 짧게 반동시킨다.
    internal sealed class ToyControls
    {
        private struct Contact
        {
            private Rect area;
            private float start;
            private int frame;

            internal float Read(Rect rect, bool inside, float now, int tick)
            {
                if (!inside) return 0;
                if (area != rect || tick - frame > 1)
                {
                    area = rect;
                    start = now;
                }
                frame = tick;
                return Kick(now - start);
            }
        }

        // 인스턴스별로 현재 화면의 스타일을 보관한다. 다른 창으로 전파하지 않는다.
        internal bool Outlined { get; set; }
        internal float Stroke(float height) => !Outlined ? 0 : height >= 65 ? 3 : 2;

        private Contact pointer, selection;
        private Rect held, released;
        private float releaseTime;

        internal static float Kick(float age)
        {
            if (age <= 0 || age >= .24f) return 0;
            float u = age / .24f;
            return Mathf.Sin(u * Mathf.PI * 2) * (1 - u) * (1 - u);
        }

        internal static Rect Face(Rect rect, float rim, float height, float travel) =>
            ToyUi.Inset(rect, rim, rim + Mathf.Max(0, travel),
                rim + Mathf.Max(.5f, height - travel));

        internal void Button(Rect area, Color color, bool enabled = true, bool focused = false,
            bool confirmed = false, bool row = false, float seam = 0)
        {
            var input = Event.current;
            bool hover = enabled && area.Contains(input.mousePosition);
            if (input.type == EventType.MouseDown && input.button == 0 && hover) held = area;
            if (input.type != EventType.Repaint) return;

            float now = Time.unscaledTime;
            bool heldHere = held == area && GUIUtility.hotControl != 0;
            if (confirmed || (held == area && !heldHere))
            {
                held = default;
                released = area;
                releaseTime = now;
            }
            bool press = enabled && (confirmed || (heldHere && hover));
            int frame = Time.frameCount;
            float pulse = pointer.Read(area, hover, now, frame) + selection.Read(area, focused, now, frame);
            if (area == released) pulse += 1.25f * Kick(now - releaseTime);
            Color face = ControlFill(color, enabled, hover || focused, press);
            bool compact = area.height < 42 || row;
            float r = compact ? 9 : area.height >= 65 ? 17 : 13;
            float rim = Stroke(area.height);
            float depth = !enabled ? 1 : compact ? 2 : area.height >= 65 ? 5 : 3;
            float travel = press ? depth * .82f : -Mathf.Clamp(pulse, -.3f, 1.2f) * depth * .48f;

            // 증감 버튼 가운데의 시각적 간격도 클릭할 수 있도록 입력 후에만 간격을 둔다.
            if (seam < 0) area.xMax += seam;
            else if (seam > 0) area.xMin += seam;
            if (!Outlined)
            {
                // 키보드·패드 포커스도 장식선 없이 윗면의 밝기와 색으로 구별한다.
                if (focused && enabled)
                {
                    var focus = color == Ink ? Muted : color == Gold ? ToyUi.Apricot : Mint;
                    face = Color.Lerp(face, focus, .63f);
                }
                if (!row && enabled)
                {
                    var baseRect = area;
                    baseRect.yMin += Mathf.Max(0, travel);
                    ToyUi.Paint(baseRect, Color.Lerp(face, ToyUi.Rim(color), .56f), r);
                    area = Face(area, 0, depth, travel);
                }
                ToyUi.Paint(area, face, r);
                return;
            }
            if (focused && enabled)
            {
                // 표 안쪽의 좁은 간격에서는 다른 행의 글자까지 침범하지 않는다.
                float pad = row ? 1 : 3;
                ToyUi.Paint(ToyUi.Inset(area, -pad, -pad, -pad), color == Gold ? Teal : Gold, r + pad);
            }
            if (row)
            {
                // 긴 명단은 고정된 면으로 읽고, 선택과 조작이 가능한 행만 강조한다.
                bool active = enabled && (focused || hover || color == Mint || color == MatchHud.SelectedRow);
                ToyUi.Paint(area, active ? Ink : face, r);
                if (active)
                {
                    float line = Mathf.Clamp(1.6f - travel, 1, 2.5f);
                    ToyUi.Paint(ToyUi.Inset(area, line, line, line), face, r - line);
                }
                return;
            }
            ToyUi.Paint(area, enabled ? Ink : ToyUi.Edge, r);
            var inner = ToyUi.Inset(area, rim, rim, rim);
            if (enabled) ToyUi.Paint(inner, ToyUi.Rim(color), r - rim);
            var surface = Face(area, rim, depth, travel);
            // 윗면의 반사는 모서리를 따라가며, 눌러 들어간 동안에는 사라진다.
            if (enabled && !compact && !press && color != Paper)
            {
                ToyUi.Paint(surface, Color.Lerp(face, Paper, .56f), r - rim);
                surface.yMin += area.height < 60 ? 1.5f : 2.5f;
            }
            ToyUi.Paint(surface, face, r - rim);
        }
    }
}
