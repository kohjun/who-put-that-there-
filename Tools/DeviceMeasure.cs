using System;
using System.Diagnostics;
using System.Numerics;

namespace WhoPutThatThere.Tools
{
    // 같은 이동 선분으로 16개 슬롯의 환경 효과와 장치 판정만 반복한다.
    // 모터, 렌더링, 통신, 배치 유효성, 점수는 측정 범위에서 제외한다.
    internal static class DeviceMeasure
    {
        private const int Ticks = 120;

        public static void Main()
        {
            foreach (int count in new[] { 8, 160, RoomSession.MaxDevices }) Measure(count);
            for (int i = 1; i <= OfficialCourses.Count; i++) Course(OfficialCourses.Create((CourseTheme)i));
            for (int i = 0; i < ChallengeCourses.Count; i++) Course(ChallengeCourses.Create(i));
            for (int i = 0; i < KineticCourses.Count; i++) Course(KineticCourses.Create(i));
        }

        private static void Measure(int count)
        {
            using var room = new RoomSession();
            if (!room.StartLab(CourseLayout.Empty(), out var reason)) throw new InvalidOperationException(reason);
            for (int i = 1; i < RoomSession.Capacity; ++i) room.Players[i] = new RoomPlayer();

            // 사전 배치 상한과 관계없이 대전 후반 560개 부하를 재현하는 합성 장치 배열이다.
            var devices = room.Layout.Devices;
            for (int i = 0; i < count; i++)
            {
                var position = new Vector3(i % 14 * 8 - 56, i / 140 * 12, i / 14 % 10 * 8 - 40);
                devices.Add(new PlacedDevice
                {
                    Kind = (DeviceKind)(i % DeviceSpec.Count), Position = position,
                    Exit = position + Vector3.UnitX * 5, Owner = -1, Rotation = i % 4
                });
            }

            var ms = new double[7];
            var bytes = new long[7];
            var init = new long[7];
            var timer = new Stopwatch();
            int expected = 0;
            for (int trial = -1; trial < ms.Length; ++trial)
            {
                room.SetLabPlaying(true);
                foreach (var player in room.Players) player.Reset();
                long setup = GC.GetAllocatedBytesForCurrentThread();
                var sim = new DeviceSimulation(room);
                if (trial >= 0) init[trial] = GC.GetAllocatedBytesForCurrentThread() - setup;
                GC.Collect();
                long before = GC.GetAllocatedBytesForCurrentThread();
                timer.Restart();
                int result = Run(room, sim);
                timer.Stop();
                long heap = GC.GetAllocatedBytesForCurrentThread() - before;
                if (trial < 0) { expected = result; continue; }
                if (result != expected) throw new InvalidOperationException("같은 입력의 장치 판정 결과가 달라졌습니다.");
                ms[trial] = timer.Elapsed.TotalMilliseconds;
                bytes[trial] = heap;
            }
            Array.Sort(init);
            Array.Sort(ms);
            Array.Sort(bytes);
            Console.WriteLine($"장치 {count}개 · {RoomSession.Capacity}슬롯 × {Ticks}틱 · 7회 중앙값 {ms[3]:0.00}ms" +
                $" · 초기화 할당 {init[3]:N0}B · 검사 할당 {bytes[3]:N0}B · 결과 {expected:X8}");
        }

        // 실제 프리셋 분포에서 중립 장치에 닿는 부하를 비교한다. 16명의 실제 경로는 재현하지 않는다.
        private static void Course(CourseLayout layout)
        {
            const int samples = 7;
            const int length = KineticMotion.RotorPeriod;
            using var room = new RoomSession();
            if (!room.StartLab(layout, out var reason)) throw new InvalidOperationException(reason);
            for (int i = 1; i < RoomSession.Capacity; i++) room.Players[i] = new RoomPlayer();
            if (layout.Devices.Count == 0)
            {
                Console.WriteLine($"{layout.Name} · 중립 장치 없음");
                return;
            }

            var durations = new long[samples * length];
            var heap = new long[samples];
            int expected = 0;
            // 한 주기를 예열한다. 초기화와 재설정 중의 할당 및 시간을 표본에서 제외한다.
            for (int trial = -1; trial < samples; trial++)
            {
                room.SetLabPlaying(true);
                foreach (var player in room.Players) player.Reset();
                var sim = new DeviceSimulation(room);
                int result = 0;
                long before = GC.GetAllocatedBytesForCurrentThread();
                for (int t = 0; t < length; t++)
                {
                    long start = Stopwatch.GetTimestamp();
                    result = Step(room, sim, t + 1, result);
                    long ticks = Stopwatch.GetTimestamp() - start;
                    if (trial >= 0) durations[trial * length + t] = ticks;
                }
                if (trial < 0) { expected = result; continue; }
                heap[trial] = GC.GetAllocatedBytesForCurrentThread() - before;
                if (result != expected) throw new InvalidOperationException(layout.Name + " 장치 판정 불일치");
            }
            Array.Sort(durations);
            Array.Sort(heap);
            double Percentile(int rank) => durations[(rank * durations.Length - 1) / 100] * 1000000d / Stopwatch.Frequency;
            Console.WriteLine($"{layout.Name} · 장치 {layout.Devices.Count}개 · {RoomSession.Capacity}슬롯 × {length}틱 × {samples}회" +
                $" · 틱당 P50 {Percentile(50):F1} / P95 {Percentile(95):F1} μs · 회당 할당 중앙값 {heap[samples / 2]:N0}B · 결과 {expected:X8}");
        }

        private static int Run(RoomSession room, DeviceSimulation sim)
        {
            int result = 0;
            for (int tick = 1; tick <= Ticks; tick++)
                result = Step(room, sim, tick, result);
            return result;
        }

        private static int Step(RoomSession room, DeviceSimulation sim, int tick, int result)
        {
            for (int slot = 0; slot < RoomSession.Capacity; slot++)
            {
                int id = (slot * 37 + tick / 12 * 17) % room.Devices.Count;
                var start = new RunnerPose
                {
                    Position = room.Devices[id].Position + Vector3.UnitX * ((tick % 12 - 6) * .4f),
                    Grounded = true
                };
                var end = start;
                var wind = sim.EnvironmentVelocity(start, out var steer, out var brake, out var pace);
                end.Position += Vector3.UnitX * .4f + wind / RoomSession.TickRate;
                bool changed = sim.Resolve(tick, slot, start, ref end, out bool warped);
                unchecked
                {
                    result = 31 * result + room.Players[slot].LastDevice;
                    result = 31 * result + (changed ? 1 : 0) + (warped ? 2 : 0) + (sim.LethalHit(tick, slot) ? 4 : 0);
                    result = 31 * result + (int)((end.Velocity.X + end.Velocity.Z + end.Vertical + wind.X +
                        wind.Z + steer + brake + pace) * 1000);
                }
            }
            return result;
        }
    }
}
