using System;

namespace WhoPutThatThere
{
    // 프레임 시간과 판정을 외부에서 주입해 씬 없이도 규칙을 검증한다.
    public sealed class TrialClock
    {
        public enum Stage { Ready, Running, Finished }

        public Stage State { get; private set; }
        public double Seconds { get; private set; }
        public int Falls { get; private set; }
        public double? Best { get; private set; }

        public void Restart()
        {
            State = Stage.Ready;
            Seconds = 0;
            Falls = 0;
        }

        public void Advance(double delta, bool moved, bool reachedGoal)
        {
            if (State == Stage.Finished || (State == Stage.Ready && !moved && !reachedGoal))
                return;

            State = Stage.Running;
            Seconds += Math.Max(0, delta);
            if (!reachedGoal) return;

            State = Stage.Finished;
            Best = Math.Min(Seconds, Best ?? Seconds);
        }

        public void RecordFall()
        {
            if (State == Stage.Running) Falls++;
        }
    }
}
