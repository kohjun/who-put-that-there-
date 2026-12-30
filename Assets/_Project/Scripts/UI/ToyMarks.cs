using UnityEngine;
using static WhoPutThatThere.MultiplayerHud;
using static WhoPutThatThere.ToyUi;

namespace WhoPutThatThere
{
    // 게임 모델의 쌍고리 태엽과 얼굴창을 기준으로 한 64 단위의 작은 표지들이다.
    internal readonly struct ToyMarks
    {
        private readonly float left, top, unit;

        private ToyMarks(Rect area)
        {
            left = area.x;
            top = area.y;
            unit = area.width / 64;
        }

        private void Block(float x, float y, float w, float h, float radius, Color color) =>
            Paint(new Rect(left + x * unit, top + y * unit, w * unit, h * unit), color, radius * unit);

        private void Dot(float x, float y, float radius, Color color) =>
            Block(x - radius, y - radius, radius * 2, radius * 2, radius, color);

        private void Robot(float x, float y, Color cap)
        {
            Block(x + 15, y + 1, 6, 10, 2, Ink);
            Dot(x + 18, y + 2, 5, Ink);
            Dot(x + 18, y + 2, 2.6f, Gold);
            Block(x, y + 7, 36, 29, 10, Ink);
            Block(x + 3, y + 10, 30, 23, 7, cap);
            Block(x + 5, y + 15, 26, 15, 5, Ink);
            Block(x + 11, y + 18, 4, 8, 2, Paper);
            Block(x + 21, y + 18, 4, 8, 2, Paper);
        }

        private void Clock()
        {
            Block(25, 1, 14, 12, 3, Ink);
            Block(20, 0, 24, 9, 4, Ink);
            Block(23, 2, 18, 4, 2, Coral);
            Dot(51, 17, 6, Ink);
            Dot(51, 17, 3, Gold);
            Dot(32, 36, 26, Ink);
            Dot(32, 36, 23, Gold);
            Dot(32, 36, 18, Ink);
            Dot(32, 36, 15, Paper);
            Block(30, 24, 4, 14, 2, Ink);
            Block(30, 34, 13, 4, 2, Ink);
            Dot(32, 36, 4, Ink);
            Dot(32, 36, 2, Coral);
        }

        // 공장용 스프링 압축기.
        private void Press()
        {
            Block(25, 7, 14, 44, 3, Ink);
            Block(28, 9, 8, 40, 3, Paper);
            for (int i = 0; i < 3; i++)
            {
                Block(17, 18 + i * 9, 30, 9, 4, Ink);
                Block(20, 20 + i * 9, 24, 4, 2, Gold);
            }
            Block(8, 4, 48, 16, 6, Ink);
            Block(11, 7, 42, 10, 4, Coral);
            Block(4, 43, 56, 17, 6, Ink);
            Block(7, 46, 50, 11, 4, Lilac);
            Block(12, 49, 10, 4, 2, Paper);
            Block(42, 49, 10, 4, 2, Paper);
        }

        private void Course()
        {
            Block(41, 3, 5, 32, 2, Ink);
            Block(42, 3, 20, 15, 4, Ink);
            Block(45, 6, 14, 9, 2, Coral);
            for (int i = 0; i < 3; i++)
            {
                float x = 3 + i * 18, y = 41 - i * 7;
                Block(x, y, 22, 18 + i * 7, 5, Ink);
                Block(x + 3, y + 3, 16, 12 + i * 7, 2, Blue);
                Block(x + 3, y + 3, 16, 7, 2, i == 2 ? Gold : Mint);
            }
        }

        private void Cup()
        {
            Block(20, 51, 24, 10, 3, Ink);
            Block(23, 54, 18, 4, 2, Gold);
            Block(28, 34, 8, 20, 1, Ink);
            Block(30, 37, 4, 14, 1, Apricot);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = 32 + side * 17;
                Dot(x, 20, 12, Ink);
                Dot(x, 20, 9, Gold);
                Dot(x, 20, 5, Ink);
            }
            Block(14, 4, 36, 37, 15, Ink);
            Block(17, 7, 30, 31, 13, Apricot);
            Block(17, 7, 30, 25, 10, Gold);
            Block(13, 4, 38, 9, 4, Ink);
            Block(16, 6, 32, 4, 2, Paper);
            Block(23, 16, 5, 11, 2, Paper);
        }

        internal static Rect ModeArea(Rect row, bool primary)
        {
            float span = primary ? 76 : 58;
            return new Rect(row.x + 55 - span * .5f, row.center.y - span * .5f - 2, span, span);
        }

