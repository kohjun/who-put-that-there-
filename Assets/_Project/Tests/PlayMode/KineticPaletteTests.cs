#if UNITY_EDITOR
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace WhoPutThatThere.Tests
{
    public sealed class KineticPaletteTests
    {
        [TestCase(false)]
        [TestCase(true)]
        public void CourseAndToolNamesMatchTheChosenLanguage(bool english)
        {
            bool before = UiLanguage.English;
            try
            {
                UiLanguage.English = english;
                for (int i = 0; i < KineticCourses.Count; ++i)
                {
                    string course = english ? KineticCourses.EnglishName(i) : KineticCourses.Name(i);
                    Assert.That(WorkshopText.Kinetic(i), Does.Contain(course));
                }
                var kinds = (TileKind[])System.Enum.GetValues(typeof(TileKind));
                Assert.That(WorkshopText.TileHints.Length, Is.EqualTo(kinds.Length));
                foreach (var kind in kinds)
                {
                    var tile = CourseTile.At(kind, 0, 12);
                    string label = WorkshopText.TileLabel(tile);
                    Assert.That(label, Is.Not.Empty);
                    if (!tile.IsKinetic) continue;
                    Assert.That(WorkshopText.Position(tile), Does.Contain(label).And.Contain("R"));
                    Assert.That(WorkshopText.TileHints[(int)kind], Does.Contain($"{tile.Breadth} × {tile.Length}"));
                }
                Assert.That(WorkshopText.MotionAction(TileKind.Tower), Does.Contain(english ? "timing" : "시점"));
                foreach (string prefix in new[] { "WPTT4-", "WPTT5-", "WPTT6-", "WPTT7-" })
                    Assert.That(WorkshopText.InvalidCode, Does.Contain(prefix));
            }
            finally { UiLanguage.English = before; }
        }

        private Scene loaded;
        private LocalMultiplayer session;

        [UnityTest]
        public IEnumerator PreviewRotatePlaceAndUndoEachMotionTool()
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
            Assert.That(trial && trial.didStart, Is.True);
            trial.OpenMultiplayer();
            session = trial.GetComponent<LocalMultiplayer>();
            session.OpenLab(true);
            yield return null;
            var lab = session.GetComponent<BuildController>().Lab;
            Assert.That(lab.Replace(CourseLayout.Empty(), false), Is.True);
            yield return null;
            lab.SetTab(WorkshopControls.Palette.Kinetic);
            Assert.That(lab.FirstTool, Is.Zero);
            Assert.That(lab.ToolCount, Is.EqualTo(3));
            var order = new[] { TileKind.Rotor, TileKind.Train, TileKind.Tower };
            for (int i = 0; i < order.Length; i++)
            {
                int x = (i - 1) * 58;
                var pointer = new Ray(new Vector3(x, 45, 50), Vector3.down);
                lab.Choose(i);
                Assert.That(lab.TileAt(i), Is.EqualTo(order[i]));
                Assert.That(lab.GetSizeTarget(out _), Is.False);
                lab.RotateBrush();
                lab.PickTile(pointer, false);
                Assert.That(lab.Hint, Does.Contain(WorkshopText.MotionAction(order[i])));
                Assert.That(session.Room.Layout.Tiles.Count, Is.EqualTo(i + 2));
                lab.PickTile(pointer, true);
                var placed = session.Room.Layout.Tiles[i + 2];
                Assert.That(placed.Kind, Is.EqualTo(order[i]));
                Assert.That(placed.Rotation, Is.EqualTo(1));
                if (placed.Kind == TileKind.Train) Assert.That(placed.Width, Is.EqualTo(46f));
                yield return null;
                lab.Undo();
                Assert.That(session.Room.Layout.Tiles.Count, Is.EqualTo(i + 2));
                lab.Redo();
                Assert.That(session.Room.Layout.Tiles[i + 2], Is.EqualTo(placed));
                yield return null;
            }
            lab.SetTab(WorkshopControls.Palette.Devices);
            Assert.That(lab.ToolCount, Is.EqualTo(DeviceSpec.Count));
            lab.SwitchDevices();
            int deviceStart = lab.FirstTool;
            var deck = CourseLayout.Empty();
            deck.Tiles.Add(CourseTile.At(TileKind.Plaza, 0, 50));
            Assert.That(lab.Replace(deck, false), Is.True);
            yield return null;
            lab.SetTab(WorkshopControls.Palette.Traps);
            Assert.That(lab.ToolCount, Is.EqualTo(12));
            for (int i = 0; i < lab.ToolCount; ++i)
            {
                if (i == WorkshopControls.PageSize) lab.SwitchDevices();
                Assert.That(lab.FirstTool, Is.EqualTo(i / 6 * 6));
                lab.Choose(i);
                lab.RotateBrush();
                lab.PickTile(new Ray(new Vector3(0, 45, 50), Vector3.down), true);
                Assert.That(session.Room.Layout.Tiles.Count, Is.EqualTo(4), lab.Hint);
                var placed = session.Room.Layout.Tiles[3];
                Assert.That(placed.Kind, Is.EqualTo((TileKind)((int)TileKind.Taffy + i)));
                Assert.That(placed.Rotation, Is.EqualTo(1));
                yield return null;
                lab.Undo();
                Assert.That(session.Room.Layout.Tiles.Count, Is.EqualTo(3));
            }
            lab.SetTab(WorkshopControls.Palette.Devices);
            Assert.That(lab.FirstTool, Is.EqualTo(deviceStart));
        }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            if (session && session.enabled) session.BackToSolo();
            if (loaded.IsValid() && loaded.isLoaded) yield return SceneManager.UnloadSceneAsync(loaded);
            loaded = default;
            session = null;
        }
    }
}
#endif
