using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace WhoPutThatThere
{
    // 생성된 기본 씬에만 적용하고 게임 종료, 씬 전환 시 해당 씬의 원래 설정을 보존한다.
    internal sealed class FactoryDaylight : System.IDisposable
    {
        private readonly Camera lens;
        private readonly Light sun;
        private readonly Scene scene;
        private readonly Material sky;
        private readonly Color high, mid, low, mist, key;
        private readonly float start, end, intensity, strength;
        private readonly bool fog;
        private bool active;

        public static FactoryDaylight Create(Camera lens, Transform course)
        {
            var sun = RenderSettings.sun;
            if (SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null ||
                !lens || lens.name != "RaceCamera" || lens.clearFlags != CameraClearFlags.SolidColor ||
                !sun || sun.name != "MorningSun" || sun.type != LightType.Directional ||
                sun.gameObject.scene != course.gameObject.scene || lens.gameObject.scene != course.gameObject.scene ||
                SceneManager.GetActiveScene() != course.gameObject.scene || RenderSettings.skybox ||
                RenderSettings.ambientMode != AmbientMode.Trilight || RenderSettings.fogMode != FogMode.Linear)
                return null;
            var shader = Resources.Load<Shader>("Factory/FactorySky");
            return shader && shader.isSupported ? new FactoryDaylight(lens, sun, shader) : null;
        }

        private FactoryDaylight(Camera lens, Light sun, Shader shader)
        {
            this.lens = lens;
            this.sun = sun;
            scene = lens.gameObject.scene;
            sky = new Material(shader) { name = "SkyFactoryMorning" };
            sky.SetVector("_SunDirection", -sun.transform.forward);
            high = RenderSettings.ambientSkyColor;
            mid = RenderSettings.ambientEquatorColor;
            low = RenderSettings.ambientGroundColor;
            mist = RenderSettings.fogColor;
            fog = RenderSettings.fog;
            start = RenderSettings.fogStartDistance;
            end = RenderSettings.fogEndDistance;
            key = sun.color;
            intensity = sun.intensity;
            strength = sun.shadowStrength;
        }

        public void Tick(bool building)
        {
            if (!lens || !sun || scene != SceneManager.GetActiveScene()) return;
            if (!active)
            {
                active = true;
                lens.clearFlags = CameraClearFlags.Skybox;
                RenderSettings.skybox = sky;
                RenderSettings.ambientSkyColor = new Color32(185, 220, 255, 255);
                RenderSettings.ambientEquatorColor = new Color32(149, 188, 232, 255);
                RenderSettings.ambientGroundColor = new Color32(204, 164, 159, 255);
                RenderSettings.fogColor = new Color32(187, 227, 251, 255);
                RenderSettings.fogStartDistance = 43;
                RenderSettings.fogEndDistance = 212;
                sun.color = new Color32(255, 237, 209, 255);
                sun.intensity = 1.22f;
                sun.shadowStrength = .76f;
            }
            // 자유 비행 중에는 멀리 줌아웃해도 설치 범위를 선명하게 유지한다.
            if (RenderSettings.fog != (fog && !building)) RenderSettings.fog = fog && !building;
        }

        public void Restore()
        {
            if (!active) return;
            active = false;
            if (lens) lens.clearFlags = CameraClearFlags.SolidColor;
            if (sun)
            {
                sun.color = key;
                sun.intensity = intensity;
                sun.shadowStrength = strength;
            }
            if (scene != SceneManager.GetActiveScene() || RenderSettings.skybox != sky) return;
            RenderSettings.skybox = null;
            RenderSettings.ambientSkyColor = high;
            RenderSettings.ambientEquatorColor = mid;
            RenderSettings.ambientGroundColor = low;
            RenderSettings.fogColor = mist;
            RenderSettings.fog = fog;
            RenderSettings.fogStartDistance = start;
            RenderSettings.fogEndDistance = end;
        }

        public void Dispose()
        {
            Restore();
            Object.Destroy(sky);
        }
    }
}
