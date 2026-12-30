#if UNITY_EDITOR
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace WhoPutThatThere.Tests
{
    public sealed class SurfaceArtTests
    {
        [Test]
        public void RoundedPanelsKeepTheSurfaceAndOnlyReplaceStockDecks()
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Environment/SkyFactory.prefab");
            var course = Object.Instantiate(source);
            try
            {
                var deck = course.transform.Find("01_Launch/LaunchPlaza/Deck");
                var filter = deck.GetComponent<MeshFilter>();
                var paint = deck.GetComponent<MeshRenderer>();
                var oldMesh = filter.sharedMesh;
                var oldColor = paint.sharedMaterial;
                var boxes = course.GetComponentsInChildren<Collider>(true);
                var size = deck.GetComponent<BoxCollider>().size;
                using var motion = new SkyFactoryMotion(course.transform);
                motion.Tick(0, false);
                var panel = filter.sharedMesh;
                Assert.That(panel, Is.Not.SameAs(oldMesh));
                Assert.That(panel.bounds.size.x, Is.EqualTo(1).Within(.0001f));
                Assert.That(panel.bounds.size.z, Is.EqualTo(1).Within(.0001f));
                Assert.That(panel.bounds.max.y, Is.EqualTo(.5f).Within(.0001f));
                Assert.That(panel.uv.Length, Is.EqualTo(panel.vertexCount));
                Assert.That(panel.tangents.Length, Is.EqualTo(panel.vertexCount));
                Assert.That(panel.normals.Any(n => n.y > .01f && n.y < .99f), Is.True);
                Assert.That(paint.sharedMaterial.GetTexture("_BaseMap").name, Is.EqualTo("SkyImprint"));
                Assert.That(deck.GetComponent<BoxCollider>().size, Is.EqualTo(size));
                motion.Tick(1, true);
                Assert.That(filter.sharedMesh, Is.SameAs(panel));
                motion.Tick(2, false, CourseLayout.Empty());
                Assert.That(filter.sharedMesh, Is.SameAs(oldMesh));
                Assert.That(paint.sharedMaterial, Is.SameAs(oldColor));
                motion.Tick(3, false);
                Assert.That(filter.sharedMesh, Is.SameAs(panel));
                motion.Restore();
                CollectionAssert.AreEqual(boxes, course.GetComponentsInChildren<Collider>(true));
                Assert.That(paint.sharedMaterial, Is.SameAs(oldColor));
                Assert.That(filter.sharedMesh, Is.SameAs(oldMesh));
            }
            finally
            {
                course.SetActive(false);
                Object.Destroy(course);
            }
        }

        [Test]
        public void CoatingCachesPerThemeAndKeepsTheOriginalColour()
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var source = new Material(shader);
            var second = new Material(shader);
            try
            {
                var tint = new Color(.4f, .7f, .9f, 1);
                source.SetColor("_BaseColor", tint);
                using var cache = new DeckCoating();
                var surfaces = new System.Collections.Generic.HashSet<Texture>();
                for (int i = 0; i <= (int)CourseTheme.Scrap; i++)
                {
                    var theme = (CourseTheme)i;
                    var coat = cache.Stamp(theme, source);
                    Assert.That(coat, Is.Not.SameAs(source));
                    Assert.That(cache.Stamp(theme, source), Is.SameAs(coat));
                    Assert.That(coat.GetColor("_BaseColor"), Is.EqualTo(source.GetColor("_BaseColor")));
                    var texture = coat.GetTexture("_BaseMap");
                    Assert.That(texture.wrapMode, Is.EqualTo(TextureWrapMode.Repeat));
                    Assert.That(texture.mipmapCount, Is.GreaterThan(1));
                    Assert.That(surfaces.Add(texture), Is.True);
                    Assert.That(cache.Stamp(theme, second).GetTexture("_BaseMap"), Is.SameAs(texture));
                    var relief = coat.GetTexture("_BumpMap");
                    Assert.That(relief, Is.Not.Null);
                    foreach (var sheet in new[] { texture, relief })
                    {
                        Assert.That(sheet.anisoLevel, Is.LessThanOrEqualTo(1));
                        Assert.That(sheet.filterMode, Is.EqualTo(FilterMode.Trilinear));
                    }
                    Assert.That(coat.IsKeywordEnabled("_NORMALMAP"), Is.EqualTo(!VisualBudget.Economy));
                }
                Assert.That(source.GetTexture("_BaseMap"), Is.Not.SameAs(surfaces.First()));
            }
            finally
            {
                Object.Destroy(source);
                Object.Destroy(second);
            }
        }

        [Test]
        public void FlowIsDeterministicAndTheWaterGridFacesUpwards()
        {
            var shader = Resources.Load<Shader>("Factory/DistrictSea");
            Assert.That(shader, Is.Not.Null);
            Assert.That(ShaderUtil.ShaderHasError(shader), Is.False);
            var samples = DistrictSea.Samples();
            Assert.That(samples.Length, Is.EqualTo(128 * 128));
            Assert.That(samples.SequenceEqual(DistrictSea.Samples()), Is.True);
            Assert.That(samples.Min(p => p.a), Is.LessThan(5));
            Assert.That(samples.Max(p => p.a), Is.GreaterThan(140));
            Assert.That(samples.Max(p => p.b) - samples.Min(p => p.b), Is.GreaterThan(110));
            var mesh = DistrictSea.Grid();
            try
            {
                var vertices = mesh.vertices;
                var indices = mesh.triangles;
                Assert.That(vertices.Length, Is.LessThan(4500));
                Assert.That(mesh.bounds.extents.y, Is.GreaterThan(1.6f));
                for (int i = 0; i < indices.Length; i += 3)
                {
                    var p = vertices[indices[i]];
                    var u = vertices[indices[i + 1]] - p;
                    var v = vertices[indices[i + 2]] - p;
                    if (Vector3.Cross(u, v).y <= 0) Assert.Fail("뒤집힌 수면 조각");
                }
            }
            finally { Object.Destroy(mesh); }
        }

        [TestCase(CourseTheme.Bubble, 1)]
        [TestCase(CourseTheme.Scrap, 2)]
        [TestCase(CourseTheme.Candy, 0)]
        public void DistrictSurfaceAvoidsThePlaySpaceAndHidesDuringEditing(CourseTheme theme, int style)
        {
            var parent = new GameObject("SurfaceFixture");
            try
            {
                var map = OfficialCourses.Create(theme);
                using var scene = new CourseSkyline(parent.transform, Shader.Find("Universal Render Pipeline/Lit"), theme);
                scene.Tick(map, 0, true);
                var surface = scene.Root.Find("DistrictSea");
                if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                {
                    Assert.That(surface == null, Is.True);
                    return;
                }
                Assert.That(surface, Is.Not.Null);
                Assert.That(surface.GetComponent<Collider>(), Is.Null);
                var renderer = surface.GetComponent<MeshRenderer>();
                Assert.That(renderer.shadowCastingMode, Is.EqualTo(ShadowCastingMode.Off));
                Assert.That(renderer.sharedMaterial.GetFloat("_Style"), Is.EqualTo(style));
                Assert.That(renderer.bounds.max.y, Is.LessThan(map.Tiles.Min(t => t.Height) - 12));
                Assert.That(surface.gameObject.layer, Is.EqualTo(LayerMask.NameToLayer("Ignore Raycast")));
                scene.Tick(map, 1, false);
                Assert.That(surface.gameObject.activeInHierarchy, Is.False);
                scene.Tick(map, 2, true);
                Assert.That(scene.Root.GetComponentsInChildren<MeshFilter>().Count(p => p.name == "DistrictSea"), Is.EqualTo(1));
            }
            finally { Object.Destroy(parent); }
        }
    }
}
#endif
