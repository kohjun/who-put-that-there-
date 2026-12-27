using System;

namespace WhoPutThatThere
{
    public enum SoundCue { Jump, Land, Dive, Impact, Portal, Spring, Fall, Finish, Lock, Count, Start, Result }

    // 짧은 효과음을 메모리에 한 번 합성한다. 씬이나 외부 음원 파일에 의존하지 않는다.
    public static class EffectSamples
    {
        public const int Rate = 32000;

        public static float[] Create(SoundCue cue)
        {
            // 길이(초), 시작·끝 주파수, 마찰음 비율, 감쇠, 최대 레벨
            (double seconds, double start, double end, double noise, double decay, double gain) = cue switch
            {
                SoundCue.Jump => (.16, 290, 805, .07, 2.2, .36),
                SoundCue.Land => (.10, 166, 67, .55, 4, .35),
                SoundCue.Dive => (.26, 340, 120, .94, 2, .42),
                SoundCue.Impact => (.25, 242, 49, .49, 5, .57),
                SoundCue.Portal => (.34, 1550, 165, .07, 1.7, .33),
                SoundCue.Spring => (.28, 133, 1120, .04, 2.7, .41),
                SoundCue.Fall => (.44, 628, 87, .10, 1.6, .35),
                SoundCue.Finish => (.52, 855, 855, .012, 3.8, .40),
                SoundCue.Lock => (.09, 1123, 276, .23, 3.3, .33),
                SoundCue.Count => (.135, 532, 520, .012, 2, .38),
                SoundCue.Start => (.30, 991, 1010, .018, 2.6, .45),
                SoundCue.Result => (.57, 624, 628, .02, 4.2, .43),
                _ => throw new ArgumentOutOfRangeException(nameof(cue))
            };
            var samples = new float[(int)(Rate * seconds)];
            var random = new Random(719 + (int)cue);
            double phase = 0, grain = 0;
            for (int i = 0; i < samples.Length; i++)
            {
                double t = i / (double)Rate;
                double u = i / (double)(samples.Length - 1);
                double hz = start + (end - start) * u;
                if (cue == SoundCue.Spring) hz *= 1 + .16 * Math.Sin(t * 92);
                phase += 2 * Math.PI * hz / Rate;
                grain += (random.NextDouble() * 2 - 1 - grain) * (cue == SoundCue.Dive ? .23 : .62);
                double tone = Math.Sin(phase) * .77 + Math.Sin(phase * 2.43) * .23;
                double fade = Math.Min(1, t * 350) * Math.Min(1, (1 - u) * 14);
                samples[i] = (float)(gain * fade * Math.Exp(-decay * u) * (tone * (1 - noise) + grain * noise));
            }
            return samples;
        }
    }
}
