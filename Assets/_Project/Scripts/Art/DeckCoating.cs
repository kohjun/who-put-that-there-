using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace WhoPutThatThere
{
    // URP Lit의 원래 그림자·안개 패스를 유지한다. 같은 테마를 다시 칠해도 인쇄와 요철은 한 벌뿐이다.
    internal sealed class DeckCoating : System.IDisposable
    {
        private const int Size = 128;
        private readonly Dictionary<CourseTheme, (Texture2D print, Texture2D relief)> sheets = new();
        private readonly Dictionary<(CourseTheme, Material), Material> enamel = new();
        private readonly Dictionary<(CourseTheme, Material[]), Material[]> palettes = new();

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

        internal Material[] Stamp(CourseTheme theme, Material[] source)
        {
            var key = (theme, source);
            if (palettes.TryGetValue(key, out var old)) return old;
            // 아래 프레임과 화살표에는 상판 무늬를 쓰지 않는다.
            return palettes[key] = new[] { Stamp(theme, source[0]), source[1], source[2], source[3] };
        }

        internal Material Stamp(CourseTheme theme, Material source)
        {
            if (enamel.TryGetValue((theme, source), out var old)) return old;
            if (!sheets.TryGetValue(theme, out var surface)) sheets[theme] = surface = Print(theme);
            var paint = new Material(source) { name = "Stamped" + theme + source.name };
            paint.SetTexture("_BaseMap", surface.print);
            paint.SetFloat("_Smoothness", theme switch
            {
                CourseTheme.Candy => .32f, CourseTheme.Clockwork => .56f, CourseTheme.Bubble => .64f,
                CourseTheme.Scrap => .33f, CourseTheme.Midnight => .59f, _ => .47f
            });
            paint.SetFloat("_Metallic", theme == CourseTheme.Clockwork ? .24f : theme == CourseTheme.Scrap ? .18f : .035f);
            if (VisualBudget.Economy) paint.DisableKeyword("_NORMALMAP");
            else paint.EnableKeyword("_NORMALMAP");
            paint.SetTexture("_BumpMap", surface.relief);
            paint.SetFloat("_BumpScale", .67f);
            return enamel[(theme, source)] = paint;
        }

        private static Texture2D Sheet(string name, bool linear, Color32[] pixels)
        {
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, true, linear)
            {
                // 세로면을 비스듬히 내려다볼 때 소프트웨어 렌더러의 타원 필터 범위가 급격히 커질 수 있다.
                // 두 밉 레벨의 보간과 재질 요철은 유지하고 샘플 수를 일정하게 둔다.
                name = name, filterMode = FilterMode.Trilinear, anisoLevel = 1, wrapMode = TextureWrapMode.Repeat
            };
            texture.SetPixels32(pixels);
            texture.Apply(true, true);
            return texture;
        }

        private static (Texture2D, Texture2D) Print(CourseTheme theme)
        {
            var color = new Color32[Size * Size];
            var normal = new Color32[color.Length];
            for (int y = 0; y < Size; ++y)
            for (int x = 0; x < Size; ++x)
            {
                int i = y * Size + x;
                int ink = Ink(theme, x, y);
                color[i] = new Color32((byte)ink, (byte)ink, (byte)ink, 255);
            }
            // 인쇄의 명암을 높이로 삼고 주기 경계에서 반대편을 읽는다. BC5·RGBA 모두에 맞춘 XYZ 법선.
            for (int y = 0; y < Size; ++y)
            for (int x = 0; x < Size; ++x)
            {
                int i = y * Size + x;
                int l = color[y * Size + (x + Size - 1) % Size].r, r = color[y * Size + (x + 1) % Size].r;
                int d = color[(i + color.Length - Size) % color.Length].r, u = color[(i + Size) % color.Length].r;
                var n = new Vector3(l - r, d - u, 92).normalized;
                normal[i] = new Color32((byte)(128 + n.x * 127), (byte)(128 + n.y * 127), (byte)(128 + n.z * 127), 255);
            }
            return (Sheet(theme + "Imprint", false, color), Sheet(theme + "Relief", true, normal));
        }

        private static int Ink(CourseTheme theme, int x, int y)
        {
            // 전역 난수와 무관한 사출 입자. 과자를 제외한 조립판은 홈과 빛나는 단차를 한 쌍으로 둔다.
            int i = x + Size * y;
            int grain = unchecked((i * 1664525 + i * i * 1013) >> 16) & 5;
            int a = x & 63, b = y & 63;
            int dx = Mathf.Min(a, 63 - a), dy = Mathf.Min(b, 63 - b);
            int rivet = (dx - 5) * (dx - 5) + (dy - 5) * (dy - 5);
            int seam = Mathf.Min(dx, dy);
            switch (theme)
            {
                case CourseTheme.Candy:
                    int px = (x + (y / 32 % 2) * 16) % 32 - 16, py = y % 32 - 16;
                    if (px * px + py * py < 11) return 199 + py * 3;
                    return 238 + grain * 2;
                case CourseTheme.Clockwork:
                    int ring = (a - 32) * (a - 32) + (b - 32) * (b - 32);
                    if (ring >= 490 && ring < 552 || ring <= 20) return 209 + grain;
                    if (ring >= 552 && ring < 605) return 255;
                    if (dx == 0 || dy == 0) return 220;
                    return 232 + grain + (y * 31 % 9);
                case CourseTheme.Bubble:
                    int u = (x + (y / 32 % 2) * 32) % 64 - 32;
                    int shell = (y + u * u / 40) % 32;
                    return shell < 2 ? 219 : shell < 5 ? 255 : 238 + grain;
                case CourseTheme.Midnight:
                    if (rivet < 6 || a == 12 && b < 39 || b == 38 && a >= 12 && a < 34) return 253;
                    if (seam == 0) return 198;
                    return 232 + grain;
                case CourseTheme.Express:
                    if (dx == 0 || y < 2) return 198;
                    if (dx == 1 || y == 2) return 254;
                    return a > 18 && a < 46 && y < 24 && y > 7 && y % 5 <= 1 ? 215 : 239 + grain;
                case CourseTheme.Scrap:
                    int rib = ((a + b) & 15) - 8, cross = ((a - b) & 15) - 8;
                    if (rib * rib * 8 + cross * cross < 35) return rib < 0 ? 202 : 252;
                    return seam == 0 ? 187 : 228 + grain * 2;
                default:
                    if (rivet <= 4) return 196;
                    if (rivet <= 9) return 255;
                    return seam == 0 ? 217 : seam == 1 ? 255 : 239 + grain;
            }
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
