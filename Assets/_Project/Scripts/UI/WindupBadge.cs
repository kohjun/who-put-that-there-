using UnityEngine;
using static WhoPutThatThere.MultiplayerHud;

namespace WhoPutThatThere
{
    // 일시 정지된 타이틀에서도 움직이는 태엽 로봇. 별도 텍스처나 카메라가 필요 없다.
    internal static class WindupBadge
    {
        private static readonly Color Night = new Color32(20, 33, 65, 255);
        private static readonly Color Sky = new Color32(43, 103, 137, 255);
        private static readonly Color Orange = new Color32(243, 135, 59, 255);
        private static readonly Color Cheek = new Color32(255, 146, 128, 255);

        internal static void Draw(float x, float y)
        {
            if (Event.current.type != EventType.Repaint) return;
            Panel(x, y, 452, 540, Night, 23);
            x += 226;
            y += 276;
            Panel(x - 136, y - 136, 272, 272, Sky, 136);
            for (int i = -1; i <= 1; i += 2)
            {
                float side = x + i * 130;
                float level = y + i * 38;
                Panel(side - 51, level, 102, 23, Muted, 12);
                Panel(side - 19, level - 20, 43, 43, Muted, 22);
                Panel(side - 55, level + 31, 82, 6, Paper, 3);
                Spark(side - i * 27, y - 95, 9, Gold);
                Spark(side + 16, y + 88, 6, Mint);
            }
            Panel(x - 82, y + 99, 164, 15, Night, 8);
            float wave = Mathf.Sin(Time.unscaledTime * 2.8f);
            y += wave * 5;
            Panel(x - 6, y - 93, 12, 36, Orange, 5);
            for (int i = -1; i <= 1; i += 2)
            {
                // 쌍고리 태엽과 둥근 장갑, 부츠
                Panel(x + i * 16 - 19, y - 113, 38, 38, Gold, 19);
                Panel(x + i * 16 - 9, y - 103, 18, 18, Sky, 9);
                Panel(x + i * 23 - 17, y + 65, 34, 25, Paper, 10);
                Panel(x + i * 58 - 14, y + 33 + i * 6 * wave, 28, 33, Paper, 14);
            }
            Panel(x - 42, y + 8, 84, 67, Orange, 22);
            Panel(x - 38, y + 8, 76, 60, Gold, 20);
            Panel(x - 12, y + 40, 24, 24, Night, 12);
            Spark(x, y + 52, 8, Mint);
            Panel(x - 79, y - 34, 158, 41, Paper, 16);
            Panel(x - 71, y - 69, 142, 105, Orange, 31);
            Panel(x - 71, y - 69, 142, 97, Gold, 31);
            Panel(x - 42, y - 63, 51, 6, Paper, 3);
            Panel(x - 57, y - 48, 114, 65, Night, 24);
            float eye = Time.unscaledTime % 3.5f < .14f ? 4 : 24;
            for (int i = -1; i <= 1; i += 2)
            {
                Panel(x + i * 22 - 7, y - 19 - eye * .5f, 14, eye, Mint, 7);
                Panel(x + i * 35 - 7, y - 2, 14, 6, Cheek, 3);
            }
        }

        private static void Spark(float x, float y, float half, Color tint)
        {
            Panel(x - 2, y - half, 4, half * 2, tint, 2);
            Panel(x - half, y - 2, half * 2, 4, tint, 2);
        }
    }
}
