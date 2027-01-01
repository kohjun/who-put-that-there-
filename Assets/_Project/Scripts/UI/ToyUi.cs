using UnityEngine;
using static WhoPutThatThere.MultiplayerHud;

namespace WhoPutThatThere
{
    // 화면별 설정을 전달하지 않은 창과 계기판은 단색 면만 그린다.
    internal static class ToyUi
    {
        internal static readonly Color Blue = new Color32(42, 143, 235, 255);
        internal static readonly Color Apricot = new Color32(248, 126, 36, 255);
        internal static readonly Color Lilac = new Color32(180, 149, 255, 255);
        internal static readonly Color Sea = new Color32(25, 175, 168, 255);
        internal static readonly Color Edge = new Color32(64, 105, 145, 255);

        internal static Rect Inset(Rect r, float edge, float top, float bottom) =>
            Rect.MinMaxRect(r.xMin + edge, r.yMin + top, r.xMax - edge, r.yMax - bottom);

        // 내부의 채움 면은 바깥 패널과 별도로 그린다.
        internal static void Paint(Rect r, Color tint, float radius)
        {
            if (Event.current.type != EventType.Repaint || r.width <= 0 || r.height <= 0) return;
            GUI.DrawTexture(r, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, tint, 0, radius);
        }

        // 외곽선은 버튼과 같은 화면 인스턴스에서만 허용한다. HUD와 팝업은 기본값을 쓴다.
        internal static float PanelStroke(ToyControls controls, float height, bool window = false) =>
            controls?.Outlined == true ? (window ? 4 : height < 48 ? 2 : 3) : 0;

        internal static void Window(float x, float y, float w, float h, ToyControls controls = null)
        {
            if (Event.current.type != EventType.Repaint) return;
            float edge = PanelStroke(controls, h, true);
            Panel(x, y, w, h, edge == 0 ? Cloud : Ink, 22);
            if (edge == 0) return;
            var rect = new Rect(x, y, w, h);
            Paint(Inset(rect, edge, edge, edge), Blue, 18);
            Paint(Inset(rect, edge, edge, edge + 5), Paper, 18);
            Paint(Inset(rect, edge + 3, edge + 3, edge + 5), Cloud, 16);
        }

        internal static void Gauge(float x, float y, float width, float height, Color color, float radius,
            ToyControls controls = null)
        {
            if (Event.current.type != EventType.Repaint) return;
            float stroke = PanelStroke(controls, height);
            Panel(x, y, width, height, stroke == 0 ? color : Ink, radius);
            if (stroke == 0 || color == Ink) return;
            Paint(Inset(new Rect(x, y, width, height), stroke, stroke, stroke + 1), color, radius - stroke);
        }

        internal static void Field(Rect area, bool focused)
        {
            Paint(area, focused ? Color.Lerp(Paper, Mint, .38f) : Paper, 11);
        }

        internal static Color Rim(Color color)
        {
            if (color == Gold) return Apricot;
            if (color == Well) return Blue;
            if (color == Mint) return Sea;
            if (color == Coral) return new Color32(228, 80, 99, 255);
            return new Color32(136, 194, 229, 255);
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
            float r = compact ? 10 : area.height >= 65 ? 22 : 16;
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
                // 큰 조작부만 같은 폭의 밑면을 남긴다. 둘레, 클릭 영역과 글자 위치는 바뀌지 않는다.
                if (!row && enabled)
                {
                    bool raised = area.height >= 48 && color != Ink;
                    if (raised) ToyUi.Paint(area, ToyUi.Rim(color), r);
                    area = Face(area, 0, raised ? depth : 1, travel);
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
