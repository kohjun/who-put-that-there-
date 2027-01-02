using UnityEngine;

namespace WhoPutThatThere
{
    // 128² 한 장에 맞춰 이음새가 이어지는 상판 원판을 만든다. 생성할 때만 실행한다.
    // 안료가 다른 부분까지 울퉁불퉁해지지 않도록 압인 깊이는 따로 보관한다.
    internal static class DeckPrint
    {
        internal static Color32 Sample(CourseTheme theme, CourseProfile profile, int x, int y, out byte relief)
        {
            // 주행 카메라 가까이 확대되는 곡선은 픽셀 안 네 지점의 면적을 평균한다.
            // 밉과 텍스처 크기는 고정한다. 마감 경계의 높이도 같은 위치에서 읽는다.
            if (theme is CourseTheme.Clockwork or CourseTheme.Bubble ||
                theme == CourseTheme.Candy && profile == CourseProfile.Sprint ||
                theme == CourseTheme.Scrap && profile == CourseProfile.Descent)
            {
                int r = 0, g = 0, b = 0, h = 0;
                for (int i = 0; i < 4; i++)
                {
                    float u = x + (i % 2 == 0 ? .25f : .75f);
                    float v = y + (i < 2 ? .25f : .75f);
                    var (ink, level) = theme switch
                    {
                        CourseTheme.Clockwork => Clock(u, v, profile),
                        CourseTheme.Bubble => Foam(u, v),
                        CourseTheme.Scrap => Furnace(u, v),
                        _ => Taffy(u, v)
                    };
                    r += ink >> 16;
                    g += (ink >> 8) & 255;
                    b += ink & 255;
                    h += level;
                }
                relief = (byte)((h + 2) / 4);
                return new Color32((byte)((r + 2) / 4), (byte)((g + 2) / 4), (byte)((b + 2) / 4), 255);
            }
            var (rgb, height) = theme switch
            {
                CourseTheme.Candy => Wafer(x, y),
                CourseTheme.Midnight when profile == CourseProfile.Transit => Roof(x, y),
                CourseTheme.Midnight => Circuit(x, y),
                CourseTheme.Express => Rail(x, y, profile == CourseProfile.Transit),
                CourseTheme.Scrap => Steel(x, y),
                _ => Glaze(x, y)
            };
            relief = (byte)height;
            return new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
        }

        private static int Sq(int n) => n * n;
        private static int Fold(int n) => Mathf.Min(n & 63, 63 - (n & 63));

        // 조립 라인의 네 모서리를 잘라 금색 고정 핀이 들어갈 자리를 남긴다.
        private static (int, int) Glaze(int x, int y)
        {
            int u = Fold(x), v = Fold(y);
            int seam = Mathf.Min(Mathf.Min(u, v), u + v - 6);
            if (seam < 0) return u + v < 4 ? (0xFFDE71, 124) : (0x8CD2FA, 115);
            if (seam == 0) return (0x99DAF6, 114);
            if (seam == 1) return (0xDAF8FF, 121);
            if (seam == 2) return (0xFFFFFF, 132);
            bool blue = (x < 64) == (y < 64);
            if (v == 5 && u > 23) return (0x93D8F0, 112);
            if (u is 6 or 7 && v is >= 12 and <= 17) return (0x80CFE1, 122);
            return (blue ? 0xD7EEFF : 0xF9FFFE, 128);
        }

        // 홈이 눌린 웨하스. 크림색 대각선에만 얕은 단차를 준다.
        private static (int, int) Wafer(int x, int y)
        {
            int a = (x + y) & 31, b = (x - y) & 31;
            int rim = Mathf.Min(Mathf.Min(a, 31 - a), Mathf.Min(b, 31 - b));
            if (rim < 3) return (0xFFFEE0, 151);
            if (rim < 6) return b < 6 || a > 25 ? (0xFFD697, 138) : (0xFFEDB3, 138);
            return rim == 6 ? (0xF0BE8A, 112) : (0xFFE2B4, 109);
        }

        private static (int, int) Taffy(float x, float y)
        {
            float stripe = Mathf.Repeat(x + y + 5 * Mathf.Sin(x * (Mathf.PI / 32)), 64);
            if (stripe < 3) return (0xFFD08D, 114);
            if (stripe < 8) return (0xFFFFFF, 136);
            if (stripe < 25) return (0xFF9FB7, 138);
            if (stripe < 30) return (0xFFBCC7, 126);
            return stripe < 34 ? (0xFFECBD, 112) : (0xFFFCF1, 132);
        }

        // 황동 다이얼, 나선 계단의 부챗살, 회전교의 바람개비를 같은 허브에서 가공한다.
        private static (int, int) Clock(float x, float y, CourseProfile profile)
        {
            float u = x - 64, v = y - 64;
            float rr = u*u + v*v;
            if (rr < 48) return (0xFFFDEA, 143);
            if (rr < 90) return (0xC07A44, 95);
            float turn = Mathf.Atan2(v, u) / (Mathf.PI * 2) + 1;
            if (profile == CourseProfile.Transit)
            {
                float vane = Mathf.Repeat(turn * 8 + rr * .00016f, 1);
                if (rr < 3180 && vane < .29f) return (vane < .07f ? 0x6EA6AE : 0x90E5D8, 118);
            }
            else if (profile == CourseProfile.Ascent)
            {
                float spoke = Mathf.Repeat(turn * 16, 1);
                if (rr < 3140 && spoke < .45f) return (spoke < .09f ? 0xDB8B73 : 0xFFDFC6, 119);
            }
            else
            {
                // 시계판의 12개 눈금과 여덟 개의 톱니.
                if (rr is > 1810 and < 2870 && Mathf.Repeat(turn * 12, 1) < .135f) return (0x995B3F, 112);
                if (rr is > 480 and < 1420 && (rr < 940 || Mathf.Repeat(turn * 8, 1) < .5f))
                    return (0xE08438, 141);
            }
            if (rr is > 3190 and < 3450) return (0xA45F37, 103);
            if (rr is >= 3450 and < 3780) return (0xFFFFF1, 143);
            return rr < 3190 ? (0xFFF5CF, 127) : (0xF2BD83, 118);
        }

