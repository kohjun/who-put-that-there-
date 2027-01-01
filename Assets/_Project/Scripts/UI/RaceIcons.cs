using UnityEngine;
using static WhoPutThatThere.MultiplayerHud;

namespace WhoPutThatThere
{
    // 같은 시계와 태엽 로봇, 체크기를 경기·상점·도움말에서 재사용한다.
    internal static class RaceIcons
    {
        private const int Size = 128;
        private const int Steps = 720;
        private static Texture2D runner, flag, ring;
        private static ushort[] phases;
        private static Color32[] pixels;
        private static int lastStep = -1;

        internal static float Fraction(double left, int duration) =>
            duration <= 0 ? 0 : Mathf.Clamp01((float)(left / duration));

        // 짧은 추격전으로 바뀌어도 분모는 원래 제한 시간이다. 양수인 마지막 한 칸은 만료 때 지운다.
        internal static int Step(float remaining01) =>
            Mathf.CeilToInt(Mathf.Clamp01(remaining01) * Steps);

        internal static void Timer(Rect area, float remaining01, bool urgent = false, bool chase = false)
        {
            if (Event.current.type != EventType.Repaint) return;
            float unit = Mathf.Min(area.width, area.height) / 80;
            float x = area.center.x, y = area.center.y + 5 * unit;
            Color face = urgent ? Danger : Ink;
            Color ink = urgent ? Paper : chase ? Gold : Mint;
            Panel(x - 6 * unit, y - 42 * unit, 12 * unit, 12 * unit, face, 2 * unit);
            Panel(x - 12 * unit, y - 45 * unit, 24 * unit, 8 * unit, Gold, 4 * unit);
            // 양쪽 누름쇠는 게이지 바깥에 둔다.
            for (int side = -1; side <= 1; side += 2)
                Panel(x + (side * 25 - 7) * unit, y - 32 * unit, 14 * unit, 14 * unit, Gold, 7 * unit);
            Panel(x - 35 * unit, y - 35 * unit, 70 * unit, 70 * unit, face, 35 * unit);
            // 시곗바늘과 호는 색각에 관계없이 잔여 비율을 보여 준다.
            Panel(x - 28 * unit, y - 28 * unit, 56 * unit, 56 * unit, urgent ? Ink : Muted, 28 * unit);
            int step = Step(remaining01);
            if (!ring) InitRing();
            if (step != lastStep)
            {
                for (int i = 0; i < phases.Length; ++i)
                    pixels[i].a = (byte)(phases[i] < step ? 255 : 0);
                ring.SetPixels32(pixels);
                ring.Apply(false, false);
                lastStep = step;
            }
            GUI.DrawTexture(new Rect(x - 29 * unit, y - 29 * unit, 58 * unit, 58 * unit),
                ring, ScaleMode.StretchToFill, true, 0, ink, 0, 0);
            Panel(x - 17 * unit, y - 17 * unit, 34 * unit, 34 * unit, face, 17 * unit);
            if (step == 0) return;
            float angle = step * (2 * Mathf.PI / Steps);
            float dx = Mathf.Sin(angle), dy = -Mathf.Cos(angle);
            // 바늘 끝과 중앙축. GUI.matrix를 회전시키지 않아 배율이 바뀌어도 시계의 중심을 지킨다.
            for (int i = 3; i <= 15; i += 3)
                Panel(x + (dx * i - 2.5f) * unit, y + (dy * i - 2.5f) * unit, 5 * unit, 5 * unit, Paper, 2.5f * unit);
            Panel(x - 5 * unit, y - 5 * unit, 10 * unit, 10 * unit, Gold, 5 * unit);
        }

