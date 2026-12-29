using static WhoPutThatThere.MultiplayerHud;
using Copy = WhoPutThatThere.MatchText;

namespace WhoPutThatThere
{
    // 대기실에서 여러 값을 바꿔도 '적용'을 누르는 순간에 한 번만 준비를 해제한다.
    internal sealed class MatchOptionsHud
    {
        private MatchOptions draft;
        private readonly MultiplayerHud ui;
        internal MatchOptionsHud(MultiplayerHud owner, MatchOptions current)
        {
            ui = owner;
            draft = current;
        }

        internal bool Draw(RoomSession room)
        {
            ui.Text(48, 24, 440, 54, Copy.Settings, 31, Paper, true);
            if (ui.Button(591, 27, 190, 46, Copy.Standard, Mint)) draft = MatchOptions.Default;
            if (ui.Button(795, 27, 211, 46, Copy.Classic, Gold)) draft = MatchOptions.Classic;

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

            if (ui.Button(48, 441, 470, 40, draft.ShortFinish ? "첫 완주 후 최대 90초" : "첫 완주 후 시간 유지",
                draft.ShortFinish ? Mint : Well)) draft.ShortFinish = !draft.ShortFinish;
            if (ui.Button(536, 441, 470, 40, draft.Combos ? "연속 타격 보너스 켬" : "연속 타격 보너스 끔",
                draft.Combos ? Mint : Well)) draft.Combos = !draft.Combos;
            Panel(48, 488, 958, 89, Well, 18);
            ui.Text(60, 488, 934, 29, draft.UseCredits ? Copy.ShopRule : Copy.CardRule, 16, Paper);
            ui.Text(60, 517, 934, 29, draft.Elimination ? Copy.EliminationHint : Copy.RespawnHint, 16, Paper);
            ui.Text(60, 546, 934, 29, draft.FinalBoost ? Copy.Boost : Copy.NoBoost, 16, Mint);
            ui.Text(48, 585, 480, 57, Copy.OptionsHint, 17, Gold, true);
            if (ui.Button(551, 585, 210, 57, Copy.Cancel, Well)) return true;
            return ui.Button(776, 585, 230, 57, Copy.Apply, Gold, draft.Valid) && room.SetOptions(draft);
        }

        private bool Choice(float y, string title, string yes, string no, bool current)
        {
            ui.Text(48, y, 300, 47, title, 19, Paper, true);
            if (ui.Button(365, y, 312, 47, yes, current ? Mint : Well)) return true;
            if (ui.Button(694, y, 312, 47, no, current ? Well : Mint)) return false;
            return current;
        }

        private int Step(float x, float y, string title, int n, int min, int max, int delta,
            bool time = false, bool enabled = true)
        {
            Panel(x, y, 470, 60, Well, 16);
            ui.Text(x + 19, y, 204, 60, title, 17, enabled ? Paper : Muted, true);
            ui.Text(x + 282, y, 109, 60, !enabled ? Copy.None : time ? Copy.Remaining(n) : n.ToString(), 22, Gold);
            if (ui.Button(x + 227, y + 8, 50, 43, "-", Mint, enabled && n > min))
                return System.Math.Max(min, n - delta);
            if (ui.Button(x + 398, y + 8, 51, 43, "+", Mint, enabled && n < max))
                return System.Math.Min(max, n + delta);
            return n;
        }
    }
}
