using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Threading;

namespace WhoPutThatThere.Tools
{
    // 같은 상대가 모든 장치를 밟는 합성 상황으로, 실제 적중률을 추정하지 않는다.
    internal static class BalanceSmoke
    {
        public static int Run()
        {
            var rooms = new List<RoomSession> { new RoomSession() };
            try
            {
                var host = rooms[0];
                host.Host("방장", 0, 0);
                var map = CourseLayout.Empty();
                map.Tiles.Add(CourseTile.At(TileKind.Deck, 0, 30).Sized(16, 16));
                if (!host.SelectCourse(map, out var reason)) throw new InvalidDataException(reason);

                Console.WriteLine("합성 타격 점수 · 상대 1/4(올림) / 전원 접촉 · 실제 플레이 통계 아님");
                foreach (int count in new[] { 2, 6, 12, 16 })
                {
                    while (rooms.Count < count)
                    {
                        int slot = rooms.Count;
                        var guest = new RoomSession();
                        rooms.Add(guest);
                        guest.Join($"참가{slot}", slot, host.Port);
                    }
                    Wait(rooms, r => r.State == RoomState.Lobby && r.Count == count);
                    if (count == 2)
                    {
                        CompareThreeRounds(rooms, MatchOptions.Default, false, 330, 285);
                        CompareThreeRounds(rooms, MatchOptions.Default, true, 330, 330);
                        CompareThreeRounds(rooms, MatchOptions.FinishPriority, false, 315, 285);
                        CompareThreeRounds(rooms, MatchOptions.FinishPriority, true, 315, 315);
                    }
                    foreach (int budget in new[] { 6, 8, 10 })
                    {
                        string lava = Race(rooms, budget, DeviceKind.Lava, true);
                        string ice = Race(rooms, budget, DeviceKind.IceFloor, false);
                        string combo = Race(rooms, budget, DeviceKind.IceFloor, true);
                        int cheap = budget / RoomSession.DeviceCost(DeviceKind.IceFloor);
                        Console.WriteLine($"{count,2}인 {budget,2}코인  용암 1개 {lava}   얼음 {cheap}개 {ice}   얼음 콤보 {combo}");
                    }
                }
                return 0;
            }
            finally
            {
                foreach (var room in rooms) room.Dispose();
            }
        }

        private static void Wait(List<RoomSession> rooms, Func<RoomSession, bool> condition)
        {
            var timer = Stopwatch.StartNew();
            while (!rooms.All(condition))
            {
                foreach (var room in rooms) room.Poll(0);
                if (timer.ElapsedMilliseconds > 8000)
                    throw new TimeoutException($"밸런스 검사 대기 초과 · {rooms.Count}명 · {rooms[0].State}");
                Thread.Sleep(1);
            }
        }

        private static void Start(List<RoomSession> rooms, MatchOptions options)
        {
            var host = rooms[0];
            if (!host.SetOptions(options)) throw new InvalidDataException("대전 설정 거절");
            Wait(rooms, r => r.RaceId == host.RaceId && r.Options.Equals(options));
            foreach (var room in rooms) if (!room.IsHost) room.ToggleReady();
            Wait(rooms, r => r.ReadyCount == rooms.Count);
            host.StartMatch();
            Wait(rooms, r => r.State == RoomState.Building);
        }

        // 상대는 매번 먼저 완주하고 방장은 두 번째로 완주한다. 가격과 동선을 고정하고 종류 구성만 바꾼다.
        private static void CompareThreeRounds(List<RoomSession> rooms, MatchOptions options, bool mixed,
            int oldTotal, int newTotal)
        {
            var host = rooms[0];
            var guest = rooms[1];
            int cap = host.Scores.HitKindCap;
            int count = options.Credits / RoomSession.DeviceCost(DeviceKind.IceFloor);
            foreach (int limit in new[] { 0, cap })
            {
                host.Scores.HitKindCap = limit;
                Start(rooms, options);
                for (int round = 1; round <= options.Rounds; ++round)
                {
                    Wait(rooms, r => r.State == RoomState.Building && r.Round == round);
                    for (int i = 0; i < count; ++i)
                    {
                        int sequence = (round - 1) * count + i;
                        var kind = mixed && sequence % 2 == 1 ? DeviceKind.StickyFloor : DeviceKind.IceFloor;
                        host.Place(kind, -6 + 3 * i, 20 + 5 * round, 0, 0, 0);
                    }
                    if (host.Devices.Count != round * count) throw new InvalidDataException(host.BuildMessage);
                    guest.SkipBuild();
                    Wait(rooms, r => r.State == RoomState.Countdown);
                    host.Poll(RoomSession.CountdownDuration);
                    Wait(rooms, r => r.State == RoomState.Racing);
                    var simulation = new DeviceSimulation(host);
                    int tick = 0;
                    foreach (var device in host.Devices)
                    {
                        tick += RoomSession.TickRate;
                        var pose = new RunnerPose { Grounded = true, Position = device.Position, Velocity = Vector3.UnitX };
                        simulation.Resolve(tick, 1, ref pose, out _);
                        host.SetResult(1, pose, false, false, false, tick);
                    }
                    host.SetResult(1, default, false, false, true);
                    host.SetResult(0, default, false, false, true);
                    Wait(rooms, r => r.State == RoomState.RoundResult);
                    var data = host.Report.Rounds[round - 1];
                    if (data.Hits != round * count || data.Points != guest.Players[0].Breakdown.Hit ||
                        host.Players[0].Score != guest.Players[0].Score)
                        throw new InvalidDataException("누적 장치의 적중 수와 정산 불일치");
                    host.Poll(RoomSession.ResultsDuration);
                }
                Wait(rooms, r => r.State == RoomState.FinalResult);
                int expected = limit == 0 ? oldTotal : newTotal;
                if (guest.Players[0].Score != expected || guest.Players[1].Score != 300 ||
                    guest.Standings[0] != (expected > 300 ? 0 : 1))
                    throw new InvalidDataException($"누적 타격 정산 불일치 · 기대 {expected}점 · 실제 {guest.Players[0].Score}점");
                host.ReturnToLobby();
                Wait(rooms, r => r.State == RoomState.Lobby);
            }
            Console.WriteLine($" 2인 {options.Credits}코인 3라운드  {(mixed ? "얼음+끈끈이" : "얼음만")}  " +
                $"매번 2위의 누적 점수 {oldTotal} → {newTotal}  ·  1위 300점 고정");
        }

