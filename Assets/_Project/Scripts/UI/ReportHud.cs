using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using static WhoPutThatThere.MultiplayerHud;

namespace WhoPutThatThere
{
    // 화면의 열을 나눠도 내보내기는 원래 보고서의 단위와 순서를 보존한다.
    internal sealed class ReportHud
    {
        internal static string Title => UiLanguage.T("경기 분석", "Match report");
        private const int PageSize = 6;
        private readonly MultiplayerHud ui;
        private readonly List<string[]> rounds = new List<string[]>();
        private readonly List<string[]> devices = new List<string[]>();
        // 설치하지 않은 종류는 표에서 빠지므로 행 번호를 아이콘 번호로 쓸 수 없다.
        private readonly List<DeviceKind> icons = new List<DeviceKind>();
        private readonly string summary;
        private readonly string[] roundLabels, deviceLabels, pages;
        private static readonly int[] RoundWidths = { 66, 64, 68, 75, 85, 85, 67, 76, 76, 72, 74, 86, 90 };
        private static readonly int[] DeviceWidths = { 228, 126, 126, 126, 126, 126, 126 };
        private int page, selectedRound = -1, selectedDevice = -1;
        private bool copied;
        internal readonly RoomReport Data;

        internal ReportHud(MultiplayerHud ui, RoomReport data)
        {
            this.ui = ui;
            Data = data;
            bool en = UiLanguage.English;
            roundLabels = en
                ? new[] { "Round", "Start", "Finish", "Rate", "First", "Last", "Retry", "Spent", "Given", "Hits", "Chain", "Hit pts", "Capped" }
                : new[] { "회차", "출발", "완주", "완주율", "첫 완주", "끝 완주", "복귀", "쓴 코인", "지급", "적중", "연속", "타격 점수", "반복 제한" };
            deviceLabels = en
                ? new[] { "Device", "Placed", "Coins spent", "Hits", "Chains", "Hit points", "Capped" }
                : new[] { "설치 장치", "설치 수", "쓴 코인", "적중", "연속", "타격 점수", "반복 제한" };
            string TimeLabel(double value) => value.ToString("F1", CultureInfo.InvariantCulture) + (en ? "s" : "초");
            int finishes = 0, hits = 0, cheers = 0;
            foreach (var r in data.Rounds)
            {
                finishes += r.Finishes;
                hits += r.Hits;
                cheers += r.Cheers;
                rounds.Add(new[] { (rounds.Count + 1).ToString(), r.Starts.ToString(), r.Finishes.ToString(),
                    $"{r.FinishRate}%", r.Finishes == 0 ? "-" : TimeLabel(r.First), r.Finishes == 0 ? "-" : TimeLabel(r.Last),
                    r.Respawns.ToString(), r.Issued > 0 ? r.Spent.ToString() : UiLanguage.T("카드", "Cards"),
                    r.Issued > 0 ? r.Issued.ToString() : "-", r.Hits.ToString(), r.Chains.ToString(),
                    r.Points.ToString(), r.LimitedHits.ToString() });
            }
            summary = en ? $"Finishes {finishes}    Hits {hits}    Cheers {cheers}"
                : $"완주 {finishes}회    적중 {hits}회    응원 {cheers}회";
            for (int i = 0; i < DeviceSpec.Count; ++i)
            {
                var d = data.Device((DeviceKind)i);
                if (d == null) continue;
                icons.Add((DeviceKind)i);
                devices.Add(new[] { BuildText.Names[i], d.Placed.ToString(), d.Spent.ToString(), d.Hits.ToString(),
                    d.Chains.ToString(), d.Points.ToString(), d.LimitedHits.ToString() });
            }
            pages = new string[(devices.Count + PageSize - 1) / PageSize];
            for (int i = 0; i < pages.Length; ++i)
                pages[i] = en ? $"{i + 1} of {pages.Length}" : $"{pages.Length}쪽 중 {i + 1}쪽";
        }

