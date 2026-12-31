using System;
using System.Collections.Generic;
using System.Text;

namespace WhoPutThatThere
{
    // 이름, 슬롯, 초대 코드, 맵 이름은 수집하지 않는다. 한 대전만 보관하며 외부로 보내지 않는다.
    public sealed class RoomReport
    {
        public sealed class RoundData
        {
            public int Issued { get; internal set; }
            public int Spent { get; internal set; }
            public int Cheers { get; internal set; }
            internal LandmarkPower Power;
            public int Starts { get; internal set; }
            public int Finishes { get; internal set; }
            public int Respawns { get; internal set; }
            public int Hits { get; internal set; }
            public int Chains { get; internal set; }
            public int LimitedHits { get; internal set; }
            public int Points { get; internal set; }
            public double First { get; internal set; }
            public double Last { get; internal set; }
            public int FinishRate => Starts == 0 ? 0 : (int)Math.Round(100.0 * Finishes / Starts);
        }

        public sealed class DeviceData
        {
            public int Placed { get; internal set; }
            public int Spent { get; internal set; }
            public int Hits { get; internal set; }
            public int Chains { get; internal set; }
            public int LimitedHits { get; internal set; }
            public int Points { get; internal set; }
        }

        private readonly List<RoundData> rounds = new List<RoundData>(RoomSession.MaxRounds);
        private readonly DeviceData[] devices = new DeviceData[DeviceSpec.Count];
        private double start;
        private RoundData Current => rounds[rounds.Count - 1];
        public IReadOnlyList<RoundData> Rounds => rounds;
        public DeviceData Device(DeviceKind kind) => devices[(int)kind];

        internal void BeginBuild(int issued, LandmarkPower power = LandmarkPower.None) =>
            rounds.Add(new RoundData { Issued = issued, Power = power });

        internal void Cheer() => Current.Cheers++;

        internal void Place(DeviceKind kind, int cost)
        {
            var device = devices[(int)kind] ??= new DeviceData();
            device.Placed++;
            device.Spent += cost;
            Current.Spent += cost;
        }

        internal void Start(double now, int runners)
        {
            start = now;
            Current.Starts = runners;
        }

        internal void Finish(double now)
        {
            // 1위 결정 뒤 추격 시간이 단축되므로 남은 시간을 역산하지 않는다.
            var round = Current;
            round.Last = now - start;
            if (++round.Finishes == 1) round.First = round.Last;
        }

        internal void Respawn() => Current.Respawns++;

        internal void Hit(DeviceKind kind, bool chain, int points, bool limited)
        {
            // 인정된 타격 수와 상한을 적용한 실제 획득 점수를 분리한다.
            var device = Device(kind);
            var round = Current;
            device.Hits++;
            round.Hits++;
            if (chain) { device.Chains++; round.Chains++; }
            if (limited) { device.LimitedHits++; round.LimitedHits++; }
            device.Points += points;
            round.Points += points;
        }

        // 탭으로 구분한 숫자와 고정 열 이름만 허용한다. 클립보드에 쓰는 것은 UI에서 직접 요청할 때뿐이다.
        public string ToTsv()
        {
            var text = new StringBuilder("round\tstarts\tfinishes\tfirst_ms\tlast_ms\trespawns\tissued\tspent\thits\tcombos\thit_points\tlimited_hits\tlandmark\tcheers\n");
            for (int i = 0; i < rounds.Count; i++)
            {
                var r = rounds[i];
                text.Append(i + 1).Append('\t').Append(r.Starts).Append('\t').Append(r.Finishes).Append('\t');
                if (r.Finishes > 0) text.Append((int)Math.Round(r.First * 1000));
                text.Append('\t');
                if (r.Finishes > 0) text.Append((int)Math.Round(r.Last * 1000));
                text.Append('\t').Append(r.Respawns).Append('\t').Append(r.Issued).Append('\t').Append(r.Spent)
                    .Append('\t').Append(r.Hits).Append('\t').Append(r.Chains).Append('\t').Append(r.Points)
                    .Append('\t').Append(r.LimitedHits).Append('\t').Append(r.Power).Append('\t').Append(r.Cheers).AppendLine();
            }
            text.AppendLine().AppendLine("device\tplaced\tspent\thits\tcombos\thit_points\tlimited_hits");
            for (int i = 0; i < devices.Length; ++i)
            {
                var d = devices[i];
                if (d == null) continue;
                text.Append((DeviceKind)i).Append('\t').Append(d.Placed).Append('\t').Append(d.Spent)
                    .Append('\t').Append(d.Hits).Append('\t').Append(d.Chains).Append('\t').Append(d.Points)
                    .Append('\t').Append(d.LimitedHits).AppendLine();
            }
            return text.ToString();
        }
    }
}
