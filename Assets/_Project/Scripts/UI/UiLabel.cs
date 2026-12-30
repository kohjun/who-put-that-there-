using UnityEngine;

namespace WhoPutThatThere
{
    internal static class UiLabel
    {
#if UNITY_EDITOR
        // 촬영 검사가 실행 중인 Repaint에만 실제 글꼴과 영역을 측정한다.
        internal static System.Action<Rect, string, GUIStyle> Measure;
#endif
        // IMGUI는 한 스레드에서 순서대로 그린다. 긴 문구에만 측정용 객체 하나를 재사용한다.
        private static readonly GUIContent Sample = new GUIContent();

        internal static int FitSize(Rect area, string value, GUIStyle style)
        {
            int original = style.fontSize;
            if (original <= 12 || string.IsNullOrEmpty(value)) return original;
            // 한글 한 글자보다 넓은 영문 확장 글리프, 명시적 줄바꿈, 낮은 목록 행도 포함한다.
            if (value.Length * original * 1.5f < area.width && original * 1.4f <= area.height &&
                value.IndexOf('\n') < 0) return original;
            Sample.text = value;
            while (style.fontSize > 12)
            {
                Vector2 size = style.CalcSize(Sample);
                if (size.x <= area.width && size.y <= area.height) break;
                // 글자마다 픽셀을 반올림하므로 비례 계산 뒤에도 실제 너비를 다시 잰다.
                float ratio = Mathf.Min(area.width / Mathf.Max(1, size.x), area.height / Mathf.Max(1, size.y));
                style.fontSize = Mathf.Clamp(Mathf.FloorToInt(style.fontSize * ratio), 12, style.fontSize - 1);
            }
            int result = style.fontSize;
            style.fontSize = original;
            return result;
        }

        // GUISkin은 다른 창과 공유하므로 이 입력란의 커서와 선택만 바꾸고 즉시 복원한다.
        internal static string Field(Rect rect, string text, int limit, GUIStyle style)
        {
            var settings = GUI.skin.settings;
            var cursor = settings.cursorColor;
            var selection = settings.selectionColor;
            try
            {
                settings.cursorColor = MultiplayerHud.Ink;
                settings.selectionColor = MultiplayerHud.Well;
                return GUI.TextField(rect, text, limit, style);
            }
            finally
            {
                settings.cursorColor = cursor;
                settings.selectionColor = selection;
            }
        }

        internal static void Draw(Rect area, string value, GUIStyle style)
        {
            int original = style.fontSize;
            int size = FitSize(area, value, style);
            if (size != original) style.fontSize = size;
#if UNITY_EDITOR
            if (Measure != null && Event.current.type == EventType.Repaint && !string.IsNullOrEmpty(value))
                Measure(area, value, style);
#endif
            GUI.Label(area, value, style);
            if (size != original) style.fontSize = original;
        }
    }
}
