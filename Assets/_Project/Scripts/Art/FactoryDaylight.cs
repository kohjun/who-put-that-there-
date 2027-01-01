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
        private CourseProfile variant;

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

        // 저장맵의 이름이 달라져도 같은 기계·높이차·테마에서는 같은 하늘을 사용한다.
        // 상단·중간·수평선은 sRGB 벡터로 전달하고 셰이더에서 프로젝트 색 공간에 맞춘다.
        internal static (uint top, uint mid, uint horizon, uint sunTint, uint reflected) Palette(
            CourseTheme theme, CourseProfile profile) => (theme, profile) switch
        {
            (CourseTheme.Candy, CourseProfile.Sprint)      => (0x8B62FBu, 0xFF8BAFu, 0xFFE6C3u, 0xFFF6F1u, 0xFD91B7u),
            (CourseTheme.Candy, _)                        => (0x8D7FFFu, 0xF6ADFFu, 0xFFE9D7u, 0xFFF7F6u, 0xF0A0D3u),
            (CourseTheme.Clockwork, CourseProfile.Ascent) => (0x494FC9u, 0x75C9FDu, 0xFADFFFu, 0xFFF6EBu, 0x9CB0F9u),
            (CourseTheme.Clockwork, CourseProfile.Transit) => (0x226EDEu, 0x48CFF5u, 0xFFF3C5u, 0xFFF7DAu, 0x6BA7FDu),
            (CourseTheme.Clockwork, _)                    => (0x5C5BEBu, 0xF082CCu, 0xFFD8ABu, 0xFFEDD1u, 0xBC8CE4u),
            (CourseTheme.Bubble, _)                       => (0x4987F1u, 0xFAB0DDu, 0xFFE8D8u, 0xFFF5E9u, 0x9DB6EEu),
            (CourseTheme.Midnight, CourseProfile.Transit) => (0x2A1C92u, 0x7749DBu, 0xFF8EC5u, 0xC6E4FFu, 0xBC71FFu),
            (CourseTheme.Midnight, _)                     => (0x162173u, 0x3455CFu, 0xC19CFFu, 0xBBF4FFu, 0xD966D7u),
            (CourseTheme.Express, CourseProfile.Transit)  => (0x3456E9u, 0x81AEFEu, 0xFFE2CFu, 0xFFF3EEu, 0xA98DFAu),
            (CourseTheme.Express, _)                      => (0x2875ECu, 0x51C7FBu, 0xDEFAFFu, 0xFFF7E7u, 0x76BBFFu),
            (CourseTheme.Scrap, CourseProfile.Descent)    => (0x5C3BBBu, 0xF36FAEu, 0xFFB45Fu, 0xFFE2CCu, 0xFF666Eu),
            (CourseTheme.Scrap, _)                        => (0x904EDEu, 0xFF8E8Fu, 0xFFE7A5u, 0xFFF0D3u, 0xF77DA1u),
            _                                             => (0x2469D9u, 0x34C3FCu, 0xC7FCFFu, 0xFFF5E8u, 0x91B2F8u)
        };

        private void SetDistrict(CourseTheme theme, CourseProfile profile)
        {
            var (top, mid, horizon, sunTint, reflected) = Palette(theme, profile);
            static Color Read(uint rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
            sky.SetVector("_Zenith", Read(top));
            sky.SetVector("_Middle", Read(mid));
            sky.SetVector("_Horizon", Read(horizon));
            // 아래를 보는 편집 카메라와 하강 코스에서도 테마의 바탕색이 회색으로 죽지 않게 한다.
            var below = Color.Lerp(Read(top), Read(mid), .55f);
            sky.SetVector("_Depth", theme == CourseTheme.Midnight ?
                Color.Lerp(Color.black, below, .72f) : Color.Lerp(below, Read(horizon), .16f));
            sky.SetFloat("_Night", theme == CourseTheme.Midnight ? 1 : 0);
            // 키라이트는 부딪히는 면을, 환경광은 그늘 속 주자의 옆면을 담당한다.
            bool night = theme == CourseTheme.Midnight;
            bool factory = theme == CourseTheme.Sky;
            bool sugar = theme == CourseTheme.Candy;
            bool lagoon = theme == CourseTheme.Bubble;
            bool liquid = theme == CourseTheme.Scrap || lagoon;
            sky.SetFloat("_Lagoon", lagoon ? 1 : 0);
            sun.color = Color.Lerp(Read(sunTint), Color.white, night ? .12f : .19f);
            // 상판과 옆판의 밝기 차이는 주광으로 만들고, 그늘 속의 재질 색은 보조광으로 유지한다.
            sun.intensity = night ? .67f : sugar ? .47f : factory ? .52f : lagoon ? .51f : .54f;
            sun.shadowStrength = night ? .61f : lagoon ? .56f : .59f;

            Color bounce = Read(reflected);
            // 분홍 노을 아래에서도 착지면의 하늘색과 민트색을 구분하도록 천정광은 푸르게 유지한다.
            Color dome = lagoon ? new Color32(202, 218, 255, 255) :
                factory ? new Color32(186, 224, 255, 255) :
                Color.Lerp(Read(mid), new Color32(209, 226, 255, 255), night ? .42f : .71f);
            Color rim = lagoon ? new Color32(226, 211, 254, 255) :
                factory ? new Color32(194, 226, 255, 255) :
                Color.Lerp(Read(horizon), Read(top), night ? .36f : .22f);
            // 상판의 흰색이 날아가지 않도록 위쪽 광량만 제한한다. 노을·야간에도 옆면은 중립광을 보탠다.
            RenderSettings.ambientSkyColor = Indirect(dome, rim, night ? .56f : sugar ? .40f : .385f);
            RenderSettings.ambientEquatorColor = Indirect(Color.Lerp(rim, Color.white, .34f), dome, night ? .82f : .725f);
            RenderSettings.ambientGroundColor = Indirect(bounce, rim, night || liquid ? .65f : .56f);
            // 긴 내리막과 밝은 하늘에서는 원거리까지 다음 발판과 배경이 섞이지 않게 한다.
            bool bright = theme == CourseTheme.Candy || theme == CourseTheme.Scrap ||
                theme == CourseTheme.Bubble || theme == CourseTheme.Express;
            RenderSettings.fogColor = lagoon ? new Color32(242, 205, 233, 255) :
                factory ? new Color32(174, 235, 250, 255) :
                bright ? Color.Lerp(Read(horizon), Read(mid), .28f) : Read(horizon);
            RenderSettings.fogStartDistance = lagoon ? 20 : factory ? 32 : bright ? 48 : 38;
            RenderSettings.fogEndDistance = lagoon ? 420 : factory ? 325 : bright ? 388 : 365;
        }

        // 반구의 코사인 가중 평균. 중심색과 수평선 사이를 법선 높이로 보간하면
        // 중심 기여는 2∫₀¹ u² du = 2/3이다. RGB 혼합은 선형 공간, 강도는 기존 Unity 설정 단위다.
        internal static Color Indirect(Color pole, Color horizon, float strength)
        {
            var tint = Color.Lerp(pole.linear, horizon.linear, 1f / 3f).gamma;
            return Color.Lerp(Color.black, tint, strength);
        }

        public void Tick(bool building, CourseTheme theme = CourseTheme.Sky, CourseProfile profile = CourseProfile.Standard)
        {
            if (!lens || !sun || scene != SceneManager.GetActiveScene()) return;
            if (!active || current != theme || variant != profile)
            {
                active = true;
                current = theme;
                variant = profile;
                lens.clearFlags = CameraClearFlags.Skybox;
                RenderSettings.skybox = sky;
                SetDistrict(theme, profile);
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
