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

        private bool english;
        private float finishAt = -1;
        private int lastPercent = -1;
        private string percent, bestTime = UiLanguage.T(TrialText.NoRecord, "No time");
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
                else if (!trial.Captured) Banner(mid, 116, 490, UiLanguage.T(TrialText.Resume, "Click to resume    Esc for menu"), true);
                else if (trial.Runner.IsHanging) Banner(mid, h - 136, 465, UiLanguage.T(TrialText.Hanging, "Hanging    Space   Climb    Ctrl   Drop"));
                else if (clock.State == TrialClock.Stage.Ready) Banner(mid, h - 136, 400, UiLanguage.T(TrialText.Ready, "Leave the plaza to start the clock!"));
                else if (Time.time < returnedUntil) Banner(mid, h - 136, 454, UiLanguage.T(TrialText.Back, "Back at the start    Still timing"));
                else if (progress > .17f && progress < .31f) Banner(mid, h - 136, 590, UiLanguage.T(TrialText.Hint, "Left   Detour     Middle   Shortcut     Right   Bridge"));
                DrawKeys(mid, h - 74);
            }
            finally { GUI.matrix = previous; }
        }

        private void UpdateText(TrialClock clock)
        {
            if (english != UiLanguage.English)
            {
                english = UiLanguage.English;
                lastFalls = -1;
                lastBest = null;
                bestTime = UiLanguage.T(TrialText.NoRecord, "No time");
            }
            if (clock.State != TrialClock.Stage.Finished) finishAt = -1;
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
                falls = UiLanguage.T(TrialText.Falls, "Falls  ") + clock.Falls;
            }
            if (lastBest != clock.Best)
            {
                lastBest = clock.Best;
                bestTime = TrialText.FormatTime(clock.Best.GetValueOrDefault());
                best = UiLanguage.T(TrialText.Best, "Best   ") + bestTime;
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
            Text(24, 29, 248, 35, UiLanguage.T(TrialText.Title, "Who Put That There?"), english ? 20 : 24, Paper);
            Text(24, 62, 248, 28, UiLanguage.T(TrialText.Course, "Sky Factory practice"), 16, Mint);

            float x = w / 2 - 190;
            Panel(x, 24, 380, 76, Ink, 21);
            Text(x + 10, 31, 60, 31, UiLanguage.T(TrialText.Start, "Start"), 16, Muted);
            Text(x + 100, 27, 180, 38, percent, 24, Paper);
            Text(x + 310, 31, 60, 31, UiLanguage.T(TrialText.Goal, "Finish"), 16, Muted);
            Panel(x + 34, 72, 312, 8, Well, 4);
            float filled = 312 * progress * .01f;
            if (filled > 0) Panel(x + 34, 72, filled, 8, Mint, 4);
            for (int i = 1; i < 4; ++i) Panel(x + 32 + 78 * i, 69, 4, 14, Ink, 2);
            Panel(x + 25 + filled, 67, 18, 18, Mint, 9);
            Panel(x + 30 + filled, 72, 8, 8, Ink, 4);

            Panel(w - 330, 24, 306, 76, Ink, 21);
            Text(w - 322, 26, 130, 41, time, time.Length <= 7 ? 32 : 24, Paper, true);
            Text(w - 322, 63, 130, 26, falls, 16, Muted, true);
            Panel(w - 176, 40, 2, 44, Well, 1);
            Text(w - 162, 32, 118, 26, UiLanguage.T(TrialText.PersonalBest, "Session best"), 16, Muted, true);
            Text(w - 162, 55, 118, 34, bestTime, 20, Mint, true);
        }

        private void DrawKeys(float center, float y)
        {
            float x = center - 503;
            Panel(x - 15, y, 1036, 50, Ink, 18);
            if (english)
            {
                Text(x - 15, y, 1036, 50, "WASD   Move      Mouse   Look      Space   Jump      Shift   Run      Ctrl   Dive      T   Restart      Esc   Menu      F2   Rooms", 16, Paper);
                return;
            }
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
            if (finishAt < 0) finishAt = Time.unscaledTime;
            float t = Mathf.Clamp01((Time.unscaledTime - finishAt) / .36f);
            y += 42 * (1 - t) * (1 - t);
            Panel(x - 208, y - 126, 416, 252, Ink, 22);
            Text(x - 192, y - 109, 384, 40, UiLanguage.T(TrialText.Finish, "Finish!"), 24, Mint);
            Text(x - 192, y - 69, 384, 58, time, 32, Paper);
            Text(x - 192, y - 10, 384, 36, best, 20, Muted);
            Banner(x, y + 52, 220, UiLanguage.T(TrialText.Retry, "T   Try again"), true);
        }

        private void Banner(float x, float y, float width, string message, bool action = false)
        {
            Panel(x - width / 2, y, width, 44, action ? Gold : Ink, 12);
            Text(x - width / 2, y, width, 44, message, 18, action ? Ink : Paper);
        }

        private void Text(float x, float y, float w, float h, string message, int size, Color color, bool right = false)
        {
            label.alignment = right ? TextAnchor.MiddleRight : TextAnchor.MiddleCenter;
            label.fontSize = size;
            label.normal.textColor = color;
            UiLabel.Draw(new Rect(x, y, w, h), message, label);
        }
    }
}
