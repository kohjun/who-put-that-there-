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
                        Assert.That(WorkshopText.ShapeDetail(tile), Is.Not.Empty);
                        Assert.That(WorkshopText.ShapeRule(tile), Is.Not.Empty);
                        Assert.That(WorkshopText.BendLabel(tile), Does.Contain(tile.Bend.ToString()));
                        if (kind == TileKind.Spiral)
                        {
                            Assert.That(WorkshopText.ShapeDetail(tile), Does.Contain("6 m"));
                            Assert.That(WorkshopText.ShapeRule(tile), Does.Contain(english ? "No devices" : "설치 불가"));
                        }
                    }
                    string status = WorkshopText.Position(tile);
                    Assert.That(status, Does.Contain(label).And.Contain("X ").And.Contain("Z "));
                    Assert.That(status, Does.Not.Match(@"\bR\b|R로|클릭|Click|PgUp|K/L|U/I"));
                    if (!tile.IsKinetic) continue;
                    Assert.That(status, Does.Contain(WorkshopText.MotionAction(kind)));
                    Assert.That(WorkshopText.TileHints[(int)kind], Does.Contain($"{tile.Breadth} × {tile.Length}"));
                }
                Assert.That(WorkshopText.MotionAction(TileKind.Tower), Does.Contain(english ? "timing" : "시점"));
                foreach (string prefix in new[] { "WPTT4-", "WPTT5-", "WPTT6-", "WPTT7-", "WPTT8-", "WPTT9-" })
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
        public IEnumerator TerrainPagesKeepAllShortcutsAndAllowDefaultShapePlacement()
        {
            yield return OpenStudio();
            var controller = session.GetComponent<BuildController>();
            var lab = controller.Lab;
            lab.SetTab(WorkshopControls.Palette.Ground);
            // 평소에는 하단 끝까지 배치 영역이다. 선택 중에는 상태 줄만 입력을 가린다.
            var hud = new BuildHud(controller, null);
            float scale = Mathf.Min(Screen.width / 1280f, Screen.height / 720f);
            var bottom = new Vector3(Screen.width * .5f, 40 * scale, 0);
            Assert.IsFalse(hud.OverControls(bottom));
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
                Assert.IsTrue(hud.OverControls(bottom));
                Assert.IsFalse(hud.OverControls(bottom + Vector3.up * (50 * scale)));
                Assert.AreEqual(kinds[i], lab.TileAt(lab.Tool));
                Assert.IsTrue(lab.GetShape(out _));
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
        public IEnumerator ShapedBrushAndSelectedTileKeepSettingsAcrossEditsAndHistory()
        {
            yield return OpenStudio();
            var lab = session.GetComponent<BuildController>().Lab;
            lab.SetTab(WorkshopControls.Palette.Ground);
            for (int i = 0; i < 3; ++i)
            {
                lab.Choose(WorkshopControls.PageSize + i);
                Assert.IsTrue(lab.GetShape(out var original));
                lab.Resize(2, 4);
                int bendStep = i == 2 ? 1 : -1;
                lab.Bend(bendStep);
                if (i > 0) lab.Lift(1);
                lab.AdjustHeight(1);
                lab.RotateBrush();
                Assert.IsTrue(lab.GetShape(out var brush));
                Assert.AreEqual(original.Breadth + 2, brush.Breadth);
                Assert.AreEqual(original.Length + 4, brush.Length);
                Assert.AreEqual(original.Bend + bendStep, brush.Bend);
                Assert.AreEqual(original.Rise + (i == 0 ? 0 : 1), brush.Rise);
                Assert.AreEqual(original.Height + 1, brush.Height);
                Assert.AreEqual(1, brush.Rotation);
                int x = (i - 1) * 42;
                lab.PickTile(new Ray(new Vector3(x, 65, 52), Vector3.down), true);
                brush.X = x;
                brush.Z = 52;
                int index = i + 2;
                Assert.AreEqual(brush, session.Room.Layout.Tiles[index]);
                yield return null;

                lab.SelectTool();
                Assert.IsTrue(lab.Group.ToggleTile(session.Room.Layout, index));
                if (i > 0) lab.Lift(-1);
                lab.Bend(-bendStep);
                lab.Resize(2, 0);
                lab.RotateSelection();
                lab.ShiftHeight(1);
                Assert.IsTrue(lab.GetShape(out var placed));
                Assert.AreEqual(brush.Breadth + 2, placed.Breadth);
                Assert.AreEqual(brush.Length, placed.Length);
                Assert.AreEqual(original.Bend, placed.Bend);
                Assert.AreEqual(original.Rise, placed.Rise);
                Assert.AreEqual(2, placed.Rotation);
                Assert.AreEqual(brush.Height + 1, placed.Height);
                Assert.IsTrue(lab.Group.TryTransform(session.Room.Layout, true, 0, 64, 1, 0,
                    out var copied, out var reason), reason);
                var duplicate = copied.Tiles[index + 1];
                Assert.AreEqual(placed.Breadth, duplicate.Breadth);
                Assert.AreEqual(placed.Length, duplicate.Length);
                Assert.AreEqual(placed.Bend, duplicate.Bend);
                Assert.AreEqual(placed.Rise, duplicate.Rise);
                Assert.AreEqual(3, duplicate.Rotation);

                lab.ResetShape();
                var reset = CourseTile.At(placed.Kind, placed.X, placed.Z, placed.Height, placed.Rotation, placed.Tint);
                Assert.AreEqual(reset, session.Room.Layout.Tiles[index]);
                lab.Undo();
                Assert.AreEqual(placed, session.Room.Layout.Tiles[index]);
                lab.Redo();
                Assert.AreEqual(reset, session.Room.Layout.Tiles[index]);
            }
        }

        [UnityTest]
        public IEnumerator ShrinkingAnIslandCannotDropItsDeviceOrAddAnUndoStep()
        {
            yield return OpenStudio();
            var lab = session.GetComponent<BuildController>().Lab;
            var course = CourseLayout.Empty();
            var island = CourseTile.At(TileKind.RoundIsland, 35, 65).Shaped(18, 18, 0, 0);
            course.Tiles.Add(island);
            course.Devices.Add(new PlacedDevice
            {
                Kind = DeviceKind.JumpPad, Position = new System.Numerics.Vector3(40, 0, 65)
            });
            Assert.IsTrue(lab.Replace(course, false));
            lab.SelectTool();
            Assert.IsTrue(lab.Group.ToggleTile(session.Room.Layout, 2));
            lab.Resize(-14, 0);
            Assert.AreEqual(island, session.Room.Layout.Tiles[2]);
            Assert.AreEqual(1, session.Room.Layout.Devices.Count);
            lab.Undo();
            Assert.AreEqual(2, session.Room.Layout.Tiles.Count);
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
