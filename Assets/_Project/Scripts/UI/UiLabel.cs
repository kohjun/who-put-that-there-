using UnityEngine;

namespace WhoPutThatThere
{
    internal static class UiLabel
    {
#if UNITY_EDITOR
        // 촬영 검사가 실행 중인 Repaint에만 실제 글꼴과 영역을 측정한다.
        internal static System.Action<Rect, string, GUIStyle> Measure;
#endif
        internal static void Draw(Rect area, string value, GUIStyle style)
        {
#if UNITY_EDITOR
            if (Measure != null && Event.current.type == EventType.Repaint && !string.IsNullOrEmpty(value))
                Measure(area, value, style);
#endif
            GUI.Label(area, value, style);
        }
    }
}
