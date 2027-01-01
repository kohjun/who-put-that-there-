#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace WhoPutThatThere.Tests
{
    public sealed class ControlHelpTests
    {
        [TestCase(false)]
        [TestCase(true)]
        public void HelpHasBothLanguagesAndFitsTheFixedHeight(bool english)
        {
            bool previous = UiLanguage.English;
            try
            {
                UiLanguage.English = english;
                var topics = ControlHelp.Guides;
                Assert.AreEqual(System.Enum.GetValues(typeof(ControlHelp.Topic)).Length, topics.Length);
                foreach (var guide in topics)
                {
                    Assert.IsNotEmpty(guide.Title);
                    Assert.That(guide.Rows.Length, Is.InRange(1, 11));
                    foreach (var row in guide.Rows)
                    {
                        Assert.IsNotEmpty(row.Action);
                        Assert.IsNotEmpty(row.Key);
                        if (!guide.Gamepad) Assert.IsEmpty(row.Pad);
                    }
                }
                var race = topics[(int)ControlHelp.Topic.Race];
                Assert.AreEqual(english ? "Race" : "레이스", race.Title);
                Assert.IsTrue(System.Array.Exists(race.Rows, row => row.Key == "Space" && row.Pad == "A"));
                Assert.IsTrue(System.Array.Exists(topics[(int)ControlHelp.Topic.Party].Rows,
                    row => row.Key == "Tab" && row.Pad == "View"));
            }
            finally { UiLanguage.English = previous; }
        }

        private Scene loaded;
        private LocalMultiplayer session;
        private PauseMenu menu;

        [UnityTest]
        public IEnumerator HelpPreservesTheEditorToolAndBlocksSwitchingUntilClosed()
        {
            const string path = "Assets/_Project/Scenes/SkyFactory.unity";
            var scene = SceneManager.GetSceneByPath(path);
            if (!scene.IsValid() || !scene.isLoaded)
            {
                yield return SceneManager.LoadSceneAsync(path, LoadSceneMode.Additive);
                loaded = scene = SceneManager.GetSceneByPath(path);
            }
            yield return null;
            SoloTrial trial = null;
            foreach (var root in scene.GetRootGameObjects())
                if (root.TryGetComponent(out trial)) break;
            Assert.IsTrue(trial && trial.didStart);
            menu = trial.GetComponent<PauseMenu>();
            float scale = Time.timeScale;
            menu.OpenHelp();
            Assert.IsTrue(menu.IsOpen);
            Assert.AreEqual(0f, Time.timeScale);
            menu.Close();
            Assert.AreEqual(scale, Time.timeScale);

            trial.OpenMultiplayer();
            session = trial.GetComponent<LocalMultiplayer>();
            menu.OpenHelp();
            Assert.IsFalse(menu.IsOpen, "방 메뉴는 뒤로 가기를 직접 처리한다.");
            session.OpenLab(true);
            yield return null;
            var lab = session.GetComponent<BuildController>().Lab;
            lab.Choose(0);
            menu.OpenHelp();
            yield return null;
            Assert.IsTrue(menu.IsOpen && session.MenuOpen && menu.BlocksBuildInput);
            Assert.IsFalse(session.ToggleLabPlay());
            Assert.AreEqual(scale, Time.timeScale);
            menu.Close();
            Assert.IsTrue(menu.BlocksBuildInput);
            yield return null;
            Assert.IsFalse(menu.BlocksBuildInput);
            Assert.AreEqual(0, lab.Tool);
            Assert.IsTrue(session.ToggleLabPlay());
            yield return null;
            menu.OpenHelp();
            yield return null;
            Assert.AreEqual(RoomState.Racing, session.Room.State);
            Assert.IsTrue(menu.IsOpen && session.MenuOpen);
            Assert.IsFalse(session.ToggleLabPlay());
            menu.Close();
            Assert.IsTrue(session.ToggleLabPlay());
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (menu) menu.Close();
            if (session && session.enabled) session.BackToSolo();
            if (loaded.IsValid() && loaded.isLoaded) yield return SceneManager.UnloadSceneAsync(loaded);
            loaded = default;
            session = null;
            menu = null;
        }
    }
}
#endif
