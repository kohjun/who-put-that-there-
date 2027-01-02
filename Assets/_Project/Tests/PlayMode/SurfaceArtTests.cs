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
        public void FurnacePlatesInterlockAcrossRowsAndKeepAWarmBevel()
        {
            byte Height(int x, int y)
            {
                DeckPrint.Sample(CourseTheme.Scrap, CourseProfile.Descent, x, y, out var h);
                return h;
            }
            // 정중앙의 이음새가 옆 타일의 안쪽에 닿아야 한다. 가로로 이어진 홈은 위험 띠로 읽힌다.
            for (int y = 0; y < 64; ++y)
            {
                int depressed = 0;
                for (int x = 0; x < 32; ++x)
                {
                    byte value = Height(x, y);
                    Assert.AreEqual(value, Height(x + 16, y + 32));
                    Assert.AreEqual(value, Height(x + 64, y + 64));
                    if (value < 120) depressed++;
                }
                Assert.Less(depressed, 16, $"홈이 이어지는 줄 {y}");
            }
            Assert.That(Height(16, 16), Is.EqualTo(129));
            Assert.That(Height(3, 16), Is.GreaterThan(130));
        }

        [TestCase(20f, 14f)]
        [TestCase(2.4f, 16f)]
        [TestCase(3.6f, 5.5f)]
        public void FactoryPressHasOneTopAndAContinuousSteppedEdge(float width, float length)
        {
            var mesh = new CourseTileMesh().FactoryPanel(new Vector3(width, .68f, length));
            try
            {
                var v = mesh.vertices;
                var triangles = mesh.triangles;
                Assert.AreEqual(1, v.Count(p => p.x == 0 && p.z == 0 && p.y > 0));
                Assert.Less((mesh.bounds.size - Vector3.one).sqrMagnitude, 1e-9f);
                for (int i = 0; i < triangles.Length; i += 3)
                {
                    var a = v[triangles[i]];
                    var normal = Vector3.Cross(v[triangles[i+1]] - a, v[triangles[i+2]] - a);
                    Assert.Greater(normal.sqrMagnitude, 1e-13f);
                }
            }
            finally { Object.Destroy(mesh); }
        }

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
                var rail = course.transform.Find("01_Launch/DeckDetails/DispatchLine");
                Assert.IsTrue(rail);
                var line = rail.GetComponent<MeshFilter>().sharedMesh;
                Assert.That(line.vertexCount, Is.InRange(1000, 32000));
                Assert.That(line.bounds.max.y, Is.GreaterThan(3.7f));
                Assert.That(line.bounds.min.y, Is.LessThan(-2));
                Assert.IsEmpty(rail.GetComponentsInChildren<Collider>(true));
                Assert.That(rail.gameObject.layer, Is.EqualTo(LayerMask.NameToLayer("Ignore Raycast")));
                Assert.That(deck.GetComponent<BoxCollider>().size, Is.EqualTo(size));
                motion.Tick(1, true);
                Assert.That(filter.sharedMesh, Is.SameAs(panel));
                Assert.IsFalse(rail.gameObject.activeInHierarchy);
                motion.Tick(2, false, CourseLayout.Empty());
                Assert.That(filter.sharedMesh, Is.SameAs(oldMesh));
                Assert.That(paint.sharedMaterial, Is.SameAs(oldColor));
                motion.Tick(3, false);
                Assert.IsTrue(rail.gameObject.activeInHierarchy);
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
        public void CoatingUsesHardwareBudgetAndPreservesTheGrooves()
        {
            Assert.AreEqual(4, DeckCoating.Anisotropy(false, "GeForce"));
            Assert.AreEqual(0, DeckCoating.Anisotropy(true, "GeForce"));
            Assert.AreEqual(0, DeckCoating.Anisotropy(false, "Mesa llvmpipe (LLVM)"));
            var channel = DeckCoating.Finish(CourseTheme.Bubble, 102, 128);
            var shell = DeckCoating.Finish(CourseTheme.Bubble, 145, 123);
            Assert.Zero(channel.b);
            Assert.Greater(shell.b, 0);
            Assert.Zero(DeckCoating.Finish(CourseTheme.Bubble, 128, 128).b);
            Assert.Less(channel.g, shell.g);
            Assert.Less(channel.a, shell.a);
            Assert.Less(shell.r, DeckCoating.Finish(CourseTheme.Clockwork, 145, 123).r);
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
                    var finish = coat.GetTexture("_MetallicGlossMap");
                    Assert.That(finish, Is.Not.Null);
                    Assert.AreSame(finish, coat.GetTexture("_OcclusionMap"));
                    Assert.AreSame(finish, cache.Stamp(theme, second).GetTexture("_MetallicGlossMap"));
                    Assert.AreEqual(!VisualBudget.Economy, coat.IsKeywordEnabled("_OCCLUSIONMAP"));
                    Assert.AreEqual(!VisualBudget.Economy, coat.IsKeywordEnabled("_METALLICSPECGLOSSMAP"));
                    foreach (var sheet in new[] { texture, relief, finish })
                    {
                        Assert.AreEqual(DeckCoating.Anisotropy(VisualBudget.Economy, SystemInfo.graphicsDeviceName), sheet.anisoLevel);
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
        public void ThirteenCoursesHaveDistinctPaintAndStampedHeight()
        {
            // 각 테마의 일반 코스와 같은 테마를 공유하는 도전·기계 코스를 실제 구성에서 읽는다.
            var samples = new System.Collections.Generic.List<Color32[]>();
            var originals = new System.Collections.Generic.List<Color32[]>();
            for (int i = 0; i <= OfficialCourses.Count + ChallengeCourses.Count + KineticCourses.Count; i++)
            {
                int extra = i - OfficialCourses.Count - 1;
                var map = extra < 0 ? OfficialCourses.Create((CourseTheme)i) :
                    extra < ChallengeCourses.Count ? ChallengeCourses.Create(extra) :
                    KineticCourses.Create(extra - ChallengeCourses.Count);
                var profile = CourseTerrain.ProfileFor(map);
                var pixels = new Color32[128 * 128];
                var levels = new System.Collections.Generic.HashSet<byte>();
                for (int j = 0; j < pixels.Length; j++)
                {
                    pixels[j] = DeckPrint.Sample(map.Theme, profile, j & 127, j / 128, out byte height);
                    levels.Add(height);
                }
                Assert.That(levels.Count, Is.GreaterThanOrEqualTo(3), map.Name);
                // 곡선 가장자리에 중간 깊이가 남아야 근접 시 눈금과 거품이 톱니처럼 보이지 않는다.
                if (map.Theme is CourseTheme.Clockwork or CourseTheme.Bubble ||
                    map.Theme == CourseTheme.Candy && profile == CourseProfile.Sprint)
                    Assert.Greater(levels.Count, 9, map.Name);
                Assert.That(pixels.All(c => c.a == 255), Is.True);
                Assert.That(pixels.Count(c => c.b != c.r), Is.GreaterThan(pixels.Length / 8), map.Name);
                Assert.IsFalse(originals.Any(old => old.SequenceEqual(pixels)), map.Name);
                originals.Add((Color32[])pixels.Clone());
                float[] Mean(Color32[] sheet) => new[] {
                    sheet.Average(c => (float)c.r), sheet.Average(c => (float)c.g), sheet.Average(c => (float)c.b)
                };
                float Spread(Color32[] sheet) => sheet.Max(c => (int)c.r) - sheet.Min(c => (int)c.r) +
                    sheet.Max(c => (int)c.g) - sheet.Min(c => (int)c.g) +
                    sheet.Max(c => (int)c.b) - sheet.Min(c => (int)c.b);

                float spread = Spread(pixels);
                var original = Mean(pixels);
                var bleached = (Color32[])pixels.Clone();
                DeckCoating.SoftenPrint(bleached, .57f);
                Assert.That(Spread(bleached), Is.InRange(.09f * spread - 3, .09f * spread + 3), map.Name);
                DeckCoating.SoftenPrint(pixels);
                var softened = Mean(pixels);
                for (int channel = 0; channel < 3; channel++)
                    Assert.That(softened[channel], Is.EqualTo(original[channel]).Within(2), map.Name);
                Assert.That(Spread(pixels), Is.InRange(.09f * spread - 3, .09f * spread + 3), map.Name);
                Assert.IsFalse(samples.Any(old => old.SequenceEqual(pixels)), map.Name);
                samples.Add(pixels);
            }
            Assert.AreEqual(13, samples.Count);
        }

        [TestCase(TileKind.Curve)]
        [TestCase(TileKind.Spiral)]
        public void TurningLanePrintFollowsTheLengthOfTheCentreLine(TileKind kind)
        {
            var tile = CourseTile.At(kind, 0, 0);
            var mesh = new CourseTileMesh().Make(tile, CourseTheme.Bubble);
            try
            {
                var points = mesh.vertices;
                var uv = mesh.uv;
                var printed = mesh.GetTriangles(0).Distinct().ToArray();
                float travelled = 0;
                Vector3 Row(int index, float side)
                {
                    var p = CurvedPath.Row(tile, index, side);
                    return new Vector3(p.x, p.y, p.z);
                }

                // 같은 위치의 두 면에서 같은 UV가 이어지고, 한 바퀴 돌아도 누적 길이는 증가한다.
                float origin = 0, scale = 0, crossLane = 0;
                for (int i = 0; i <= CurvedPath.Count(kind); ++i)
                {
                    if (i > 0) travelled += Vector3.Distance(Row(i - 1, 0), Row(i, 0));
                    var edge = Row(i, -.86f);
                    var corners = printed.Where(index => points[index] == edge).Select(index => uv[index]).ToArray();
                    Assert.IsNotEmpty(corners);
                    if (i == 0) { origin = corners[0].y; crossLane = corners[0].x; }
                    if (i == 1) scale = (corners[0].y - origin) / travelled;
                    foreach (var corner in corners)
                    {
                        Assert.That(corner.x, Is.EqualTo(crossLane).Within(.0001f));
                        Assert.That(corner.y, Is.EqualTo(origin + travelled * scale).Within(.001f));
                    }
                }
                Assert.Positive(scale);
            }
            finally { Object.Destroy(mesh); }
        }

        [Test]
        public void OpenBridgesShowLandingMarksOnlyAtTheTwoExposedEnds()
        {
            var tile = CourseTile.At(TileKind.Bridge, 0, 0).Sized(6, 10);
            for (int i = 0; i <= (int)CourseTheme.Scrap; ++i)
            {
                var theme = (CourseTheme)i;
                var open = new CourseTileMesh().Make(tile, theme);
                var linked = new CourseTileMesh().Make(tile, theme, pattern: 5);
                try
                {
                    var marks = open.GetTriangles(3);
                    var points = open.vertices;
                    Assert.False(points.Any(p => p.y > .006f && Mathf.Abs(p.x) < 1 && Mathf.Abs(p.z) < 3));
                    var joined = linked.vertices;
                    Assert.False(linked.GetTriangles(3).Any(k => Mathf.Abs(joined[k].x) > 1 &&
                        Mathf.Abs(joined[k].z) > 4.6f && joined[k].y > 0));
                    Assert.True(marks.Any(k => points[k].z > 4.6f && points[k].y > 0));
                    Assert.True(marks.Any(k => points[k].z < -4.6f && points[k].y > 0));
                }
                finally { Object.Destroy(open); Object.Destroy(linked); }
            }
        }

        [Test]
        public void ChangingCourseProfileReusesOnlyMatchingPrints()
        {
            var source = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            try
            {
                using var cache = new DeckCoating();
                Material Dial(CourseProfile profile) => cache.Stamp(CourseTheme.Clockwork, source, profile);
                var regular = Dial(CourseProfile.Standard);
                var lift = Dial(CourseProfile.Ascent);
                var rotor = Dial(CourseProfile.Transit);
                Assert.AreSame(regular, Dial(CourseProfile.Standard));
                foreach (var property in new[] { "_BaseMap", "_BumpMap" })
                {
                    Assert.AreNotSame(regular.GetTexture(property), lift.GetTexture(property));
                    Assert.AreNotSame(lift.GetTexture(property), rotor.GetTexture(property));
                }
                Assert.That(source.GetTextureScale("_BaseMap"), Is.EqualTo(Vector2.one));
                Assert.That(lift.GetTextureScale("_BaseMap").x, Is.LessThan(1));
            }
            finally { Object.Destroy(source); }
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
