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
        private CourseTheme current;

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
            Quality(VisualBudget.Economy);
            VisualBudget.Changed += Quality;
        }

        private void Quality(bool economy)
        {
            if (sky) sky.SetFloat("_Economy", economy ? 1 : 0);
        }

        // 상단·중간·수평선은 sRGB 벡터로 전달하고 셰이더가 프로젝트 색 공간에 맞춰 변환한다.
        private void SetDistrict(CourseTheme theme)
        {
            (uint top, uint mid, uint horizon, uint sunTint, uint reflected) = theme switch
            {
                CourseTheme.Candy => (0xA768DFu, 0xFFADD0u, 0xFFF1DAu, 0xFFF0EAu, 0xF69CBDu),
                CourseTheme.Clockwork => (0x30337Fu, 0xC082B5u, 0xFFD392u, 0xFFDAABu, 0xB26A65u),
                CourseTheme.Bubble => (0x2265D5u, 0x3EDADCu, 0xDBFFF3u, 0xEDFFF6u, 0x4BC5C7u),
                CourseTheme.Midnight => (0x131539u, 0x39347Eu, 0x935CA7u, 0xB7DEFFu, 0xBD69A5u),
                CourseTheme.Express => (0x2575D3u, 0x77D2FFu, 0xFFFDF0u, 0xFFFAEDu, 0x76ACDFu),
                CourseTheme.Scrap => (0x63578Au, 0xF89264u, 0xFFE8A8u, 0xFFD09Au, 0xD37751u),
                _ => (0x2B63D9u, 0x52C2FEu, 0xDBF2FFu, 0xFFEDD1u, 0xCCA49Fu)
            };
            static Color Read(uint rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
            sky.SetVector("_Zenith", Read(top));
            sky.SetVector("_Middle", Read(mid));
            sky.SetVector("_Horizon", Read(horizon));
            sky.SetVector("_Depth", Color.Lerp(Color.black, Color.Lerp(Read(top), Read(mid), .45f),
                theme == CourseTheme.Midnight ? .56f : .77f));
            sky.SetFloat("_Night", theme == CourseTheme.Midnight ? 1 : 0);
            sun.color = Read(sunTint);
            // 상판에는 하늘빛과 직사광이 겹친다. 밝은 크림색 타일에서도 표식과 그림자가 남도록 한다.
            bool night = theme == CourseTheme.Midnight;
            bool factory = theme == CourseTheme.Sky;
            sun.intensity = night ? .74f : .43f;
            sun.shadowStrength = .76f;
            // 용광로와 만의 반사색은 아래쪽 조명으로만 넣어 상판 식별색과 그림자를 유지한다.
            Color bounce = theme switch
            {
                CourseTheme.Scrap => new Color32(255, 89, 43, 255),
                CourseTheme.Bubble => new Color32(47, 221, 213, 255),
                _ => Read(reflected)
            };
            bool liquid = theme == CourseTheme.Scrap || theme == CourseTheme.Bubble;
            RenderSettings.ambientGroundColor = Color.Lerp(Color.black, bounce, night || liquid ? .82f : .66f);
            Color ambient = factory ? new Color32(185, 220, 255, 255) :
                Color.Lerp(Read(mid), Color.white, .38f);
            RenderSettings.ambientSkyColor = Color.Lerp(Color.black, ambient, factory ? .41f : night ? .82f : .39f);
            Color fill = factory ? new Color32(149, 188, 232, 255) :
                Color.Lerp(Read(horizon), Read(top), .43f);
            RenderSettings.ambientEquatorColor = Color.Lerp(Color.black, fill, night ? .92f : .76f);
            // 긴 내리막과 밝은 하늘에서는 원거리까지 다음 발판과 배경이 섞이지 않게 한다.
            bool bright = theme == CourseTheme.Candy || theme == CourseTheme.Scrap ||
                theme == CourseTheme.Bubble || theme == CourseTheme.Express;
            RenderSettings.fogColor = factory ? new Color32(187, 227, 251, 255) :
                bright ? Color.Lerp(Read(horizon), Read(top), .18f) : Read(horizon);
            RenderSettings.fogStartDistance = factory ? 36 : bright ? 72 : 40;
            RenderSettings.fogEndDistance = factory ? 212 : bright ? 340 : 250;
        }

        public void Tick(bool building, CourseTheme theme = CourseTheme.Sky)
        {
            if (!lens || !sun || scene != SceneManager.GetActiveScene()) return;
            if (!active || current != theme)
            {
                active = true;
                current = theme;
                lens.clearFlags = CameraClearFlags.Skybox;
                RenderSettings.skybox = sky;
                SetDistrict(theme);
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
            VisualBudget.Changed -= Quality;
            Object.Destroy(sky);
        }
    }
}
