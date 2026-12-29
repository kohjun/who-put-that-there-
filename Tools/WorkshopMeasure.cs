using System;
using System.Diagnostics;
using System.Numerics;

namespace WhoPutThatThere.Tools
{
    // 같은 기기와 Mono로 편집 계산만 비교한다. 카메라 투영, 물리, 렌더링은 측정 대상에서 제외한다.
    internal static class WorkshopMeasure
    {
        private static void Measure(string title, Action body)
        {
            body();
            var ms = new double[7];
            var bytes = new long[7];
            for (int i = 0; i < ms.Length; ++i)
            {
                GC.Collect();
                long before = GC.GetAllocatedBytesForCurrentThread();
                var timer = Stopwatch.StartNew();
                body();
                timer.Stop();
                ms[i] = timer.Elapsed.TotalMilliseconds;
                bytes[i] = GC.GetAllocatedBytesForCurrentThread() - before;
            }
            Array.Sort(ms);
            Array.Sort(bytes);
            Console.WriteLine($"{title} · 7회 중앙값 {ms[3]:0.00}ms · 호출 스레드 할당 {bytes[3]:N0}B");
        }

        private static CourseLayout Sample()
        {
            var map = CourseLayout.Empty();
            for (int i = 0; i < 158; ++i)
            {
                int x = -200 + i % 10 * 12, z = -200 + i / 10 % 4 * 12, height = i / 40 * 20;
                map.Tiles.Add(CourseTile.At(TileKind.Deck, x, z, height));
                map.Devices.Add(new PlacedDevice
                {
                    Kind = DeviceKind.IceFloor, Owner = -1, Position = new Vector3(x, height, z - 2)
                });
                if (i < 2) map.Devices.Add(new PlacedDevice
                {
                    Kind = DeviceKind.JumpPad, Owner = -1, Position = new Vector3(x, height, z + 2)
                });
            }
            return map;
        }

        public static void Main()
        {
            using var room = new RoomSession();
            if (!room.StartLab(Sample(), out var reason)) throw new InvalidOperationException(reason);
            var workshop = new CourseWorkshop(room);
            var drag = new CourseDrag();
            var group = new CourseSelection();
            Func<Vector3, Vector2> project = p => new Vector2(p.X, p.Z);
            Measure("색상 편집 40회", () =>
            {
                for (int i = 0; i < 40; ++i)
                {
                    var next = room.Layout.Clone();
                    var tile = next.Tiles[2 + i];
                    tile.Tint = (tile.Tint + 1) % 8;
                    next.Tiles[2 + i] = tile;
                    if (!workshop.Change(next, out reason)) throw new InvalidOperationException(reason);
                }
            });
            drag.Begin(room.Layout, new Vector2(-221, -221), 4, false, false);
            Measure("영역 선택 2,000회", () =>
            {
                for (int i = 0; i < 2000; ++i)
                {
                    drag.Move(room.Layout, group, new Vector2(-15 + i % 3, -15), project);
                    if (drag.Preview.Count != 318) throw new InvalidOperationException("선택 수가 달라졌습니다.");
                }
            });
        }
    }
}
