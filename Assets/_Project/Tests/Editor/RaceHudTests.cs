using NUnit.Framework;

namespace WhoPutThatThere.Tests
{
    public sealed class RaceHudTests
    {
        private const int Rate = RoomSession.TickRate;
        private RecoveryStatus recovery;
        private RoomPlayer runner;

        [SetUp]
        public void SetUp()
        {
            recovery = new RecoveryStatus();
            runner = new RoomPlayer();
        }

        [TestCase(-.2f, false, 0)]
        [TestCase(.875f, false, 87)]
        [TestCase(1f, false, 99)]
        [TestCase(1.2f, false, 99)]
        [TestCase(.98f, true, 100)]
        public void OnlyAConfirmedFinishShowsOneHundredPercent(float projection, bool finished, int expected)
        {
            Assert.That(TrialText.ProgressPercent(projection, finished), Is.EqualTo(expected));
        }

        [Test]
        public void CheckpointSurvivesNoticeAndRespawnProtectionMayOutlastIt()
        {
            runner.CheckpointIndex = 8;
            recovery.Refresh(runner, 1, Rate, 5 * Rate);
            Assert.That(recovery.Message, Is.EqualTo(RecoveryStatus.Notice.Saved));
            recovery.Refresh(runner, 1, 3 * Rate, 5 * Rate);
            Assert.That(recovery.Message, Is.EqualTo(RecoveryStatus.Notice.None));
            Assert.That(recovery.AtCheckpoint, Is.True);

            runner.Respawns++;
            runner.ProtectedUntil = 9 * Rate;
            recovery.Refresh(runner, 1, 4 * Rate, 5 * Rate);
            Assert.That(recovery.Message, Is.EqualTo(RecoveryStatus.Notice.Checkpoint));
            Assert.That(recovery.SecondsLeft, Is.EqualTo(5));
            Assert.That(recovery.Fraction, Is.EqualTo(1f));
            recovery.Refresh(runner, 1, 6 * Rate, 5 * Rate);
            Assert.That(recovery.Message, Is.EqualTo(RecoveryStatus.Notice.None));
            Assert.That(recovery.SecondsLeft, Is.EqualTo(3));
            Assert.That(recovery.Fraction, Is.EqualTo(.6f).Within(.0001f));
            recovery.Refresh(runner, 1, 9 * Rate - 1, 5 * Rate);
            Assert.That(recovery.SecondsLeft, Is.EqualTo(1));
            recovery.Refresh(runner, 1, 9 * Rate, 5 * Rate);
            Assert.That(recovery.SecondsLeft, Is.Zero);
            Assert.That(recovery.Fraction, Is.Zero);
        }

        [Test]
        public void TowerCheckpointShowsActualHeightInsteadOfTheTileIndex()
        {
            Assert.That(RecoveryStatus.HasCheckpoint(null), Is.False);
            Assert.That(RecoveryStatus.HasCheckpoint(CourseLayout.Empty()), Is.False);
            var map = CourseRoutes.Tower();
            Assert.That(RecoveryStatus.HasCheckpoint(map), Is.True);
            runner.CheckpointIndex = map.Tiles.FindLastIndex(tile => tile.Kind == TileKind.Checkpoint);
            recovery.Refresh(runner, 1, 1, 0, map);
            Assert.That(recovery.Height, Is.EqualTo(192));
            runner.CheckpointIndex = -1;
            recovery.Refresh(runner, 1, 2, 0, map);
            Assert.That(recovery.Height, Is.Null);
        }

        [Test]
        public void ManualPracticeRestartClearsTheMarkerWithNoFalseProtection()
        {
            runner.CheckpointIndex = 9;
            recovery.Refresh(runner, 1, 10, 2 * Rate);
            runner.CheckpointIndex = -1;
            runner.Respawns++;
            recovery.Refresh(runner, 1, 11, 2 * Rate);
            Assert.That(recovery.AtCheckpoint, Is.False);
            Assert.That(recovery.Message, Is.EqualTo(RecoveryStatus.Notice.Start));
            Assert.That(recovery.SecondsLeft, Is.Zero);
        }

        [Test]
        public void ChangingRoundOrPlayerDoesNotReplayAnOldNotice()
        {
            runner.Respawns++;
            recovery.Refresh(runner, 1, 50, 0);
            Assert.That(recovery.Message, Is.EqualTo(RecoveryStatus.Notice.Start));
            Assert.That(recovery.Fraction, Is.Zero);
            runner.Reset();
            recovery.Refresh(runner, 2, 0, 0);
            Assert.That(recovery.Message, Is.EqualTo(RecoveryStatus.Notice.None));
            runner.CheckpointIndex = 2;
            recovery.Refresh(runner, 2, 1, 0);
            Assert.That(recovery.AtCheckpoint, Is.True);
            recovery.Refresh(new RoomPlayer(), 2, 1, 0);
            Assert.That(recovery.AtCheckpoint, Is.False);
            Assert.That(recovery.Message, Is.EqualTo(RecoveryStatus.Notice.None));
        }
    }
}
