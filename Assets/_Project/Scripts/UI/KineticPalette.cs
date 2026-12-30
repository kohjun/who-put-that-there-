using UnityEngine;
using static WhoPutThatThere.MultiplayerHud;

namespace WhoPutThatThere
{
    internal sealed partial class BuildHud
    {
        // 실제 주행과 같은 판정식을 도구함 안에서 미리 보여 준다. 편집 중인 물리 장면은 고정한다.
        private void DrawMotionGuide(WorkshopControls lab)
        {
            if (Event.current.type != EventType.Repaint) return;
            int count = 0;
            foreach (var tile in build.Room.Layout.Tiles)
                if (tile.IsKinetic) count++;
            Box(26, 258, 196, 203, Well, 13);
            Text(29, 265, 190, 27, UiLanguage.English ? $"Moving tiles   {count} / {CourseLayout.MaxKineticTiles}" :
                $"움직이는 지형    {count} / {CourseLayout.MaxKineticTiles}", 15, Gold);
            if (lab.Tool < 0)
            {
                Text(30, 302, 188, 31, UiLanguage.T("1~3으로 조각 선택", "Choose a tile with 1–3"), 15, Paper);
                Text(30, 344, 188, 30, UiLanguage.T("움직일 공간도 비워요", "Leave its path clear"), 14, Mint);
                Text(30, 377, 188, 30, UiLanguage.T("장치는 고정 지형 위에", "Devices on fixed tiles"), 14, Paper);
                Text(30, 420, 188, 30, UiLanguage.T("F5   주행으로 확인", "F5   Test the course"), 15, Gold);
                return;
            }
            var piece = lab.TileAt(lab.Tool);
            int turn = lab.BrushRotation;
            int tick = (int)(Time.unscaledTimeAsDouble * RoomSession.TickRate % int.MaxValue);
            var kind = new CourseTile { Kind = piece }.MotionKind;
            MotionIcon(kind, new Vector2(124, 337), 39, turn, tick);
            string detail = kind switch
            {
                KineticKind.Rotor => turn >= 2 ? UiLanguage.T("반시계 방향", "Counterclockwise") : UiLanguage.T("시계 방향", "Clockwise"),
                KineticKind.Train => turn % 2 == 0 ? UiLanguage.T("세로 왕복", "Along Z") : UiLanguage.T("가로 왕복", "Along X"),
                _ => UiLanguage.English ? $"Timing   {turn + 1} / 4" : $"시작 타이밍    {turn + 1} / 4"
            };
            Text(30, 381, 188, 25, detail, 15, Mint);
            Text(30, 408, 188, 23, WorkshopText.MotionAction(piece), 14, Paper);
            Text(30, 432, 188, 22, UiLanguage.T("F5   실제 주행", "F5   Test the course"), 13, Gold);
        }

        private static void MotionIcon(KineticKind kind, Vector2 center, float size, int turn, int tick)
        {
            var motion = new KineticMotion(kind, turn, tick);
            float angle = (turn * 90 + motion.Yaw) * Mathf.Deg2Rad;
            Vector2 axis = new Vector2(Mathf.Sin(angle), -Mathf.Cos(angle)) * size;
            if (kind == KineticKind.Rotor)
            {
                Line(center - axis * .84f, center + axis * .84f, Mint, size * .34f);
                Box(center.x - size * .41f, center.y - size * .41f, size * .82f, size * .82f, Gold, size * .41f);
                Box(center.x - size * .16f, center.y - size * .16f, size * .32f, size * .32f, Ink, size * .16f);
                Line(center + axis * .72f, center + axis * .85f, Paper, size * .26f);
            }
            else if (kind == KineticKind.Train)
            {
                var side = new Vector2(-axis.y, axis.x) * .14f;
                Line(center - axis + side, center + axis + side, Muted, size * .09f);
                Line(center - axis - side, center + axis - side, Muted, size * .09f);
                var car = center + axis * (motion.Travel / KineticMotion.TrainTravel * .6f);
                Line(car - axis * .24f, car + axis * .24f, Gold, size * .43f);
                Line(car, car + axis * .11f, Ink, size * .25f);
            }
            else
            {
                float top = center.y + size * (-.8f + 1.23f * motion.Failure);
                float x = center.x - size * .65f;
                Box(x, top, size * 1.3f, center.y + size * .86f - top, motion.Solid ? Mint : Muted, size * .1f);
                Box(x - size * .1f, top, size * 1.5f, size * .25f, motion.Warning || !motion.Solid ? Coral : Gold, size * .07f);
                for (int i = 0; i < 3 && top + (.61f + i * .38f) * size <= center.y + size * .86f; ++i)
                    Box(center.x - size * .4f, top + size * (.4f + i * .38f), size * .8f, size * .2f, Ink, size * .05f);
            }
        }
    }
}
