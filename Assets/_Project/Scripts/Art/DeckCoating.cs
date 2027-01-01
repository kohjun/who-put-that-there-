using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace WhoPutThatThere
{
    // URP Lit의 원래 그림자·안개 패스를 유지한다. 같은 테마를 다시 칠해도 인쇄와 요철은 한 벌뿐이다.
    internal sealed class DeckCoating : System.IDisposable
    {
        private const int Size = 128;
        internal static float PrintScale(CourseTheme theme) => theme == CourseTheme.Sky ? .5f : .625f;
        private readonly Dictionary<(CourseTheme, CourseProfile), (Texture2D print, Texture2D relief, Texture2D finish)> sheets = new();
        private readonly Dictionary<(CourseTheme, CourseProfile, Material), Material> enamel = new();
        private readonly Dictionary<(CourseTheme, CourseProfile, Material[]), Material[]> palettes = new();

        internal DeckCoating() => VisualBudget.Changed += Quality;

        internal static Shader Vinyl()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null) return null;
            var shader = Resources.Load<Shader>("Factory/BuoyVinyl");
            return shader && shader.isSupported ? shader : null;
        }

        private void Quality(bool economy)
        {
            int filter = Anisotropy(economy, SystemInfo.graphicsDeviceName);
            foreach (var sheet in sheets.Values)
            {
                sheet.print.anisoLevel = sheet.relief.anisoLevel = sheet.finish.anisoLevel = filter;
            }
            foreach (var paint in enamel.Values)
            {
                if (!paint) continue;
                Detail(paint, economy);
            }
        }

        internal Material[] Stamp(CourseTheme theme, Material[] source, CourseProfile profile = CourseProfile.Standard)
        {
            var key = (theme, profile, source);
            if (palettes.TryGetValue(key, out var old)) return old;
            // 아래 프레임과 화살표에는 상판 무늬를 쓰지 않는다.
            return palettes[key] = new[] { Stamp(theme, source[0], profile), source[1], source[2], source[3] };
        }

        internal Material Stamp(CourseTheme theme, Material source, CourseProfile profile = CourseProfile.Standard)
        {
            if (enamel.TryGetValue((theme, profile, source), out var old)) return old;
            var key = (theme, profile);
            if (!sheets.TryGetValue(key, out var surface)) sheets[key] = surface = Print(theme, profile);
            var paint = new Material(source) { name = "Stamped" + theme + source.name };
            if (theme == CourseTheme.Sky && FactoryPanels.TryDye(source, out var dye))
            {
                var vinyl = Vinyl();
                if (vinyl) paint.shader = vinyl;
                paint.SetColor("_BaseColor", dye);
            }
            paint.SetTexture("_BaseMap", surface.print);
            // 2.5m마다 반복하던 판을 넓혀 원거리에서 선이 모여 회색으로 보이지 않게 한다.
            float scale = PrintScale(theme);
            paint.SetTextureScale("_BaseMap", source.GetTextureScale("_BaseMap") * scale);
            paint.SetFloat("_Smoothness", theme switch
            {
                CourseTheme.Candy => .32f, CourseTheme.Clockwork => .56f, CourseTheme.Bubble => .64f,
                CourseTheme.Scrap => .33f, CourseTheme.Midnight => .59f, _ => .47f
            });
            paint.SetFloat("_Metallic", theme == CourseTheme.Clockwork ? .24f : theme == CourseTheme.Scrap ? .18f : .035f);
            // URP Lit은 금속도 맵을 쓸 때 _Metallic을 곱하지 않는다. 마스크 R에 재질별 값을 직접 기록한다.
            paint.SetTexture("_MetallicGlossMap", surface.finish);
            paint.SetTexture("_OcclusionMap", surface.finish);
            paint.SetFloat("_OcclusionStrength", .82f);
            Detail(paint, VisualBudget.Economy);
            paint.SetTexture("_BumpMap", surface.relief);
            paint.SetFloat("_BumpScale", theme == CourseTheme.Bubble ? .23f : .41f);
            return enamel[(theme, profile, source)] = paint;
        }

        private static void Detail(Material paint, bool economy)
        {
            if (economy)
            {
                paint.DisableKeyword("_NORMALMAP");
                paint.DisableKeyword("_METALLICSPECGLOSSMAP");
                paint.DisableKeyword("_OCCLUSIONMAP");
            }
            else
            {
                paint.EnableKeyword("_NORMALMAP");
                paint.EnableKeyword("_METALLICSPECGLOSSMAP");
                paint.EnableKeyword("_OCCLUSIONMAP");
            }
        }

        internal static int Anisotropy(bool economy, string device)
        {
            if (economy || string.IsNullOrEmpty(device)) return 0;
            // 소프트웨어 장치에서는 기울어진 면의 샘플 수가 급증할 수 있다.
            const System.StringComparison match = System.StringComparison.OrdinalIgnoreCase;
            return device.IndexOf("llvmpipe", match) >= 0 || device.IndexOf("softpipe", match) >= 0 ||
                device.IndexOf("SwiftShader", match) >= 0 || device.IndexOf("Basic Render", match) >= 0 ||
                device.IndexOf("Null", match) >= 0 ? 0 : 4;
        }

        private static Texture2D Sheet(string name, bool linear, Color32[] pixels)
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, true, linear)
            {
                name = name, filterMode = FilterMode.Trilinear, wrapMode = TextureWrapMode.Repeat,
                anisoLevel = Anisotropy(VisualBudget.Economy, SystemInfo.graphicsDeviceName)
            };
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }

        // 원판의 평균 잉크색을 유지하면서 명암만 약 1/3로 줄인다. 캐시에 처음 넣을 때만
        // 처리한다. 사용자 도색, 이륙선, 장치와 모서리 띠는 이 과정에 들어오지 않는다.
        internal static void SoftenPrint(Color32[] pixels)
        {
            int r = 0, g = 0, b = 0;
            foreach (var p in pixels) { r += p.r; g += p.g; b += p.b; }
            var paper = new Color32((byte)(r / pixels.Length), (byte)(g / pixels.Length),
                (byte)(b / pixels.Length), 255);
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = Color32.Lerp(paper, pixels[i], .34f);
        }

        // R 금속도, G 틈새 차폐, A 광택. 움푹 팬 곳은 빛을 덜 받고, 돌출된 테두리는 더 매끈하다.
        internal static Color32 Finish(CourseTheme theme, int height, int mean)
        {
            int seam = Mathf.Max(0, mean - height);
            int cavity = Mathf.Max(0, 126 - height);
            int alloy = theme == CourseTheme.Clockwork ? 62 : theme == CourseTheme.Scrap ? 46 : 9;
            int gloss = theme switch
            {
                CourseTheme.Bubble => 221, CourseTheme.Midnight => 214, CourseTheme.Candy => 174, _ => 193
            };
            return new Color32((byte)alloy, (byte)Mathf.Max(115, 255 - 3 * seam - 2 * cavity), 0,
                (byte)Mathf.Clamp(gloss + (height - 128) * 3 - seam, 78, 255));
        }

        private static (Texture2D, Texture2D, Texture2D) Print(CourseTheme theme, CourseProfile profile)
        {
            var color = new Color32[Size * Size];
            var normal = new Color32[color.Length];
            var finish = new Color32[color.Length];
            var relief = new byte[color.Length];
            for (int y = 0; y < Size; ++y)
            for (int x = 0; x < Size; ++x)
            {
                int i = y * Size + x;
                color[i] = DeckPrint.Sample(theme, profile, x, y, out relief[i]);
            }
            SoftenPrint(color);
            // 야시장과 과자 공장 등 색 잉크가 진한 무늬는 흰 바탕을 더 남긴다.
            // 상판의 안료를 두 번 곱해 탁해지거나 홈이 검은 선으로 보이지 않게 한다.
            if (theme is not (CourseTheme.Bubble or CourseTheme.Sky))
            {
                var paper = new Color32(255, 255, 255, 255);
                for (int i = 0; i < color.Length; ++i)
                {
                    color[i] = Color32.Lerp(color[i], paper, .45f);
                    relief[i] = (byte)(128 + (relief[i] - 128) / 2);
                }
            }
            // 안료와 분리한 높이 지도에서 경계를 넘으면 맞은편 픽셀을 읽는다. BC5·RGBA 모두에 맞춘 XYZ 법선.
            for (int y = 0; y < Size; ++y)
            for (int x = 0; x < Size; ++x)
            {
                int i = y * Size + x;
                int l = relief[y * Size + (x + Size - 1) % Size], r = relief[y * Size + (x + 1) % Size];
                int d = relief[(i + color.Length - Size) % color.Length], u = relief[(i + Size) % color.Length];
                finish[i] = Finish(theme, relief[i], (l + r + d + u) / 4);
                var n = new Vector3(l - r, d - u, 118).normalized;
                normal[i] = new Color32((byte)(128 + n.x * 127), (byte)(128 + n.y * 127), (byte)(128 + n.z * 127), 255);
            }
            return (Sheet(theme + "Imprint", false, color), Sheet(theme + "Relief", true, normal),
                Sheet(theme + "Finish", true, finish));
        }

        public void Dispose()
        {
            VisualBudget.Changed -= Quality;
            foreach (var paint in enamel.Values) Object.Destroy(paint);
            foreach (var pair in sheets.Values)
            {
                Object.Destroy(pair.print);
                Object.Destroy(pair.relief);
                Object.Destroy(pair.finish);
            }
            sheets.Clear();
            enamel.Clear();
            palettes.Clear();
        }
    }
}
