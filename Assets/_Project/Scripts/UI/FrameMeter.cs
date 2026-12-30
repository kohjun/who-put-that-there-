using System;
using UnityEngine;

namespace WhoPutThatThere
{
    // F9로 요청한 동안만 갱신한다. 시간 단위는 ms. 중간값과 느린 쪽 95백분위를 함께 제공한다.
    internal sealed class FrameMeter
    {
        private const int Capacity = 180;
        private readonly float[] frames = new float[Capacity], sorted = new float[Capacity];
        private float elapsed;
        private int cursor;
        private string line;
        private GUIStyle label;
        internal int Count { get; private set; }
        internal float P50 { get; private set; }
        internal float P95 { get; private set; }

        internal void Record(float seconds)
        {
            if (!float.IsFinite(seconds) || seconds <= 0) return;
            frames[cursor] = seconds * 1000f;
            cursor = (cursor + 1) % Capacity;
            Count = Math.Min(Capacity, Count + 1);
            elapsed += seconds;
            if (elapsed < .5f && Count != 1) return;
            elapsed = 0;
            Array.Copy(frames, sorted, Count);
            Array.Sort(sorted, 0, Count);
            P50 = sorted[(Count - 1) / 2];
            P95 = sorted[(Count * 95 - 1) / 100];
            float total = 0;
            for (int i = 0; i < Count; i++) total += sorted[i];
            line = $"F9   {Count * 1000f / total:F0} FPS    P50 {P50:F1}    P95 {P95:F1} ms    3D {VisualBudget.Scale * 100:F0}%";
        }

        internal void Draw(Font font)
        {
            if (line == null || !font || Event.current.type != EventType.Repaint) return;
            label ??= new GUIStyle
            {
                font = font, fontSize = 16, alignment = TextAnchor.MiddleCenter, richText = false,
                clipping = TextClipping.Clip, normal = { textColor = MultiplayerHud.Paper }
            };
            float width = Mathf.Min(Screen.width, 500f);
            var area = new Rect((Screen.width - width) / 2, Screen.height - 34, width, 30);
            MultiplayerHud.Panel(area.x, area.y, area.width, area.height, MultiplayerHud.Ink, 10);
            UiLabel.Draw(area, line, label);
        }
    }
}
