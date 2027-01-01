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

        [Test]
        public void BurstConsumesAtMostOneExtraStepPerSnapshotWithoutDeferringNewActions()
        {
            var player = new RoomPlayer();
            Assert.IsTrue(player.Enqueue(Run(1)));
            Assert.AreEqual(1, player.Consume().Sequence);
            // 3틱 동안 이전 명령을 유지하다가 6틱의 직진 명령이 한꺼번에 도착했다.
            for (int i = 0; i < RoomPlayer.HeldTicks; ++i) Assert.AreEqual(1, player.Consume().Sequence);
            for (int i = 2; i <= 7; ++i) Assert.IsTrue(player.Enqueue(Run(i)));
            Assert.AreEqual(3, player.Consume().Sequence);
            Assert.AreEqual(4, player.Consume().Sequence);
            Assert.AreEqual(5, player.Consume().Sequence);
            Assert.AreEqual(6, player.Consume().Sequence);
            Assert.AreEqual(7, player.Consume().Sequence);
            for (int i = 8; i <= 13; ++i) Assert.IsTrue(player.Enqueue(Run(i)));
            Assert.AreEqual(9, player.Consume().Sequence);
            var jump = new MoveInput(14, -1, 0, MoveButtons.Jump);
            Assert.IsTrue(player.Enqueue(jump));
            Assert.AreEqual(12, player.Consume().Sequence);
            Assert.AreEqual(13, player.Consume().Sequence);
            Assert.AreEqual(jump, player.Consume());
            Assert.AreEqual(MoveButtons.None, player.Consume().Buttons);
        }

        [Test]
        public void TenTickBurstSpreadsTheReplayCorrectionAndLeavesNoPermanentBacklog()
        {
            var player = new RoomPlayer();
            var replay = new RoomReplay();
            var pending = Window(1);
            int delivered = 0, distance = 0, previous = 0, total = 0;
            // 등속 이동의 한 틱을 단위 거리로 둔다. 9틱간 보류한 명령과 새 입력을 함께 전달한다.
            for (int tick = 1; tick <= 40; ++tick)
            {
                pending.Enqueue(Run(tick + 6));
                if (tick < 5 || tick >= 14)
                    while (delivered < tick) Assert.IsTrue(player.Enqueue(Run(++delivered)));
                if (player.Consume().Z > 0) ++distance;
                if (tick % 2 != 0) continue;
                MoveInput last = default;
                while (pending.Peek().Sequence <= player.Acknowledged) last = pending.Dequeue();
                int skipped = replay.Repeated(2, player.Acknowledged, last, pending, Grounded, false);
                int lead = distance + pending.Count - skipped - tick - 6;
                int step = Math.Abs(lead - previous);
                Assert.LessOrEqual(step, 1, $"스냅샷 {tick}");
                total += step;
                previous = lead;
            }
            Assert.AreEqual(4, total);
            Assert.AreEqual(38, player.Acknowledged);
            Assert.AreEqual(-4, previous);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void LargeBurstCannotAdvanceEightCommandsInTwoTicks(bool jumpAtEnd)
        {
            var player = new RoomPlayer();
            for (int i = 1; i <= 12; i++)
                Assert.True(player.Enqueue(jumpAtEnd && i == 12
                    ? new MoveInput(i, 0, 1, MoveButtons.Sprint | MoveButtons.Jump)
                    : Run(i)));
            var first = player.Consume();
            var second = player.Consume();
            Assert.That(first.Sequence, Is.InRange(1, 2));
            Assert.That(second.Sequence, Is.InRange(2, jumpAtEnd ? 4 : 3));
            int jumps = 0;
            for (int i = 0; i < 12; i++)
                if ((player.Consume().Buttons & MoveButtons.Jump) != 0) jumps++;
            Assert.AreEqual(12, player.Acknowledged);
            Assert.AreEqual(jumpAtEnd ? 1 : 0, jumps);
        }

        [TestCase(MoveButtons.Jump)]
        [TestCase(MoveButtons.Dive)]
        [TestCase(MoveButtons.Rescue)]
        [TestCase(MoveButtons.Shove)]
        [TestCase(MoveButtons.Reset)]
        public void MatchingActionDoesNotWaitBehindBufferedStepsOrRepeat(MoveButtons button)
        {
            var player = new RoomPlayer();
            var action = new MoveInput(2, 0, 1, MoveButtons.Sprint | button);
            var second = new MoveInput(3, 0, 1, MoveButtons.Sprint | button);
            Assert.True(player.Enqueue(Run(1)));
            Assert.True(player.Enqueue(action));
            Assert.True(player.Enqueue(second));
            Assert.AreEqual(action, player.Consume());
            Assert.AreEqual(2, player.Acknowledged);
            Assert.AreEqual(second, player.Consume());
            Assert.AreEqual(Run(3), player.Consume());
        }

        [Test]
        public void BurstWithJumpOnSixthCommandDoesNotRemoveFourStepsInOneSnapshot()
        {
            var player = new RoomPlayer();
            for (int tick = 1; tick <= 5; tick++) Assert.IsTrue(player.Enqueue(Run(tick)));
            var jump = new MoveInput(6, 0, 1, MoveButtons.Sprint | MoveButtons.Jump);
            Assert.IsTrue(player.Enqueue(jump));
            Assert.IsTrue(player.Enqueue(Run(7)));
            Assert.IsTrue(player.Enqueue(Run(8)));
            Assert.AreEqual(Run(3), player.Consume());
            Assert.AreEqual(Run(5), player.Consume());
            Assert.AreEqual(5, player.Acknowledged);
            Assert.AreEqual(jump, player.Consume());
            Assert.AreEqual(Run(7), player.Consume());
            Assert.AreEqual(Run(8), player.Consume());
            player.Reset();
            Assert.IsTrue(player.Enqueue(Run(1)));
            Assert.AreEqual(Run(1), player.Consume());
        }

        [Test]
        public void EarlyActionCannotReplaceATurnOrSprintChange()
        {
            var player = new RoomPlayer();
            var turn = new MoveInput(2, 1, 0, MoveButtons.Sprint | MoveButtons.Jump);
            var walk = new MoveInput(4, 0, 1, MoveButtons.Dive);
            Assert.True(player.Enqueue(Run(1)));
            Assert.True(player.Enqueue(turn));
            Assert.AreEqual(Run(1), player.Consume());
            Assert.AreEqual(turn, player.Consume());
            Assert.True(player.Enqueue(Run(3)));
            Assert.True(player.Enqueue(walk));
            Assert.AreEqual(Run(3), player.Consume());
            Assert.AreEqual(walk, player.Consume());
        }

        [TestCase(false)]
        [TestCase(true)]
        public void StaleBatchNeverAcknowledgesAnEntireRunInOneTick(bool jumpAtEnd)
        {
            var player = new RoomPlayer();
            for (int i = 1; i <= 24; ++i)
                Assert.True(player.Enqueue(jumpAtEnd && i == 24
                    ? new MoveInput(i, 0, 1, MoveButtons.Sprint | MoveButtons.Jump)
                    : Run(i)));

            int jumps = 0;
            for (int tick = 0; tick < 24; ++tick)
            {
                int previous = player.Acknowledged;
                var input = player.Consume();
                Assert.LessOrEqual(player.Acknowledged - previous, jumpAtEnd ? 5 : 2);
                if ((input.Buttons & MoveButtons.Jump) == 0) continue;
                Assert.AreEqual(24, input.Sequence);
                Assert.LessOrEqual(tick, 6);
                ++jumps;
            }
            Assert.AreEqual(24, player.Acknowledged);
            Assert.AreEqual(jumpAtEnd ? 1 : 0, jumps);
        }

        [Test]
        public void SixTicksOfNormalAcksBetweenBatchesDoNotReleaseAndReapplyOverlap()
        {
            var replay = new RoomReplay();
            int Overlap(int ack) => replay.Repeated(2, ack, Run(ack), Window(ack + 1), Grounded, false);
            Assert.Zero(Overlap(2));
            // 한 틱은 호스트가 직전 명령을 유지했다. 뒤늦은 입력이 확인될 때까지 같은 거리만 제외한다.
            Assert.AreEqual(1, Overlap(3));
            Assert.AreEqual(1, Overlap(5));
            Assert.AreEqual(1, Overlap(7));
            Assert.AreEqual(1, Overlap(9));
            Assert.Zero(Overlap(12));
        }

        [Test]
        public void PeakKeepsTheMatchingSnapshotAndResetsForRematch()
        {
            var timing = new RoomTiming();
            timing.Correction(.2f, 0, 0, 2, 1, 8);
            timing.Correction(1.15f, .16f, 1, 4, 7, 11, -.34f);
            timing.Correction(.9f, .45f, 0, 1, 2, 4, .46f, -.31f);
            timing.Correction(.94f, .11f, 0, 2, 3, 7);
            Assert.AreEqual(31, timing.VisualPeakHeightCm);
            Assert.AreEqual(90, timing.VisualPeakDistanceCm);
            Assert.AreEqual(115, timing.MaxCorrectionCm);
            Assert.AreEqual(45, timing.MaxVisualStepCm);
            Assert.AreEqual(4, timing.PeakTicks);
            Assert.AreEqual(7, timing.PeakAdvance);
            Assert.AreEqual(11, timing.PeakPending);
            Assert.AreEqual(34, timing.PeakVerticalCm);
            timing.Reset();
            Assert.Zero(timing.PeakTicks + timing.PeakAdvance + timing.PeakPending);
            Assert.Zero(timing.VisualPeakHeightCm + timing.VisualPeakDistanceCm);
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
