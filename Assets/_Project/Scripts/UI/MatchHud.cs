using UnityEngine;
using static WhoPutThatThere.MultiplayerHud;
using Copy = WhoPutThatThere.MatchText;

namespace WhoPutThatThere
{
    // 호스트가 보낸 결과를 표시한다. 점수와 탈락 귀속을 화면에서 다시 계산하지 않는다.
    internal sealed class MatchHud
    {
        private sealed class Row
        {
            public RoomPlayer Player;
            public int Score, Points, Finish, Device, Hits;
            public bool Eliminated, TimedOut;
            public string Total, Change, HitChange, State, Cause;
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
        private float rewardUntil;
        private int lastHits;
        private string reward;
        private bool english;
        private readonly RoomPlayer[] leaders = new RoomPlayer[3];
        private int raceId = -1, round = -1, seconds = -1;
        private RoomState state;
        private string clock, next, progress, points, title, winner, roundText, personal;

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
            winner = order.Length == 0 ? Copy.None : Copy.Winner(rows[order[0]].Player.Name);
            tied = false;
            for (int i = 0; i < order.Length; i++)
            {
                int slot = order[i];
                var row = rows[slot];
                if (i > 0 && row.Score == rows[order[i - 1]].Score) tied = true;
                if (slot == room.LocalSlot) personal = Copy.PersonalRank(i + 1, row.Score);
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
            Panel(24, 22, 324, 76, Ink, 19);
            Panel(42, 43, 31, 31, RunnerColors.Get(local.Player.Color), 16);
            ui.Text(84, 27, 250, 35, local.Player.Name, 20, Paper, true);
            ui.Text(84, 61, 250, 30, points, 18, Mint, true);
            Panel(w - 321, 22, 297, 76, Ink, 19);
            ui.Text(w - 321, 24, 297, 32, roundText, 20, Paper);
            ui.Text(w - 321, 54, 297, 25, progress, 16, Paper);
            int rounds = room.Options.Rounds;
            float step = 246f / rounds;
            for (int i = 0; i < rounds; ++i)
                Panel(w - 293 + step * i, 84, step - 5, 5, i == round - 1 ? Gold : i < round ? Mint : Well, 3);

            if (state == RoomState.Countdown)
            {
                float mid = w * .5f, y = h * .37f;
                float pulse = 93 + 10 * Mathf.Repeat((float)room.Remaining, 1);
                Panel(mid - pulse, y - pulse, pulse * 2, pulse * 2, Mint, pulse);
                Panel(mid - 90, y - 90, 180, 180, Ink, 90);
                ui.Text(0, y - 81, w, 110, clock, 82, Gold);
                ui.Text(0, y + 26, w, 32, Copy.Ready, 20, Mint);
                for (int i = 0; i < 3; ++i)
                    Panel(mid - 26 + i * 21, y + 62, 10, 10, i < seconds ? Gold : Well, 5);
                Panel(mid - 288, y + 104, 576, 40, Ink, 17);
                ui.Text(mid - 288, y + 104, 576, 40, countdownHint, 18, Paper);
            }
            else
            {
                DrawClock(w * .5f);
                DrawLog(w);
                if (room.Count > 1 && h >= 600) DrawLeaders();
                if (Time.unscaledTime < rewardUntil)
                {
                    float rise = 1 - Mathf.Clamp01((rewardUntil - Time.unscaledTime) * 2);
                    float y = 266 - rise * 28;
                    float bounce = 4 * Mathf.Sin(Mathf.Min(1, (rewardUntil - Time.unscaledTime) * 3) * Mathf.PI);
                    Panel(24, y, 182 + bounce * 2, 40, Gold, 16);
                    ui.Text(24, y, 182 + bounce * 2, 40, reward, 18 + Mathf.RoundToInt(bounce), Ink);
                }
                if (!local.Player.Done)
                {
                    if (room.BoostActive)
                    {
                        Panel(w / 2 - 230, 154, 460, 36, Ink, 15);
                        ui.Text(w / 2 - 230, 154, 460, 36, Copy.Boost, 18, Mint);
                    }
                    Panel(24, 106, 324, 49, Ink, 17);
                    int place = RaceOrder.Position(room, room.LocalSlot);
                    if (place > 0 && place <= ranks.Length)
                    {
                        ui.Text(30, 106, 78, 49, Copy.Live, 16, Muted);
                        ui.Text(108, 106, 53, 49, ranks[place - 1], 20, Paper);
                    }
                    Panel(166, 116, 2, 29, Well, 1);
                    DrawRecovery(w, h, local.Player);
                }
                if (local.Player.Done) DrawSpectator(w, h, local.State);
                if (!game.Captured && !local.Player.Done)
                {
                    Panel(w / 2 - 246, 105, 492, 42, Gold, 20);
                    ui.Text(w / 2 - 246, 105, 492, 42, MultiplayerText.Resume, 16, Ink);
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
                float y = 316 + 36 * visible++;
                bool self = room.Players[room.LocalSlot] == leader;
                Panel(24, y, 278, 32, self ? Mint : Ink, 9);
                ui.Text(27, y, 40, 32, ranks[i], 16, self ? Ink : i == 0 ? Gold : Paper, right: true);
                Panel(80, y + 9, 14, 14, RunnerColors.Get(leader.Color), 7);
                ui.Text(101, y, 189, 32, leader.Name, 16, self ? Ink : Paper, true);
            }
        }

        private void DrawClock(float mid)
        {
            // 첫 완주 뒤에는 방장이 적용한 추격 제한을 기준으로 눈금을 바꾼다.
            bool chase = chaseSeconds > 0 && room.FinishCount > 0;
            int limit = chase ? chaseSeconds : room.Options.RaceSeconds;
            float fraction = Mathf.Clamp01((float)room.Remaining / limit);
            Color tint = seconds <= 10 ? Coral : chase ? Gold : Mint;
            Panel(mid - 168, 22, 336, 76, Ink, 20);
            ui.Text(mid - 162, 29, 180, 48, chase ? Copy.LastChase : Copy.RaceClock, 18, tint);
            ui.Text(mid + 19, 26, 130, 51, clock, 32, seconds <= 10 ? Coral : Paper, right: true);
            Panel(mid - 140, 79, 280, 7, Well, 4);
            if (fraction > 0) Panel(mid - 140, 79, 280 * fraction, 7, tint, 4);
        }

        internal void DrawRecovery(float w, float h, RoomPlayer runner)
        {
            if (room.EliminationRace)
            {
                ui.Text(172, 106, 170, 49, Copy.DropOut, 16, Coral);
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
            if (!room.IsMatch) Panel(24, 106, 324, 49, Ink, 17);
            float left = room.IsMatch ? 171 : 24;
            float width = 348 - left;
            ui.Text(left, 108, width, 24, recovery.AtCheckpoint ? Copy.SavedPoint : Copy.StartPoint, 16, Mint);
            ui.Text(left, 130, width, 21, retryCount, 16, Paper);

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
            float x = (w - span) * .5f, y = h - 137;
            Panel(x, y, span, 48, Ink, 17);
            if (notice != null) ui.Text(x, y, both ? 232 : span, 48, notice, 18, Mint);
            if (protection == null) return;
            float start = both ? x + 232 : x;
            float size = both ? 220 : span;
            ui.Text(start, y + 1, size, 32, protection, 18, Gold);
            Panel(start + 22, y + 35, size - 44, 5, Well, 3);
            Panel(start + 22, y + 35, (size - 44) * recovery.Fraction, 5, Gold, 3);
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
                Panel(x, y, 321, detail ? 57 : 33, Ink, 14);
                ui.Text(x + 14, y, 189, 33, row.Player.Name, 16, Paper, true);
                ui.Text(x + 203, y, 111, 33, row.State, 16, row.Eliminated ? Coral : Mint);
                if (detail) ui.Text(x + 14, y + 28, 295, 25, row.Cause, 16, Muted, true);
            }
        }

        internal void DrawSpectator(float w, float h, string outcome)
        {
            var target = (uint)game.Spectating < room.Players.Length ? room.Players[game.Spectating] : null;
            float y = h - 157;
            if (target == null)
            {
                string hint = room.IsMatch ? Copy.Settling : room.IsHost ? Copy.PracticeOverHost : Copy.PracticeOver;
                Panel(w / 2 - 277, y + 19, 554, 55, Ink, 21);
                ui.Text(w / 2 - 277, y + 19, 554, 55, hint, 18, Mint);
                return;
            }
            int active = 0;
            foreach (var player in room.Players)
                if (player != null && !player.Done) active++;
            Panel(w / 2 - 277, y, 554, 74, Ink, 21);
            ui.Text(w / 2 - 269, y, 158, 74, outcome, 20, room.Players[room.LocalSlot].Eliminated ? Coral : Mint);
            ui.Text(w / 2 - 109, y + 6, 87, 35, Copy.Spectating, 18, Gold);
            Panel(w / 2 - 15, y + 14, 18, 18, RunnerColors.Get(target.Color), 9);
            ui.Text(w / 2 + 10, y + 6, 249, 35, target.Name, 20, Paper, true);
            ui.Text(w / 2 - 108, y + 39, 362, 27, active > 1 ? Copy.ChangeTarget : Copy.LastRunner, 16, Muted);
        }

        internal void DrawResults(float w, float h)
        {
            if (room.LocalSlot < 0 || room.Players[room.LocalSlot] == null) return;
            Refresh();
            DrawBoard(w, h);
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
            Panel(0, 0, w, h, Shade, 0);
            // 두 명일 때는 행을 넓게 쓰고, 최대 16명까지 같은 화면에 모두 담는다.
            float step = Mathf.Min(46f, 448f / Mathf.Max(1, order.Length));
            float rowHeight = step - 1;
            float height = 242 + step * order.Length;
            float extra = settled && order.Length > 0 && height <= h - 208 ? 190 : 0;
            float x = (w - RoomLayout.Width) * .5f, y = (h - height + extra) * .5f;
            if (extra > 0)
            {
                // 짧은 명단에서는 실제 누적 순위 상위 3명을 시상대에 배치한다.
                int podium = Mathf.Min(3, order.Length);
                Panel(x + 192, y - 190, 672, 181, Ink, 22);
                ui.Stage.Draw(room, new Rect(x + 204, y - 187, 648, 138), order, 0);
                float width = 648f / podium;
                for (int i = 0; i < podium; i++)
                {
                    float left = x + 204 + width * i;
                    int place = Showroom.StageSlot(true, i, podium);
                    float label = left + (width - 216) * .5f;
                    ui.Text(label + 4, y - 48, 38, 32, ranks[place], 16, place == 0 ? Gold : Mint, right: true);
                    ui.Text(label + 50, y - 48, 158, 32, rows[order[place]].Player.Name, 16, Paper);
                }
            }
            float footer = y + height - 156;
            Panel(x, y, RoomLayout.Width, height, Ink, 22);
            ui.Text(x + 32, y + 5, 300, 46, title, 32, Paper, true);
            ui.Text(x + 332, y + 5, 320, 46, personal, 20, Mint);
            ui.Text(x + 652, y + 5, 372, 46, final ? winner : roundText, 20, Paper, right: true);

            // 열 제목과 숫자는 자리수가 바뀌어도 같은 오른쪽 끝을 맞춘다.
            const float rank = 32, seat = 84, name = 170, status = 400, cause = 512, change = 808, total = 928;
            ui.Text(x + rank, y + 49, 44, 27, Copy.Rank, 16, Muted, right: true);
            ui.Text(x + seat, y + 49, 44, 27, Copy.Seat, 16, Muted, right: true);
            ui.Text(x + name, y + 49, 194, 27, Copy.Player, 16, Muted, true);
            ui.Text(x + status, y + 49, 112, 27, final ? Copy.LastStatus : Copy.Status, 16, Muted);
            ui.Text(x + cause, y + 49, 288, 27, final ? Copy.LastDevice : Copy.Device, 16, Muted);
            ui.Text(x + change, y + 49, 104, 27, final ? Copy.LastPoints : settled ? Copy.Points : Copy.Hits, 16, Muted, right: true);
            ui.Text(x + total, y + 49, 92, 27, Copy.Total, 16, Muted, right: true);

            // 16번째 행도 내역 띠 위에 끝난다. 정렬과 동점 순서는 방장의 명단을 따른다.
            for (int i = 0; i < order.Length; i++)
            {
                int slot = order[i];
                var row = rows[slot];
                bool self = slot == room.LocalSlot;
                float top = y + 79 + step * i;
                int size = rowHeight >= 34 ? 18 : 16;
                bool highlighted = settled ? inspected == slot : self;
                Color baseColor = highlighted ? Paper : i % 2 == 0 ? Well : Ink;
                if (settled)
                {
                    if (ui.Button(x + 24, top, RoomLayout.Width - 48, rowHeight, string.Empty, baseColor))
                        Inspect(slot);
                }
                else Panel(x + 24, top, RoomLayout.Width - 48, rowHeight, baseColor, 9);
                Color text = highlighted ? Ink : Paper;
                ui.Text(x + rank, top, 44, rowHeight, ranks[i], size, i == 0 && !highlighted ? Gold : text, right: true);
                ui.Text(x + seat, top, 44, rowHeight, ui.Seat(slot), 16, highlighted ? Ink : Muted, right: true);
                Panel(x + 144, top + (rowHeight - 16) * .5f, 16, 16, RunnerColors.Get(row.Player.Color), 8);
                ui.Text(x + name, top, 194, rowHeight, row.Player.Name, size, text, true);
                if (self) ui.Text(x + 364, top, 36, rowHeight, MultiplayerText.Me, 16, text);
                ui.Text(x + status, top, 112, rowHeight, state == RoomState.Countdown ? Copy.Ready : row.State,
                    16, !highlighted && row.Eliminated ? Coral : text);
                ui.Text(x + cause, top, 288, rowHeight, row.Cause, 16, highlighted ? Ink : Muted);
                int gained = settled ? row.Points : row.Hits;
                ui.Text(x + change, top, 104, rowHeight, settled ? row.Change : row.HitChange, size,
                    highlighted ? Ink : gained < 0 ? Coral : gained > 0 ? Mint : Muted, right: true);
                ui.Text(x + total, top, 92, rowHeight, row.Total, size, text, right: true);
            }
            if (settled) DrawBreakdown(x + 24, footer, final);
            else
            {
                ui.Text(x + 32, footer, 814, 52, room.IsHost ? Copy.NotSettled : Connection(), 18, Muted, true);
                ui.Text(x + 850, footer, 170, 52, clock, 24, Paper, right: true);
            }
            if (tied) ui.Text(x + 32, footer + 54, 610, 28, Copy.Ties, 16, Muted, true);
            if (!final)
            {
                ui.Text(x, footer + 82, RoomLayout.Width, 55, settled ? next : Copy.Close, 20, Mint);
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
                ui.Text(x + 210, footer + 82, 810, 29, Copy.Waiting, 18, Mint);
                ui.Text(x + 210, footer + 111, 810, 29, Connection(), 16, Muted);
            }
            if (leave) game.Leave();
            else if (lobby) game.ReturnToLobby();
            else if (rematch) game.Rematch();
        }

        private void DrawBreakdown(float x, float y, bool final)
        {
            Panel(x, y, RoomLayout.Width - 48, 52, Well, 14);
            string label = inspected == room.LocalSlot ? (final ? Copy.LastBreakdown : Copy.MyBreakdown) :
                room.Players[inspected].Name;
            ui.Text(x + 8, y, 182, 52, label, 16, Paper);
            for (int i = 0; i < Breakdown.Count; i++)
            {
                float left = x + 192 + i * 114;
                var amount = Breakdown[i];
                Color tint = amount[0] == '-' ? Coral : i == Breakdown.Count - 1 ? Mint :
                    amount == "0" ? Muted : Paper;
                ui.Text(left, y + 2, 104, 21, Copy.BreakdownLabels[i], 16, Muted, right: true);
                ui.Text(left, y + 21, 104, 29, amount, 18, tint, right: true);
            }
        }
    }
}
