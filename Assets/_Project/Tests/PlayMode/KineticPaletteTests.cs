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
                    if (tile.IsShaped)
                    {
                        Assert.That(WorkshopText.TileHints[(int)kind], Does.Contain($"{tile.Breadth} × {tile.Length}"));
                        Assert.That(WorkshopText.Position(tile), Does.Contain(label));
                        Assert.That(WorkshopText.ShapeDetail(kind), Is.Not.Empty);
                        Assert.That(WorkshopText.ShapeRule(kind), Is.Not.Empty);
                        if (kind == TileKind.Spiral)
                        {
                            Assert.That(WorkshopText.ShapeDetail(kind), Does.Contain("6 m"));
                            Assert.That(WorkshopText.ShapeRule(kind), Does.Contain(english ? "No devices" : "설치 불가"));
                        }
                    }
                    if (!tile.IsKinetic) continue;
                    Assert.That(WorkshopText.Position(tile), Does.Contain(label).And.Contain("R"));
                    Assert.That(WorkshopText.TileHints[(int)kind], Does.Contain($"{tile.Breadth} × {tile.Length}"));
                }
                Assert.That(WorkshopText.MotionAction(TileKind.Tower), Does.Contain(english ? "timing" : "시점"));
                foreach (string prefix in new[] { "WPTT4-", "WPTT5-", "WPTT6-", "WPTT7-", "WPTT8-" })
                    Assert.That(WorkshopText.InvalidCode, Does.Contain(prefix));
            }
            finally { UiLanguage.English = before; }
        }

        private Scene loaded;
        private LocalMultiplayer session;

        private IEnumerator OpenStudio()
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
        }

        [TestCase(TileKind.Curve)]
        [TestCase(TileKind.Spiral)]
        public void PreviewEndpointsFollowTheRotatedSpans(TileKind kind)
        {
            for (int turn = 0; turn < 4; ++turn)
            {
                var tile = CourseTile.At(kind, 11, 22, 9, turn);
                var rotation = Quaternion.Euler(0, turn * 90, 0);
                float side = kind == TileKind.Spiral ? -5 : 0;
                var center = new Vector3(11, 9, 22);
                var start = center + rotation * new Vector3(side, 0, -8);
                var end = center + rotation * new Vector3(side, tile.Rise, 8);
                Assert.Less(Vector3.Distance(BuildHud.ShapePoint(tile, 0, 0), start), .001f);
                Assert.Less(Vector3.Distance(BuildHud.ShapePoint(tile, CurvedPath.Count(kind), 0), end), .001f);
            }
        }

        [UnityTest]
        public IEnumerator TerrainPagesKeepAllShortcutsAndAllowFixedShapePlacement()
        {
            yield return OpenStudio();
            var lab = session.GetComponent<BuildController>().Lab;
            lab.SetTab(WorkshopControls.Palette.Ground);
            Assert.AreEqual(2, lab.PageCount);
            Assert.AreEqual(9, lab.ToolCount);
            Assert.AreEqual(0, lab.FirstTool);
            for (int i = 0; i < WorkshopControls.PageSize; ++i)
                Assert.AreEqual((TileKind)i, lab.TileAt(i));
            lab.SwitchDevices();
            var kinds = new[] { TileKind.RoundIsland, TileKind.Curve, TileKind.Spiral };
            for (int i = 0; i < kinds.Length; ++i)
            {
                Assert.AreEqual(6, lab.FirstTool);
                lab.Choose(lab.FirstTool + i);
                Assert.AreEqual(kinds[i], lab.TileAt(lab.Tool));
                Assert.IsFalse(lab.GetSizeTarget(out _));
                lab.RotateBrush();
                int x = (i - 1) * 36;
                var pointer = new Ray(new Vector3(x, 40, 56), Vector3.down);
                lab.PickTile(pointer, false);
                var expected = CourseTile.At(kinds[i], x, 56, 0, 1);
                Assert.That(lab.Hint, Does.Contain(WorkshopText.TileLabel(expected)));
                Assert.AreEqual(i + 2, session.Room.Layout.Tiles.Count);
                lab.PickTile(pointer, true);
                Assert.AreEqual(expected, session.Room.Layout.Tiles[i + 2]);
                yield return null;
                lab.Undo();
                Assert.AreEqual(i + 2, session.Room.Layout.Tiles.Count);
                lab.Redo();
                Assert.AreEqual(expected, session.Room.Layout.Tiles[i + 2]);
            }
            lab.SetTab(WorkshopControls.Palette.Traps);
            Assert.AreEqual(0, lab.FirstTool);
            lab.SetTab(WorkshopControls.Palette.Ground);
            Assert.AreEqual(6, lab.FirstTool);
            lab.SwitchDevices();
            Assert.AreEqual(0, lab.FirstTool);
            lab.Choose(1);
            Assert.IsTrue(lab.GetSizeTarget(out _));
        }

        [UnityTest]
        public IEnumerator PreviewRotatePlaceAndUndoEachMotionTool()
        {
            yield return OpenStudio();
            var lab = session.GetComponent<BuildController>().Lab;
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
