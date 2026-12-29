using NUnit.Framework;
using UnityEngine;

namespace WhoPutThatThere.Tests
{
    public sealed class FrontEndTests
    {
        [Test]
        public void LanguageSwitchRefreshesDeviceNamesWithoutEditingKeys()
        {
            bool language = UiLanguage.English;
            try
            {
                UiLanguage.English = false;
                string[] local = BuildText.Names;
                Assert.That(MatchText.Local, Is.EqualTo("로컬"));
                UiLanguage.English = true;
                Assert.That(MatchText.Local, Is.EqualTo("Local"));
                Assert.That(BuildText.Names.Length, Is.EqualTo(local.Length));
                for (int i = 0; i < local.Length; ++i)
                {
                    Assert.That(BuildText.Names[i], Is.Not.Empty);
                    Assert.That(BuildText.Names[i], Is.Not.EqualTo(local[i]));
                }
            }
            finally { UiLanguage.English = language; }
        }

        [Test]
        public void StickRejectsDriftAndClampsDiagonal()
        {
            Assert.That(ControllerInput.Stick(Vector2.one * .1f), Is.EqualTo(Vector2.zero));
            Assert.That(ControllerInput.Stick(Vector2.one).magnitude, Is.EqualTo(1).Within(.001f));
            Assert.That(ControllerInput.Stick(Vector2.left * .6f).x, Is.InRange(-.55f, -.5f));
            Assert.That(ControllerInput.Move.sqrMagnitude, Is.LessThan(1.001f));
            Assert.That(ControllerInput.Look.sqrMagnitude, Is.LessThan(1.001f));
        }

        [Test]
        public void PodiumKeepsWinnerInCenterAndLobbyOrderIsUnchanged()
        {
            for (int i = 0; i < 4; ++i) Assert.That(Showroom.StageSlot(false, i, 4), Is.EqualTo(i));
            Assert.That(Showroom.StageSlot(true, 0, 2), Is.Zero);
            for (int i = 0; i < 3; ++i)
                Assert.That(Showroom.StageSlot(true, i, 3), Is.EqualTo(new[] { 1, 0, 2 }[i]));
        }

        [Test]
        public void TourMusicFollowsMapAndReturnsToFactoryWithoutLeakingSources()
        {
            var root = new GameObject("TourFixture");
            try
            {
                var music = root.AddComponent<GameMusic>();
                music.Configure(root.AddComponent<SoloTrial>());
                var tracks = root.GetComponents<AudioSource>();
                foreach (CourseTheme theme in System.Enum.GetValues(typeof(CourseTheme)))
                {
                    var clip = GameMusic.Tour(theme);
                    Assert.That(clip, Is.Not.Null, theme.ToString());
                    Assert.That(clip.channels, Is.EqualTo(2));
                    Assert.That(clip.length, Is.EqualTo(theme == CourseTheme.Sky ? 320f/3 : 160f/3).Within(.04f));
                    music.SelectTour(theme);
                    music.Tick(MusicPart.Run, true, .5f, .05f, AudioSettings.dspTime);
                    Assert.That(tracks[(int)MusicPart.Run].clip, Is.EqualTo(clip));
                }
                music.SelectTour(CourseTheme.Sky);
                Assert.That(tracks[(int)MusicPart.Run].clip, Is.EqualTo(GameMusic.Clip(MusicPart.Run)));
                Assert.That(root.GetComponents<AudioSource>().Length, Is.EqualTo(GameMusic.Count));
            }
            finally { Object.DestroyImmediate(root); }
        }
    }
}
