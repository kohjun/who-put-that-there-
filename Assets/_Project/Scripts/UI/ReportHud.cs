using System.Collections.Generic;
using UnityEngine;
using static WhoPutThatThere.MultiplayerHud;

namespace WhoPutThatThere
{
    // 최종 결과에서만 한 번 표를 구성한다. 재경기나 새 방으로 넘어가면 이전 보고서를 닫는다.
    internal sealed class ReportHud
    {
        internal const string Title = "경기 분석";
        private const int PageSize = 6;
        private readonly MultiplayerHud ui;
        private readonly List<string[]> rounds = new List<string[]>();
        private readonly List<string[]> devices = new List<string[]>();
        private static readonly string[] RoundLabels = { "라운드", "완주 / 출발", "완주율", "첫 완주", "마지막 완주", "복귀", "사용 / 지급", "적중", "연속", "타격 점수", "반복 제한" };
        private static readonly string[] DeviceLabels = { "설치 장치", "설치 수", "쓴 코인", "적중", "연속", "타격 점수", "반복 제한" };
        private readonly string[] pages;
        private int page;
        private bool copied;
        internal readonly RoomReport Data;

        internal ReportHud(MultiplayerHud ui, RoomReport data)
        {
            this.ui = ui;
            Data = data;
            foreach (var r in data.Rounds)
                rounds.Add(new[] { (rounds.Count + 1).ToString(), $"{r.Finishes} / {r.Starts}", $"{r.FinishRate}%",
                    r.Finishes == 0 ? "-" : $"{r.First:F1}초", r.Finishes == 0 ? "-" : $"{r.Last:F1}초",
                    r.Respawns.ToString(), r.Issued > 0 ? $"{r.Spent} / {r.Issued}" : "카드전",
                    r.Hits.ToString(), r.Chains.ToString(), r.Points.ToString(), r.LimitedHits.ToString() });
            for (int i = 0; i < DeviceSpec.Count; ++i)
            {
                var d = data.Device((DeviceKind)i);
                if (d == null) continue;
                devices.Add(new[] { BuildText.Names[i], d.Placed.ToString(), d.Spent.ToString(), d.Hits.ToString(),
                    d.Chains.ToString(), d.Points.ToString(), d.LimitedHits.ToString() });
            }
            pages = new string[(devices.Count + PageSize - 1) / PageSize];
            for (int i = 0; i < pages.Length; ++i) pages[i] = $"{i + 1} / {pages.Length}";
        }

        internal bool Draw(float w, float h)
        {
            float x = w / 2 - 550, y = h / 2 - 333;
            Panel(0, 0, w, h, Shade, 0);
            Panel(x, y, 1100, 666, Ink, 26);
            ui.Text(x + 32, y + 10, 180, 52, Title, 27, Mint, true);
            ui.Text(x + 235, y + 10, 833, 52, "출발 후 퇴장해도 출발 인원에 포함돼요. 시간은 출발부터 측정해요.", 16, Muted);
            Row(x, y + 69, RoundLabels, true);
            for (int i = 0; i < rounds.Count; ++i)
                Row(x, y + 102 + i * 33, rounds[i], false);
            ui.Text(x + 32, y + 273, 720, 45, "장치별 누적 기록   ·   사전 장치와 자기 적중 제외", 19, Gold, true);
            if (pages.Length > 1)
            {
                bool back = ui.Button(x + 802, y + 278, 80, 35, "이전", Well, page > 0);
                ui.Text(x + 882, y + 278, 100, 35, pages[page], 16, Paper);
                bool forward = ui.Button(x + 982, y + 278, 80, 35, "다음", Well, page + 1 < pages.Length);
                if (back) page--;
                if (forward) page++;
            }
            Row(x, y + 322, DeviceLabels, true);
            if (devices.Count == 0) ui.Text(x, y + 369, 1100, 60, "플레이어가 설치한 장치가 없어요.", 18, Muted);
            for (int i = 0; i < PageSize && page * PageSize + i < devices.Count; ++i)
                Row(x, y + 355 + i * 33, devices[page * PageSize + i], false);
            ui.Text(x + 32, y + 556, 1036, 36, "반복 제한은 같은 상대에게 같은 종류의 장치로 맞혀 점수가 줄어든 횟수예요. 연속과 반복 제한 모두 적중에 포함돼요.", 16, Muted, true);
            ui.Text(x + 32, y + 597, 600, 47, "이름과 참가 코드 없이 표를 복사해 스프레드시트에 붙일 수 있어요.", 15, Paper, true);
            if (ui.Button(x + 662, y + 597, 192, 47, copied ? "복사 완료" : "기록 복사", Mint))
            {
                GUIUtility.systemCopyBuffer = Data.ToTsv();
                copied = true;
            }
            return ui.Button(x + 874, y + 597, 192, 47, "최종 결과", Gold);
        }

        private void Row(float x, float y, string[] values, bool header)
        {
            float cell = 1040f / values.Length;
            if (header) Panel(x + 29, y, 1042, 32, Well, 9);
            for (int i = 0; i < values.Length; ++i)
                ui.Text(x + 30 + cell * i, y, cell, 32, values[i], header ? 15 : 17,
                    header ? Muted : i == 0 ? Mint : Paper);
        }
    }
}
