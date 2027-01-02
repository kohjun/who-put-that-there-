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
        public void BlenderFinishesAreOnlyAttachedToStagePaint()
        {
            var stage = Resources.Load<Shader>("Factory/StageEnamel");
            var custom = Resources.Load<Shader>("Factory/ToySurface");
            using var shared = new HarborKit();
            using var other = new HarborKit();
            Assert.IsTrue(shared.Load(stage));
            Assert.IsTrue(other.Load(custom));
            Assert.IsTrue(shared.Paint.IsKeywordEnabled("_BAY_FINISH"));
            Assert.AreSame(custom, other.Paint.shader);
            Assert.IsFalse(other.Skipper.HasVertexAttribute(VertexAttribute.Color));
            foreach (var mesh in new[] { shared.Skipper, shared.Bell, shared.Pump, shared.Impeller })
            {
                Assert.AreEqual(1, mesh.subMeshCount);
                Assert.IsTrue(mesh.HasVertexAttribute(VertexAttribute.Color));
                Assert.AreEqual(VertexAttributeFormat.UNorm8, mesh.GetVertexAttributeFormat(VertexAttribute.Color));
            }
        }

        [Test]
        public void OldHarborPaintAndPartialFileDoNotUseTheFinishTable()
        {
            var data = Resources.Load<TextAsset>("Factory/BubbleHarbor").bytes;
            var stage = Resources.Load<Shader>("Factory/StageEnamel");
            const int paletteEnd = 4 + 16 * 3, finishes = 16 * 2;
            var old = new byte[data.Length - finishes];
            System.Array.Copy(data, old, paletteEnd);
            old[3] = (byte)'1';
            System.Array.Copy(data, paletteEnd + finishes, old, paletteEnd, old.Length - paletteEnd);
            using var kit = new HarborKit();
            Assert.IsTrue(kit.Load(stage, old));
            Assert.IsFalse(kit.Paint.IsKeywordEnabled("_BAY_FINISH"));
            Assert.AreEqual(.46f, kit.Paint.GetFloat("_Smoothness"), .0001f);
            Assert.IsFalse(kit.Skipper.HasVertexAttribute(VertexAttribute.Color));
            using var broken = new HarborKit();
            System.Array.Resize(ref data, data.Length - 1);
            UnityEngine.TestTools.LogAssert.Expect(LogType.Warning, "비눗방울 만 장식 파일을 읽지 못했습니다. Impeller");
            Assert.IsFalse(broken.Load(stage, data));
            Assert.IsNull(broken.Skipper);
            Assert.IsNull(broken.Paint);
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
