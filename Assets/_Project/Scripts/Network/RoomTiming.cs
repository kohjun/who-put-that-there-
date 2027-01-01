using System;

namespace WhoPutThatThere
{
    // 별도 패킷 없이 참가자가 보낸 입력과 호스트가 최종 확인한 순번을 연결한다.
    // 프레임, 입력 대기열, 15Hz 스냅샷 대기까지 포함한 체감 지표로 네트워크 핑과 구분한다.
    public sealed class RoomTiming
    {
        private const int Window = RoomSession.TickRate * 4;
        private readonly double[] sent = new double[Window];
        // 라운드 전체의 보정량을 cm 단위로 모은다. 200cm 이상은 마지막 구간으로 합치며
        // 최대 보정과 즉시 표시는 원래대로 상한 없이 기록한다. 프레임별 할당·정렬은 하지 않는다.
        public const int CorrectionOverflowCm = 200;
        private readonly int[] corrections = new int[CorrectionOverflowCm + 1];
        private double lastSnapshot, total;
        private int lastAck, latest;
        public int Samples { get; private set; }
        public int AverageMs => Samples == 0 ? 0 : (int)Math.Round(total * 1000 / Samples);
        public int MaxGapMs { get; private set; }
        public int MaxCorrectionCm { get; private set; }
        // 최대 오차가 발생한 스냅샷 한 건의 호스트 경과 틱, 확인 순번 증가량, 남은 입력 수.
        public int PeakTicks { get; private set; }
        public int PeakAdvance { get; private set; }
        public int PeakPending { get; private set; }
        public int PeakVerticalCm { get; private set; }
        public int MaxVisualStepCm { get; private set; }
        // 화면에서 가장 크게 이동한 순간은 캡슐 오차가 가장 큰 순간과 다를 수 있다.
        public int VisualPeakHeightCm { get; private set; }
        public int VisualPeakDistanceCm { get; private set; }
        public int Corrections { get; private set; }
        public int AdjustedSnapshots { get; private set; }
        public int MedianCorrectionCm => Percentile(50);
        public int P95CorrectionCm => Percentile(95);

        private int Percentile(int p)
        {
            int remaining = (Corrections * p + 99) / 100;
            for (int i = 0; i < corrections.Length; ++i)
                if ((remaining -= corrections[i]) <= 0) return i;
            return CorrectionOverflowCm;
        }

        internal void Reset()
        {
            lastSnapshot = -1;
            VisualPeakHeightCm = VisualPeakDistanceCm = 0;
            PeakTicks = PeakAdvance = PeakPending = PeakVerticalCm = 0;
            Corrections = AdjustedSnapshots = 0;
            Array.Clear(corrections, 0, corrections.Length);
            total = 0;
            Samples = lastAck = latest = MaxGapMs = MaxCorrectionCm = MaxVisualStepCm = 0;
        }

        internal void Input(int sequence, double now)
        {
            if (sequence <= 0) return;
            latest = sequence;
            sent[sequence % Window] = now;
        }

        internal void Snapshot(int acknowledged, double now)
        {
            if (lastSnapshot >= 0)
                MaxGapMs = Math.Max(MaxGapMs, (int)Math.Round((now - lastSnapshot) * 1000));
            lastSnapshot = now;
            if (acknowledged <= lastAck || acknowledged > latest || latest - acknowledged >= Window) return;
            lastAck = acknowledged;
            total += now - sent[acknowledged % Window];
            Samples++;
        }

        internal void Correction(float metres, float visualStep, int repeated = 0,
            int ticks = 0, int advance = 0, int pending = 0, float vertical = 0, float visualVertical = 0)
        {
            int cm = Math.Max(0, (int)Math.Round(metres * 100));
            ++corrections[Math.Min(cm, CorrectionOverflowCm)];
            ++Corrections;
            if (repeated > 0) ++AdjustedSnapshots;
            if (Corrections == 1 || cm > MaxCorrectionCm)
            {
                MaxCorrectionCm = cm;
                PeakTicks = ticks;
                PeakAdvance = advance;
                PeakPending = pending;
                PeakVerticalCm = (int)Math.Round(100 * Math.Abs(vertical));
            }
            int visible = (int)Math.Round(visualStep * 100);
            if (visible > MaxVisualStepCm)
            {
                MaxVisualStepCm = visible;
                VisualPeakHeightCm = (int)Math.Round(100 * Math.Abs(visualVertical));
                VisualPeakDistanceCm = cm;
            }
        }
    }
}
