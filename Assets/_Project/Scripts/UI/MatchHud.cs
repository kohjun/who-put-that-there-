using UnityEngine;
using static WhoPutThatThere.MultiplayerHud;
using Copy = WhoPutThatThere.MatchText;

namespace WhoPutThatThere
{
    // 호스트가 보낸 결과를 표시한다. 점수와 탈락 귀속을 화면에서 다시 계산하지 않는다.
    internal sealed partial class MatchHud
    {
        internal static readonly Color SelectedRow = Color.Lerp(Paper, Gold, .36f);
        private static readonly Color MyRow = Color.Lerp(Paper, Mint, .36f);

        // 흰 카드에서만 크림색 외장 표식의 명도를 조금 낮춘다.
        internal static void RunnerDot(float x, float y, float size, int color)
        {
            var tint = RunnerColors.Get(color);
            if (tint.r > .9f && tint.g > .9f && tint.b > .9f) tint = Color.Lerp(tint, Muted, .28f);
            Panel(x, y, size, size, tint, size * .5f);
        }

        private sealed class Row
        {
            public RoomPlayer Player;
            public int Score, Points, Finish, Device, Hits;
            public bool Eliminated, TimedOut;
            public string Total, Change, HitChange, State, Cause, Summary;
        }

        private readonly MultiplayerHud ui;
        private readonly LocalMultiplayer game;
        private readonly RoomSession room;
        private readonly Row[] rows = new Row[RoomSession.Capacity];
        private readonly string[] ranks = new string[RoomSession.Capacity];
        private readonly string[] breakdown = new string[Copy.BreakdownLabels.Length];
        private readonly int[] events = new int[3];
        private readonly float[] eventExpiry = new float[3];
        private int eventCount;
        private int[] order;
        private int measuredRace = -1;
        private string connection;
        private float measureAfter;
        private bool tied;
        private ReportHud report;
        private int inspected = -1;
        internal bool InspectingReport => report != null;
        internal void CloseReport() => report = null;
        private readonly RecoveryStatus recovery = new RecoveryStatus();
        private int protectionSeconds, chaseSeconds, retries = -1;
        private string protection, retryCount, countdownHint;
        private int? retryHeight;
        private float rewardUntil, stageStart;
        private int lastHits;
        private string reward;
        private bool english;
        private readonly RoomPlayer[] leaders = new RoomPlayer[3];
        private int raceId = -1, round = -1, seconds = -1;
        private RoomState state;
        private string clock, next, progress, points, title, roundText, personal;

        internal MatchHud(MultiplayerHud ui, LocalMultiplayer game)
        {
            this.ui = ui;
            this.game = game;
            room = game.Room;
            RefreshLabels();
        }

        private void RefreshLabels()
        {
            english = UiLanguage.English;
            for (int i = 0; i < ranks.Length; ++i) ranks[i] = Copy.RankLabel(i + 1);
            protectionSeconds = retries = -1;
        }

