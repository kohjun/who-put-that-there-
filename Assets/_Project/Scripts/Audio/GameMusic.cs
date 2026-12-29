using UnityEngine;

namespace WhoPutThatThere
{
    internal enum MusicPart { Loft, Assembly, Run, Podium, Overtime }

    // 게임 현재 상태를 읽기만 한다. 음악 시계는 게임 틱이나 네트워크 보정으로 되감지 않는다.
    [DisallowMultipleComponent]
    public sealed class GameMusic : MonoBehaviour
    {
        internal const int Count = 5;
        private static float duckUntil;
        private SoloTrial trial;
        private LocalMultiplayer multiplayer;
        private PauseMenu pause;
        private readonly AudioSource[] voices = new AudioSource[Count];
        private readonly float[] power = new float[Count];
        private readonly bool[] scheduled = new bool[Count];
        private float mix, accent;
        private double readyAt;
        private MusicPart current;
        private CourseTheme tour;
        private bool started;

        internal static AudioClip Clip(MusicPart part) => Resources.Load<AudioClip>("Music/" + part);
        internal static void Duck() => duckUntil = Time.unscaledTime + .24f;

        internal static MusicPart Choose(TrialClock.Stage solo, RoomState? room, bool workshop)
        {
            if (!room.HasValue)
                return solo switch
                {
                    TrialClock.Stage.Running => MusicPart.Run,
                    TrialClock.Stage.Finished => MusicPart.Podium,
                    _ => MusicPart.Loft
                };
            return room.Value switch
            {
                RoomState.Racing => MusicPart.Run,
                RoomState.Building or RoomState.Countdown when !workshop => MusicPart.Assembly,
                RoomState.RoundResult or RoomState.FinalResult => MusicPart.Podium,
                _ => MusicPart.Loft
            };
        }

        internal void Configure(SoloTrial source)
        {
            if (trial) return;
            trial = source;
            pause = source.GetComponent<PauseMenu>();
            for (int i = 0; i < Count; ++i)
            {
                var clip = Clip((MusicPart)i);
                if (!clip)
                {
                    Debug.LogWarning("배경 음악을 찾지 못했습니다. " + (MusicPart)i);
                    continue;
                }
                var voice = voices[i] = gameObject.AddComponent<AudioSource>();
                voice.playOnAwake = false;
                voice.loop = true;
                voice.clip = clip;
                voice.priority = 36;
                voice.volume = 0;
                voice.spatialBlend = 0;
                voice.dopplerLevel = 0;
                if (clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
            }
        }

        private void LateUpdate()
        {
            if (!trial) return;
            if (!trial.enabled && !multiplayer) multiplayer = GetComponent<LocalMultiplayer>();
            var room = !trial.enabled && multiplayer && multiplayer.enabled ? multiplayer.Room : null;
            var part = Choose(trial.Clock.State, room?.State, room?.IsLab == true);
            if (part == MusicPart.Run) SelectTour(room?.Layout?.Theme ?? CourseTheme.Sky);
            float gain = GamePreferences.MusicGain;
            if (!Application.isFocused) gain = 0;
            else if (room?.State == RoomState.Countdown) gain *= .28f;
            else if (pause && pause.IsOpen && part == MusicPart.Run) gain *= .45f;
            if (Time.unscaledTime < duckUntil) gain *= .52f;
            Tick(part, room?.BoostActive == true, gain, Time.unscaledDeltaTime, AudioSettings.dspTime);
        }

        // 32마디 테마는 기본 64마디 타악기와 같은 시작점에서 정확히 두 번 순환한다.
        internal static AudioClip Tour(CourseTheme theme) =>
            theme == CourseTheme.Sky ? Clip(MusicPart.Run) : Resources.Load<AudioClip>("Tours/" + theme);

        internal void SelectTour(CourseTheme theme)
        {
            int run = (int)MusicPart.Run;
            if (theme == tour || !voices[run]) return;
            if (scheduled[run])
            {
                StopVoice(run);
                StopVoice((int)MusicPart.Overtime);
                started = false;
            }
            var music = Tour(theme);
            tour = music ? theme : CourseTheme.Sky;
            voices[run].clip = music ? music : Clip(MusicPart.Run);
        }

        internal void Tick(MusicPart part, bool boosted, float gain, float dt, double clock)
        {
            if (!started || current != part)
            {
                current = part;
                started = true;
                int id = (int)part;
                if (!scheduled[id])
                {
                    readyAt = clock + .1;
                    StartVoice(id);
                    // 레이스 리듬도 같은 샘플 위치에서 시작한다. 강화 시에는 음량만 올린다.
                    if (part == MusicPart.Run)
                    {
                        StartVoice((int)MusicPart.Overtime);
                        accent = 0;
                    }
                }
            }
            mix = Mathf.MoveTowards(mix, gain, dt * (mix > gain ? 7f : 2.5f));
            accent = Mathf.MoveTowards(accent, boosted && part == MusicPart.Run ? 1 : 0, dt * 1.8f);
            if (clock >= readyAt)
            {
                // 조기 설치와 연속 재시작에도 현재 들리는 지점부터 전환한다.
                float step = dt / (part == MusicPart.Podium ? .38f : .72f);
                for (int i = 0; i < (int)MusicPart.Overtime; ++i)
                {
                    power[i] = Mathf.MoveTowards(power[i], i == (int)part ? 1 : 0, step);
                    if (power[i] == 0 && i != (int)part && scheduled[i])
                    {
                        StopVoice(i);
                        if (i == (int)MusicPart.Run) StopVoice((int)MusicPart.Overtime);
                    }
                }
            }
            // 세 곡에 걸친 빠른 상태 변화에서도 합산 세기를 제한한다.
            float total = 0;
            for (int i = 0; i < (int)MusicPart.Overtime; i++) total += power[i];
            float level = mix / Mathf.Sqrt(Mathf.Max(1, total));
            for (int i = 0; i < (int)MusicPart.Overtime; i++)
                if (scheduled[i]) voices[i].volume = level * Mathf.Sqrt(power[i]) *
                    (i == (int)MusicPart.Run ? 1 - accent * .1f : 1);
            int extra = (int)MusicPart.Overtime;
            if (scheduled[extra]) voices[extra].volume = level * Mathf.Sqrt(power[(int)MusicPart.Run]) * accent *
                (tour == CourseTheme.Sky ? 1 : .73f);
        }

        private void StartVoice(int id)
        {
            var voice = voices[id];
            if (!voice) return;
            voice.volume = 0;
            voice.PlayScheduled(readyAt);
            scheduled[id] = true;
        }

        private void StopVoice(int id)
        {
            // Stop은 직전 프레임의 음량을 보존한다. 예약을 해제할 때 출력도 명시적으로 닫는다.
            if (voices[id])
            {
                voices[id].volume = 0;
                voices[id].Stop();
            }
            power[id] = 0;
            scheduled[id] = false;
        }

        private void OnDisable()
        {
            for (int i = 0; i < Count; i++) StopVoice(i);
            mix = accent = 0;
            started = false;
        }

        private void OnDestroy()
        {
            foreach (var voice in voices)
                if (voice) Destroy(voice);
        }
    }
}
