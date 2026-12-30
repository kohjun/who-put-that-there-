using UnityEngine;
using static WhoPutThatThere.MultiplayerHud;

namespace WhoPutThatThere
{
    internal sealed partial class BuildHud
    {
        // 42×34 도구함 칸에 들어가는 표식. 글꼴의 특수문자나 별도 아이콘 에셋에 의존하지 않는다.
        private static void TrapIcon(TileKind kind, Vector2 p)
        {
            void Stroke(float x, float y, float u, float v, Color c, float weight = 3) =>
                Line(p + new Vector2(x, y), p + new Vector2(u, v), c, weight);
            void Dot(float x, float y, float r, Color c) =>
                Box(p.x + x - r, p.y + y - r, r * 2, r * 2, c, r);
            switch (kind)
            {
                case TileKind.Taffy:
                    Stroke(-10, -7, 10, 7, Gold, 6);
                    Dot(-11, -7, 6, Coral); Dot(11, 7, 6, Coral); Dot(0, 0, 4, Paper);
                    break;
                case TileKind.ClockLock:
                    Dot(0, 0, 13, Gold); Dot(0, 0, 10, Ink);
                    Stroke(0, 1, 0, -7, Paper); Stroke(0, 0, 6, 4, Mint);
                    break;
                case TileKind.Bubble:
                    Dot(-3, 2, 12, Teal); Dot(-3, 2, 10, Mint);
                    Dot(-7, -2, 3, Paper); Dot(10, -9, 4, Teal);
                    break;
                case TileKind.Neon:
                    Stroke(5, -12, -6, 1, Teal, 5); Stroke(-6, 1, 6, -1, Ink, 4); Stroke(6, -1, -4, 12, Gold, 5);
                    break;
                case TileKind.Jet:
                    for (int i = -1; i <= 1; ++i) Stroke(-14, i * 7, 13 - 7 * Mathf.Abs(i), i * 7, i == 0 ? Gold : Teal);
                    Dot(9, -8, 4, Teal);
                    break;
                case TileKind.Magnet:
                    Dot(0, 1, 12, Coral); Dot(0, 1, 6, Well);
                    Box(p.x - 13, p.y - 12, 26, 13, Well, 1);
                    for (int i = -1; i <= 1; i += 2)
                    {
                        Stroke(9 * i, 2, 9 * i, -7, Coral, 6);
                        Stroke(9 * i, -6, 9 * i, -12, Teal, 6);
                    }
                    break;
                case TileKind.Downdraft:
                case TileKind.Geyser:
                    int sign = kind == TileKind.Geyser ? -1 : 1;
                    for (int i = 0; i < 2; i++)
                    {
                        int y = 11 - 12 * i;
                        Stroke(-11, sign * (y - 9), 0, sign * y, i == 0 ? Gold : Coral, 4);
                        Stroke(0, sign * y, 11, sign * (y - 9), i == 0 ? Gold : Coral, 4);
                    }
                    break;
                case TileKind.Popcorn:
                    Dot(-7, 0, 6, Gold); Dot(5, -1, 8, Paper); Dot(-1, -7, 6, Gold);
                    Box(p.x - 9, p.y + 3, 18, 10, Coral, 3); Stroke(0, 5, 0, 12, Paper);
                    break;
                case TileKind.Vortex:
                    for (int i = 1; i <= 21; ++i)
                    {
                        Vector2 Spiral(float t) => new Vector2(Mathf.Sin(t * .51f), Mathf.Cos(t * .51f)) * (.61f * t);
                        Line(p + Spiral(i - 1), p + Spiral(i), i < 10 ? Gold : Teal, 3);
                    }
                    break;
                case TileKind.Switch:
                    Stroke(-12, 11, -12, -11, Teal); Stroke(12, 11, 12, -11, Teal);
                    Stroke(-12, 8, 12, -8, Gold, 5); Dot(12, -8, 4, Paper);
                    break;
                case TileKind.Wreck:
                    Stroke(-10, -13, 5, 4, Ink, 3); Dot(6, 4, 10, Coral); Dot(3, 1, 3, Gold);
                    break;
            }
        }
    }
}
