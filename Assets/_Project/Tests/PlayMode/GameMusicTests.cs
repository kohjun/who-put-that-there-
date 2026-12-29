using NUnit.Framework;
using UnityEngine;

namespace WhoPutThatThere.Tests
{
    public sealed class GameMusicTests
    {
        [Test]
        public void ScoreUsesStereoAndRhythmMatchesTheFullLoop()
        {
            foreach (MusicPart part in System.Enum.GetValues(typeof(MusicPart)))
            {
                var track = GameMusic.Clip(part);
                Assert.That(track, Is.Not.Null, part.ToString());
                Assert.That(track.channels, Is.EqualTo(2));
                Assert.That(track.frequency, Is.EqualTo(48000));
                Assert.That(track.loadType, Is.EqualTo(AudioClipLoadType.CompressedInMemory));
                float seconds = part switch
                {
                    MusicPart.Loft => 76.8f,
                    MusicPart.Assembly => 48f,
                    MusicPart.Podium => 32f,
                    _ => 320f / 3f
                };
                Assert.That(track.length, Is.EqualTo(seconds).Within(.04f));
            }
            Assert.That(GameMusic.Clip(MusicPart.Run).samples, Is.EqualTo(GameMusic.Clip(MusicPart.Overtime).samples));
        }

        [Test]
        public void MenuEditorAndRoundsUseTheIntendedMusic()
        {
            const TrialClock.Stage waiting = TrialClock.Stage.Ready;
            Assert.That(GameMusic.Choose(waiting, null, false), Is.EqualTo(MusicPart.Loft));
            Assert.That(GameMusic.Choose(TrialClock.Stage.Running, null, false), Is.EqualTo(MusicPart.Run));
            Assert.That(GameMusic.Choose(TrialClock.Stage.Finished, null, false), Is.EqualTo(MusicPart.Podium));
            Assert.That(GameMusic.Choose(waiting, RoomState.Lobby, false), Is.EqualTo(MusicPart.Loft));
            Assert.That(GameMusic.Choose(waiting, RoomState.Building, true), Is.EqualTo(MusicPart.Loft));
            Assert.That(GameMusic.Choose(waiting, RoomState.Building, false), Is.EqualTo(MusicPart.Assembly));
            Assert.That(GameMusic.Choose(waiting, RoomState.Countdown, false), Is.EqualTo(MusicPart.Assembly));
            Assert.That(GameMusic.Choose(waiting, RoomState.Racing, true), Is.EqualTo(MusicPart.Run));
            Assert.That(GameMusic.Choose(waiting, RoomState.RoundResult, false), Is.EqualTo(MusicPart.Podium));
            Assert.That(GameMusic.Choose(waiting, RoomState.FinalResult, false), Is.EqualTo(MusicPart.Podium));
        }

        [Test]
        public void FastTransitionsNeverCreateExtraVoicesAndMuteClearsAllGains()
        {
            var root = new GameObject("MusicFixture");
            try
            {
                var solo = root.AddComponent<SoloTrial>();
                var music = root.AddComponent<GameMusic>();
                music.Configure(solo);
                music.Configure(solo);
                var sources = root.GetComponents<AudioSource>();
                Assert.That(sources.Length, Is.EqualTo(GameMusic.Count));
                foreach (var voice in sources)
                {
                    Assert.That(voice.loop, Is.True);
                    Assert.That(voice.spatialBlend, Is.Zero);
                    Assert.That(voice.playOnAwake, Is.False);
                }
                double clock = AudioSettings.dspTime;
                void Advance(MusicPart part, int frames, bool boost = false, float volume = 1)
                {
                    for (int i = 0; i < frames; ++i)
                    {
                        clock += .02;
                        music.Tick(part, boost, volume, .02f, clock);
                    }
                }
                Advance(MusicPart.Loft, 50);
                Advance(MusicPart.Assembly, 2);
                Advance(MusicPart.Run, 50);
                var run = System.Array.Find(sources, s => s.clip == GameMusic.Clip(MusicPart.Run));
                var drums = System.Array.Find(sources, s => s.clip == GameMusic.Clip(MusicPart.Overtime));
                Assert.That(run.volume, Is.EqualTo(1).Within(.001f));
                Assert.That(drums.volume, Is.Zero);
                Advance(MusicPart.Run, 40, true);
                Assert.That(drums.volume, Is.GreaterThan(.9f));
                Advance(MusicPart.Podium, 3);
                Advance(MusicPart.Run, 40);
                Assert.That(drums.volume, Is.Zero);
                Advance(MusicPart.Podium, 60);
                Assert.That(run.volume, Is.Zero);
                Advance(MusicPart.Podium, 25, false, 0);
                foreach (var voice in sources) Assert.That(voice.volume, Is.Zero);
                Assert.That(root.GetComponents<AudioSource>().Length, Is.EqualTo(GameMusic.Count));
            }
            finally
            {
                root.SetActive(false);
                Object.Destroy(root);
            }
        }

        [Test]
        public void ExistingMuteAndIndependentGainsSurviveMigration()
        {
            string[] keys = { "WhoPutThatThere.Volume", "WhoPutThatThere.Music", "WhoPutThatThere.Effects" };
            var saved = System.Array.ConvertAll(keys, k => PlayerPrefs.HasKey(k) ? PlayerPrefs.GetFloat(k) : (float?)null);
            var previous = new GamePreferences { Volume = AudioListener.volume,
                Music = GamePreferences.MusicGain, Effects = GamePreferences.EffectsGain };
            try
            {
                var mix = new GamePreferences();
                PlayerPrefs.SetFloat(keys[0], 0);
                PlayerPrefs.DeleteKey(keys[1]);
                PlayerPrefs.DeleteKey(keys[2]);
                mix.ReadMix();
                Assert.That(mix.Volume, Is.Zero);
                Assert.That(mix.Music, Is.EqualTo(.65f));
                Assert.That(mix.Effects, Is.EqualTo(1));
                PlayerPrefs.SetFloat(keys[1], 2);
                PlayerPrefs.SetFloat(keys[2], .35f);
                mix.ReadMix();
                mix.ApplyMix();
                Assert.That(GamePreferences.MusicGain, Is.EqualTo(1));
                Assert.That(GamePreferences.EffectsGain, Is.EqualTo(.35f));
                Assert.That(AudioListener.volume, Is.Zero);
            }
            finally
            {
                previous.ApplyMix();
                for (int i = 0; i < keys.Length; ++i)
                {
                    if (saved[i].HasValue) PlayerPrefs.SetFloat(keys[i], saved[i].Value);
                    else PlayerPrefs.DeleteKey(keys[i]);
                }
            }
        }
    }
}