        // 각 화소의 시계 방향 위치는 한 번만 계산한다. 비율이 같은 프레임에서는 전송하지 않는다.
        private static void InitRing()
        {
            ring = Texture("WPTT Timer");
            lastStep = -1;
            phases = new ushort[Size * Size];
            pixels = new Color32[Size * Size];
            for (int i = 0; i < phases.Length; i++)
            {
                float x = (i % Size + .5f) / Size - .5f, y = (i / Size + .5f) / Size - .5f;
                float phase = Mathf.Repeat(Mathf.Atan2(x, y) / (2 * Mathf.PI), 1);
                phases[i] = x*x + y*y <= .233f ? (ushort)(phase * Steps) : ushort.MaxValue;
                pixels[i] = new Color32(255, 255, 255, 0);
            }
        }

        private static Texture2D Texture(string name) => new Texture2D(Size, Size, TextureFormat.RGBA32, false)
        {
            name = name, hideFlags = HideFlags.HideAndDontSave, wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };

        internal static void Runner(Rect area)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (!runner) runner = Symbol(true);
            GUI.DrawTexture(area, runner, ScaleMode.ScaleToFit);
        }

        internal static void Flag(Rect area)
        {
            if (Event.current.type != EventType.Repaint) return;
            if (!flag) flag = Symbol(false);
            GUI.DrawTexture(area, flag, ScaleMode.ScaleToFit);
        }

        private static Texture2D Symbol(bool running)
        {
            var symbol = Texture(running ? "WPTT Runner" : "WPTT Finish");
            var data = new Color32[Size * Size];
            for (int i = 0; i < data.Length; ++i)
            {
                float x = (i % Size + .5f) * 40 / Size, y = 40 - (i / Size + .5f) * 40 / Size;
                data[i] = running ? Robot(x, y) : Checks(x, y);
            }
            symbol.SetPixels32(data);
            symbol.Apply(false, true);
            return symbol;
        }

        // 40 단위 원화. 로봇의 두 눈과 뒤에 달린 쌍고리, 질주 자세를 작게 남긴다.
        private static Color Robot(float x, float y)
        {
            if (Stroke(x, y, 24, 10, 24, 14, 1.45f) || Stroke(x, y, 31, 10, 31, 14, 1.45f)) return Ink;
            if (Stroke(x, y, 20, 12, 29, 12, 7.8f) || Stroke(x, y, 19, 21, 16, 26, 5) ||
                Stroke(x, y, 19, 26, 27, 26, 2.8f) || Stroke(x, y, 27, 26, 30, 34, 2.8f) ||
                Stroke(x, y, 16, 26, 10, 34, 2.8f) || Stroke(x, y, 10, 34, 5, 32, 2.8f) ||
                Stroke(x, y, 23, 21, 30, 23, 2.2f) || Stroke(x, y, 30, 23, 36, 19, 2.2f))
                return Mint;
            if (Stroke(x, y, 6, 14, 10, 18, 3.2f) || Stroke(x, y, 4, 21, 10, 18, 3.2f) ||
                Stroke(x, y, 10, 18, 14, 20, 1.5f)) return Gold;
            return Color.clear;
        }

        private static Color Checks(float x, float y)
        {
            x += (y - 20) * .14f;
            if (Stroke(x, y, 7, 5, 7, 36, 2.1f)) return Gold;
            if (x < 9 || x >= 36) return Color.clear;
            y += 1.6f * Mathf.Sin((x - 9) * .23f);
            if (y < 6 || y >= 26) return Color.clear;
            if (x > 34.7f || y < 7.3f || y > 24.7f) return Gold;
            return (((int)((x - 9) * 4 / 27) + (int)((y - 6) * 3 / 20)) & 1) == 0 ? Paper : Ink;
        }

        private static bool Stroke(float x, float y, float ax, float ay, float bx, float by, float radius)
        {
            float u = bx - ax, v = by - ay;
            x -= ax;
            y -= ay;
            float t = Mathf.Clamp01((x * u + y * v) / (u * u + v * v));
            x -= t * u;
            y -= t * v;
            return x * x + y * y <= radius * radius;
        }
    }
}