        internal static void Mode(Rect row, int index)
        {
            if (Event.current.type != EventType.Repaint) return;
            var icon = new ToyMarks(ModeArea(row, index == 0));
            switch (index)
            {
                case 0:
                    icon.Robot(1, 9, Mint);
                    icon.Robot(27, 21, Coral);
                    break;
                case 1: icon.Clock(); break;
                case 2: icon.Press(); break;
                case 3: icon.Course(); break;
            }
        }

        // 낮은 채도의 배경 그래픽은 태엽과 손동작이 닿지 않는 양 가장자리에 둔다.
        private void CloudPuff()
        {
            Block(1, 29, 62, 21, 11, Cloud);
            Dot(22, 27, 14, Cloud);
            Dot(38, 29, 12, Cloud);
            Block(10, 32, 46, 11, 5, Paper);
        }

        private void Factory()
        {
            Color steel = new Color32(56, 127, 183, 255);
            Block(15, 4, 14, 34, 3, steel);
            Block(18, 5, 8, 28, 2, Paper);
            Block(18, 14, 8, 6, 1, Coral);
            Block(12, 1, 20, 9, 4, steel);
            Block(15, 3, 14, 4, 2, Mint);
            Block(6, 25, 49, 27, 5, steel);
            Block(9, 28, 43, 18, 3, Cloud);
            for (int i = 0; i < 3; ++i) Block(14 + 12 * i, 32, 8, 10, 3, Blue);
            Block(1, 44, 61, 14, 7, steel);
            Block(4, 47, 55, 8, 4, Well);
            for (int i = 0; i < 4; ++i) Dot(10 + 14 * i, 51, 3, Blue);
        }

        internal static void Skyline(Rect frame)
        {
            if (Event.current.type != EventType.Repaint) return;
            new ToyMarks(new Rect(frame.x + 20, frame.y + 145, 76, 76)).CloudPuff();
            new ToyMarks(new Rect(frame.xMax - 96, frame.y + 168, 63, 63)).CloudPuff();
            new ToyMarks(new Rect(frame.x + 18, frame.yMax - 119, 75, 75)).Factory();
            new ToyMarks(new Rect(frame.x + 16, frame.yMax - 164, 50, 50)).CloudPuff();
            new ToyMarks(new Rect(frame.xMax - 88, frame.yMax - 168, 65, 65)).Factory();
            new ToyMarks(new Rect(frame.xMax - 85, frame.yMax - 203, 40, 40)).CloudPuff();
        }

        // 종이 조각은 화면 전환 때 한 번만 내린다. 전역 난수와 경기 시계에 영향을 주지 않는다.
        internal static Rect Confetti(Rect scene, int index, float age)
        {
            float u = age / 2.4f + (index * 23 % 31) / 35f - .09f;
            if (u < 0 || u > 1 || age > 2.4f) return default;
            float spin = Mathf.Sin(index + age * 8);
            float x = 13 + index * 7 % 23 + spin * 5;
            float y = scene.y + 9 + u * (scene.height - 18);
            return new Rect(index % 2 == 0 ? scene.x + x : scene.xMax - x - 6,
                y - 4, 6, 3 + 7 * Mathf.Abs(spin));
        }

        internal static void Celebrate(Rect scene, float age)
        {
            if (Event.current.type != EventType.Repaint || age > 2.4f) return;
            for (int i = 0; i < 24; ++i)
            {
                var piece = Confetti(scene, i, age);
                if (piece.width <= 0) continue;
                int hue = i % 5;
                Paint(piece, hue == 0 ? Mint : hue == 1 ? Coral : hue == 2 ? Paper : hue == 3 ? Gold : Lilac, 1);
            }
        }

        internal static void Trophy(Rect icon)
        {
            if (Event.current.type == EventType.Repaint) new ToyMarks(icon).Cup();
        }

        internal static void Timer(Rect icon)
        {
            if (Event.current.type == EventType.Repaint) new ToyMarks(icon).Clock();
        }

        internal static void Coin(float x, float y, float r)
        {
            if (Event.current.type != EventType.Repaint) return;
            Paint(new Rect(x - r, y - r, r * 2, r * 2), Ink, r);
            Paint(new Rect(x - r + 2, y - r + 2, r * 2 - 4, r * 2 - 4), Gold, r);
            Paint(new Rect(x - r * .17f, y - r * .47f, r * .34f, r * .94f), Honey, 2);
        }
    }
}
