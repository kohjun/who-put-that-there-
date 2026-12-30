using System;
using UnityEngine;

namespace WhoPutThatThere
{
    internal enum Accent { Step, Rotate, Remove, Select, Score, Respawn, Whoosh, Warning }

    // 확장 음원이 빠져도 기존 12개 합성음 중 알맞은 소리를 사용한다.
    // Resources에서 공유하는 클립은 파괴하지 않고 이 인스턴스에서 합성한 것만 반환한다.
    internal sealed class SfxBank : IDisposable
    {
        private readonly AudioClip[] standards, fallback;
        private readonly AudioClip[] devices = new AudioClip[DeviceSpec.Count];
        private readonly AudioClip[] accents, transit, ceremony;
        private readonly AudioClip[] locks, steps;
        private int lockIndex, stepIndex;

        internal SfxBank()
        {
            var cues = (SoundCue[])Enum.GetValues(typeof(SoundCue));
            standards = new AudioClip[cues.Length];
            fallback = new AudioClip[cues.Length];
            foreach (var cue in cues)
            {
                var clip = Load(cue.ToString());
                if (!clip)
                {
                    var pcm = EffectSamples.Create(cue);
                    clip = AudioClip.Create(cue.ToString(), pcm.Length, 1, EffectSamples.Rate, false);
                    clip.SetData(pcm, 0);
                    fallback[(int)cue] = clip;
                }
                standards[(int)cue] = clip;
            }
            var extra = (Accent[])Enum.GetValues(typeof(Accent));
            accents = new AudioClip[extra.Length];
            foreach (var cue in extra)
            {
                var replacement = cue switch
                {
                    Accent.Step => SoundCue.Land,
                    Accent.Whoosh => SoundCue.Dive,
                    Accent.Warning => SoundCue.Count,
                    Accent.Respawn => SoundCue.Portal,
                    Accent.Score => SoundCue.Result,
                    _ => SoundCue.Lock
                };
                accents[(int)cue] = Load(cue.ToString(), standards[(int)replacement]);
            }
            for (int i = 0; i < devices.Length; i++)
            {
                var kind = (DeviceKind)i;
                var replacement = kind switch
                {
                    DeviceKind.JumpPad => SoundCue.Spring,
                    DeviceKind.TeleportPortal => SoundCue.Portal,
                    DeviceKind.SpeedPad or DeviceKind.Fan => SoundCue.Dive,
                    DeviceKind.MovingPlatform or DeviceKind.IceFloor or DeviceKind.Conveyor or
                        DeviceKind.Turntable or DeviceKind.StickyFloor or DeviceKind.BlinkPlatform => SoundCue.Land,
                    _ => SoundCue.Impact
                };
                devices[i] = Load(kind.ToString(), standards[(int)replacement]);
            }
            var moving = (TransitCue[])Enum.GetValues(typeof(TransitCue));
            transit = new AudioClip[moving.Length];
            foreach (var cue in moving)
            {
                var clip = Resources.Load<AudioClip>("Transit/" + cue);
                transit[(int)cue] = clip ? clip : cue switch
                {
                    TransitCue.HeavyTouchdown => standards[(int)SoundCue.Land],
                    TransitCue.FacadeBreak => standards[(int)SoundCue.Impact],
                    TransitCue.TowerStrain => accents[(int)Accent.Warning],
                    TransitCue.SteamBrake or TransitCue.TowerRise => accents[(int)Accent.Whoosh],
                    _ => standards[(int)SoundCue.Lock]
                };
            }
            var awards = (CeremonyCue[])Enum.GetValues(typeof(CeremonyCue));
            ceremony = new AudioClip[awards.Length];
            foreach (var cue in awards)
            {
                var clip = Resources.Load<AudioClip>("Ceremony/" + cue);
                ceremony[(int)cue] = clip ? clip : cue == CeremonyCue.TrophyFlight ?
                    accents[(int)Accent.Whoosh] : standards[(int)SoundCue.Lock];
            }
            locks = Variants("Lock", standards[(int)SoundCue.Lock]);
            steps = Variants("Step", accents[(int)Accent.Step]);
        }

        private static AudioClip Load(string id, AudioClip substitute = null)
        {
            var clip = Resources.Load<AudioClip>("SFX/" + id);
            return clip ? clip : substitute;
        }

        private static AudioClip[] Variants(string stem, AudioClip first) =>
            new[] { first, Load(stem + "2", first), Load(stem + "3", first), Load(stem + "4", first) };

        public AudioClip Cue(SoundCue cue) => cue == SoundCue.Lock ? locks[lockIndex++ & 3] : standards[(int)cue];
        public AudioClip Cue(Accent cue) => cue == Accent.Step ? steps[stepIndex++ & 3] : accents[(int)cue];
        public AudioClip Cue(CeremonyCue cue) => ceremony[(int)cue];
        public AudioClip Cue(TransitCue cue) => transit[(int)cue];
        public AudioClip Device(DeviceKind kind) => devices[(int)kind];

        public void Dispose()
        {
            foreach (var clip in fallback)
                if (clip) UnityEngine.Object.Destroy(clip);
        }
    }
}
