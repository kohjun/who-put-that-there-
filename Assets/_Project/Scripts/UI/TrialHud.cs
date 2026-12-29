using UnityEngine;
using static WhoPutThatThere.MultiplayerHud;

namespace WhoPutThatThere
{
    public sealed class TrialHud : MonoBehaviour
    {
        [SerializeField] private SoloTrial trial;
        [SerializeField] private Font font;
        [SerializeField, Range(.6f, 1.4f)] private float hudScale = 1f;

        public Font KoreanFont => font;
        internal bool MenuOpen { get; set; }

        private int lastPercent = -1;
        private string percent, bestTime = TrialText.NoRecord;
        private float returnedUntil;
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
            scale = Mathf.Min(scale, Mathf.Min(Screen.width / 1070f, Screen.height / 560f));
            if (scale <= 0) return;
            float w = Screen.width / scale, h = Screen.height / scale;
            var previous = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            try
            {
                float progress = trial.Progress;
                bool finished = clock.State == TrialClock.Stage.Finished;
                DrawHeader(w, TrialText.ProgressPercent(progress, finished));
                float mid = w / 2;
                if (finished) DrawResult(mid, Mathf.Max(243, h * .43f));
                else if (!trial.Captured) Banner(mid, 116, 490, TrialText.Resume);
                else if (trial.Runner.IsHanging) Banner(mid, h - 136, 465, TrialText.Hanging);
                else if (clock.State == TrialClock.Stage.Ready) Banner(mid, h - 136, 400, TrialText.Ready);
                else if (Time.time < returnedUntil) Banner(mid, h - 136, 454, TrialText.Back);
                else if (progress > .17f && progress < .31f) Banner(mid, h - 136, 590, TrialText.Hint);
                DrawKeys(mid, h - 74);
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
                returnedUntil = lastFalls >= 0 && clock.Falls > lastFalls ? Time.time + 1.8f : 0;
                lastFalls = clock.Falls;
                falls = TrialText.Falls + clock.Falls;
            }
            if (lastBest != clock.Best)
            {
                lastBest = clock.Best;
                bestTime = TrialText.FormatTime(clock.Best.GetValueOrDefault());
                best = TrialText.Best + bestTime;
            }
        }

        private void DrawHeader(float w, int progress)
        {
            if (progress != lastPercent)
            {
                lastPercent = progress;
                percent = progress + "%";
            }
            Panel(24, 24, 248, 76, Ink, 21);
            Text(24, 29, 248, 35, TrialText.Title, 24, Paper);
            Text(24, 62, 248, 28, TrialText.Course, 16, Mint);

            float x = w / 2 - 190;
            Panel(x, 24, 380, 76, Ink, 21);
            Text(x + 10, 31, 60, 31, TrialText.Start, 16, Muted);
            Text(x + 100, 27, 180, 38, percent, 24, Paper);
            Text(x + 310, 31, 60, 31, TrialText.Goal, 16, Gold);
            Panel(x + 34, 72, 312, 8, Well, 4);
            float filled = 312 * progress * .01f;
            if (filled > 0) Panel(x + 34, 72, filled, 8, Mint, 4);
            for (int i = 1; i < 4; ++i) Panel(x + 32 + 78 * i, 69, 4, 14, Ink, 2);
            Panel(x + 25 + filled, 67, 18, 18, Gold, 9);
            Panel(x + 30 + filled, 72, 8, 8, Ink, 4);

            Panel(w - 330, 24, 306, 76, Ink, 21);
            Text(w - 330, 26, 154, 41, time, 29, Paper);
            Text(w - 330, 63, 154, 26, falls, 16, Gold);
            Panel(w - 176, 40, 2, 44, Well, 1);
            Text(w - 174, 32, 150, 26, TrialText.PersonalBest, 15, Muted);
            Text(w - 174, 55, 150, 34, bestTime, 20, Mint);
        }

        private void DrawKeys(float center, float y)
        {
            float x = center - 503;
            Panel(x - 15, y, 1036, 50, Ink, 18);
            foreach (var (key, action, width) in TrialText.Shortcuts)
            {
                float cap = width - action.Length * 16 - 30;
                Panel(x, y + 10, cap, 30, Well, 8);
                Text(x, y + 10, cap, 30, key, 16, Mint);
                Text(x + cap, y, width - cap - 9, 50, action, 16, Paper);
                x += width;
            }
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

        private void Text(float x, float y, float w, float h, string message, int size, Color color)
        {
            label.fontSize = size;
            label.normal.textColor = color;
            GUI.Label(new Rect(x, y, w, h), message, label);
        }
    }
}
