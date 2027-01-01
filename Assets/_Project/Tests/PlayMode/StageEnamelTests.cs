#if UNITY_EDITOR
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace WhoPutThatThere.Tests
{
    public sealed class StageEnamelTests
    {
        [Test]
        public void StagePaintRespectsExistingCustomMaterialsAndHeadlessTests()
        {
            var paint = Resources.Load<Shader>("Factory/StageEnamel");
            Assert.That(paint, Is.Not.Null);
            Assert.That(ShaderUtil.ShaderHasError(paint), Is.False);
            var custom = Resources.Load<Shader>("Factory/ToySurface");
            Assert.That(custom, Is.Not.Null);
            Assert.AreSame(custom, StageEnamel.Select(custom));
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            Assert.That(lit, Is.Not.Null);
            bool render = SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null && paint.isSupported;
            Assert.AreSame(render ? paint : lit, StageEnamel.Select(lit));
        }

        [Test]
        public void TitleGateFitsBehindTurntableAndUsesOnlyExistingPalette()
        {
            var mould = new ToyMould();
            Showroom.Plinth.LaunchHoop(mould);
            var mesh = mould.Finish("TitleGateTest");
            try
            {
                Assert.That(mesh.vertexCount, Is.InRange(1000, 30000));
                Assert.AreEqual(mesh.vertexCount, mesh.normals.Length);
                Assert.That(mesh.bounds.extents.x, Is.LessThan(1.25f));
                Assert.That(mesh.bounds.max.z, Is.LessThan(-.5f));
                foreach (var uv in mesh.uv)
                    Assert.That(uv.x, Is.InRange(.0625f, .9375f));
            }
            finally { Object.DestroyImmediate(mesh); }
        }
    }
}
#endif