        // 매 프레임 바뀌지 않는 문자열과 순위 배열은 상태 변경 때만 갱신한다.
        private void Refresh()
        {
            bool languageChanged = english != UiLanguage.English;
            if (languageChanged)
            {
                RefreshLabels();
                measuredRace = -1;
            }
            bool reset = languageChanged || raceId != room.RaceId || round != room.Round ||
                rows[room.LocalSlot]?.Player != room.Players[room.LocalSlot];
            bool changed = reset || state != room.State || order != room.Standings;
            if (reset)
            {
                inspected = -1;
                eventCount = 0;
                lastHits = languageChanged ? room.Players[room.LocalSlot].HitPoints : 0;
                rewardUntil = 0;
                chaseSeconds = room.Options.FinishLimit(room.Layout);
                countdownHint = room.EliminationRace ? Copy.EliminationHint :
                    RecoveryStatus.HasCheckpoint(room.Layout) ? Copy.RetryAtCheckpoint : Copy.RetryAtStart;
            }
            var runner = room.Players[room.LocalSlot];
            if (runner.HitPoints > lastHits)
            {
                reward = Copy.HitReward(runner.HitPoints - lastHits);
                rewardUntil = Time.unscaledTime + 1.6f;
                lastHits = runner.HitPoints;
            }
            int remaining = Mathf.Max(0, Mathf.CeilToInt((float)room.Remaining));
            if (changed || seconds != remaining)
            {
                seconds = remaining;
                clock = room.State == RoomState.Countdown ? Mathf.Max(1, seconds).ToString() : Copy.Remaining(seconds);
                if (room.State == RoomState.RoundResult)
                    next = room.Round == room.Options.Rounds ? Copy.FinalIn(seconds) : Copy.Next(seconds);
            }
            if (state != room.State || raceId != room.RaceId) stageStart = Time.unscaledTime;
            raceId = room.RaceId;
            round = room.Round;
            state = room.State;
            int active = 0;
            for (int i = 0; i < rows.Length; ++i)
            {
                var player = room.Players[i];
                var previous = rows[i];
                if (player == null)
                {
                    if (previous != null) changed = true;
                    rows[i] = null;
                    continue;
                }
                if (!player.Done) active++;
                if (!reset && previous != null && previous.Player == player && previous.Score == player.Score && previous.Hits == player.HitPoints &&
                    previous.Points == player.RoundScore && previous.Finish == player.FinishPlace &&
                    previous.Device == player.EliminatedBy && previous.Eliminated == player.Eliminated &&
                    previous.TimedOut == player.TimedOut) continue;

                changed = true;
                if (player.Done && state == RoomState.Racing &&
                    (reset || previous == null || (!previous.Eliminated && previous.Finish == 0)))
                {
                    for (int j = events.Length - 1; j > 0; --j)
                    {
                        events[j] = events[j - 1];
                        eventExpiry[j] = eventExpiry[j - 1];
                    }
                    events[0] = i;
                    eventExpiry[0] = Time.unscaledTime + 7;
                    eventCount = Mathf.Min(events.Length, eventCount + 1);
                }
                rows[i] = new Row
                {
                    Player = player, Score = player.Score, Hits = player.HitPoints, Points = player.RoundScore,
                    Finish = player.FinishPlace, Device = player.EliminatedBy, Eliminated = player.Eliminated,
                    TimedOut = player.TimedOut,
                    Total = player.Score.ToString(), Change = player.RoundScore.ToString("+0;-0;0"),
                    HitChange = player.HitPoints.ToString("+0;-0;0"),
                    State = player.TimedOut ? Copy.TimedOut : player.Eliminated ? Copy.Eliminated :
                        player.FinishPlace > 0 ? Copy.Finish(player.FinishPlace) : Copy.Racing
                };
            }
            if (!changed) return;
            order = room.Standings;
            progress = Copy.Progress(active, room.FinishCount);
            points = Copy.Score(runner.Score, runner.HitPoints);
            roundText = Copy.Round(round, room.Options.Rounds);
            title = state == RoomState.FinalResult ? Copy.Final :
                state == RoomState.RoundResult ? Copy.Result(round) : Copy.Tab;
            tied = false;
            for (int i = 0; i < order.Length; i++)
            {
                int slot = order[i];
                var row = rows[slot];
                if (i > 0 && row.Score == rows[order[i - 1]].Score) tied = true;
                if (slot == room.LocalSlot) personal = Copy.PersonalRank(i + 1, row.Score);
                if (state is RoomState.RoundResult or RoomState.FinalResult)
                    row.Summary = Copy.RunnerScore(row.Player.Breakdown);
                row.Cause = row.TimedOut ? Copy.TimeEnded : row.Eliminated ? Copy.Fall : Copy.None;
                if (!row.Eliminated || (uint)row.Device >= room.Devices.Count) continue;
                var device = room.Devices[row.Device];
                string owner = device.Owner < 0 ? WorkshopText.Neutral : device.Owner == slot ? Copy.Self : room.Players[device.Owner]?.Name ?? Copy.Departed;
                row.Cause = Copy.Cause(owner, BuildText.Names[(int)device.Kind]);
            }
            if (state != RoomState.RoundResult && state != RoomState.FinalResult) return;
            // 참가자의 Inspector 설정과 관계없이 방장이 전송한 정산값을 그대로 사용한다.
            if (!Inspect(inspected)) Inspect(room.LocalSlot);
        }

