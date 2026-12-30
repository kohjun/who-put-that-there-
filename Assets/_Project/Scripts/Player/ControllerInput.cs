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

    // OnGUI의 여러 이벤트 중 Repaint에서만 방향키와 패드 입력을 소비한다.
    internal sealed class MenuFocus
    {
        private int count, page = -1, readFrame = -1;
        private Rect[] buttons = new Rect[32];
        private Rect focused;
        private bool active, select;
        private float next;

        internal void Begin(int view, bool keyboard = true)
        {
            if (Event.current.type != EventType.Repaint) return;
            int previous = count;
            count = 0;
            select = false;
            if (page != view)
            {
                page = view;
                focused = default;
                active = false;
                next = 0;
                return;
            }
            int index = active ? System.Array.IndexOf(buttons, focused, 0, previous) : -1;
            if (index == -1) active = false;
            if (readFrame == Time.frameCount || !Application.isFocused) return;
            readFrame = Time.frameCount;
            if (Input.GetMouseButtonDown(0)) active = false;
            Vector2 move = ControllerInput.Move;
            float d = Mathf.Abs(move.y) > Mathf.Abs(move.x) ? -move.y : move.x;
            if (keyboard)
            {
                if (Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.LeftArrow)) d = -1;
                else if (Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.RightArrow)) d = 1;
            }
            if (Mathf.Abs(d) < .45f) next = 0;
            else if (Time.unscaledTime >= next && previous > 0)
            {
                index = active ? (index + (d > 0 ? 1 : -1) + previous) % previous : 0;
                focused = buttons[index];
                active = true;
                next = Time.unscaledTime + (next == 0 ? .36f : .16f);
            }
            if (previous > 0 && (ControllerInput.Jump ||
                keyboard && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))))
            {
                select = active;
                if (!active) focused = buttons[0];
                active = true;
            }
        }

        internal bool Visit(Rect rect, bool enabled)
        {
            if (!enabled || Event.current.type != EventType.Repaint) return false;
            // 앞쪽의 이전·감소 버튼이 활성화되어도 포커스가 다른 동작으로 옮겨 가지 않는다.
            if (count == buttons.Length) System.Array.Resize(ref buttons, count * 2);
            buttons[count++] = rect;
            if (!active || rect != focused) return false;
            MultiplayerHud.Panel(rect.x - 3, rect.y - 3, rect.width + 6, rect.height + 6, MultiplayerHud.Paper, 12);
            return select;
        }
    }
}
