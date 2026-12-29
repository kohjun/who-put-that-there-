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
                Assert.That(docks.childCount, Is.EqualTo(6));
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
                Assert.That(horizon.gameObject.activeSelf || trim.gameObject.activeSelf, Is.False);
                launch.gameObject.SetActive(false);
                motion.Tick(2, false);
                Assert.That(horizon.gameObject.activeSelf, Is.True);
                Assert.That(docks.gameObject.activeSelf || trim.gameObject.activeSelf, Is.False);
                launch.gameObject.SetActive(true);
                motion.Tick(0, false);
                Assert.That(trim.gameObject.activeSelf && docks.gameObject.activeSelf, Is.True);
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
                light.Tick(true);
                Assert.That(RenderSettings.fog, Is.False);
                light.Restore();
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
