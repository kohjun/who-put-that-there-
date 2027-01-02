#if UNITY_EDITOR
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace WhoPutThatThere.Tests
{
    public sealed class FactorySceneryTests
    {
        [Test]
        public void SkyLaunchUsesTheSameSingleColourGridWithoutAnOverlay()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Environment/SkyFactory.prefab");
            var course = Object.Instantiate(prefab);
            try
            {
                using var motion = new SkyFactoryMotion(course.transform);
                motion.Tick(0, false);
                var trim = course.transform.Find("01_Launch/DeckDetails");
                var mesh = trim.GetComponent<MeshFilter>().sharedMesh;
                var v = mesh.vertices;
                var uv = mesh.uv;
                bool InGrid(Vector3 p) => p.y > 0 && Mathf.Abs(p.x) < 4 && p.z < 0 && p.z > -6;
                var marks = new System.Collections.Generic.HashSet<Vector3>();
                for (int k = 0; k < v.Length; ++k)
                {
                    if (!InGrid(v[k])) continue;
                    Assert.AreEqual(5.5f / 8, uv[k].x);
                    int x = Mathf.RoundToInt((v[k].x + 3) / 2);
                    int z = Mathf.RoundToInt((-v[k].z - .53f) / 1.55f);
                    var origin = CourseTileMesh.StartMark(x, z);
                    Assert.Less(Vector3.Distance(v[k], origin), .4f);
                    marks.Add(origin);
                }
                Assert.AreEqual(RoomSession.Capacity, marks.Count);
                var rail = trim.Find("DispatchLine").GetComponent<MeshFilter>().sharedMesh;
                Assert.IsFalse(rail.vertices.Any(InGrid));
            }
            finally { Object.Destroy(course); }
        }

        [Test]
        public void DocksSharePaintAndHideWithoutChangingTheCourse()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Environment/SkyFactory.prefab");
            Assert.That(prefab, Is.Not.Null, "Setup Project로 원본 코스를 생성하세요.");
            var course = Object.Instantiate(prefab);
            try
            {
                var floors = course.GetComponentsInChildren<Collider>(true);
                var horizon = course.transform.Find("07_Horizon");
                var launch = course.transform.Find("01_Launch");
                using var motion = new SkyFactoryMotion(course.transform);
                motion.Tick(0, false);
                var docks = horizon.Find("Harbour");
                var trim = launch.Find("DeckDetails");
                var foundry = horizon.Find("SkyFoundry");
                Assert.That(foundry.GetComponentsInChildren<MeshFilter>(true).Count(p => p.name != "DistrictSea"), Is.EqualTo(21));
                Assert.IsNotNull(foundry.Find("LaunchPavilion"));
                Assert.IsNotNull(foundry.Find("FestivalHall/HallDrive"));
                Assert.That(foundry.GetComponentsInChildren<Collider>(true), Is.Empty);
                Assert.That(trim.GetComponent<MeshFilter>().sharedMesh.bounds.min.y, Is.LessThan(-2));
                Assert.That(docks.childCount, Is.EqualTo(6));
                var hulls = docks.Cast<Transform>().Select(o => o.GetComponent<MeshFilter>().sharedMesh).ToArray();
                // 기존 선체 1,788정점 여섯 번 제출하던 예산 안에서 서로 다른 외곽을 만든다.
                Assert.That(hulls.Sum(m => m.vertexCount), Is.LessThanOrEqualTo(1788 * 6));
                Assert.That(hulls.Select(m => m.bounds.max.y).Distinct().Count(), Is.GreaterThanOrEqualTo(4));
                for (int i = 0; i < hulls.Length; ++i)
                {
                    CheckSurface(hulls[i]);
                    for (int j = 0; j < i; ++j)
                        Assert.IsFalse(hulls[i].vertices.SequenceEqual(hulls[j].vertices));
                }
                Assert.That(trim.GetComponent<MeshFilter>().sharedMesh.vertexCount, Is.GreaterThan(0));
                var rotors = docks.GetComponentsInChildren<MeshRenderer>()
                    .Where(r => r.name.Contains("_fan")).ToArray();
                Assert.That(rotors.Length, Is.EqualTo(docks.childCount));
                Assert.That(rotors[0].sharedMaterial.GetTexture("_BaseMap"),
                    Is.SameAs(Resources.Load<Texture2D>("Factory/spacebits_texture")));
                Assert.That(rotors.All(r => r.sharedMaterial == rotors[0].sharedMaterial &&
                    r.gameObject.layer == LayerMask.NameToLayer("Ignore Raycast") && r.shadowCastingMode == ShadowCastingMode.Off), Is.True);
                var rest = rotors[0].transform.localRotation;
                motion.Tick(1, false);
                Assert.That(Quaternion.Angle(rest, rotors[0].transform.localRotation), Is.GreaterThan(10));
                motion.Tick(1, true);
                Assert.That(horizon.gameObject.activeSelf || trim.gameObject.activeSelf || foundry.gameObject.activeSelf, Is.False);
                launch.gameObject.SetActive(false);
                motion.Tick(2, false, CourseLayout.Empty());
                Assert.That(foundry.gameObject.activeSelf, Is.False);
                Assert.That(horizon.gameObject.activeSelf, Is.True);
                Assert.That(docks.gameObject.activeSelf || trim.gameObject.activeSelf, Is.False);
                launch.gameObject.SetActive(true);
                motion.Tick(0, false);
                Assert.That(trim.gameObject.activeSelf && docks.gameObject.activeSelf && foundry.gameObject.activeSelf, Is.True);
                Assert.That(Quaternion.Angle(rest, rotors[0].transform.localRotation), Is.LessThan(.1f));
                CollectionAssert.AreEqual(floors, course.GetComponentsInChildren<Collider>(true));
                motion.Restore();
                Assert.That(horizon.gameObject.activeSelf, Is.True);
                Assert.That(docks.gameObject.activeSelf || trim.gameObject.activeSelf, Is.False);
            }
            finally
            {
                course.SetActive(false);
                Object.Destroy(course);
            }
        }

        [TestCase(CourseTheme.Candy)]
        [TestCase(CourseTheme.Clockwork)]
        [TestCase(CourseTheme.Bubble)]
        [TestCase(CourseTheme.Midnight)]
        [TestCase(CourseTheme.Express)]
        [TestCase(CourseTheme.Scrap)]
        public void DistrictAnimatesWithoutCollidersAndYieldsToSkyFactory(CourseTheme theme)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Environment/SkyFactory.prefab");
            var course = Object.Instantiate(prefab);
            try
            {
                var horizon = course.transform.Find("07_Horizon");
                using var motion = new SkyFactoryMotion(course.transform);
                var map = OfficialCourses.Create(theme);
                motion.Tick(0, false, map);
                var district = course.transform.Find("CourseSkyline");
                Assert.That(district, Is.Not.Null);
                Assert.That(horizon.gameObject.activeSelf, Is.False);
                Assert.That(district.GetComponentsInChildren<Collider>(true), Is.Empty);
                var parts = district.GetComponentsInChildren<MeshFilter>(true).Where(p => p.name != "DistrictSea").ToArray();
                Assert.That(parts.Length, Is.EqualTo(33));
                Assert.AreEqual(1, parts.Count(p => p.name == "LaunchPavilion"));
                Assert.IsNotNull(district.Find("FestivalHall/HallDrive"));
                Assert.That(parts.All(p => p.sharedMesh.vertexCount > 0), Is.True);
                var icon = parts.Single(p => p.name == "CourseLandmark");
                StringAssert.StartsWith("Landmark_" + theme, icon.sharedMesh.name);
                Assert.That(parts.Single(p => p.name == "SkyParade").sharedMesh.name, Does.StartWith("Parade_" + theme));
                Assert.That(parts.Count(p => p.name == "ParcelAirship"), Is.EqualTo(2));
                Assert.That(parts.Where(p => p.name != "SkyParade").Select(p => p.sharedMesh).Distinct().Count(), Is.EqualTo(13));
                Assert.That(parts.Select(p => p.sharedMesh).Distinct().Count(), Is.EqualTo(14));
                Assert.That(parts.Sum(p => p.sharedMesh.vertexCount), Is.LessThan(100000));
                Assert.That(parts.All(p => p.gameObject.layer == LayerMask.NameToLayer("Ignore Raycast")), Is.True);
                Assert.That(parts.Select(p => p.GetComponent<MeshRenderer>().sharedMaterial).Distinct().Count(), Is.EqualTo(1));
                var courier = district.Find("ParcelAirship");
                var origin = courier.localPosition;
                Assert.That(origin.x, Is.LessThan(map.Tiles.Min(t => t.X - .5f * t.Width) - 20f));
                var sea = district.Find("LowerCloudPort").GetComponent<Renderer>();
                Assert.That(sea.bounds.max.y, Is.LessThan(course.transform.position.y + map.Tiles.Min(t => t.Height) - 10));
                Assert.That(parts.Count(p => p.name == "DistantDistrict"), Is.EqualTo(4));
                var hand = district.GetChild(0).GetChild(0);
                var position = hand.localPosition;
                var orientation = hand.localRotation;
                motion.Tick(1, false, map);
                Assert.That(hand.localPosition != position || hand.localRotation != orientation, Is.True);
                Assert.That(Vector3.Distance(courier.localPosition, origin), Is.GreaterThan(.5f));
                motion.Tick(2, true, map);
                Assert.That(district.gameObject.activeSelf, Is.False);
                // 같은 저장맵 객체를 유지한 채 편집 영역이 변경된 경우에도 다시 경계를 계산한다.
                map.Tiles.Add(CourseTile.At(TileKind.Step, -200, 0));
                motion.Tick(3, false, map);
                Assert.That(courier.localPosition.x, Is.LessThan(-220f));
                Assert.That(district.gameObject.activeSelf, Is.True);
                motion.Tick(4, false);
                Assert.That(!district || !district.gameObject.activeSelf, Is.True);
                Assert.That(horizon.gameObject.activeSelf, Is.True);
            }
            finally
            {
                course.SetActive(false);
                Object.Destroy(course);
            }
        }

        private static void CheckSurface(Mesh mesh)
        {
            var vertices = mesh.vertices;
            var triangles = mesh.triangles;
            var normals = mesh.normals;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                int a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
                var n = Vector3.Cross(vertices[b] - vertices[a], vertices[c] - vertices[a]);
                if (!(Vector3.Dot(n, normals[a]) > 0 && Vector3.Dot(n, normals[b]) > 0 &&
                      Vector3.Dot(n, normals[c]) > 0))
                    Assert.Fail($"{mesh.name} 삼각형 {i / 3}의 면적 또는 법선 방향을 확인하세요.");
            }
        }

        [Test]
        public void DistrictChangesRoofWhenProfileChangesAndSharesOneShellAcrossSixStations()
        {
            var parent = new GameObject("DistrictRoof");
            try
            {
                var shader = Shader.Find("Universal Render Pipeline/Lit");
                var shapes = new System.Collections.Generic.List<Vector3[]>();
                for (int i = 1; i <= OfficialCourses.Count; ++i)
                {
                    var theme = (CourseTheme)i;
                    using var sky = new CourseSkyline(parent.transform, shader, theme);
                    for (int j = -1; j < ChallengeCourses.Count + KineticCourses.Count; ++j)
                    {
                        var map = j == -1 ? OfficialCourses.Create(theme) :
                            j < ChallengeCourses.Count ? ChallengeCourses.Create(j) :
                            KineticCourses.Create(j - ChallengeCourses.Count);
                        if (map.Theme != theme) continue;
                        sky.Tick(map, 0, true);
                        var shells = sky.Root.GetComponentsInChildren<MeshFilter>().Where(p => p.name == "District").ToArray();
                        Assert.AreEqual(6, shells.Length);
                        var mesh = shells[0].sharedMesh;
                        Assert.IsTrue(shells.All(p => p.sharedMesh == mesh));
                        var points = mesh.vertices;
                        Assert.IsFalse(shapes.Any(p => p.SequenceEqual(points)), map.Name);
                        shapes.Add(points);
                        CheckSurface(mesh);
                        sky.Tick(map, 1, false);
                        sky.Tick(map, 2, true);
                        Assert.AreSame(mesh, shells[0].sharedMesh);
                    }
                }
                Assert.AreEqual(12, shapes.Count);
            }
            finally { Object.Destroy(parent); }
        }

        [Test]
        public void IndirectLightMixesIrradianceInLinearSpace()
        {
            Color fill = FactoryDaylight.Indirect(Color.red, Color.blue, 1f);
            Assert.That(fill.linear.r, Is.EqualTo(2f / 3).Within(.002f));
            Assert.That(fill.linear.b, Is.EqualTo(1f / 3).Within(.002f));
            Assert.That(fill.g, Is.EqualTo(0f).Within(.001f));
            Assert.That(FactoryDaylight.Indirect(Color.white, Color.white, .45f).maxColorComponent,
                Is.EqualTo(.45f).Within(.002f));
        }

        [Test]
        public void MorningSkyPreservesCustomScenesAndRestoresFog()
        {
            var shader = Resources.Load<Shader>("Factory/FactorySky");
            Assert.That(shader, Is.Not.Null);
            Assert.That(ShaderUtil.ShaderHasError(shader), Is.False);
            var camera = new GameObject("RaceCamera").AddComponent<Camera>();
            var sun = new GameObject("MorningSun").AddComponent<Light>();
            var oldSky = RenderSettings.skybox;
            var oldSun = RenderSettings.sun;
            var originalStrength = sun.shadowStrength;
            var originalFill = RenderSettings.ambientEquatorColor;
            var oldFog = RenderSettings.fog;
            var oldMode = RenderSettings.fogMode;
            var oldAmbient = RenderSettings.ambientMode;
            var oldMist = RenderSettings.fogColor;
            try
            {
                sun.type = LightType.Directional;
                RenderSettings.sun = sun;
                RenderSettings.skybox = null;
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.fogMode = FogMode.Linear;
                RenderSettings.fog = true;
                camera.clearFlags = CameraClearFlags.Depth;
                Assert.That(FactoryDaylight.Create(camera, camera.transform), Is.Null);
                camera.clearFlags = CameraClearFlags.SolidColor;
                using var light = FactoryDaylight.Create(camera, camera.transform);
                if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null)
                {
                    Assert.That(light, Is.Null);
                    Assert.That(camera.clearFlags, Is.EqualTo(CameraClearFlags.SolidColor));
                    Assert.That(RenderSettings.skybox, Is.Null);
                    Assert.That(RenderSettings.fog, Is.True);
                    Assert.That(RenderSettings.fogColor, Is.EqualTo(oldMist));
                    return;
                }
                Assert.That(light, Is.Not.Null);
                light.Tick(false);
                Assert.That(camera.clearFlags, Is.EqualTo(CameraClearFlags.Skybox));
                Assert.That(sun.intensity, Is.LessThan(1f));
                Assert.That(sun.shadowStrength, Is.InRange(.5f, .67f));
                Assert.Greater(RenderSettings.ambientEquatorColor.maxColorComponent,
                    RenderSettings.ambientSkyColor.maxColorComponent);
                Assert.That(RenderSettings.ambientSkyColor.maxColorComponent, Is.LessThan(.8f));
                var original = RenderSettings.skybox.GetVector("_Zenith");
                var depth = RenderSettings.skybox.GetVector("_Depth");
                Assert.That(depth, Is.Not.EqualTo(RenderSettings.skybox.GetVector("_Horizon")));
                // 아래를 향한 편집 카메라도 밝은 하늘을 유지하되, 주야 테마의 밝기 차이를 지킨다.
                Assert.That(depth.z, Is.GreaterThan(.85f));
                Assert.That(depth.y, Is.GreaterThan(.58f));
                light.Tick(false, CourseTheme.Candy);
                Assert.That(sun.intensity, Is.LessThan(.48f));
                Assert.That(RenderSettings.skybox.GetVector("_Depth"), Is.Not.EqualTo(depth));
                Assert.That(RenderSettings.ambientSkyColor.maxColorComponent, Is.LessThan(.5f));
                Assert.That(RenderSettings.fogEndDistance, Is.GreaterThanOrEqualTo(250f));
                foreach (var theme in new[] { CourseTheme.Candy, CourseTheme.Scrap, CourseTheme.Bubble, CourseTheme.Express })
                {
                    light.Tick(false, theme);
                    // 150m 너머의 하부 경로가 선형 안개에 1/3 이상 가려지지 않게 한다.
                    Assert.That(Mathf.InverseLerp(RenderSettings.fogStartDistance, RenderSettings.fogEndDistance, 150),
                        Is.LessThan(1f / 3), theme.ToString());
                }
                light.Tick(false, CourseTheme.Midnight);
                Assert.That(RenderSettings.skybox.GetFloat("_Night"), Is.EqualTo(1f));
                Assert.That(RenderSettings.skybox.GetVector("_Depth").y, Is.LessThan(depth.y));
                Assert.That(RenderSettings.skybox.GetVector("_Zenith"), Is.Not.EqualTo(original));
                light.Tick(true);
                Assert.That(RenderSettings.skybox.GetFloat("_Night"), Is.EqualTo(0f));
                Assert.That(RenderSettings.skybox.GetVector("_Zenith"), Is.EqualTo(original));
                Assert.That(RenderSettings.fog, Is.False);
                light.Restore();
                Assert.That(sun.shadowStrength, Is.EqualTo(originalStrength).Within(.001f));
                Assert.Less(Vector4.Distance(originalFill, RenderSettings.ambientEquatorColor), .001f);
                Assert.That(RenderSettings.fog, Is.True);
                Assert.That(RenderSettings.fogColor, Is.EqualTo(oldMist));
                Assert.That(camera.clearFlags, Is.EqualTo(CameraClearFlags.SolidColor));
                Assert.That(RenderSettings.skybox, Is.Null);
            }
            finally
            {
                RenderSettings.sun = oldSun;
                RenderSettings.skybox = oldSky;
                RenderSettings.ambientMode = oldAmbient;
                RenderSettings.fog = oldFog;
                RenderSettings.fogMode = oldMode;
                Object.Destroy(camera.gameObject);
                Object.Destroy(sun.gameObject);
            }
        }
    }
}
#endif
