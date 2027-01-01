using NUnit.Framework;
using Vec = System.Numerics.Vector3;

namespace WhoPutThatThere.Tests
{
    public sealed class RobotActTests
    {
        [Test]
        public void IdleLooksBeforeTurningThenChecksItsGloveAndStretches()
        {
            RobotAct Idle(float t) => RobotAct.Sample(RobotGesture.Idle, t);
            Assert.Greater(Idle(.39f).Glance, .9f);
            Assert.AreEqual(0, Idle(.39f).Look);
            Assert.Greater(Idle(1).Look, 15);
            Assert.Less(Idle(4).LeftPitch, -45);
            Assert.Greater(Idle(6.8f).Left, Idle(6.8f).Right);
            Assert.Greater(Idle(7.8f).Right, Idle(7.8f).Left);
            Assert.Greater(Idle(10.4f).Right, 70);
            Assert.AreEqual(RobotMood.Laugh, Idle(10.4f).Mood);
            Assert.AreEqual(Idle(0), Idle(12));
        }

        [Test]
        public void VictoryHasItsOwnJumpFootworkAndPose()
        {
            RobotAct Win(float t) => RobotAct.Sample(RobotGesture.Victory, t);
            Assert.Greater(Win(.14f).Crouch, .07f);
            Assert.Greater(Win(.52f).Lift, .15f);
            Assert.Greater(Win(.52f).Step, 25);
            Assert.AreEqual(RobotMood.Star, Win(.52f).Mood);
            Assert.Greater(Win(.88f).Crouch, .05f);
            Assert.Greater(Win(1.38f).Right, Win(1.38f).Left + 60);
            Assert.Greater(Win(2.06f).Left, Win(2.06f).Right + 60);
            Assert.AreEqual(RobotMood.Star, Win(3).Mood);
            Assert.AreEqual(Win(0), Win(3.6f));
            Assert.AreNotEqual(Win(.52f), RobotAct.Sample(RobotGesture.Cheer, .52f));
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void PodiumMotionHasOneJumpPerCycleAndNoFrameStepAtTheLoop(int rate)
        {
            int jumps = 0;
            var previous = RobotAct.Sample(RobotGesture.Victory, 0);
            for (int i = 1; i <= 7.2f * rate; ++i)
            {
                var pose = RobotAct.Sample(RobotGesture.Victory, i / (float)rate);
                if (pose.Lift > 0 && previous.Lift == 0) jumps++;
                Assert.That(pose.Lift, Is.InRange(0, .166f));
                Assert.That(pose.Crouch, Is.InRange(0, .09f));
                Assert.That(pose.Left, Is.InRange(0, 115));
                Assert.That(pose.Right, Is.InRange(0, 115));
                Assert.That(System.Math.Abs(pose.Twist - previous.Twist), Is.LessThan(8));
                Assert.That(System.Math.Abs(pose.Lift - previous.Lift), Is.LessThan(.048f));
                previous = pose;
            }
            Assert.AreEqual(2, jumps);
        }

        [Test]
        public void ResultPoseFollowsTheRoundClockAndOnlyRetriesOnce()
        {
            Assert.AreEqual(RobotGesture.Defeat, Showroom.ResultPose(true, 1, .84f, out float age));
            var sad = RobotAct.Sample(RobotGesture.Defeat, age);
            Assert.AreEqual(RobotMood.Sad, sad.Mood);
            Assert.Less(sad.Glance, -.9f);
            Assert.Less(sad.LeftPitch, -70);
            Assert.AreEqual(0, sad.RightReach);
            Assert.AreEqual(RobotGesture.Defeat, Showroom.ResultPose(true, 1, 2.35f, out age));
            var retry = RobotAct.Sample(RobotGesture.Defeat, age);
            Assert.AreEqual(RobotMood.Focus, retry.Mood);
            Assert.Greater(retry.Right, 70);
            Assert.Greater(retry.RightReach, .16f);
            Assert.Less(retry.Crouch, sad.Crouch);
            Assert.AreEqual(default(RobotAct), RobotAct.Sample(RobotGesture.Defeat, RobotAct.DefeatDuration));
            Assert.AreEqual(RobotGesture.Cheer, Showroom.ResultPose(true, 1, RobotAct.DefeatDuration, out age));
            Assert.AreEqual(0f, age);
            Assert.AreEqual(RobotGesture.Victory, Showroom.ResultPose(false, 0, 2.8f, out age));
            var salute = RobotAct.Sample(RobotGesture.Victory, age);
            Assert.Greater(salute.Right, 105);
            Assert.Greater(salute.RightReach, .3f);
            Assert.Greater(salute.Wrist, 40);
            Assert.AreEqual(RobotGesture.Cheer, Showroom.ResultPose(false, 2, 1.4f, out age));
        }

        [Test]
        public void TemporaryGesturesReturnToTheChosenFaceAndPose()
        {
            foreach (var gesture in new[] { RobotGesture.Wave, RobotGesture.Cheer, RobotGesture.Bow })
            {
                var end = RobotAct.Sample(gesture, RoomSession.GestureDuration);
                Assert.AreEqual(RobotMood.Outfit, end.Mood);
                Assert.AreEqual(0, end.Crouch);
                Assert.AreEqual(0, end.Left);
                Assert.AreEqual(0, end.Right);
                Assert.AreEqual(0, end.Wrist);
                Assert.AreEqual(0, end.Lift);
            }
        }

        [Test]
        public void GlancesLeadTheHandsAndLandingsSwitchTheSupportFoot()
        {
            var wave = RobotAct.Sample(RobotGesture.Wave, .61f);
            Assert.Greater(wave.RightReach, .15f);
            Assert.Greater(wave.Step, 25);
            Assert.Greater(wave.EyeBeat, .95f);
            var first = RobotAct.Sample(RobotGesture.Cheer, .42f);
            var second = RobotAct.Sample(RobotGesture.Cheer, 1.05f);
            Assert.Less(first.Step, -30);
            Assert.Greater(second.Step, 30);
            Assert.Greater(first.LeftReach, first.RightReach);
            Assert.Greater(second.RightReach, second.LeftReach);
            var look = RobotAct.Sample(RobotGesture.Victory, .96f);
            Assert.Greater(look.Glance, .95f);
            Assert.AreEqual(0, look.RightReach);
            var finale = RobotAct.Sample(RobotGesture.Victory, 2.8f);
            Assert.Greater(finale.RightReach, .2f);
            Assert.Greater(finale.EyeBeat, .98f);
            foreach (var gesture in new[] { RobotGesture.Wave, RobotGesture.Cheer, RobotGesture.Bow })
            {
                var end = RobotAct.Sample(gesture, RoomSession.GestureDuration);
                Assert.AreEqual(0, end.EyeLift);
                Assert.AreEqual(0, end.EyeBeat);
                Assert.AreEqual(0, end.LeftReach + end.RightReach);
                Assert.AreEqual(0, end.Step);
            }
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void SecondHitStartsAFreshExpressionAndReversesTheBrace(int rate)
        {
            var motion = new RunnerMotion();
            var pose = new RunnerPose { Velocity = Vec.UnitX * 12, Stun = .23f };
            RobotAct Draw()
            {
                for (int i = 0; i < rate / 10; ++i) motion.Step(pose, 1f / rate, 2.65f);
                return RobotAct.Stagger(motion);
            }
            var first = Draw();
            Assert.Greater(first.LeftReach, .28f);
            Assert.Greater(first.EyeRoll, 5);
            var held = Draw();
            Assert.Less(held.EyeRoll, 0, "기절 상태를 반복해서 그려도 눈의 움직임이 이어진다.");
            pose.Velocity *= -1;
            pose.Stun += .14f;
            var next = Draw();
            Assert.That(next.EyeRoll, Is.EqualTo(first.EyeRoll).Within(.001f));
            Assert.AreEqual(first.LeftReach, next.RightReach);
            Assert.AreEqual(first.Glance, -next.Glance);
            pose = default;
            Assert.AreEqual(default(RobotAct), Draw());
        }

        [Test]
        public void TrapBodyLanguageUsesTheRemainingTicksAndStopsOnRelease()
        {
            var signatures = new System.Collections.Generic.HashSet<RobotAct>();
            for (int i = 0; i < MapTrapRules.Count; i++)
            {
                var kind = (TileKind)((int)TileKind.Taffy + i);
                var pose = new RunnerPose { Trap = kind, TrapTicks = MapTrapRules.Duration(kind) / 2 };
                var act = RobotAct.Trapped(pose);
                Assert.AreNotEqual(default(RobotAct), act);
                Assert.IsTrue(signatures.Add(act), kind.ToString());
                Assert.AreEqual(act, RobotAct.Trapped(pose));
                if (kind == TileKind.Bubble)
                {
                    pose.TrapPushed = true;
                    Assert.AreNotEqual(act, RobotAct.Trapped(pose));
                }
                pose.TrapTicks = 0;
                Assert.AreEqual(default(RobotAct), RobotAct.Trapped(pose));
            }
        }

        [Test]
        public void DirectionalBraceMirrorsTheImpactAndHeadRecoversBeforeTheWrist()
        {
            RobotAct Brace(int side)
            {
                var motion = new RunnerMotion();
                motion.Step(new RunnerPose { Grounded = true, Velocity = Vec.UnitX * side * 12, Stun = .24f }, .05f, 2.65f);
                // 회전이 끝나기 전에는 손을 짚지 않는다. 같은 95ms 기상 시점의 자세를 비교한다.
                for (int i = 0; i < 5; i++) motion.Step(new RunnerPose { Grounded = true }, .092f, 2.65f);
                Assert.That(motion.GetUp, Is.Zero.Within(.001f));
                motion.Step(new RunnerPose { Grounded = true }, .095f, 2.65f);
                return RobotAct.Stand(motion);
            }
            var left = Brace(-1);
            var right = Brace(1);
            Assert.Less(right.LeftPitch, right.RightPitch);
            Assert.AreEqual(left.LeftPitch, right.RightPitch);
            Assert.AreEqual(left.Twist, -right.Twist);
            Assert.Less(ImpactRig.ReleaseWeight(0, .1f), ImpactRig.ReleaseWeight(1, .1f));
            Assert.Less(ImpactRig.ReleaseWeight(1, .1f), ImpactRig.ReleaseWeight(7, .1f));
            Assert.AreEqual(0, ImpactRig.ReleaseWeight(7, 0));
        }

        [Test]
        public void HitsAndBubbleStateOverrideEmotesWithoutChangingThePose()
        {
            var motion = new RunnerMotion();
            var pose = new RunnerPose { Grounded = true };
            RobotMood Read(bool reaching = false, bool push = false)
            {
                var before = pose;
                motion.Step(pose, 1f / 60, 2.65f);
                var mood = RobotAct.Reaction(motion, pose, RobotMood.Laugh, reaching, push);
                Assert.AreEqual(before, pose);
                return mood;
            }
            Assert.AreEqual(RobotMood.Laugh, Read());
            Assert.AreEqual(RobotMood.Wink, Read(true));
            Assert.AreEqual(RobotMood.Focus, Read(true, true));
            pose.Trap = TileKind.Bubble;
            pose.TrapTicks = 19;
            Assert.AreEqual(RobotMood.Wide, Read());
            pose.TrapPushed = true;
            Assert.AreEqual(RobotMood.Squeeze, Read());
            pose.Stun = .3f;
            Assert.AreEqual(RobotMood.Dizzy, Read());
            pose = new RunnerPose { Velocity = Vec.UnitY * -12, Vertical = -12 };
            Assert.AreEqual(RobotMood.Wide, Read());
            pose = new RunnerPose { Grounded = true };
            for (int i = 0; i < 2; i++) Read();
            Assert.AreEqual(RobotMood.Squeeze, Read());
        }
    }
}
