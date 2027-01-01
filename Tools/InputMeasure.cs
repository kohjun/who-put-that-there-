using System;
using System.Collections.Generic;
using System.Numerics;

namespace WhoPutThatThere.Tools
{
    // 실제 RoomPlayer와 RoomReplay를 사용한다. 물리, 소켓, 렌더링 시간은 포함하지 않는다.
    internal static class InputMeasure
    {
        private static readonly MoveButtons[] Actions =
            { MoveButtons.Jump, MoveButtons.Dive, MoveButtons.Rescue, MoveButtons.Shove, MoveButtons.Reset };

        public static void Main()
        {
            foreach (int burst in new[] { 3, 6, 12, 24 }) MixedCommands(burst);
            foreach (int burst in new[] { 6, 10, 12, 14 }) StraightRun(burst);
            foreach (int burst in new[] { 3, 6, 12, 24 }) StraightRun(burst, true);
        }

        private static void Enqueue(RoomPlayer player, MoveInput command)
        {
            if (!player.Enqueue(command)) throw new InvalidOperationException($"명령 거절 {command.Sequence}");
        }

        private static void MixedCommands(int maxBurst)
        {
            const int duration = 6000;
            var delays = new List<int>();
            int maxAdvance = 0, bursts = 0;
            for (int seed = 0; seed < RoomSession.Capacity; seed++)
            {
                var random = new Random(seed);
                var player = new RoomPlayer();
                var planned = new Queue<(int tick, MoveInput input)>();
                var transit = new List<MoveInput>();
                int nextBatch = 0, nextAction = 1, lastAdvance = 0;
                for (int tick = 1; tick <= duration + RoomSession.TickRate; tick++)
                {
                    if (tick <= duration)
                    {
                        var buttons = MoveButtons.Sprint;
                        if (tick == nextAction)
                        {
                            buttons |= Actions[random.Next(Actions.Length)];
                            nextAction += random.Next(3, 19);
                        }
                        bool forward = tick % 180 < 90;
                        transit.Add(new MoveInput(tick, forward ? 0 : 1, forward ? 1 : 0, buttons));
                    }
                    if (tick >= nextBatch || tick == duration)
                    {
                        nextBatch = tick + random.Next(1, maxBurst + 1);
                        foreach (var input in transit)
                        {
                            Enqueue(player, input);
                            if (input.Buttons != MoveButtons.Sprint) planned.Enqueue((tick, input));
                        }
                        transit.Clear();
                    }
                    int previous = player.Acknowledged;
                    var used = player.Consume();
                    int advance = player.Acknowledged - previous;
                    maxAdvance = Math.Max(maxAdvance, advance);
                    // 스냅샷 시작 시점에 따라 놓치지 않도록 서로 인접한 모든 두 틱을 본다.
                    if (lastAdvance + advance >= 6) ++bursts;
                    lastAdvance = advance;
                    if ((used.Buttons & ~MoveButtons.Sprint) == 0) continue;
                    if (planned.Count == 0 || !planned.Peek().input.Equals(used))
                        throw new InvalidOperationException($"중복 또는 순서 오류 {seed} {tick}");
                    // 전송 전 대기를 제외하고 호스트에 도착한 뒤부터 센다.
                    delays.Add(tick - planned.Dequeue().tick);
                }
                if (planned.Count != 0 || player.Acknowledged != duration)
                    throw new InvalidOperationException($"미처리 명령 {seed}");
            }
            delays.Sort();
            Console.WriteLine($"최대 {maxBurst}개 묶음   단발 입력 {delays.Count}건 일치   대기 P50 {delays[(delays.Count - 1) / 2]}틱" +
                $"   P95 {delays[(delays.Count * 95 - 1) / 100]}틱   최대 {delays[^1]}틱   한 틱 최대 확인 증가 {maxAdvance}건   두 틱에 6건 이상 {bursts}회");
        }

        private static MoveInput Run(int sequence) => new MoveInput(sequence, 0, 1, MoveButtons.Sprint);

        private static void StraightRun(int burst, bool irregular = false)
        {
            // 등속을 가정해 한 걸음 단위의 변화량을 잰다. 20틱까지는 초기 예열이다.
            var pose = new RunnerPose { Grounded = true, Planar = Vector3.UnitZ * 8.625f };
            var pending = new Queue<MoveInput>();
            for (int i = 1; i <= 8; i++) pending.Enqueue(Run(i));
            var player = new RoomPlayer();
            var replay = new RoomReplay();
            int last = 0, changes = 0, sum = 0, count = 0, max = 0;
            int delivered = 0, distance = 0, previous = 0;
            // 고정 주기는 기존 결과와 직접 비교한다. 불규칙 간격은 동일한 난수열로 재현한다.
            var random = new Random(0);
            int next = 1, duration = irregular ? 30000 : 500;
            for (int tick = 1; tick <= duration; tick++)
            {
                pending.Enqueue(Run(tick + 8));
                if (irregular ? tick >= next : tick % 40 == 0 || tick % 40 >= burst)
                {
                    if (irregular) next = tick + random.Next(1, burst + 1);
                    while (delivered < tick) Enqueue(player, Run(++delivered));
                }
                if (player.Consume().Z > 0) distance++;
                if (tick % RoomSession.SnapshotInterval != 0 || delivered == 0) continue;
                MoveInput confirmed = default;
                while (pending.Peek().Sequence <= player.Acknowledged) confirmed = pending.Dequeue();
                int skipped = replay.Repeated(tick - last, player.Acknowledged, confirmed, pending, pose, false);
                last = tick;
                int lead = distance + pending.Count - skipped - (tick + 8);
                int step = Math.Abs(lead - previous);
                if (tick > 20)
                {
                    count++;
                    if (step > 0) changes++;
                    sum += step;
                    max = Math.Max(max, step);
                }
                previous = lead;
            }
            string method = irregular ? "불규칙 직진 최대" : "직진";
            Console.WriteLine($"{method} {burst}개 묶음   변화 {changes}/{count}   최대 {max}틱   합계 {sum}틱");
        }
    }
}
