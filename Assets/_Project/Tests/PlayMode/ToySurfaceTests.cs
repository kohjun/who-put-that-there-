#if UNITY_EDITOR
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace WhoPutThatThere.Tests
{
    public sealed class ToySurfaceTests
    {
        [Test]
        public void CoatingShaderKeepsTheDepthAndShadowPasses()
        {
            var shader = Resources.Load<Shader>("Factory/ToySurface");
            Assert.IsNotNull(shader);
            Assert.IsFalse(ShaderUtil.ShaderHasError(shader));
            var probe = new Material(shader);
            try
            {
                foreach (string pass in new[] { "ToySurface", "ShadowCaster", "DepthOnly", "DepthNormals" })
                    Assert.GreaterOrEqual(probe.FindPass(pass), 0, pass);
            }
            finally { Object.Destroy(probe); }
        }

        [Test]
        public void StockDeviceTrimAndMapWarningsUseTheSameShaderWithDistinctSwatches()
        {
            using var kit = new MapTrapModel.Kit();
            var view = DeviceView.Spawn(DeviceKind.JumpPad, DeviceSpec.Default(DeviceKind.JumpPad), 0, false, false);
            try
            {
                var trim = view.transform.Find("Body/" + ToyDeviceShell.Part).GetComponent<Renderer>().sharedMaterial;
                Assert.AreSame(trim.shader, kit.Paint.shader);
                Assert.AreEqual(1, kit.Paint.GetTexture("_BaseMap").height);
                Assert.AreEqual(2, trim.GetTexture("_BaseMap").height);
                Assert.IsTrue(kit.Paint.IsKeywordEnabled("_EMISSION"));
                Assert.IsFalse(kit.Paint.IsKeywordEnabled("_METALLICSPECGLOSSMAP"));
                Assert.IsTrue(trim.IsKeywordEnabled("_METALLICSPECGLOSSMAP"));
                Assert.IsFalse(trim.IsKeywordEnabled("_EMISSION"));
            }
            finally { Object.Destroy(view.gameObject); }
        }

        [Test]
        public void CustomColorOnAnOriginalMouldKeepsItsMaterial()
        {
            var source = DeviceDefinition.Load(DeviceKind.MovingPlatform).Prefab;
            var copy = Object.Instantiate(source);
            var body = copy.transform.Find("Body");
            var plate = body.Find("Plate").GetComponent<MeshRenderer>();
            var original = plate.sharedMaterial;
            var custom = new Material(original) { name = original.name };
            try
            {
                custom.SetColor("_BaseColor", Color.magenta);
                plate.sharedMaterial = custom;
                ToyDeviceShell.Fit(DeviceKind.MovingPlatform, copy.transform, body);
                Assert.AreSame(custom, plate.sharedMaterial);
                Assert.AreSame(original, source.transform.Find("Body/Plate").GetComponent<MeshRenderer>().sharedMaterial);
            }
            finally
            {
                Object.Destroy(copy.gameObject);
                Object.Destroy(custom);
            }
        }

        [Test]
        public void FactoryModelsShareFinishesAndLeavePaintAndPreviewIntact()
        {
            var spec = DeviceSpec.Default(DeviceKind.RotatingHammer);
            var stock = DeviceDefinition.Load(DeviceKind.RotatingHammer).Prefab;
            var root = new GameObject("Coatings");
            DeviceView Hammer(bool preview)
            {
                var view = DeviceView.Spawn(DeviceKind.RotatingHammer, spec, 0, false, preview);
                view.transform.SetParent(root.transform, false);
                view.Show(Vector3.up * 250, 0, true, false, true);
                return view;
            }
            Material Paint(DeviceView view, string path) => view.transform.Find(path).GetComponent<Renderer>().sharedMaterial;
            try
            {
                var a = Hammer(false);
                var b = Hammer(false);
                var ghost = Hammer(true);
                const string pad = "Mallet/Bumper", shaft = "Body/Axle", cover = "Body/Base";
                foreach (string path in new[] { pad, shaft, cover })
                {
                    var paint = Paint(a, path);
                    Assert.AreSame(paint, Paint(b, path));
                    Assert.AreSame(ghost.PreviewMaterial(true), Paint(ghost, path));
                    Assert.AreEqual("Universal Render Pipeline/Lit", Paint(stock, path).shader.name);
                    Assert.AreEqual(Paint(stock, path).GetColor("_BaseColor"), paint.GetColor("_BaseColor"));
                    if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) continue;
                    Assert.AreEqual("WhoPutThatThere/ToySurface", paint.shader.name);
                    Assert.AreNotSame(paint, Paint(stock, path));
                }
                if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return;
                Assert.Less(Paint(a, pad).GetFloat("_Smoothness"), Paint(a, cover).GetFloat("_Smoothness"));
                Assert.Greater(Paint(a, shaft).GetFloat("_Metallic"), .5f);
                Assert.Greater(Paint(a, cover).GetFloat("_ClearCoatMask"), .6f);
            }
            finally { Object.Destroy(root); }
        }
    }
}
#endif
