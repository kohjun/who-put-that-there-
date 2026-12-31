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
        private double? lastBest, previousBest;
        private bool improved;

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
                if (finished)
                {
                    DrawResult(h);
                    if (trial.Replay) Banner(w * .5f, h - 90, 370, MatchText.Replay);
                    return;
                }
                DrawHeader(w, TrialText.ProgressPercent(progress, false));
                float mid = w / 2;
                if (!trial.Captured) Banner(mid, 116, 490, Application.isFocused
                    ? UiLanguage.T(TrialText.Resume, "Move the mouse to resume") : MultiplayerText.Resume, true);
                else if (trial.Cheering) Banner(mid, h - 136, 510, MatchText.Cheer(LandmarkPower.Wings));
                else if (trial.Runner.IsHanging) Banner(mid, h - 136, 465, UiLanguage.T(TrialText.Hanging, "Hanging    Space   Climb    Ctrl   Drop"));
                else if (clock.State == TrialClock.Stage.Ready) Banner(mid, h - 136, 400, UiLanguage.T(TrialText.Ready, "Leave the plaza to start the clock!"));
                else if (Time.time < returnedUntil) Banner(mid, h - 136, 454, UiLanguage.T(TrialText.Back, "Back at the start    Still timing"));
                else if (progress > .17f && progress < .31f) Banner(mid, h - 136, 590, UiLanguage.T(TrialText.Hint, "Left   Detour     Middle   Shortcut     Right   Bridge"));
                if (clock.State == TrialClock.Stage.Ready || Input.GetKey(KeyCode.Tab))
                    DrawKeys(mid, h - 74);
                else
                {
                    ToyUi.Gauge(w - 187, h - 60, 163, 36, Ink, 18);
                    Text(w - 187, h - 60, 163, 36, UiLanguage.T("Tab   조작법", "Tab   Controls"), 16, Paper);
                }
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
            if (clock.State != TrialClock.Stage.Finished)
            {
                finishAt = -1;
                previousBest = clock.Best;
            }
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
            // 보이는 기록은 0.1초 단위다. 같은 기록에 신기록 안내가 뜨지 않게 한다.
            bool record = clock.State == TrialClock.Stage.Finished && IsImprovement(previousBest, clock.Seconds);
            if (lastBest != clock.Best || improved != record)
            {
                improved = record;
                lastBest = clock.Best;
                bestTime = TrialText.FormatTime(clock.Best.GetValueOrDefault());
                best = improved ? UiLanguage.T("이전 최고   ", "Previous best   ") +
                    TrialText.FormatTime(previousBest.GetValueOrDefault()) :
                    UiLanguage.T(TrialText.Best, "Best   ") + bestTime;
            }
        }

        internal static bool IsImprovement(double? before, double now) =>
            before.HasValue && (int)(now * 10) < (int)(before.Value * 10);

        private void DrawHeader(float w, int progress)
        {
            if (progress != lastPercent)
            {
                lastPercent = progress;
                percent = progress + "%";
            }
            // 코스 정보는 화면 양 끝으로 보낸다. 카메라 위쪽에 있는 다음 발판을 가리지 않는다.
            ToyUi.Gauge(24, 22, 322, 76, Paper, 21);
            Text(40, 26, 208, 42, UiLanguage.T(TrialText.Course, "Sky Factory practice"), 20, Ink);
            Text(250, 26, 74, 42, percent, 24, Teal, true);
            Panel(48, 74, 276, 7, Well, 4);
            float filled = 276 * progress * .01f;
            if (filled > 0) Panel(48, 74, filled, 7, Teal, 4);
            for (int i = 1; i < 4; ++i) Panel(46 + 69 * i, 71, 4, 13, Paper, 2);
            Panel(40 + filled, 69, 17, 17, Gold, 9);

            float x = w - 356;
            ToyUi.Gauge(x, 22, 332, 76, Ink, 22);
            ToyMarks.Timer(new Rect(x + 16, 36, 32, 32));
            Text(x + 50, 23, 126, 44, time, time.Length <= 7 ? 32 : 24, Paper, true);
            Text(x + 50, 65, 126, 24, falls, 16, Cloud, true);
            Text(x + 192, 29, 120, 26, UiLanguage.T(TrialText.PersonalBest, "Session best"), 16, Cloud, true);
            Text(x + 192, 56, 120, 32, bestTime, 20, Mint, true);
        }

        private void DrawKeys(float center, float y)
        {
            Panel(center - 500, y, 1000, 50, Ink, 18);
            Text(center - 484, y, 968, 50, UiLanguage.T(TrialText.Controls,
                "WASD   Move      Mouse   Look      Space   Jump      Shift   Run      Ctrl   Dive      T   Restart      Esc   Menu      F2   Rooms"), 16, Paper);
        }

        private void DrawResult(float h)
        {
            // 중앙의 로봇이 승리 동작을 하는 동안 왼쪽에서 기록만 보여 준다.
            if (finishAt < 0) finishAt = Time.unscaledTime;
            float t = Mathf.Clamp01((Time.unscaledTime - finishAt) / .3f);
            float y = h * .44f - 144 + 18 * (1 - t) * (1 - t);
            ToyUi.Gauge(24, y, 400, 288, Cloud, 22);
            ToyMarks.Trophy(new Rect(50, y + 15, 42, 42));
            Text(96, y + 18, 256, 36, improved ? UiLanguage.T("이번 연습 신기록!", "New session best!") :
                UiLanguage.T(TrialText.Finish, "Finish!"), 24, improved ? Honey : Teal);
            Text(44, y + 56, 360, 68, time, 48, Ink);
            Text(44, y + 126, 232, 34, best, 18, Muted);
            Text(276, y + 126, 128, 34, falls, 18, Muted);
            Banner(224, y + 178, 220, UiLanguage.T(TrialText.Retry, "T   Try again"), true);
            Text(44, y + 234, 360, 32, UiLanguage.T("Esc   메뉴      F2   멀티플레이", "Esc   Menu      F2   Rooms"), 16, Muted);
        }

        private void Banner(float x, float y, float width, string message, bool action = false)
        {
            ToyUi.Gauge(x - width / 2, y, width, 44, action ? Gold : Paper, 12);
            Text(x - width / 2, y, width, 44, message, 18, Ink);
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
