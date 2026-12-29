using UnityEngine;

namespace WhoPutThatThere
{
    // 상점, 편집기, 경기 알림이 같은 장치 그림을 사용한다. 원본은 Tools/Art/DeviceIcons.svg에 있다.
    internal static class DeviceIcons
    {
        internal const int Columns = 5, Rows = 5;
        private static Texture2D atlas;
        internal static Texture2D Atlas => atlas ? atlas : atlas = Resources.Load<Texture2D>("UI/DeviceIcons");

        internal static Rect Uv(DeviceKind kind)
        {
            int i = (int)kind;
            if ((uint)i >= DeviceSpec.Count) throw new System.ArgumentOutOfRangeException(nameof(kind));
            // SVG는 왼쪽 위에서 시작하며 Unity 텍스처 좌표는 왼쪽 아래가 원점이다.
            return new Rect(i % Columns / (float)Columns, (Rows - 1 - i / Columns) / (float)Rows,
                1f / Columns, 1f / Rows);
        }

        internal static void Draw(Rect rect, DeviceKind kind, bool available = true)
        {
            if (Event.current.type != EventType.Repaint || !Atlas) return;
            Color old = GUI.color;
            if (!available) GUI.color = old * new Color(.72f, .76f, .88f, .63f);
            GUI.DrawTextureWithTexCoords(rect, atlas, Uv(kind), true);
            GUI.color = old;
        }
    }
}