        internal System.Collections.Generic.IReadOnlyList<string> Breakdown => breakdown;

        internal bool Inspect(int slot)
        {
            if (room.State is not (RoomState.RoundResult or RoomState.FinalResult) ||
                (uint)slot >= room.Players.Length || room.Players[slot] == null) return false;
            inspected = slot;
            var score = room.Players[slot].Breakdown;
            breakdown[0] = score.Base.ToString("+0;-0;0");
            breakdown[1] = score.Hit.ToString("+0;-0;0");
            breakdown[2] = score.Trap.ToString("+0;-0;0");
            breakdown[3] = score.Leader.ToString("+0;-0;0");
            breakdown[4] = score.Solo.ToString("+0;-0;0");
            breakdown[5] = score.Self.ToString("+0;-0;0");
            breakdown[6] = score.Total.ToString("+0;-0;0");
            return true;
        }

        internal void DrawRace(float w, float h)
        {
            if (room.LocalSlot < 0 || room.Players[room.LocalSlot] == null) return;
            Refresh();
            if (Application.isFocused && ControllerInput.Board)
            {
                DrawBoard(w, h);
                return;
            }

            var local = rows[room.LocalSlot];
            bool live = state == RoomState.Racing && !local.Player.Done;
            int place = live ? RaceOrder.Position(room, room.LocalSlot) : local.Finish;
            ToyUi.Gauge(24, 22, 324, live ? 111 : 76, Paper, 21);
            bool ranked = place > 0 && place <= ranks.Length;
            if (ranked)
            {
                Panel(32, 29, 82, 62, place == 1 ? Gold : Mint, 15);
                ui.Text(32, 26, 82, 41, ranks[place - 1], 32, Ink);
                ui.Text(32, 67, 82, 24, live ? Copy.Live : Copy.Finished, 16, Ink);
            }
            float playerX = ranked ? 126 : 42;
            RunnerDot(playerX, 39, 16, local.Player.Color);
            ui.Text(playerX + 24, 29, 309 - playerX, 34, local.Player.Name, 20, Ink, true);
            ui.Text(playerX, 63, 333 - playerX, 28, points, 16, Teal, true);
            if (live)
            {
                Panel(32, 97, 308, 29, Cloud, 13);
                DrawRecovery(w, h, local.Player);
            }
            ToyUi.Gauge(w - 288, 22, 264, 76, Paper, 21);
            ui.Text(w - 288, 25, 264, 32, roundText, 20, Ink);
            ui.Text(w - 288, 56, 264, 25, progress, 16, Muted);
            int rounds = room.Options.Rounds;
            float step = 212f / rounds;
            for (int i = 0; i < rounds; ++i)
                Panel(w - 260 + step * i, 84, step - 4, 5, i == round - 1 ? Gold : i < round ? Teal : Well, 3);

            if (state == RoomState.Countdown)
            {
                float mid = w * .5f, y = 94;
                float pulse = 60 + 5 * Mathf.Repeat((float)room.Remaining, 1);
                ToyUi.Gauge(mid - pulse, y - pulse, pulse * 2, pulse * 2, Gold, pulse);
                ui.Text(mid - 58, y - 52, 116, 78, clock, 64, Ink);
                ui.Text(mid - 58, y + 22, 116, 26, Copy.Ready, 18, Ink);
                ToyUi.Gauge(mid - 288, h - 122, 576, 40, Cloud, 17);
                ui.Text(mid - 288, h - 122, 576, 40, countdownHint, 18, Ink);
            }
            else
            {
                DrawClock(w * .5f);
                DrawLog(w);
                if (room.Count > 1 && h >= 600) DrawLeaders();
                if (Time.unscaledTime < rewardUntil)
                {
                    float rise = 1 - Mathf.Clamp01((rewardUntil - Time.unscaledTime) * 2);
                    float y = 392 - rise * 12;
                    float bounce = 4 * Mathf.Sin(Mathf.Min(1, (rewardUntil - Time.unscaledTime) * 3) * Mathf.PI);
                    ToyUi.Gauge(24, y, 182 + bounce * 2, 40, Gold, 16);
                    ui.Text(24, y, 182 + bounce * 2, 40, reward, 18 + Mathf.RoundToInt(bounce), Ink);
                }
                if (live && (room.BoostActive || CheerPad.Affects(room.CheerTick, game.DeviceTick,
                    game.Practice.Course.Spawn, game.Practice.Runner.transform.position)))
                {
                    ToyUi.Gauge(w / 2 - 230, 154, 460, 36, MyRow, 15);
                    ui.Text(w / 2 - 230, 154, 460, 36, room.BoostActive ? Copy.Boost : Copy.Cheer, 18, Teal);
                }
                if (local.Player.Done) DrawSpectator(w, h, local.State);
                if (!game.Captured && !local.Player.Done)
                {
                    ToyUi.Gauge(w / 2 - 142, 106, 284, 36, Gold, 18);
                    ui.Text(w / 2 - 142, 106, 284, 36, MultiplayerText.Resume, 16, Ink);
                }
            }
            Panel(w / 2 - 306, h - 72, 612, 48, Ink, 20);
            ui.Text(w / 2 - 306, h - 72, 612, 48, room.IsHost ? Copy.HostKeys : Copy.Keys, 16, Paper);
        }

