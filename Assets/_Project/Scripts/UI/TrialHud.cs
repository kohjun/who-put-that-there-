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
        private float courseUntil;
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

        private void OnEnable()
        {
            // 타이틀에서 머문 시간은 제외한다. 추락·재도전·메뉴 닫기는 맵 진입이 아니다.
            courseUntil = -1;
            returnedUntil = 0;
            lastFalls = -1;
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
                if (clock.State == TrialClock.Stage.Finished)
                {
                    DrawResult(h);
                    if (trial.Replay) Banner(w, MatchText.Replay);
                    return;
                }
                DrawHeader(w, TrialText.ProgressPercent(trial.Progress, false));
                if (!trial.Captured) Banner(w, MultiplayerText.Resume, true);
                else
                {
                    if (courseUntil < 0) courseUntil = Time.time + 2f;
                    if (Time.time < returnedUntil) Banner(w, UiLanguage.T(TrialText.Back, "Back at the start"));
                    else if (trial.Runner.IsHanging) Banner(w, UiLanguage.T(TrialText.Hanging, "Hanging"));
                    else if (trial.Cheering) Banner(w, MatchText.Cheer(LandmarkPower.Wings));
                    else if (Time.time < courseUntil) Banner(w, TrialText.Course);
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
            var (route, _, record) = HeaderLayout(w);
            ToyUi.Gauge(route.x, route.y, route.width, route.height, Paper, 21);
            ToyMarks.Trophy(new Rect(route.x + 16, 38, 44, 44));
            float start = route.x + 76, length = route.width - 100;
            Text(start, 26, length, 42, percent, 24, Teal);
            Panel(start, 72, length, 8, Well, 4);
            float filled = length * progress * .01f;
            if (filled > 0) Panel(start, 72, filled, 8, Teal, 4);
            Panel(start + filled - 7, 69, 14, 14, Gold, 7);

            // 혼자 연습은 제한 시간이 없다. 경과 기록과 최고 기록만 비교한다.
            float x = record.x;
            ToyUi.Gauge(x, record.y, record.width, record.height, Ink, 21);
            ToyMarks.Timer(new Rect(x + 16, 36, 32, 32));
            Text(x + 50, 23, 126, 44, time, time.Length <= 7 ? 32 : 24, Paper, true);
            Text(x + 50, 65, 126, 24, falls, 16, Cloud, true);
            Text(x + 192, 29, 120, 26, UiLanguage.T(TrialText.PersonalBest, "Session best"), 16, Cloud, true);
            Text(x + 192, 56, 120, 32, bestTime, 20, Mint, true);
        }

        internal static (Rect route, Rect notice, Rect record) HeaderLayout(float width) =>
            (new Rect(24, 22, 236, 76), new Rect(width * .5f - 148, 38, 296, 44),
                new Rect(width - 356, 22, 332, 76));

        private void DrawResult(float h)
        {
            // 중앙의 로봇이 승리 동작을 하는 동안 왼쪽에서 기록만 보여 준다.
            if (finishAt < 0) finishAt = Time.unscaledTime;
            float t = Mathf.Clamp01((Time.unscaledTime - finishAt) / .3f);
            float y = h * .44f - 90 + 18 * (1 - t) * (1 - t);
            ToyUi.Gauge(24, y, 400, 180, Cloud, 22);
            ToyMarks.Trophy(new Rect(50, y + 15, 42, 42));
            Text(96, y + 18, 256, 36, improved ? UiLanguage.T("이번 연습 신기록!", "New session best!") :
                UiLanguage.T(TrialText.Finish, "Finish!"), 24, improved ? Honey : Teal);
            Text(44, y + 56, 360, 68, time, 48, Ink);
            Text(44, y + 126, 232, 34, best, 18, Muted);
            Text(276, y + 126, 128, 34, falls, 18, Muted);
        }

        private void Banner(float width, string message, bool action = false)
        {
            var r = HeaderLayout(width).notice;
            ToyUi.Gauge(r.x, r.y, r.width, r.height, action ? Gold : Paper, 18);
            Text(r.x, r.y, r.width, r.height, message, 18, Ink);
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