        private static string Race(List<RoomSession> rooms, int budget, DeviceKind kind, bool combos)
        {
            var host = rooms[0];
            var options = MatchOptions.Default;
            options.Credits = budget;
            options.Combos = combos;
            Start(rooms, options);
            int cost = RoomSession.DeviceCost(kind);
            int count = kind == DeviceKind.Lava ? 1 : budget / cost;
            for (int i = 0; i < count; i++) host.Place(kind, -6 + 3 * i, 30, 0, 0, 0);
            if (host.Devices.Count != count) throw new InvalidDataException(host.BuildMessage);
            foreach (var room in rooms) room.SkipBuild();
            Wait(rooms, r => r.State == RoomState.Countdown);
            if (rooms.Any(r => r.Players[0].Credits != budget - cost * count))
                throw new InvalidDataException("설치 비용 불일치");
            host.Poll(RoomSession.CountdownDuration);
            Wait(rooms, r => r.State == RoomState.Racing);

            // 각 상대가 1초 간격으로 모든 바닥을 거친다. 용암은 추락 처리 후 재도전한다.
            int partial = 0, tick = 0;
            var sim = new DeviceSimulation(host);
            var rules = host.Scores;
            int perTarget = count * rules.Hit + (combos ? (count - 1) * rules.Combo : 0);
            if (rules.HitKindCap > 0) perTarget = Math.Min(rules.HitKindCap, perTarget);
            for (int slot = 1; slot < rooms.Count; slot++)
            {
                foreach (var device in host.Devices)
                {
                    tick += RoomSession.TickRate;
                    var pose = new RunnerPose { Grounded = true, Position = device.Position, Velocity = Vector3.UnitX };
                    sim.Resolve(tick, slot, ref pose, out _);
                    bool fell = sim.LethalHit(tick, slot);
                    if (fell != (kind == DeviceKind.Lava)) throw new InvalidDataException("용암 판정 불일치");
                    host.SetResult(slot, pose, fell, false, false, tick);
                }
                int hits = host.Players[0].HitPoints;
                if (hits != Math.Min(rules.HitCap, perTarget * slot))
                    throw new InvalidDataException($"적중 점수 불일치 · {kind} {count}개 · {slot}명 · {hits}점");
                if (slot == (rooms.Count - 1 + 3) / 4) partial = hits;
            }

            // 방장이 2등으로 완주했을 때 각 참가자가 받는 타격 내역과 총점까지 비교한다.
            int all = host.Players[0].HitPoints;
            host.SetResult(1, default, false, false, true);
            host.SetResult(0, default, false, false, true);
            for (int slot = 2; slot < rooms.Count; slot++) host.SetResult(slot, default, false, false, true);
            Wait(rooms, r => r.State == RoomState.RoundResult);
            if (rooms.Any(r => r.Players[0].Breakdown.Hit != all || r.Players[0].Score != rules.Second + all))
                throw new InvalidDataException("2위 완주 정산 불일치");

            // 상한 뒤에도 실제로 적중한 장치 수와 적용된 점수를 분리해서 보고해야 한다.
            int opponents = rooms.Count - 1;
            var deviceStats = host.Report.Device(kind);
            var round = host.Report.Rounds[0];
            if (deviceStats.Placed != count || deviceStats.Spent != cost * count ||
                deviceStats.Hits != count * opponents || deviceStats.Points != all ||
                deviceStats.Chains != (combos ? (count - 1) * opponents : 0) ||
                round.Hits != deviceStats.Hits || round.Chains != deviceStats.Chains || round.Points != all ||
                round.Issued != budget * rooms.Count || round.Spent != cost * count ||
                round.Respawns != (kind == DeviceKind.Lava ? opponents : 0) || round.FinishRate != 100)
                throw new InvalidDataException($"방장 통계 불일치 · {kind} {count}개 · {rooms.Count}명");
            host.ReturnToLobby();
            Wait(rooms, r => r.State == RoomState.Lobby);
            return $"{partial,2}/{all,2}";
        }
    }
}
