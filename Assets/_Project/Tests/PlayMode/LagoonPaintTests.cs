#if UNITY_EDITOR
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace WhoPutThatThere.Tests
{
    public sealed class LagoonPaintTests
    {
        [Test]
        public void BayTintsRespectThePaintToolAndShareOneImprint()
        {
            var vinyl = Resources.Load<Shader>("Factory/BuoyVinyl");
            Assert.IsNotNull(vinyl);
            Assert.IsFalse(ShaderUtil.ShaderHasError(vinyl));
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            bool supported = SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null && vinyl.isSupported;
            var root = new GameObject("BuoyTest");
            var course = root.AddComponent<RaceCourse>();
            var original = new GameObject("Original");
            original.transform.SetParent(root.transform, false);
            course.Configure(original.transform, original.AddComponent<BoxCollider>());
            using var terrain = new CourseTerrain(course);
            try
            {
                var layout = CourseLayout.Empty();
                layout.Theme = CourseTheme.Bubble;
                for (int i = 0; i < 8; i++) layout.Tiles.Add(CourseTile.At(TileKind.Deck, 0, 20 + 12 * i, tint: i));
                terrain.Apply(layout);
                var tiles = root.transform.Find("CourseWorkshop").Cast<Transform>().Where(t => t.name == "Tile").ToArray();
                var paints = layout.Tiles.Skip(2).Select(tile =>
                    tiles.Single(t => t.localPosition.z == tile.Z && t.localPosition.x == tile.X)
                    .GetComponent<MeshRenderer>().sharedMaterials).ToArray();
                Assert.AreEqual(8, paints.Length);
                Assert.AreEqual(8, paints.Select(m => m[0].GetColor("_BaseColor")).Distinct().Count());
                Assert.AreEqual(1, paints.Select(m => m[0].GetTexture("_BaseMap")).Distinct().Count());
                foreach (var set in paints)
                {
                    Assert.IsTrue(set.All(m => m.shader == (supported ? vinyl : lit)));
                    Assert.AreSame(paints[0][1], set[1]);
                    Assert.NotNull(set[0].GetTexture("_BumpMap"));
                }
            }
            finally
            {
                terrain.Restore();
                root.SetActive(false);
                Object.Destroy(root);
            }
        }

        [Test]
        public void FactoryDyeLeavesRepaintedOrRenamedStockPanelsAlone()
        {
            var source = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "Toy_FFF3D6" };
            try
            {
                source.SetFloat("_Smoothness", .34f);
                Assert.IsTrue(ColorUtility.TryParseHtmlString("#FFF3D6", out var cream));
                source.SetColor("_BaseColor", cream);
                Assert.IsTrue(FactoryPanels.TryDye(source, out var dye));
                Assert.AreEqual("25C3FF", ColorUtility.ToHtmlStringRGB(dye));
                Assert.AreEqual(cream, source.GetColor("_BaseColor"));
                source.name = "MyDeck";
                Assert.IsFalse(FactoryPanels.TryDye(source, out _));
                source.name = "Toy_FFF3D6";
                source.SetColor("_BaseColor", Color.red);
                Assert.IsFalse(FactoryPanels.TryDye(source, out _));
            }
            finally { Object.Destroy(source); }
        }

        [Test]
        public void ChaseLensLeavesTheNextLandingVisibleAboveTheRunner()
        {
            var target = new GameObject("StartPosition");
            var rig = new GameObject("CourseCamera");
            try
            {
                target.transform.position = new Vector3(670, 100, 670);
                var lens = rig.AddComponent<Camera>();
                lens.enabled = false;
                lens.fieldOfView = 63;
                lens.nearClipPlane = .06f;
                var view = rig.AddComponent<RaceCamera>();
                view.Configure(target.transform);
                view.Snap();
                float ScreenY(Vector3 point) => lens.WorldToViewportPoint(target.transform.position + point).y;
                float feet = ScreenY(Vector3.zero);
                float head = ScreenY(Vector3.up * 1.8f);
                Assert.That(feet, Is.InRange(.23f, .31f));
                Assert.That(head - feet, Is.InRange(.26f, .32f));
                Assert.That(ScreenY(Vector3.forward * 12), Is.GreaterThan(head + .035f));
            }
            finally
            {
                Object.Destroy(rig);
                Object.Destroy(target);
            }
        }
    }
}
#endif
