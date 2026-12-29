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

        private static int Run(RoomSession room, DeviceSimulation sim)
        {
            int result = 0;
            for (int tick = 1; tick <= Ticks; tick++)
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