        // 완주자는 호스트가 확정한 순위로, 주행 중인 사람은 코스 진행 축 기준으로 표시한다.
        private void DrawLeaders()
        {
            if (Event.current.type != EventType.Repaint) return;
            System.Array.Clear(leaders, 0, leaders.Length);
            for (int i = 0; i < room.Players.Length; ++i)
            {
                int position = RaceOrder.Position(room, i);
                if (position >= 1 && position <= 3) leaders[position - 1] = room.Players[i];
            }
            int visible = 0;
            for (int i = 0; i < leaders.Length; ++i)
            {
                var leader = leaders[i];
                if (leader == null) continue;
                float y = 248 + 38 * visible++;
                bool self = room.Players[room.LocalSlot] == leader;
                ToyUi.Gauge(24, y, 240, 34, self ? Mint : Paper, 17);
                ui.Text(28, y, 44, 34, ranks[i], 18, Ink);
                RunnerDot(76, y + 10, 14, leader.Color);
                ui.Text(98, y, 154, 34, leader.Name, 16, Ink, true);
            }
        }

        private void DrawClock(float mid)
        {
            // 첫 완주 뒤에는 방장이 적용한 추격 제한을 기준으로 눈금을 바꾼다.
            bool chase = chaseSeconds > 0 && room.FinishCount > 0;
            int limit = chase ? chaseSeconds : room.Options.RaceSeconds;
            float fraction = Mathf.Clamp01((float)room.Remaining / limit);
            var tones = ClockColors(seconds, chase);
            ToyUi.Gauge(mid - 142, 22, 284, 76, tones.face, 25);
            ToyMarks.Timer(new Rect(mid - 122, 38, 32, 32));
            ui.Text(mid - 84, 29, 94, 48, chase ? Copy.LastChase : Copy.RaceClock, 16, tones.accent);
            ui.Text(mid + 10, 26, 107, 51, clock, 34, Paper, right: true);
            Panel(mid - 116, 79, 232, 6, Muted, 3);
            if (fraction > 0) Panel(mid - 116, 79, 232 * fraction, 6, tones.accent, 3);
        }

        // 추격전과 마지막 열 초를 구분한다. 깜빡임과 레이아웃 변화 없이 숫자를 유지한다.
        internal static (Color face, Color accent) ClockColors(int remaining, bool chase) =>
            remaining <= 10 ? (Danger, Paper) : (Ink, chase ? Gold : Mint);

