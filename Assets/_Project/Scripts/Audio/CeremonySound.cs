namespace WhoPutThatThere
{
    internal enum CeremonyCue { PodiumLift, PaperBlast, TrophyFlight, CupLatch, MedalPress }

    // 해당 주자와 특별상이 실제로 있을 때만 재생한다. 프레임 드롭이나 정산 패킷
    // 지연으로 건너뛴 소리를 한꺼번에 재생하지 않고 시계가 되감겨도 반복하지 않는다.
    internal struct CeremonySound
    {
        private static readonly (float time, CeremonyCue cue, float gain, int runners, int prizes)[] Events =
        {
            (.10f, CeremonyCue.PodiumLift, .52f, 3, 0),
            (.55f, CeremonyCue.PodiumLift, .57f, 2, 0),
            (1.02f, CeremonyCue.PodiumLift, .70f, 1, 0),
            (1.70f, CeremonyCue.PaperBlast, .66f, 1, 0),
            (1.88f, CeremonyCue.TrophyFlight, .56f, 1, 0),
            (2.67f, CeremonyCue.CupLatch, .78f, 1, 0),
            (2.90f, CeremonyCue.MedalPress, .50f, 1, 1),
            (3.10f, CeremonyCue.MedalPress, .50f, 1, 2)
        };

        private int next;

        internal bool Advance(float age, int runners, int prizes, out CeremonyCue cue, out float gain)
        {
            while (next < Events.Length && age >= Events[next].time)
            {
                var e = Events[next++];
                if (age - e.time > .15f || runners < e.runners || prizes < e.prizes) continue;
                cue = e.cue;
                gain = e.gain;
                return true;
            }
            cue = default;
            gain = 0;
            return false;
        }
    }
}
