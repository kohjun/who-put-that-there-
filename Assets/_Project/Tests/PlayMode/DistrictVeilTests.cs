#if UNITY_EDITOR
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace WhoPutThatThere.Tests
{
    public sealed class DistrictVeilTests
    {
        [Test]
        public void OnlyDefaultLagoonDistrictUsesAtmosphericPaint()
        {
            var veil = Resources.Load<Shader>("Factory/DistrictVeil");
            Assert.That(veil, Is.Not.Null);
            Assert.That(ShaderUtil.ShaderHasError(veil), Is.False);
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var custom = Resources.Load<Shader>("Factory/ToySurface");
            Assert.That(lit, Is.Not.Null);
            Assert.That(custom, Is.Not.Null);
            var root = new GameObject("DistrictPaintTest");
            try
            {
                using var bay = new CourseSkyline(root.transform, lit, CourseTheme.Bubble);
                using var other = new CourseSkyline(root.transform, lit, CourseTheme.Express);
                using var saved = new CourseSkyline(root.transform, custom, CourseTheme.Bubble);
                bool supported = SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null && veil.isSupported;
                Assert.That(bay.Paint.shader, Is.EqualTo(supported ? veil : lit));
                Assert.That(bay.Paint.GetTexture("_BaseMap").width, Is.EqualTo(8));
                Assert.That(other.Paint.shader, Is.EqualTo(lit));
                Assert.That(saved.Paint.shader, Is.EqualTo(custom));
            }
            finally
            {
                Object.Destroy(root);
            }
        }
    }
}
#endif