        internal void DrawRecovery(float w, float h, RoomPlayer runner)
        {
            if (room.EliminationRace)
            {
                ui.Text(40, 97, 292, 29, Copy.DropOut, 16, Danger);
                return;
            }
            int duration = room.IsMatch ? room.Options.RecoverySeconds * RoomSession.TickRate : RoomSession.RecoveryTicks;
            recovery.Refresh(runner, room.RaceId, room.SnapshotTick, duration, room.Layout);
            if (runner.Respawns != retries || retryHeight != recovery.Height)
            {
                retries = runner.Respawns;
                retryHeight = recovery.Height;
                retryCount = Copy.RespawnCount(retries, retryHeight);
            }
            string checkpoint = recovery.AtCheckpoint ? Copy.SavedPoint : Copy.StartPoint;
            if (room.IsLab)
                ui.TrialPair(new TrialLayout(w, h).Recovery, retryCount, checkpoint, Cloud);
            else
            {
                if (!room.IsMatch) ToyUi.Gauge(24, 106, 324, 49, Paper, 17);
                int top = room.IsMatch ? 97 : 106;
                int height = room.IsMatch ? 29 : 44;
                ui.Text(44, top, 122, height, checkpoint, 16, Teal, true);
                ui.Text(170, top, 158, height, retryCount, 16, Ink, right: true);
            }

            if (recovery.SecondsLeft != protectionSeconds)
            {
                protectionSeconds = recovery.SecondsLeft;
                protection = protectionSeconds > 0 ? Copy.Protection(protectionSeconds) : null;
            }
            string notice = recovery.Message switch
            {
                RecoveryStatus.Notice.Saved => Copy.Checkpoint,
                RecoveryStatus.Notice.Start => Copy.ReturnStart,
                RecoveryStatus.Notice.Checkpoint => Copy.ReturnPoint,
                _ => null
            };
            if (notice == null && protection == null) return;
            bool both = notice != null && protection != null;
            float span = both ? 452 : 250;
            float x = (w - span) * .5f, y = h - (room.IsLab ? 161 : 137);
            ToyUi.Gauge(x, y, span, 48, Paper, 17);
            if (notice != null) ui.Text(x, y, both ? 232 : span, 48, notice, 18, Teal);
            if (protection == null) return;
            float start = both ? x + 232 : x;
            float size = both ? 220 : span;
            ui.Text(start, y + 1, size, 32, protection, 18, Honey);
            Panel(start + 22, y + 35, size - 44, 5, Well, 3);
            Panel(start + 22, y + 35, (size - 44) * recovery.Fraction, 5, Honey, 3);
        }

        private void DrawLog(float width)
        {
            int visible = 0;
            for (int i = 0; i < eventCount; ++i)
            {
                var row = rows[events[i]];
                if (row == null || Time.unscaledTime >= eventExpiry[i]) continue;
                float x = width - 345, y = 112 + 65 * visible++;
                bool detail = row.Cause != Copy.None;
                ToyUi.Gauge(x, y, 321, detail ? 57 : 33, Paper, 14);
                ui.Text(x + 14, y, 189, 30, row.Player.Name, 16, Ink, true);
                ui.Text(x + 203, y, 111, 30, row.State, 16, row.Eliminated ? Danger : Teal);
                if (detail) ui.Text(x + 14, y + 30, 295, 25, row.Cause, 16, Muted, true);
            }
        }

        internal void DrawSpectator(float w, float h, string outcome)
        {
            var target = (uint)game.Spectating < room.Players.Length ? room.Players[game.Spectating] : null;
            float y = h - 157;
            if (game.FinishCamera)
            {
                ToyUi.Gauge(w / 2 - 242, y + 19, 484, 55, Paper, 21);
                ui.Text(w / 2 - 242, y + 19, 142, 55, outcome, 20, Teal);
                ui.Text(w / 2 - 98, y + 19, 340, 55, game.Replay ? Copy.Replay : Copy.WatchNow, 18, Ink);
                return;
            }
            if (target == null)
            {
                string hint = room.IsMatch ? Copy.Settling : room.IsHost ? Copy.PracticeOverHost : Copy.PracticeOver;
                ToyUi.Gauge(w / 2 - 277, y + 19, 554, 55, Paper, 21);
                ui.Text(w / 2 - 277, y + 19, 554, 55, hint, 18, Teal);
                return;
            }
            int active = 0;
            foreach (var player in room.Players)
                if (player != null && !player.Done) active++;
            ToyUi.Gauge(w / 2 - 277, y, 554, 74, Cloud, 21);
            ui.Text(w / 2 - 269, y, 158, 74, outcome, 20, room.Players[room.LocalSlot].Eliminated ? Danger : Teal);
            ui.Text(w / 2 - 109, y + 6, 87, 35, Copy.Spectating, 18, Honey);
            RunnerDot(w / 2 - 15, y + 14, 18, target.Color);
            ui.Text(w / 2 + 10, y + 6, 249, 35, target.Name, 20, Ink, true);
            ui.Text(w / 2 - 108, y + 41, 362, 27, active > 1 ? Copy.ChangeTarget : Copy.LastRunner, 16, Muted);
        }