        internal bool Draw(float w, float h)
        {
            float x = (w - RoomLayout.Width) / 2, y = h / 2 - 333;
            Panel(0, 0, w, h, Shade, 0);
            ToyUi.Window(x, y, RoomLayout.Width, 666);
            x += 36;
            ui.Text(x, y + 10, 226, 52, Title, 32, Ink, true);
            ui.Text(x + 226, y + 10, 366, 52, summary, 16, Teal, true);
            ui.Text(x + 596, y + 10, 388, 52, UiLanguage.T("출발 인원에 중도 퇴장자 포함",
                "Starts include players who left during the race."), 16, Muted, right: true);
            Table(x, y + 69, RoundWidths, roundLabels, rounds, 0, rounds.Count, ref selectedRound);
            ui.Text(x, y + 273, 244, 45, UiLanguage.T("장치별 기록", "Device stats"), 20, Ink, true);
            ui.Text(x + 246, y + 273, 430, 45, UiLanguage.T("사전 장치와 본인 적중 제외",
                "Excludes preset devices and self-hits."), 16, Muted, true);
            if (pages.Length > 1)
            {
                bool back = ui.Button(x + 690, y + 278, 94, 36, UiLanguage.T("이전", "Previous"), Well, page > 0);
                ui.Text(x + 784, y + 278, 106, 36, pages[page], 16, Ink);
                bool forward = ui.Button(x + 890, y + 278, 94, 36, UiLanguage.T("다음", "Next"), Well, page + 1 < pages.Length);
                if (back) page--;
                if (forward) page++;
            }
            Table(x, y + 322, DeviceWidths, deviceLabels, devices, page * PageSize, PageSize, ref selectedDevice);
            if (devices.Count == 0)
                ui.Text(x, y + 369, 984, 60, UiLanguage.T("설치한 장치가 없습니다.", "No devices placed."), 18, Muted);
            ui.Text(x, y + 556, 984, 36, UiLanguage.T("반복 제한은 같은 장치로 같은 상대를 맞혀 점수가 줄어든 횟수입니다.",
                "Capped hits earn fewer points for hitting the same player with the same device type."), 16, Muted, true);
            ui.Text(x, y + 597, 580, 47, UiLanguage.T("기록을 복사할 때 닉네임과 참가 코드는 제외됩니다.",
                "Copied results omit names and join codes."), 16, Muted, true);
            if (ui.Button(x + 580, y + 597, 194, 47, copied ? MatchText.Copied : UiLanguage.T("기록 복사", "Copy report"), Well))
            {
                GUIUtility.systemCopyBuffer = Data.ToTsv();
                copied = true;
            }
            return ui.Button(x + 790, y + 597, 194, 47, UiLanguage.T("결과로 돌아가기", "Back to results"), Gold);
        }

        // 원본 데이터의 순서는 고정하고 선택한 행 하나만 강조한다.
        private void Table(float x, float y, int[] widths, string[] labels, List<string[]> rows,
            int start, int limit, ref int selected)
        {
            for (int i = -1; i < limit && start + i < rows.Count; ++i)
            {
                bool header = i < 0;
                int index = start + i;
                var data = header ? labels : rows[index];
                float top = y + (i + 1) * 33;
                bool active = !header && index == selected;
                if (header) Panel(x, top, 984, 32, Well, 8);
                else if (ui.Button(x, top, 984, 32, string.Empty, active ? MatchHud.SelectedRow : Paper))
                    selected = active ? -1 : index;
                if (!header && widths == DeviceWidths)
                    DeviceIcons.Draw(new Rect(x + 5, top + 1, 30, 30), icons[index]);
                float left = x;
                for (int c = 0; c < widths.Length; ++c)
                {
                    bool name = c == 0 && widths == DeviceWidths;
                    int inset = name ? 42 : 6;
                    ui.Text(left + inset, top, widths[c] - inset - 6, 32, data[c], 16,
                        header ? Muted : Ink, left: name, right: !name);
                    left += widths[c];
                }
            }
        }
    }
}
