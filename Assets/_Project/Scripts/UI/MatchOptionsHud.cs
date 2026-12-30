using static WhoPutThatThere.MultiplayerHud;
using Copy = WhoPutThatThere.MatchText;

namespace WhoPutThatThere
{
    // 대기실에서 여러 값을 바꿔도 '적용'을 누르는 순간에 한 번만 준비를 해제한다.
    internal sealed class MatchOptionsHud
    {
        private MatchOptions draft;
        private string shopHint, priorityHint;
        private bool hintsInEnglish;
        private readonly MultiplayerHud ui;
        internal MatchOptionsHud(MultiplayerHud owner, MatchOptions current)
        {
            ui = owner;
            draft = current;
        }

        internal bool Draw(RoomSession room)
        {
            ui.Text(48, 24, 250, 54, Copy.Settings, 32, Ink, true);
            if (ui.Button(340, 27, 172, 46, Copy.Standard, draft.Equals(MatchOptions.Default) ? Mint : Well))
                draft = MatchOptions.Default;
            if (ui.Button(526, 27, 255, 46, Copy.FinishPriority, draft.Equals(MatchOptions.FinishPriority) ? Mint : Well))
                draft = MatchOptions.FinishPriority;
            if (ui.Button(795, 27, 211, 46, Copy.Classic, draft.Equals(MatchOptions.Classic) ? Mint : Well))
                draft = MatchOptions.Classic;

            draft.UseCredits = Choice(103, Copy.Placement, Copy.Credits, Copy.Cards, draft.UseCredits);
            draft.Elimination = Choice(164, Copy.FallRule, Copy.Elimination, Copy.Respawn, draft.Elimination);
            draft.FinalBoost = Choice(225, Copy.LastMinute, Copy.Enabled, Copy.Disabled, draft.FinalBoost);

            draft.Rounds = Step(48, 304, Copy.Rounds, draft.Rounds, 1, RoomSession.MaxRounds, 1);
            draft.RaceSeconds = Step(536, 304, Copy.RaceTime, draft.RaceSeconds,
                MatchOptions.MinRaceSeconds, MatchOptions.MaxRaceSeconds, 30, true);
            draft.Credits = Step(48, 373, Copy.Budget, draft.Credits,
                MatchOptions.MinCredits, MatchOptions.MaxCredits, 1, false, draft.UseCredits);
            draft.BuildSeconds = Step(536, 373, Copy.BuildTime, draft.BuildSeconds,
                MatchOptions.MinBuildSeconds, MatchOptions.MaxBuildSeconds, 5, true);

            // 자동, 30~180초, 시간 유지 순서로 바꾼다. 남은 레이스 시간이 더 짧으면 연장하지 않는다.
            if (ui.Button(48, 441, 346, 40, Copy.Pursuit(draft, room.Layout), draft.ShortFinish ? Mint : Well))
            {
                bool next = !draft.ShortFinish || draft.FinishSeconds < MatchOptions.MaxFinishSeconds;
                draft.FinishSeconds = draft.ShortFinish && next ? draft.FinishSeconds + MatchOptions.FinishStep : 0;
                draft.ShortFinish = next;
            }
            if (ui.Button(408, 441, 280, 40, Copy.Recovery(draft),
                draft.RecoverySeconds > 0 ? Mint : Well, !draft.Elimination))
                draft.RecoverySeconds = (draft.RecoverySeconds + 1) % (MatchOptions.MaxRecoverySeconds + 1);
            if (ui.Button(702, 441, 304, 40, Copy.Combo(draft), draft.Combos ? Mint : Well))
            {
                if (!draft.Combos)
                {
                    draft.Combos = true;
                    draft.ComboSeconds = 1;
                }
                else if (draft.ComboSeconds == MatchOptions.MaxComboSeconds)
                {
                    draft.Combos = false;
                    draft.ComboSeconds = MatchOptions.Default.ComboSeconds;
                }
                else draft.ComboSeconds++;
            }
            Panel(48, 488, 958, 89, Well, 14);
            // 방장 설정 창에서만 해당 프로젝트의 점수 설정을 읽는다.
            if (shopHint == null || hintsInEnglish != UiLanguage.English)
            {
                hintsInEnglish = UiLanguage.English;
                string limits = Copy.HitLimits(room.Scores);
                shopHint = Copy.ShopRule + limits;
                priorityHint = Copy.FinishPriorityHint + limits;
            }
            ui.Text(68, 488, 918, 29, draft.Equals(MatchOptions.FinishPriority) ? priorityHint :
                draft.UseCredits ? shopHint : Copy.CardRule, 16, Ink, true);
            ui.Text(68, 517, 918, 29, draft.Elimination ? Copy.EliminationHint : Copy.RespawnHint, 16, Ink, true);
            ui.Text(68, 546, 918, 29, draft.FinalBoost ? Copy.Boost : Copy.NoBoost, 16, Ink, true);
            ui.Text(48, 585, 480, 28, Copy.TimeHint, 16, Ink, true);
            ui.Text(48, 613, 480, 29, Copy.OptionsHint, 16, Muted, true);
            if (ui.Button(551, 585, 210, 57, Copy.Cancel, Well)) return true;
            return ui.Button(776, 585, 230, 57, Copy.Apply, Gold, draft.Valid) && room.SetOptions(draft);
        }

        private bool Choice(float y, string title, string yes, string no, bool current)
        {
            ui.Text(48, y, 300, 47, title, 20, Ink, true);
            if (ui.Button(365, y, 312, 47, yes, current ? Mint : Well)) return true;
            if (ui.Button(694, y, 312, 47, no, current ? Well : Mint)) return false;
            return current;
        }

        private int Step(float x, float y, string title, int n, int min, int max, int delta,
            bool time = false, bool enabled = true)
        {
            ToyUi.Gauge(x, y, 470, 60, Well, 16, ui.Controls);
            ui.Text(x + 19, y, 204, 60, title, 18, enabled ? Ink : Muted, true);
            ui.Text(x + 284, y, 94, 60, !enabled ? Copy.None : time ? Copy.Remaining(n) : n.ToString(),
                20, enabled ? Ink : Muted, right: true);
            if (ui.Button(x + 227, y + 8, 50, 43, "-", Paper, enabled && n > min))
                return System.Math.Max(min, n - delta);
            if (ui.Button(x + 398, y + 8, 51, 43, "+", Paper, enabled && n < max))
                return System.Math.Min(max, n + delta);
            return n;
        }
    }
}