        internal void DrawResults(float w, float h)
        {
            if (room.LocalSlot < 0 || room.Players[room.LocalSlot] == null) return;
            Refresh();
            if (ShowAwards) DrawAwards(w, h);
            else DrawBoard(w, h);
        }

        private string Connection()
        {
            if (measuredRace != raceId || Time.unscaledTime >= measureAfter)
            {
                measuredRace = raceId;
                measureAfter = Time.unscaledTime + .5f;
                var t = room.Timing;
                connection = t.Samples == 0 ? Copy.WaitForInput :
                    Copy.Network(t.AverageMs, t.MaxGapMs, t.MaxCorrectionCm);
            }
            return connection;
        }

        // 720p에서도 시상대와 16명을 함께 보여 준다. Tab으로 볼 때는 주행 중 탈락 원인 열을 펼친다.
        internal readonly struct BoardLayout
        {
            internal const float PodiumWidth = 438;
            internal readonly Rect Frame, Stage, Robots;
            internal readonly float Footer;
            private readonly float step, left, start, width;

            internal BoardLayout(float w, float h, int count, bool settled)
            {
                float x = (w - RoomLayout.Width) * .5f;
                float table = settled ? 474 : 24;
                float listHeight = settled ? Mathf.Max(284, count * 27) : Mathf.Min(448, count * 46);
                float height = 250 + listHeight;
                float y = (h - height) * .5f;
                Frame = new Rect(x, y, RoomLayout.Width, height);
                left = x + table;
                width = RoomLayout.Width - table - 24;
                start = y + 86;
                step = listHeight / Mathf.Max(1, count);
                Footer = start + listHeight + 8;
                Stage = settled ? new Rect(x + 24, y + 64, PodiumWidth, Footer - y - 80) : default;
                float robotHeight = Mathf.Min(194, Stage.height - 144);
                Robots = settled ? new Rect(Stage.x, Stage.center.y - robotHeight * .5f, PodiumWidth, robotHeight) : default;
            }

            internal Rect Row(int index) => new Rect(left, start + index * step, width, step - 3);
        }

