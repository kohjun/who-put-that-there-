using UnityEngine;
using static WhoPutThatThere.MultiplayerHud;

namespace WhoPutThatThere
{
    // 정산 시 숫자 문자열만 미리 만든다. 같은 프레임에 언어를 바꿔도 즉시 반영한다.
    internal readonly struct PrizeCard
    {
        internal readonly int Slot;
        private readonly PrizeKind kind;
        private readonly string korean, english;
        internal bool Present => kind != PrizeKind.None;
        internal string Result => UiLanguage.T(korean, english);

        internal PrizeCard(SpecialPrize prize)
        {
            Slot = prize.Slot;
            kind = prize.Kind;
            int value = prize.Value;
            (korean, english) = kind switch
            {
                PrizeKind.Comeback => ($"{value}명 추월", $"Passed {value}"),
                PrizeKind.Last or PrizeKind.First => ($"{value}등", $"#{value}"),
                PrizeKind.None => (null, null),
                _ => ($"{value}점", $"{value} pts")
            };
        }

        internal string Title => kind switch
        {
            PrizeKind.Traps => UiLanguage.T("함정왕", "Trap ace"),
            PrizeKind.Comeback => UiLanguage.T("역전상", "Comeback"),
            PrizeKind.Self => UiLanguage.T("자업자득상", "Self-trapped"),
            PrizeKind.Solo => UiLanguage.T("단독 완주", "Solo finish"),
            PrizeKind.First => UiLanguage.T("첫 완주", "First across"),
            PrizeKind.Last => UiLanguage.T("막차 탑승", "Last across"),
            _ => null
        };
    }

    internal sealed partial class MatchHud
    {
        private int dismissedRace = -1;

        internal bool ShowAwards => room.Standings.Length != 0 &&
            AwardShow.Plays(room.State, room.Round, room.Options.Rounds, dismissedRace == room.RaceId);

        internal void ResetAwards() => dismissedRace = -1;

        private void DrawAwards(float w, float h)
        {
            float age = ui.Stage.Shot.Age;
            var scene = new Rect((w - 1280) / 2, (h - 720) / 2, 1280, 720);
            Panel(0, 0, w, h, Showroom.Sky, 0);
            ui.Stage.DrawAwards(scene);
            PaperStream(scene, age);
            DrawPrize(scene, ui.Stage.FirstPrize, false, age);
            DrawPrize(scene, ui.Stage.SecondPrize, true, age);
            int count = Mathf.Min(3, order.Length);
            for (int rank = count - 1; rank >= 0; rank--)
            {
                var plate = ui.Stage.Shot.Plate(AwardShow.Position(rank, count, age), w, h);
                if (plate.yMax > scene.yMax - 80) continue;
                var row = rows[order[rank]];
                var colour = rank == 0 ? Gold : rank == 1 ? Cloud : new Color32(255, 173, 112, 255);
                float x = plate.x, y = plate.y;
                ToyUi.Gauge(x, y, plate.width, plate.height, colour, 19);
                ui.Text(x + 7, y + 5, 80, 69, ranks[rank], 32, Ink);
                ui.Text(x + 88, y + 5, 188, 38, row.Player.Name, 24, Ink);
                ui.Text(x + 88, y + 42, 188, 30, row.Total, 20, Ink);
            }
            float left = scene.x + 34, top = scene.y + 28;
            ToyUi.Gauge(left, top, 176, 57, Paper, 22);
            ToyMarks.Trophy(new Rect(left + 14, top + 8, 42, 42));
            ui.Text(left + 54, top, 110, 56, MatchText.Awards, 24, Ink);
            // 본인 순위를 상위 세 명 바깥에서도 바로 확인할 수 있다.
            ToyUi.Gauge(scene.xMax - 307, top, 273, 57, Paper, 22);
            ui.Text(scene.xMax - 300, top, 259, 56, personal, 20, Ink);
            float footer = scene.yMax - 72;
            ToyUi.Gauge(scene.center.x - 192, footer + 5, 384, 44, Ink, 16);
            ui.Text(scene.center.x - 188, footer + 5, 376, 42, next, 18, Paper);
            Panel(scene.center.x - 160, footer + 43, 320 * (1 - age / (float)RoomSession.ResultsDuration), 4, Mint, 2);

            // 1차 누름은 내 화면에만 작용한다. 다른 주자와 방장의 정산은 방해하지 않는다.
            if (ui.Button(scene.xMax - 234, footer, 200, 54, MatchText.Scores, Gold))
                dismissedRace = room.RaceId;
        }

        // 중앙의 우승컵과 두 명일 때 오른쪽으로 옮긴 컵 손잡이도 가리지 않는다.
        internal static Rect PrizePanel(Rect scene, bool right, float elapsed)
        {
            float y = scene.y + 105 + Mathf.SmoothStep(12, 0, elapsed / .14f);
            return new Rect(right ? scene.xMax - 338 : scene.x + 34, y, 304, 84);
        }

        private void DrawPrize(Rect scene, PrizeCard prize, bool right, float age)
        {
            float elapsed = age - (right ? 3.1f : 2.9f);
            if (!prize.Present || elapsed < 0) return;
            var player = room.Players[prize.Slot];
            if (player == null) return;
            var r = PrizePanel(scene, right, elapsed);
            Panel(r.x, r.y, r.width, r.height, Ink, 18);
            ui.Text(r.x + 17, r.y + 7, 151, 32, prize.Title, 20, Gold, true);
            ui.Text(r.x + 170, r.y + 7, 117, 32, prize.Result, 18, Mint, right: true);
            RunnerDot(r.x + 18, r.y + 50, 16, player.Color);
            ui.Text(r.x + 43, r.y + 39, 245, 36, player.Name, 22, Paper, true);
        }

        private static void PaperStream(Rect scene, float age)
        {
            if (Event.current.type != EventType.Repaint || age < 1.7f) return;
            // 양쪽 대포에서 발사한 종이 조각이 중앙의 컵과 주자 얼굴을 피하도록 한다.
            for (int i = 0; i < 94; i++)
            {
                float t = age - 1.7f - (i * 37 % 83) * .015f - (i % 4 == 0 ? 2.1f : 0);
                if (t < 0 || t > 3.2f) continue;
                float u = t / 3.2f;
                float spread = 96 + (i * 59 % 398);
                float dx = spread * (1 - Mathf.Exp(-2 * t)) + 28 * Mathf.Sin(t * 4 + i);
                float x = (i % 2 == 0 ? scene.x + dx : scene.xMax - dx);
                float y = scene.y + 625 - (2300 + i * 67 % 755) * u * (1-u) + 210 * u;
                if (y < scene.y + 4 || y > scene.yMax - 48) continue;
                int hue = i % 5;
                float spin = Mathf.Sin(i * 13 + t * 9);
                Panel(x, y, 4 + 10 * Mathf.Abs(spin), 15 - 7 * Mathf.Abs(spin),
                    hue == 0 ? Mint : hue == 1 ? Coral : hue == 2 ? Paper : hue == 3 ? Gold : ToyUi.Lilac, 2);
            }
        }
    }
}
