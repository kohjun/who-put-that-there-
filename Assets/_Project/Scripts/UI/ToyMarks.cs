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
            Block(x + 16, y + 1, 4, 10, 2, Ink);
            Dot(x + 18, y + 1, 4, Sea);
            Block(x, y + 7, 36, 29, 11, cap);
            Block(x + 7, y + 10, 10, 3, 1.5f, Paper);
            Block(x + 2, y + 18, 32, 17, 7, Ink);
            Block(x + 10, y + 22, 5, 9, 2.5f, Paper);
            Block(x + 21, y + 22, 5, 9, 2.5f, Paper);
        }

        private void Clock()
        {
            Block(25, 1, 14, 12, 3, Apricot);
            Block(20, 0, 24, 9, 4, Coral);
            Dot(13, 17, 6, Apricot);
            Dot(51, 17, 6, Apricot);
            Dot(32, 36, 26, Gold);
            Block(30, 20, 4, 18, 2, Ink);
            Block(30, 34, 16, 4, 2, Ink);
            Dot(32, 36, 4, Ink);
        }

        // 공장용 스프링 압축기.
        private void Press()
        {
            Block(26, 7, 12, 44, 3, Sea);
            for (int i = 0; i < 3; i++)
                Block(17, 20 + i * 9, 30, 6, 3, Gold);
            Block(8, 6, 48, 14, 6, Apricot);
            Block(8, 3, 48, 14, 6, Coral);
            Block(15, 6, 13, 3, 1.5f, Paper);
            Block(4, 46, 56, 14, 6, Blue);
            Block(12, 50, 10, 4, 2, Paper);
            Block(42, 50, 10, 4, 2, Paper);
        }

        private void Course()
        {
            Block(41, 3, 5, 32, 2, Sea);
            Block(42, 3, 20, 15, 4, Coral);
            for (int i = 0; i < 3; i++)
            {
                float x = 3 + i * 20, y = 41 - i * 7;
                Block(x, y, 17, 18 + i * 7, 4, Blue);
                Block(x, y, 17, 7, 3, i == 2 ? Gold : Mint);
            }
        }

        private void Cup()
        {
            Block(28, 34, 8, 20, 1, Apricot);
            Block(20, 51, 24, 10, 3, Gold);
            for (int side = -1; side <= 1; side += 2)
            {
                float x = 32 + side * 17;
                Dot(x, 20, 12, Apricot);
                Dot(x, 20, 6, Paper);
            }
            Block(14, 7, 36, 37, 15, Apricot);
            Block(14, 4, 36, 37, 15, Gold);
            Block(11, 3, 42, 8, 4, Apricot);
            Block(22, 15, 5, 12, 2, Paper);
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
            Block(15, 4, 14, 34, 3, Paper);
            Block(15, 14, 14, 6, 1, Coral);
            Block(12, 1, 20, 9, 4, Sea);
            Block(6, 25, 49, 27, 5, Cloud);
            for (int i = 0; i < 3; ++i) Block(14 + 12 * i, 32, 8, 10, 3, Blue);
            Block(1, 44, 61, 14, 7, Well);
            for (int i = 0; i < 4; ++i) Dot(10 + 14 * i, 51, 3, Blue);
        }

        // 코스 밖의 열기구를 홈에서도 같은 두 줄의 고정끈과 작은 곤돌라로 알아보게 한다.
        private void Balloon(Color canopy)
        {
            Block(22, 36, 4, 18, 2, Blue);
            Block(38, 36, 4, 18, 2, Blue);
            Block(21, 50, 22, 11, 5, Sea);
            Block(19, 48, 26, 6, 3, Gold);
            Dot(32, 24, 22, canopy);
            Block(22, 2, 20, 44, 10, Paper);
            Block(28, 2, 8, 44, 4, canopy);
        }

        // 중앙은 캐릭터, 오른쪽은 모드 선택에 비워 둔다. 시간에 따라 움직이는 것은 구름뿐이다.
        internal static void Skyline(float w, float h, Rect frame)
        {
            if (Event.current.type != EventType.Repaint) return;
            float drift = VisualBudget.Economy ? 0 : Mathf.Sin(Time.unscaledTime * .34f) * 14;
            float bank = frame.yMax + 22;
            float horizon = Mathf.Lerp(bank, h, .46f);
            Paint(new Rect(0, horizon, w, h - horizon), Cloud, 0);
            // 화면 비율이 달라져도 아래쪽 구름과 발판 사이 여백을 유지한다.
            for (int i = 0; i * 152 < w + 156; ++i)
            {
                float radius = 103 + 13 * (i % 3);
                float y = Mathf.Max(bank - 6, horizon - 56 - (i * 29 % 45));
                float x = 152 * i - radius + drift;
                Paint(new Rect(x, y, radius * 2, radius * 2), Cloud, radius);
            }
            float side = Mathf.Min(frame.x + 54, 220);
            new ToyMarks(new Rect(-side * .1f, frame.y + 94, side, side)).CloudPuff();
            // 출발 고리를 가리지 않도록 전경 장식은 미리보기 바깥에 둔다.
            if (frame.x >= 114)
            {
                new ToyMarks(new Rect(frame.x - 108, frame.y + 30, 86, 86)).Balloon(Coral);
                new ToyMarks(new Rect(w - frame.x + 20, frame.y + 128, 72, 72)).Balloon(Gold);
            }
            new ToyMarks(new Rect(w - 97 + drift, frame.y + 200, 165, 165)).CloudPuff();
            new ToyMarks(new Rect(-23, bank - 208, side, side)).Factory();
            new ToyMarks(new Rect(9 + drift, bank - 270, 86, 86)).CloudPuff();
            new ToyMarks(new Rect(w - 108, bank - 120, 121, 121)).Factory();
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
            Paint(new Rect(x - r, y - r, r * 2, r * 2), Gold, r);
            Paint(new Rect(x - r * .17f, y - r * .47f, r * .34f, r * .94f), Honey, 2);
        }
    }
}