        private void DrawBoard(float w, float h)
        {
            bool final = state == RoomState.FinalResult;
            if (!final || report?.Data != room.Report) report = null;
            if (report != null)
            {
                if (report.Draw(w, h)) report = null;
                return;
            }
            bool settled = final || state == RoomState.RoundResult;
            var layout = new BoardLayout(w, h, order.Length, settled);
            float x = layout.Frame.x, y = layout.Frame.y, footer = layout.Footer;
            Panel(0, 0, w, h, Shade, 0);
            ToyUi.Window(x, y, layout.Frame.width, layout.Frame.height);
            if (settled) ToyMarks.Trophy(new Rect(x + 27, y + 12, 42, 42));
            ui.Text(x + (settled ? 77 : 32), y + 8, 356, 48, title, 32, Ink, true);
            string hovered = DrawStandings(layout, settled, final);
            if (settled)
            {
                ui.Text(x + 480, y + 10, 308, 42, hovered ?? Copy.Inspect, 16, Muted, true);
                ui.Text(x + 788, y + 10, 236, 42, personal, 20, Teal, right: true);
                if (order.Length > 0) DrawPodium(layout, final);
            }
            else
            {
                ui.Text(x + 434, y + 10, 284, 42, personal, 20, Teal);
                ui.Text(x + 718, y + 10, 306, 42, roundText, 20, Ink, right: true);
            }
            if (settled) DrawBreakdown(x + 24, footer, final);
            else
            {
                ui.Text(x + 32, footer, 814, 52, room.IsHost ? Copy.NotSettled : Connection(), 18, Muted, true);
                ui.Text(x + 850, footer, 170, 52, clock, 24, Ink, right: true);
            }
            if (tied) ui.Text(x + 32, footer + 54, 610, 28, Copy.Ties, 16, Muted, true);
            if (!final)
            {
                ui.Text(x, footer + 82, RoomLayout.Width, 55, settled ? next : Copy.Close, 20, Teal);
                return;
            }

            bool leave = ui.Button(x + 32, footer + 85, 161, 53, MultiplayerText.Leave, Well);
            bool lobby = room.IsHost && ui.Button(x + 598, footer + 85, 200, 53, Copy.Lobby, Well);
            bool rematch = room.IsHost && ui.Button(x + 814, footer + 85, 210, 53, Copy.Rematch, Gold, room.Count >= 2);
            if (room.IsHost)
            {
                ui.Text(x + 650, footer + 54, 374, 28, Copy.ResetHint, 16, Muted, right: true);
                ui.Text(x + 200, footer + 85, 204, 53, MultiplayerText.HostClosing, 16, Muted);
                if (room.Report != null && ui.Button(x + 416, footer + 85, 168, 53, ReportHud.Title, Well))
                    report = new ReportHud(ui, room.Report);
            }
            else
            {
                ui.Text(x + 210, footer + 82, 810, 29, Copy.Waiting, 18, Teal);
                ui.Text(x + 210, footer + 111, 810, 29, Connection(), 16, Muted);
            }
            if (leave) game.Leave();
            else if (lobby) game.ReturnToLobby();
            else if (rematch) game.Rematch();
        }

        private void DrawPodium(BoardLayout layout, bool final)
        {
            Rect area = layout.Stage;
            Rect scene = layout.Robots;
            int count = Mathf.Min(3, order.Length);
            var leader = rows[order[0]];
            float head = (area.y + scene.y) * .5f;
            ui.Text(area.x, head - 34, area.width, 26, Copy.Leader(final), 18, Ink);
            ui.Text(area.x, head - 8, area.width, 40, leader.Player.Name, 32, Honey);

            // 카메라와 명패가 같은 순서를 사용해야 세 명일 때 1등이 가운데 선다.
            ui.Stage.Draw(room, scene, order, 0);
            ToyMarks.Celebrate(scene, Time.unscaledTime - stageStart);
            float width = area.width / count;
            float foot = (scene.yMax + area.yMax) * .5f;
            for (int i = 0; i < count; i++)
            {
                int place = Showroom.StageSlot(true, i, count);
                int slot = order[place];
                float left = area.x + width * i;
                if (place == 0) Panel(left + 2, foot - 31, width - 4, 62, SelectedRow, 12);
                ui.Text(left, foot - 31, width, 33, ranks[place], place == 0 ? 24 : 20, place == 0 ? Honey : Teal);
                ui.Text(left, foot + 2, width, 28, ui.RosterName(slot, rows[slot].Player.Name), 16, Ink);
            }
        }

