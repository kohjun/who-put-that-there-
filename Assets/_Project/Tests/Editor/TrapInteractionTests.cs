using System.Numerics;
using NUnit.Framework;

namespace WhoPutThatThere.Tests
{
    public sealed class TrapInteractionTests
    {
        private RoomSession room;
        private TrapInteraction interaction;
        private RoomPlayer target;
        private int blocked;

        [SetUp]
        public void Setup()
        {
            var map = CourseLayout.Empty();
            map.Tiles.Add(CourseTile.At(TileKind.Plaza, 0, 30));
            map.Tiles.Add(CourseTile.At(TileKind.Bubble, 0, 30));
            room = new RoomSession();
            Assert.That(room.StartLab(map, out var reason), Is.True, reason);
            room.SetLabPlaying(true);
            blocked = -1;
            interaction = new TrapInteraction(room, (i, j) => blocked != i);
            for (int i = 0; i < 4; ++i)
            {
                room.Players[i] ??= new RoomPlayer();
                room.Players[i].Pose = new RunnerPose { Position = new Vector3(i, 0, 30) };
            }
            target = room.Players[0];
            var pose = target.Pose;
            Assert.That(new DeviceSimulation(room).Resolve(25, 0, pose, ref pose, out _), Is.True);
            target.Pose = pose;
        }

        [TearDown]
        public void Cleanup() => room.Dispose();

        [Test]
        public void RescueWinsEvenAgainstCloserShoveAndReleasesOnce()
        {
            interaction.Record(1, MoveButtons.Shove, 25, false);
            interaction.Record(2, MoveButtons.Rescue, 25, false);
            interaction.Record(3, MoveButtons.Rescue, 25, false);
            Assert.That(interaction.Resolve(25), Is.EqualTo(1));
            Assert.That(target.Contact.Actor, Is.EqualTo(2));
            Assert.That(target.Contact.Shove, Is.False);
            Assert.That(target.Pose.TrapTicks, Is.Zero);
            Assert.That(room.Players[2].ActionCooldown, Is.EqualTo(24));
            Assert.That(room.Players[1].ActionCooldown, Is.Zero);
            Assert.That(interaction.Resolve(26), Is.Zero);
        }

        [Test]
        public void PushedBubbleCannotBeShovedTwiceAndAThirdPlayerCanCatchIt()
        {
            interaction.Record(1, MoveButtons.Shove, 25, false);
            Assert.That(interaction.Resolve(25), Is.EqualTo(1));
            Assert.That(target.Pose.TrapPushed, Is.True);
            Assert.That(target.Pose.Planar.X, Is.Negative);
            interaction.Record(2, MoveButtons.Shove, 26, false);
            interaction.Record(1, MoveButtons.Rescue, 26, false);
            Assert.That(interaction.Resolve(26), Is.Zero);
            interaction.Record(3, MoveButtons.Rescue, 27, false);
            Assert.That(interaction.Resolve(27), Is.EqualTo(1));
            Assert.That(target.Pose.TrapPushed, Is.False);
            Assert.That(target.Contact.Actor, Is.EqualTo(3));
            Assert.That(target.Contact.Shove, Is.False);
            Assert.That(target.Pose.Planar.X, Is.Positive);
            room.Players[3] = null;
            interaction.Record(0, 0, 28, false);
            Assert.That(target.Contact.Ticks, Is.Zero);
        }

        [Test]
        public void ExcludesWallUpperFloorOutOfReachAndInvalidActors()
        {
            blocked = 1;
            interaction.Record(1, MoveButtons.Rescue, 25, false);
            room.Players[2].Pose = new RunnerPose { Position = new Vector3(0, 4, 30) };
            room.Players[3].Pose = new RunnerPose { Position = new Vector3(3.7f, 0, 30) };
            interaction.Record(2, MoveButtons.Rescue, 25, false);
            interaction.Record(3, MoveButtons.Shove, 25, false);
            Assert.That(interaction.Resolve(25), Is.Zero);
            blocked = -1;
            Assert.That(interaction.Resolve(26), Is.Zero, "벽에 막힌 요청을 재시도하지 않는다");
            var helper = room.Players[1];
            foreach (var pose in new[] { new RunnerPose { Stun = 1 }, new RunnerPose { Ledge = 1 },
                         new RunnerPose { Dive = 1 }, target.Pose })
            {
                helper.Pose = pose;
                var near = helper.Pose;
                near.Position = new Vector3(2, 0, 30);
                helper.Pose = near;
                Assert.That(TrapInteraction.FindTarget(room, 1, 26), Is.EqualTo(-1));
            }
            helper.Pose = new RunnerPose { Position = new Vector3(1, 0, 30) };
            helper.ProtectedUntil = 26;
            Assert.That(TrapInteraction.FindTarget(room, 1, 26), Is.EqualTo(-1));
            target.ProtectedUntil = 27;
            Assert.That(TrapInteraction.FindTarget(room, 1, 27), Is.EqualTo(-1));
            Assert.That(TrapInteraction.FindTarget(room, 1, 28), Is.Zero);
            helper.FinishPlace = 1;
            Assert.That(TrapInteraction.FindTarget(room, 1, 28), Is.EqualTo(-1));
        }

        [TestCase(7, false, 1)]
        [TestCase(8, false, 0)]
        [TestCase(3, true, 0)]
        public void EarlyPressHasShortWindowAndDoesNotSurviveRespawn(int elapsed, bool relocated, int expected)
        {
            var caught = target.Pose;
            target.Pose = default;
            interaction.Record(1, MoveButtons.Rescue, 25, false);
            Assert.That(interaction.Resolve(25), Is.Zero);
            target.Pose = caught;
            interaction.Record(1, 0, 25 + elapsed, relocated);
            Assert.That(interaction.Resolve(25 + elapsed), Is.EqualTo(expected));
        }

        [Test]
        public void ButtonEdgesAreNotRepeatedDuringNetworkGaps()
        {
            var player = room.Players[1];
            Assert.That(player.Enqueue(new MoveInput(1, 0, 0, MoveButtons.Shove | MoveButtons.Sprint)), Is.True);
            Assert.That(player.Enqueue(new MoveInput(2, 0, 0, MoveButtons.Rescue)), Is.True);
            Assert.That(player.Consume().Buttons, Is.EqualTo(MoveButtons.Shove | MoveButtons.Sprint));
            Assert.That(player.Consume().Buttons, Is.EqualTo(MoveButtons.Rescue));
            Assert.That(player.Consume().Buttons, Is.EqualTo(MoveButtons.None));
            player.Reset();
            Assert.That(player.ActionCooldown, Is.Zero);
        }
    }
}
