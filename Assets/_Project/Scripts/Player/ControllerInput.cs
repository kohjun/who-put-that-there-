using UnityEngine;

namespace WhoPutThatThere
{
    // Windows XInput 기본 배치. 키보드와 패드는 그 순간 입력이 더 큰 쪽을 사용한다.
    internal static class ControllerInput
    {
        internal static Vector2 Stick(Vector2 v)
        {
            const float dead = .18f;
            float length = v.magnitude;
            return length <= dead ? Vector2.zero : v / length * Mathf.Clamp01((length - dead) / (1 - dead));
        }

        internal static Vector2 Move => Stick(new Vector2(Input.GetAxisRaw("WPTT Move X"), Input.GetAxisRaw("WPTT Move Y")));
        internal static Vector2 Look => Stick(new Vector2(Input.GetAxisRaw("WPTT Look X"), Input.GetAxisRaw("WPTT Look Y")));
        internal static bool Board => Input.GetKey(KeyCode.Tab) || Input.GetKey(KeyCode.JoystickButton6);
        internal static bool Jump => Input.GetKeyDown(KeyCode.JoystickButton0);
        internal static bool Back => Input.GetKeyDown(KeyCode.JoystickButton1);
        internal static bool Menu => Input.GetKeyDown(KeyCode.JoystickButton7);
    }

    // OnGUI의 여러 이벤트 중 Repaint에서만 패드 입력을 소비한다.
    internal sealed class MenuFocus
    {
        private int index, count, previous, page = -1, readFrame = -1;
        private bool active, select;
        private float next;

        internal void Begin(int view)
        {
            if (Event.current.type != EventType.Repaint) return;
            previous = count;
            count = 0;
            select = false;
            if (page != view)
            {
                page = view;
                index = 0;
                active = false;
                next = 0;
                return;
            }
            if (readFrame == Time.frameCount || !Application.isFocused) return;
            readFrame = Time.frameCount;
            if (Input.GetMouseButtonDown(0)) active = false;
            Vector2 move = ControllerInput.Move;
            float d = Mathf.Abs(move.y) > Mathf.Abs(move.x) ? -move.y : move.x;
            if (Mathf.Abs(d) < .45f) next = 0;
            else if (Time.unscaledTime >= next && previous > 0)
            {
                if (active) index = (index + (d > 0 ? 1 : -1) + previous) % previous;
                active = true;
                next = Time.unscaledTime + (next == 0 ? .36f : .16f);
            }
            if (ControllerInput.Jump)
            {
                select = active;
                active = true;
            }
            if (index >= previous) index = 0;
        }

        internal bool Visit(Rect rect, bool enabled)
        {
            if (!enabled || Event.current.type != EventType.Repaint || count++ != index || !active) return false;
            MultiplayerHud.Panel(rect.x - 4, rect.y - 4, rect.width + 8, rect.height + 8, MultiplayerHud.Paper, 20);
            return select;
        }
    }
}