        private string DrawStandings(BoardLayout layout, bool settled, bool final)
        {
            string hovered = null;
            Rect first = layout.Row(0);
            float x = first.x, header = first.y - 30;
            // 소규모 대전은 넓은 행에 완주와 타격 점수를 함께 표시한다.
            float status = settled ? 284 : 376;
            float gain = settled ? 376 : 784;
            float total = settled ? 460 : 904;
            float gainWidth = settled ? 84 : 104;
            float nameWidth = status - 138;
            ui.Text(x + 4, header, 40, 26, Copy.Rank, 16, Muted, right: true);
            ui.Text(x + 48, header, 34, 26, Copy.Seat, 16, Muted, right: true);
            ui.Text(x + 108, header, nameWidth, 26, Copy.Player, 16, Muted, true);
            ui.Text(x + status, header, 92, 26, final ? Copy.LastStatus : Copy.Status, 16, Muted);
            if (!settled) ui.Text(x + 468, header, 308, 26, Copy.Device, 16, Muted);
            ui.Text(x + gain, header, gainWidth, 26, final ? Copy.LastPoints : settled ? Copy.Points : Copy.Hits, 16, Muted, right: true);
            ui.Text(x + total, header, 86, 26, Copy.Total, 16, Muted, right: true);

            for (int i = 0; i < order.Length; i++)
            {
                int slot = order[i];
                var row = rows[slot];
                bool self = slot == room.LocalSlot;
                Rect cell = layout.Row(i);
                bool highlighted = settled ? inspected == slot : self;
                Color fill = settled && highlighted ? SelectedRow : self ? MyRow : i % 2 == 0 ? Paper : Cloud;
                if (settled)
                {
                    if (ui.Button(cell.x, cell.y, cell.width, cell.height, string.Empty, fill, row: true)) Inspect(slot);
                }
                else Panel(cell.x, cell.y, cell.width, cell.height, fill, 9);
                Color secondary = highlighted || self ? Ink : Muted;
                bool details = settled && cell.height >= 62;
                float center = cell.center.y - (details ? 13 : 0);
                float top = center - 12;
                int size = cell.height >= 34 ? 18 : 16;
                int emphasis = cell.height >= 56 ? 24 : size;
                ui.Text(x + 4, cell.y, 40, cell.height, ranks[i], emphasis, i == 0 ? Honey : Ink, right: true);
                ui.Text(x + 48, cell.y, 34, cell.height, ui.Seat(slot), 16, secondary, right: true);
                RunnerDot(x + 92, center - 6, 12, row.Player.Color);
                string name = settled ? ui.RosterName(slot, row.Player.Name) : row.Player.Name;
                if (name != row.Player.Name && cell.Contains(Event.current.mousePosition)) hovered = row.Player.Name;
                ui.Text(x + 108, top, nameWidth, 24, name, size, Ink, true);
                if (self) ui.Text(x + status - 30, top, 30, 24, MultiplayerText.Me, 16, Teal);
                ui.Text(x + status, top, 92, 24, state == RoomState.Countdown ? Copy.Ready : row.State,
                    16, row.Eliminated ? Danger : Ink);
                if (!settled) ui.Text(x + 468, top, 308, 24, row.Cause, 16, secondary);
                if (details)
                    ui.Text(x + 108, top + 26, 340, 24, row.Cause != Copy.None ? row.Cause : row.Summary, 16, secondary, true);
                int gained = settled ? row.Points : row.Hits;
                ui.Text(x + gain, top, gainWidth, 24, settled ? row.Change : row.HitChange, size,
                    gained < 0 ? Danger : gained > 0 ? Teal : secondary, right: true);
                ui.Text(x + total, cell.y, 86, cell.height, row.Total, emphasis, Ink, right: true);
            }
            return hovered;
        }

        private void DrawBreakdown(float x, float y, bool final)
        {
            ToyUi.Gauge(x, y, RoomLayout.Width - 48, 52, Paper, 14);
            var selected = rows[inspected];
            string label = inspected == room.LocalSlot ? (final ? Copy.LastBreakdown : Copy.MyBreakdown) :
                selected.Player.Name;
            bool cause = selected.Cause != Copy.None;
            ui.Text(x + 16, y, 292, cause ? 24 : 52, label, 18, Ink, true);
            if (cause) ui.Text(x + 16, y + 24, 292, 26, selected.Cause, 16, Muted, true);
            for (int i = 0; i < Breakdown.Count; i++)
            {
                float left = x + 318 + i * 96;
                var amount = Breakdown[i];
                Color tint = amount[0] == '-' ? Danger : i == Breakdown.Count - 1 ? Teal :
                    amount == "0" ? Muted : Ink;
                ui.Text(left, y + 2, 92, 20, Copy.BreakdownLabels[i], 16, Muted, right: true);
                ui.Text(left, y + 22, 92, 28, amount, 18, tint, right: true);
            }
        }
    }
}
