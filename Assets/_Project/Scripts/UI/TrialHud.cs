using UnityEngine;

namespace WhoPutThatThere
{
    public sealed class TrialHud : MonoBehaviour
    {
        [SerializeField] private SoloTrial trial;
        [SerializeField] private Font font;
        [SerializeField, Range(.6f, 1.4f)] private float hudScale = 1f;

        public Font KoreanFont => font;
        internal bool MenuOpen { get; set; }

        private static readonly Color Ink = new Color32(28, 42, 79, 241);
        private static readonly Color Gold = new Color32(255, 207, 65, 255);
        private static readonly Color Mint = new Color32(115, 255, 217, 255);
        private static readonly Color Paper = new Color32(255, 253, 239, 255);
        private GUIStyle label;
        private int lastTime = -1;
        private int lastFalls = -1;
        private string time;
        private string falls;
        private string best;
        private double? lastBest;

        public void Configure(SoloTrial session, Font korean)
        {
            trial = session;
            font = korean;
        }

        private void OnGUI()
        {
            if (MenuOpen || Event.current.type != EventType.Repaint || !trial || !font) return;
            label ??= new GUIStyle { font = font, alignment = TextAnchor.MiddleCenter };
            var clock = trial.Clock;
            UpdateText(clock);

            // 넓은 화면에서는 양 끝을 기준으로, 좁은 화면에서는 함께 축소한다.
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f) * hudScale;
            scale = Mathf.Min(scale, Screen.width / 1070f);
            if (scale <= 0) return;
            float w = Screen.width / scale, h = Screen.height / scale;
            var previous = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            try
            {
                DrawHeader(w, trial.Progress);
                float mid = w / 2;
                if (clock.State == TrialClock.Stage.Finished)
                    DrawResult(mid, h * .43f);
                else if (clock.State == TrialClock.Stage.Ready && trial.Captured)
                    Banner(mid, h - 136, 380, TrialText.Ready);
                else if (trial.Progress > .17f && trial.Progress < .31f && trial.Captured)
                    Banner(mid, h - 136, 590, TrialText.Hint);

                if (!trial.Captured && clock.State != TrialClock.Stage.Finished)
                    Banner(mid, 116, 490, TrialText.Resume);
                Panel(mid - 477, h - 72, 954, 48, Ink, 20);
                Text(mid - 477, h - 72, 954, 48, TrialText.Controls, 17, Paper);
            }
            finally { GUI.matrix = previous; }
        }

        private void UpdateText(TrialClock clock)
        {
            int tenths = (int)(clock.Seconds * 10);
            if (tenths != lastTime)
            {
                lastTime = tenths;
                time = TrialText.FormatTime(clock.Seconds);
            }
            if (lastFalls != clock.Falls)
            {
                lastFalls = clock.Falls;
                falls = TrialText.Falls + clock.Falls;
            }
            if (lastBest != clock.Best)
            {
                lastBest = clock.Best;
                best = TrialText.Best + TrialText.FormatTime(clock.Best.GetValueOrDefault());
            }
        }

        private void DrawHeader(float w, float progress)
        {
            Panel(24, 24, 248, 76, Ink, 21);
            Text(24, 29, 248, 35, TrialText.Title, 24, Paper);
            Text(24, 62, 248, 28, TrialText.Course, 16, Mint);

            float start = w / 2 - 151;
            Panel(start - 20, 31, 342, 46, Ink, 23);
            Panel(start, 49, 242, 10, Paper, 5);
            Panel(start, 49, Mathf.Max(10, progress * 242), 10, Mint, 5);
            Panel(start - 10 + progress * 242, 44, 20, 20, Gold, 10);
            Text(start + 252, 33, 56, 40, TrialText.Goal, 16, Gold);

            Panel(w - 194, 24, 170, 76, Ink, 21);
            Text(w - 194, 26, 170, 41, time, 29, Paper);
            Text(w - 194, 63, 170, 26, falls, 16, Gold);
        }

        private void DrawResult(float x, float y)
        {
            Panel(x - 197, y - 135, 394, 270, Ink, 32);
            Text(x - 197, y - 121, 394, 46, TrialText.Finish, 31, Gold);
            Text(x - 197, y - 79, 394, 68, time, 49, Paper);
            Text(x - 197, y - 9, 394, 32, best, 20, Mint);
            Text(x - 197, y + 27, 394, 32, TrialText.Motto, 16, Paper);
            Banner(x, y + 72, 222, TrialText.Retry);
        }

        private void Banner(float x, float y, float width, string message)
        {
            Panel(x - width / 2, y, width, 44, Gold, 22);
            Text(x - width / 2, y, width, 44, message, 18, Ink);
        }

        private static void Panel(float x, float y, float w, float h, Color color, float radius) =>
            GUI.DrawTexture(new Rect(x, y, w, h), Texture2D.whiteTexture, ScaleMode.StretchToFill,
                true, 0f, color, 0f, radius);

        private void Text(float x, float y, float w, float h, string message, int size, Color color)
        {
            label.fontSize = size;
            label.normal.textColor = color;
            GUI.Label(new Rect(x, y, w, h), message, label);
        }
    }
}
