using UnityEngine;
using static WhoPutThatThere.MultiplayerHud;

namespace WhoPutThatThere
{
    // 대상 미리보기는 로컬 안내에만 쓴다. 실제 판정 결과는 호스트가 보내 준 대상의 기록만 사용한다.
    internal sealed class TrapActionHud
    {
        internal const float Left = 24, Top = 442, Width = 324, Height = 113;
        private CourseLayout map;
        private bool hasTraps;

        internal int Target(LocalMultiplayer game)
        {
            var room = game.Room;
            if (room.IsLab || room.State != RoomState.Racing || game.Spectating >= 0 || !game.Captured ||
                room.Count < 2 || !game.Practice || !game.Practice.Runner) return -1;
            int target = TrapInteraction.FindTarget(room, room.LocalSlot, room.SnapshotTick, true);
            return target >= 0 && NetworkRace.ClearPath(game.Practice.Runner,
                PlayerMotor.ToUnity(room.Players[target].Pose.Position)) ? target : -1;
        }

        // 한 주자가 도움을 준 직후 다른 함정에 걸릴 수도 있다. 방금 받은 조작을 우선 표시한다.
        internal static int Result(RoomSession room, int observer)
        {
            if ((uint)observer >= room.Players.Length) return -1;
            var watched = room.Players[observer];
            if (watched == null || watched.Done) return -1;
            int best = -1;
            for (int i = 0; i < room.Players.Length; ++i)
            {
                var target = room.Players[i];
                if (target == null || target.Done) continue;
                var contact = target.Contact;
                if (contact.Ticks <= 0 || (uint)contact.Actor >= room.Players.Length ||
                    room.Players[contact.Actor] == null) continue;
                if (i == observer) return i;
                if (contact.Actor == observer && (best < 0 || contact.Ticks > room.Players[best].Contact.Ticks))
                    best = i;
            }
            return best;
        }

        internal void Draw(MultiplayerHud ui, LocalMultiplayer game, float height, int target)
        {
            var room = game.Room;
            if (room.IsLab || room.Count < 2) return;
            if (map != room.Layout)
            {
                map = room.Layout;
                hasTraps = map != null && map.Tiles.Exists(t => t.IsTrap);
            }
            int me = game.Spectating >= 0 ? game.Spectating : room.LocalSlot;
            if ((uint)me >= room.Players.Length || room.Players[me] == null || room.Players[me].Done) return;

            // 순위표 아래와 화면 왼쪽 맨 아래를 사용해 중앙의 복귀·관전 안내를 가리지 않는다.
            const float top = Top;
            if (target >= 0)
            {
                var player = room.Players[target];
                if (player.Pose.TrapTicks == 0)
                {
                    BodyRow(ui, room, target, UiLanguage.T("F 또는 B 밀치기", "F or B  Push"));
                    return;
                }
                var kind = player.Pose.Trap;
                bool pushed = player.Pose.TrapPushed;
                ToyUi.Gauge(Left, top, Width, Height, Paper, 18);
                MatchHud.RunnerDot(40, top + 13, 16, player.Color);
                ui.Text(66, top + 5, 146, 30, ui.RosterName(target, player.Name), 18, Ink, true);
                ui.Text(218, top + 5, 114, 30, MapTrapText.Name(kind), 16, Muted, right: true);
                Action(ui, top + 36, Teal, UiLanguage.T("E 또는 Y", "E or Y"), MapTrapText.Rescue(kind));
                if (!pushed) Action(ui, top + 66, Danger, UiLanguage.T("F 또는 B", "F or B"), MapTrapText.Shove(kind));
                else ui.Text(40, top + 66, 292, 29,
                    UiLanguage.T("이미 밀린 방울은 구조만 가능", "Already pushed. Help only."), 16, Muted, true);
                // 호스트 스냅샷의 남은 시간을 보여 주며, 입력 가능 여부를 임의로 늘리지 않는다.
                float left = Mathf.Clamp01(player.Pose.TrapTicks / (float)MapTrapRules.Duration(kind));
                Panel(40, top + 99, 292, 4, Well, 2);
                Panel(40, top + 99, 292 * left, 4, Honey, 2);
                return;
            }

            int id = Result(room, me);
            if (id >= 0)
            {
                var effect = room.Players[id].Contact;
                var color = effect.Shove ? Danger : Teal;
                if (effect.BodyShove)
                {
                    bool received = id == me;
                    BodyRow(ui, room, received ? effect.Actor : id, received
                        ? UiLanguage.T("나를 밀침", "Pushed you") : UiLanguage.T("내가 밀침", "You pushed"));
                    return;
                }
                string action = effect.Shove ? MapTrapText.Shove(effect.Trap) : MapTrapText.Rescue(effect.Trap);
                ToyUi.Gauge(Left, top, Width, Height, Cloud, 18);
                Action(ui, top + 4, color, effect.Shove ? UiLanguage.T("방해", "Shove") : UiLanguage.T("구조", "Help"), action);
                Action(ui, top + 33, Muted, UiLanguage.T("행동한 사람", "By"), room.Players[effect.Actor].Name);
                Action(ui, top + 62, Muted, UiLanguage.T("대상", "Target"), room.Players[id].Name);
                Panel(40, top + 94, 292 * effect.Ticks / (float)TrapInteraction.SignalTicks, 4, color, 2);
                return;
            }
            if (game.Spectating >= 0 || !game.Captured || room.Players[me].Pose.TrapTicks > 0) return;
            int ticks = room.Players[me].ActionCooldown;
            if (ticks > 0)
            {
                ToyUi.Gauge(Left, top, Width, 48, Paper, 18);
                ui.Text(40, top + 9, 136, 30, UiLanguage.T("다시 준비 중", "Recharging"), 16, Muted, true);
                Panel(185, top + 22, 147, 4, Well, 2);
                Panel(185, top + 22, 147 * (1 - ticks / (float)TrapInteraction.ShoveCooldown), 4, Teal, 2);
                return;
            }
            if (!hasTraps) return;
            Panel(24, height - 72, 287, 48, Ink, 18);
            ui.Text(32, height - 72, 132, 48, UiLanguage.T("E 또는 Y  구조", "E or Y  Help"), 16, Mint);
            ui.Text(165, height - 72, 137, 48, UiLanguage.T("F 또는 B  방해", "F or B  Shove"), 16, Coral);
        }

        private static void BodyRow(MultiplayerHud ui, RoomSession room, int slot, string hint)
        {
            var player = room.Players[slot];
            ToyUi.Gauge(Left, Top, Width, 48, Paper, 18);
            MatchHud.RunnerDot(40, Top + 16, 16, player.Color);
            ui.Text(66, Top + 9, 146, 30, ui.RosterName(slot, player.Name), 18, Ink, true);
            ui.Text(218, Top + 9, 114, 30, hint, 16, Danger, right: true);
        }

        private static void Action(MultiplayerHud ui, float y, Color color, string key, string label)
        {
            ui.Text(40, y, 84, 29, key, 16, color, true);
            ui.Text(132, y, 202, 29, label, 18, color == Muted ? Ink : color, true);
        }
    }
}
