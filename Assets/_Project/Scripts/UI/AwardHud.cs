using UnityEngine;
using static WhoPutThatThere.MultiplayerHud;

namespace WhoPutThatThere
{
    internal sealed partial class MatchHud
    {
        private int dismissedRace = -1;

        internal bool ShowAwards => room.Standings.Length != 0 &&
            AwardShow.Plays(room.State, room.Round, room.Options.Rounds, dismissedRace == room.RaceId);

        internal void ResetAwards() => dismissedRace = -1;

        private void DrawAwards(float w, float h)
        {
            float age = AwardShow.Age(room.Remaining);
            var scene = new Rect((w - 1280) / 2, (h - 720) / 2, 1280, 720);
            Panel(0, 0, w, h, Showroom.Sky, 0);
            ui.Stage.DrawAwards(scene);
            PaperStream(scene, age);
            int count = Mathf.Min(3, order.Length);
            for (int rank = count - 1; rank >= 0; rank--)
            {
                var plate = AwardShow.Plate(AwardShow.Position(rank, count, age), w, h);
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
