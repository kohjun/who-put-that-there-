using System;

namespace WhoPutThatThere
{
    // 별도 패킷 없이 참가자가 보낸 입력과 호스트가 최종 확인한 순번을 연결한다.
    // 프레임, 입력 대기열, 15Hz 스냅샷 대기까지 포함한 체감 지표로 네트워크 핑과 구분한다.
    public sealed class RoomTiming
    {
        private const int Window = RoomSession.TickRate * 4;
        private readonly double[] sent = new double[Window];
        private double lastSnapshot, total;
        private int lastAck, latest;
        public int Samples { get; private set; }
        public int AverageMs => Samples == 0 ? 0 : (int)Math.Round(total * 1000 / Samples);
        public int MaxGapMs { get; private set; }
        public int MaxCorrectionCm { get; private set; }
        public int MaxVisualStepCm { get; private set; }

        internal void Reset()
        {
            lastSnapshot = -1;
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

        internal void Correction(float metres, float visualStep)
        {
            MaxCorrectionCm = Math.Max(MaxCorrectionCm, (int)Math.Round(metres * 100));
            MaxVisualStepCm = Math.Max(MaxVisualStepCm, (int)Math.Round(visualStep * 100));
        }
    }
}
