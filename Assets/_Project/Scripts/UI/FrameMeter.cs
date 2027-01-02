using System;
using System.Globalization;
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
        private float copiedUntil;
        private int width, height, race, population;
        private float scale;
        private readonly RenderSamples rendering = new RenderSamples();
        private RoomState state;
        private RoomSession context;
        private bool economy;
        private GUIStyle label;
        internal int Count { get; private set; }
        internal float P50 { get; private set; }
        internal float P95 { get; private set; }

        internal void Update(float seconds, RoomSession room)
        {
            // 해상도, 인원, 라운드가 달라지면 직전 화면의 느린 프레임을 섞지 않는다.
            int players = room?.Count ?? 1;
            if (context != room || race != (room?.RaceId ?? 0) || state != (room?.State ?? RoomState.Menu) ||
                width != Screen.width || height != Screen.height || economy != VisualBudget.Economy ||
                population != players || scale != VisualBudget.Scale)
            {
                context = room;
                race = room?.RaceId ?? 0;
                state = room?.State ?? RoomState.Menu;
                width = Screen.width;
                height = Screen.height;
                economy = VisualBudget.Economy;
                scale = VisualBudget.Scale;
                population = players;
                rendering.Restart();
                Count = cursor = 0;
                elapsed = copiedUntil = 0;
                line = null;
                return;
            }
            rendering.Poll();
            Record(seconds);
            if (Count == 0 || !Input.GetKeyDown(KeyCode.F10)) return;
            // F10의 기존 열 순서를 사용하는 기록표도 그대로 쓸 수 있다.
            GUIUtility.systemCopyBuffer = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)
                ? GraphicsFootprint.Capture().Append(rendering.Append(Snapshot(room), scale, SystemInfo.graphicsDeviceName))
                : Snapshot(room);
            copiedUntil = Time.unscaledTime + 1.5f;
        }

        // 프레임은 최근 180개, 통신은 현재 라운드 전체다. 호스트의 미측정 값은 0과 구분한다.
        internal string Snapshot(RoomSession room)
        {
            if (Count == 0) return string.Empty;
            Array.Copy(frames, sorted, Count);
            Array.Sort(sorted, 0, Count);
            int slow = 0;
            for (int i = 0; i < Count; i++) if (sorted[i] > 1000f / 30) slow++;
            string Ms(int percentile) =>
                sorted[(Count * percentile - 1) / 100].ToString("F2", CultureInfo.InvariantCulture);
            string role = room == null ? "Solo" : room.IsHost ? "Host" : "Guest";
            string link = room == null ? "NA" : room.IsOnline ? "Relay" : "Local";
            var timing = room != null && !room.IsHost ? room.Timing : null;
            string delay = timing != null && timing.Samples > 0
                ? $"{timing.AverageMs}\t{timing.MaxGapMs}" : "NA\tNA";
            string error = timing != null && timing.Corrections > 0
                ? $"{timing.P95CorrectionCm}\t{timing.MaxCorrectionCm}\t{timing.MaxVisualStepCm}" : "NA\tNA\tNA";
            return "role\tlink\tstate\tlandmark\tround\tplayers\twidth\theight\teconomy\tframes\tframe_p50_ms\tframe_p95_ms\tframe_p99_ms\tover_33ms\tack_ms\tgap_max_ms\tcorrection_samples\tcorrection_p95_cm\tcorrection_max_cm\tvisual_max_cm\n" +
                $"{role}\t{link}\t{room?.State.ToString() ?? "Solo"}\t{room?.Power ?? LandmarkPower.Wings}\t{room?.Round ?? 0}\t{room?.Count ?? 1}\t" +
                $"{width}\t{height}\t{economy}\t{Count}\t{Ms(50)}\t{Ms(95)}\t{Ms(99)}\t{slow}\t{delay}\t{timing?.Corrections ?? 0}\t{error}";
        }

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
            line = $"{Count * 1000f / total:F0} FPS    P50 {P50:F1}    P95 {P95:F1} ms    3D {VisualBudget.Scale * 100:F0}%";
        }

        internal void Draw(Font font)
        {
            if (line == null || !font || Event.current.type != EventType.Repaint) return;
            label ??= new GUIStyle
            {
                font = font, fontSize = 16, alignment = TextAnchor.MiddleCenter, richText = false,
                clipping = TextClipping.Clip, normal = { textColor = MultiplayerHud.Paper }
            };
            float width = Mathf.Min(Screen.width, 620f);
            var area = new Rect((Screen.width - width) / 2, Screen.height - 34, width, 30);
            MultiplayerHud.Panel(area.x, area.y, area.width, area.height, MultiplayerHud.Ink, 10);
            label.fontSize = Mathf.Clamp(Mathf.FloorToInt(16 * width / 620f), 10, 16);
            UiLabel.Draw(area, Time.unscaledTime < copiedUntil ? UiLanguage.T("측정값 복사됨", "Measurements copied") : line, label);
        }
    }

    // 전체 프레임 간격과 GPU 처리 시간은 별개다. 유효 시각이 제공되는 기기에서만
    // 최근 180회 조회 중 서로 다른 프레임을 기록한다. 읽기 대기나 픽셀 복사는 없다.
    internal sealed class RenderSamples
    {
        private const int Capacity = 180;
        private readonly FrameTiming[] latest = new FrameTiming[1];
        private readonly double[] gpu = new double[Capacity], main = new double[Capacity];
        private readonly double[] sorted = new double[Capacity];
        private int cursor, warmup;
        private ulong last;
        private int previousFrame = -1;

        internal void Restart()
        {
            Array.Clear(gpu, 0, Capacity);
            Array.Clear(main, 0, Capacity);
            cursor = 0;
            // Unity의 지연된 타이밍 결과와 첫 프레임의 셰이더 준비를 제외한다.
            warmup = 30;
            previousFrame = -1;
        }

        internal void Poll()
        {
            if (previousFrame >= 0 && Time.frameCount != previousFrame + 1) Restart();
            previousFrame = Time.frameCount;
            if (!FrameTimingManager.IsFeatureEnabled()) return;
            FrameTimingManager.CaptureFrameTimings();
            Record(FrameTimingManager.GetLatestTimings(1, latest) == 1 ? latest[0] : default);
        }

        internal void Record(FrameTiming frame)
        {
            bool fresh = frame.frameStartTimestamp > last;
            if (fresh) last = frame.frameStartTimestamp;
            if (warmup > 0)
            {
                --warmup;
                return;
            }
            static double Valid(double value) => value > 0 && double.IsFinite(value) ? value : 0;
            gpu[cursor] = fresh ? Valid(frame.gpuFrameTime) : 0;
            main[cursor] = fresh ? Valid(frame.cpuMainThreadFrameTime) : 0;
            cursor = (cursor + 1) % Capacity;
        }

        private string Summary(double[] values)
        {
            int n = 0;
            foreach (double ms in values) if (ms > 0) sorted[n++] = ms;
            if (n == 0) return "0\tNA\tNA";
            Array.Sort(sorted, 0, n);
            return FormattableString.Invariant($"{n}\t{sorted[(n - 1) / 2]:F2}\t{sorted[(n * 95 - 1) / 100]:F2}");
        }

        internal string Append(string snapshot, float scale, string device)
        {
            if (string.IsNullOrEmpty(snapshot)) return snapshot;
            const string headers = "\trender_scale\trenderer\tmain_n\tmain_p50_ms\tmain_p95_ms\tgpu_n\tgpu_p50_ms\tgpu_p95_ms";
            string name = (device ?? "NA").Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' ');
            return snapshot.Insert(snapshot.IndexOf('\n'), headers) +
                $"\t{scale.ToString("F2", CultureInfo.InvariantCulture)}\t{name}\t{Summary(main)}\t{Summary(gpu)}";
        }
    }
}