        // 큰 기포와 위로 뜨는 물방울을 한 쌍으로 찍는다. 작은 무늬와 바탕의
        // 파도는 모두 128픽셀에서 이어지고 걸을 때 홈의 음영이 과장되지 않는다.
        private static (int, int) Foam(float x, float y)
        {
            float u = (x + (y < 64 ? 0 : 32)) % 64 - 29;
            float v = y % 64 - 28;
            float radius = Mathf.Sqrt(u * u + v * v);
            if (radius < 13)
            {
                int h = 128 + Mathf.RoundToInt(13 * Mathf.Cos(radius * Mathf.PI / 13));
                // 이중 물결 테두리와 초승달 모양의 볼록 인쇄. 바닥색을 곱해도 하이라이트를 남긴다.
                if (radius > 11) return (0x9BCBEC, h);
                if (radius > 8 && (u < -2 && v > 0 || v < -5 && u > 0)) return (0xFFFFFF, 149);
                return radius > 8 ? (0xD2F6FF, 133) : (0xE3FBFF, h);
            }
            if ((u - 14) * (u - 14) + (v - 12) * (v - 12) < 19) return (0xFFFFFF, 144);
            float swell = y + 9 * Mathf.Sin(x * (Mathf.PI / 64));
            return (Mathf.Repeat(swell, 64) < 19 ? 0xC5E8F7 : 0xF7FDFF, 128);
        }

        private static (int, int) Circuit(int x, int y)
        {
            int u = x & 63, v = (y + ((x >> 6) * 32)) & 63;
            int pad = Mathf.Min(Sq(u - 14) + Sq(v - 12), Sq(u - 48) + Sq(v - 50));
            if (pad < 17) return (0xFFFFFF, 145);
            if (pad < 49) return (0x605BBA, 110);
            bool line = v is >= 12 and <= 26 && Mathf.Abs(u - 14) <= 1 ||
                v is >= 26 and <= 50 && Mathf.Abs(u - v + 12) <= 1 ||
                u is >= 38 and <= 48 && Mathf.Abs(v - 50) <= 1;
            if (line) return (0x71F8FF, 138);
            return Fold(y) < 2 ? (0x817AC2, 98) : (0xE7DCFF, 126);
        }

        private static (int, int) Roof(int x, int y)
        {
            int u = Fold(x + (y / 32 % 2) * 32), v = Mathf.Min(y & 31, 31 - (y & 31));
            if (v < 1 || u < 1) return (0x6C7CA8, 90);
            if (v == 1 || u == 1) return (0xFAFFFF, 132);
            if (v > 10 && u is >= 9 and < 23) return (0xA9BBFA, 117);
            return (0xEAF3FF, 128);
        }

        private static (int, int) Rail(int x, int y, bool station)
        {
            int u = Fold(x);
            if (u <= 1) return (0x6B9BCC, 92);
            if (u == 2) return (0xFFFFFF, 144);
            if (station)
            {
                if (u < 8) return (0xFFBC4E, 130);
                if (u < 15) return Sq(u - 11) + Sq((y & 15) - 8) < 8 ? (0x477AA9, 152) : (0xC5D9EF, 128);
                return Fold(y) < 1 ? (0xAEC6D9, 114) : (0xFFFFFB, 128);
            }
            // 날개와 평행한 돌기와 환기구.
            if (u < 8 && y % 32 < 22) return (0x85DAFF, 144);
            if (u > 16 && y < 36 && (y & 7) < 3) return (0x6DA3CB, 102);
            return (x < 64 ? 0xAAE9FF : 0xF7FDFF, 128);
        }

        // 인접한 두 줄의 육각형 중 가까운 셀을 선택한다. 한 줄에서 잘라내면
        // 꼭짓점이 다음 줄과 맞물리지 않아 어두운 띠가 도로를 가로지른다.
        private static (int, int) Furnace(float x, float y)
        {
            float u = Mathf.Abs(x % 32 - 16);
            float v = Mathf.Abs((y + 16) % 64 - 32);
            float Edge(float a, float b) => Mathf.Max(a, .5f * a + .75f * b);
            float radius = Mathf.Min(Edge(u, v), Edge(16 - u, 32 - v));
            if (radius > 14.7f) return (0xE59755, 113);
            if (radius > 13.3f) return (0xFFDC95, 124);
            if (radius > 11.8f) return (0xFFFFDC, 138);
            return (0xFFF0BF, 129);
        }

        private static (int, int) Steel(int x, int y)
        {
            int a = (x & 31) - 16, b = (y & 31) - 16;
            if (((x ^ y) & 32) != 0) a = -a;
            if (Sq(a + b) * 9 + Sq(a - b) < 285)
                return a + b < 0 ? (0x91B1BC, 139) : (0xFFFFFF, 152);
            if (x < 2 || y < 2) return (0x657D99, 92);
            return Sq(x - 8) + Sq(y - 8) <= 18 ? (0xFFB547, 146) : (0xE3F2FA, 127);
        }
    }
}
