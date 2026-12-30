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
        private readonly Dictionary<(CourseTheme, CourseProfile), (Texture2D print, Texture2D relief)> sheets = new();
        private readonly Dictionary<(CourseTheme, CourseProfile, Material), Material> enamel = new();
        private readonly Dictionary<(CourseTheme, CourseProfile, Material[]), Material[]> palettes = new();

        internal DeckCoating() => VisualBudget.Changed += Quality;

        private void Quality(bool economy)
        {
            foreach (var paint in enamel.Values)
            {
                if (!paint) continue;
                if (economy) paint.DisableKeyword("_NORMALMAP");
                else paint.EnableKeyword("_NORMALMAP");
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
            if (VisualBudget.Economy) paint.DisableKeyword("_NORMALMAP");
            else paint.EnableKeyword("_NORMALMAP");
            paint.SetTexture("_BumpMap", surface.relief);
            paint.SetFloat("_BumpScale", .29f);
            return enamel[(theme, profile, source)] = paint;
        }

        private static Texture2D Sheet(string name, bool linear, Color32[] pixels)
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, true, linear)
            {
                // 세로면을 비스듬히 내려다볼 때 소프트웨어 렌더러의 타원 필터 범위가 급격히 커질 수 있다.
                // 두 밉 레벨의 보간과 재질 요철은 유지하고 샘플 수를 일정하게 둔다.
                name = name, filterMode = FilterMode.Trilinear, anisoLevel = 0, wrapMode = TextureWrapMode.Repeat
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

        private static (Texture2D, Texture2D) Print(CourseTheme theme, CourseProfile profile)
        {
            var color = new Color32[Size * Size];
            var normal = new Color32[color.Length];
            var relief = new byte[color.Length];
            for (int y = 0; y < Size; ++y)
            for (int x = 0; x < Size; ++x)
            {
                int i = y * Size + x;
                color[i] = DeckPrint.Sample(theme, profile, x, y, out relief[i]);
            }
            SoftenPrint(color);
            // 안료와 분리한 높이 지도에서 경계를 넘으면 맞은편 픽셀을 읽는다. BC5·RGBA 모두에 맞춘 XYZ 법선.
            for (int y = 0; y < Size; ++y)
            for (int x = 0; x < Size; ++x)
            {
                int i = y * Size + x;
                int l = relief[y * Size + (x + Size - 1) % Size], r = relief[y * Size + (x + 1) % Size];
                int d = relief[(i + color.Length - Size) % color.Length], u = relief[(i + Size) % color.Length];
                var n = new Vector3(l - r, d - u, 118).normalized;
                normal[i] = new Color32((byte)(128 + n.x * 127), (byte)(128 + n.y * 127), (byte)(128 + n.z * 127), 255);
            }
            return (Sheet(theme + "Imprint", false, color), Sheet(theme + "Relief", true, normal));
        }

        public void Dispose()
        {
            VisualBudget.Changed -= Quality;
            foreach (var paint in enamel.Values) Object.Destroy(paint);
            foreach (var pair in sheets.Values)
            {
                Object.Destroy(pair.print);
                if (pair.relief) Object.Destroy(pair.relief);
            }
            sheets.Clear();
            enamel.Clear();
            palettes.Clear();
        }
    }
}
