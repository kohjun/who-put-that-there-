using UnityEngine;

namespace WhoPutThatThere
{
    // 숫자가 낮을수록 중요하다. 재생 중인 소리보다 우선순위가 낮으면 새 소리가 양보한다.
    internal enum SoundPriority { Alert = 20, Personal = 40, Warning = 56, Nearby = 96, Step = 144 }

    internal sealed class SfxVoices : System.IDisposable
    {
        internal const int Limit = 12;
        private readonly GameObject root;
        private readonly AudioSource[] channels = new AudioSource[Limit];
        private readonly float[] ends = new float[Limit], gains = new float[Limit], starts = new float[Limit];
        private readonly System.Random random = new System.Random(1543);

        public SfxVoices()
        {
            // 로컬 주자의 부모를 따라다니지 않도록 월드에 독립된 재생 지점을 둔다.
            root = new GameObject("FactorySFX");
            for (int i = 0; i < Limit; i++)
            {
                var node = new GameObject("Voice" + i);
                node.transform.SetParent(root.transform, false);
                var channel = channels[i] = node.AddComponent<AudioSource>();
                channel.playOnAwake = false;
                channel.dopplerLevel = 0;
                channel.rolloffMode = AudioRolloffMode.Linear;
                channel.minDistance = 7;
                channel.maxDistance = 26;
                channel.spread = 24;
            }
        }

        // 물리나 네트워크 틱과 무관한 실시간 수명으로 관리해 같은 렌더 프레임의 폭주도 제한한다.
        private int Find(AudioClip clip, SoundPriority priority, float now)
        {
            int free = -1, victim = -1;
            int lowest = (int)priority;
            for (int i = 0; i < Limit; i++)
            {
                var source = channels[i];
                if (ends[i] <= now)
                {
                    free = i;
                    continue;
                }
                // 같은 프레임에 원격음부터 들어왔다면 그 자리를 로컬음으로 교체한다.
                if (source.clip == clip && now - starts[i] < .07f)
                    return source.priority <= (int)priority ? -1 : i;
                if (source.priority <= lowest) continue;
                lowest = source.priority;
                victim = i;
            }
            return free >= 0 ? free : victim;
        }

        public void Play(AudioClip clip, SoundPriority priority, float gain, Vector3? at = null, float variation = 0)
        {
            if (!clip || !Application.isFocused || AudioListener.volume <= 0 || GamePreferences.EffectsGain <= 0) return;
            var source = Reserve(clip, priority, gain, at, variation, Time.unscaledTime);
            if (!source) return;
            Mix();
            source.Play();
            if (priority == SoundPriority.Alert) GameMusic.Duck();
        }

        internal AudioSource Reserve(AudioClip clip, SoundPriority priority, float gain, Vector3? at, float variation, float now)
        {
            int i = Find(clip, priority, now);
            if (i < 0) return null;
            var source = channels[i];
            source.Stop();
            source.clip = clip;
            source.priority = (int)priority;
            source.spatialBlend = at.HasValue ? .9f : 0;
            if (at.HasValue) source.transform.position = at.Value;
            source.pitch = variation > 0 ? 1f + variation * (float)(2 * random.NextDouble() - 1) : 1f;
            gains[i] = gain;
            starts[i] = now;
            ends[i] = now + clip.length / source.pitch;
            return source;
        }

        public void Mix()
        {
            // 먼 주자 여럿이 동시에 착지해도 개인 입력과 위험 예고의 여유를 남긴다.
            float now = Time.unscaledTime, foreground = 0, others = 0;
            for (int i = 0; i < Limit; i++)
            {
                if (ends[i] <= now) continue;
                if (channels[i].priority <= (int)SoundPriority.Warning) foreground += gains[i];
                else others += gains[i];
            }
            float level = Application.isFocused ? GamePreferences.EffectsGain : 0;
            float front = level / Mathf.Max(1, foreground / 1.12f);
            float back = level / Mathf.Max(1, others / .46f);
            for (int i = 0; i < Limit; i++)
            {
                if (ends[i] <= now) continue;
                var source = channels[i];
                float volume = gains[i] * (source.priority <= (int)SoundPriority.Warning ? front : back);
                if (!Mathf.Approximately(volume, source.volume)) source.volume = volume;
            }
        }

        public void Stop()
        {
            for (int i = 0; i < Limit; i++)
            {
                ends[i] = 0;
                if (channels[i]) channels[i].Stop();
            }
        }

        public void Dispose()
        {
            Stop();
            if (root) Object.Destroy(root);
        }
    }
}
