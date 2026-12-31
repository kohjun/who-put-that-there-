using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;

namespace WhoPutThatThere.Tests
{
    public sealed class RoomReplayTests
    {
        private static MoveInput Run(int sequence) => new MoveInput(sequence, 0, 1, MoveButtons.Sprint);
        private static RunnerPose Grounded => new RunnerPose { Grounded = true, Planar = Vector3.UnitZ * 9 };

        private static Queue<MoveInput> Window(int first)
        {
            var pending = new Queue<MoveInput>();
            for (int i = 0; i < 6; ++i) pending.Enqueue(Run(first + i));
            return pending;
        }

        // 직선 등속 구간의 틱 수만 비교한다. 호스트 자체의 입력 처리와 이동량은 바꾸지 않는다.
        [Test]
        public void HeldInputsAreNotPredictedTwiceAfterAStall()
        {
            var player = new RoomPlayer();
            var replay = new RoomReplay();
            var pending = Window(1);
            int delivered = 0, distance = 0, oldLead = 0, lead = 0, oldStep = 0, step = 0;
            for (int tick = 1; tick <= 22; ++tick)
            {
                pending.Enqueue(Run(tick + 6));
                if (tick != 5 && tick != 6)
                    while (delivered < tick) Assert.IsTrue(player.Enqueue(Run(++delivered)));
                if (player.Consume().Z > 0) ++distance;
                if (tick % 2 != 0) continue;
                MoveInput last = default;
                while (pending.Peek().Sequence <= player.Acknowledged) last = pending.Dequeue();
                int count = pending.Count;
                int skipped = replay.Repeated(2, player.Acknowledged, last, pending, Grounded, false);
                int original = distance + count - tick - 6;
                int corrected = original - skipped;
                oldStep = Math.Max(oldStep, Math.Abs(original - oldLead));
                step = Math.Max(step, Math.Abs(corrected - lead));
                oldLead = original;
                lead = corrected;
                Assert.AreEqual(count, pending.Count);
                if (tick == 6) Assert.AreEqual(2, skipped);
                if (tick == 22) Assert.Zero(skipped);
            }
            Assert.AreEqual(22, distance);
            Assert.AreEqual(2, oldStep);
            Assert.AreEqual(1, step);
        }

        [TestCase(MoveButtons.Jump)]
        [TestCase(MoveButtons.Dive)]
        [TestCase(MoveButtons.Reset)]
        [TestCase(MoveButtons.Rescue)]
        [TestCase(MoveButtons.Shove)]
        [TestCase(MoveButtons.None)]
        public void EveryDistinctCommandAndTurnUsesTheWholeReplay(MoveButtons action)
        {
            var replay = new RoomReplay();
            var window = Window(8);
            Assert.Zero(replay.Repeated(2, 7, Run(7), window, Grounded, false));
            window.Enqueue(new MoveInput(14, 0, 1, action));
            Assert.Zero(replay.Repeated(2, 7, default, window, Grounded, false));
            window = Window(8);
            window.Enqueue(new MoveInput(14, 1, 0, MoveButtons.Sprint));
            Assert.Zero(replay.Repeated(2, 7, default, window, Grounded, false));
            Assert.AreEqual(7, window.Count);
        }

        [Test]
        public void RecoveredPacketsAndInterruptionsCancelOverlapImmediately()
        {
            var replay = new RoomReplay();
            int Stall(RunnerPose pose, bool interrupted = false) =>
                replay.Repeated(2, 5, default, Window(6), pose, interrupted);
            Assert.Zero(replay.Repeated(1, 5, Run(5), Window(6), Grounded, false));
            Assert.AreEqual(2, Stall(Grounded));
            Assert.AreEqual(RoomPlayer.HeldTicks, Stall(Grounded));
            Assert.Zero(Stall(Grounded, true));
            Assert.Zero(Stall(new RunnerPose { Planar = Vector3.UnitZ }));
            Assert.Zero(Stall(new RunnerPose { Planar = Vector3.UnitZ, Grounded = true, Stun = .1f }));
            Assert.Zero(Stall(new RunnerPose { Planar = Vector3.UnitZ, Grounded = true, TrapTicks = 2 }));
            Assert.Zero(replay.Repeated(2, 5, default, Window(7), Grounded, false));
            Assert.AreEqual(2, Stall(Grounded));
            Assert.Zero(replay.Repeated(2, 9, Run(9), Window(10), Grounded, false));
        }

        [Test]
        public void RoundPercentilesIncludeZeroesButNeverClampTheMaximum()
        {
            var t = new RoomTiming();
            for (int i = 1; i <= 100; ++i)
                t.Correction(i <= 51 ? 0 : i * .01f, 0, i % 3);
            Assert.AreEqual(100, t.Corrections);
            Assert.AreEqual(67, t.AdjustedSnapshots);
            Assert.Zero(t.MedianCorrectionCm);
            Assert.AreEqual(95, t.P95CorrectionCm);
            for (int i = 0; i < 10; ++i) t.Correction(4, 2);
            Assert.AreEqual(RoomTiming.CorrectionOverflowCm, t.P95CorrectionCm);
            Assert.AreEqual(400, t.MaxCorrectionCm);
            t.Reset();
            Assert.Zero(t.P95CorrectionCm + t.MedianCorrectionCm + t.Corrections + t.AdjustedSnapshots);
        }
    }
}
