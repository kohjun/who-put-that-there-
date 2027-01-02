#if UNITY_EDITOR
using NUnit.Framework;
using UnityEngine;
using UnityEditor;
using Vec = System.Numerics.Vector3;

namespace WhoPutThatThere.Tests
{
    public sealed class WindupActingTests
    {
        [TestCase(false)]
        [TestCase(true)]
        public void MouldingStaysOnTheHelmetInBothLods(bool far)
        {
            var stock = Resources.Load<WindupSkin>(WindupSkin.Resource);
            var source = far ? stock.suitFar : stock.suit;
            var mesh = WindupShell.Make(stock, far);
            try
            {
                Assert.IsEmpty(source.uv2);
                var shell = mesh.uv2;
                var weights = mesh.boneWeights;
                var vertices = mesh.vertices;
                Assert.AreEqual(vertices.Length, shell.Length);
                int upper = 0, lower = 0;
                for (int i = 0; i < shell.Length; i++)
                {
                    if (weights[i].boneIndex0 == 0)
                    {
                        Assert.AreEqual(Vector2.zero, shell[i]);
                        continue;
                    }
                    Assert.That(shell[i].x, Is.InRange(1.99f, 4.01f));
                    Assert.That((shell[i].x - 3) * .439f + .34762f, Is.EqualTo(vertices[i].y).Within(.0001f));
                    Assert.That(shell[i].y * .465f - .04154f, Is.EqualTo(vertices[i].z).Within(.0001f));
                    if (shell[i].x - 3 + .41f + .16f * shell[i].y > 0) ++upper;
                    else ++lower;
                }
                Assert.Positive(upper);
                Assert.Positive(lower);
            }
            finally { Object.Destroy(mesh); }
        }

        [TestCase(15)]
        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void LegTargetCrossesAtTheSupportPhase(int hz)
        {
            // 초당 세 보폭의 정속 주행에서 보간된 발은 지지하는 쪽이 바뀔 때 중립을 지난다.
            float cycles = 3f / hz;
            float blend = 1 - Mathf.Exp(-19f / hz);
            float lead = RobotAct.LegLead(cycles, blend);
            float foot = 0;
            for (int i = 1; i <= hz; ++i)
                foot = Mathf.Lerp(foot, Mathf.Sin(i * cycles * 2 * Mathf.PI + lead), blend);
            Assert.That(lead, Is.InRange(.01f, .8f));
            Assert.That(foot, Is.EqualTo(0).Within(.001f));
            Assert.AreEqual(0, RobotAct.LegLead(0, blend));
            Assert.AreEqual(0, RobotAct.LegLead(.5f, blend));
            Assert.AreEqual(0, RobotAct.LegLead(cycles, 1));
        }

        [Test]
        public void OutsideGloveCountersTheTurnAndBothHandsBraceForBraking()
        {
            var right = RobotAct.Stride(.8f, .6f, 1, 1);
            var left = RobotAct.Stride(-.8f, -.6f, 1, -1);
            Assert.AreEqual(right.Left, left.Right);
            Assert.AreEqual(right.LeftReach, left.RightReach);
            Assert.AreEqual(right.Glance, -left.Glance);
            Assert.Greater(right.Left, right.Right);
            var brake = RobotAct.Stride(.8f, .6f, 1, 0, -1);
            Assert.Less(brake.LeftPitch, right.LeftPitch);
            Assert.Less(brake.RightPitch, right.RightPitch);
            Assert.Greater(brake.Crouch, right.Crouch);
        }

        [Test]
        public void JumpLeadsWithOppositeGloveAndGivesWayToLanding()
        {
            var left = RobotAct.Airborne(.7f, 1, 0, 1, 1);
            var right = RobotAct.Airborne(.7f, 1, 0, 1, -1);
            Assert.Greater(left.Step, 0);
            Assert.Greater(left.RightReach, left.LeftReach);
            Assert.AreEqual(left.Step, -right.Step);
            Assert.AreEqual(left.RightReach, right.LeftReach);
            Assert.AreEqual(left.Right, right.Left);
            Assert.AreEqual(left.Twist, -right.Twist);
            Assert.Less(left.Nodding, RobotAct.Airborne(0, 0, 0, 1, 1).Nodding);
            Assert.AreEqual(default(RobotAct), RobotAct.Airborne(-.5f, .3f, 1, 1, -1));
        }

        [Test]
        public void SameRunTurnAndJumpSamplesMoveLocalAndDisplayedLimbsTogether()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                "Assets/_Project/Prefabs/Characters/WhoPutThatThereRunner.prefab");
            var local = Object.Instantiate(prefab).GetComponent<PlayerMotor>();
            var remote = Object.Instantiate(prefab).GetComponent<PlayerMotor>();
            try
            {
                remote.GetComponent<CharacterController>().enabled = false;
                var first = local.GetComponentInChildren<RunnerVisual>();
                var second = remote.GetComponentInChildren<RunnerVisual>();
                var a = first.GetComponent<WindupRig>().ImpactBones();
                var b = second.GetComponent<WindupRig>().ImpactBones();
                for (int i = 0; i < 42; i++)
                {
                    bool air = i >= 15 && i < 35;
                    float vertical = air ? 8 - .8f * (i - 15) : 0;
                    var pose = new RunnerPose
                    {
                        Position = new Vec(714, 291, 701 + i * .24f),
                        Velocity = new Vec(0, vertical, 7.2f), Vertical = vertical, Grounded = !air,
                        Yaw = Mathf.Min(i, 12) * 2
                    };
                    local.RestorePose(pose);
                    remote.DisplayPose(pose);
                    var before = local.CapturePose();
                    var snapshot = remote.CapturePose();
                    first.Animate(1f / 30);
                    second.Animate(1f / 30);
                    Assert.AreEqual(before, local.CapturePose());
                    Assert.AreEqual(snapshot, remote.CapturePose());
                    for (int j = 0; j < a.Length; j++)
                        Assert.Greater(Mathf.Abs(Quaternion.Dot(a[j].localRotation, b[j].localRotation)), .9999f);
                }
            }
            finally
            {
                Object.Destroy(local.gameObject);
                Object.Destroy(remote.gameObject);
            }
        }

        [Test]
        public void OnlyHappyExpressionsUsePairedCheekLights()
        {
            foreach (var mood in new[] { RobotMood.Wink, RobotMood.Laugh, RobotMood.Focus, RobotMood.Squeeze })
            {
                var face = WindupFace.Get(mood);
                int left = 0, right = 0;
                var points = face.vertices;
                var uv = face.uv;
                for (int i = 0; i < uv.Length; ++i)
                {
                    if (Mathf.FloorToInt(uv[i].x * 16) != 6 || points[i].y >= -.04f) continue;
                    if (points[i].x > 0) ++right;
                    else ++left;
                }
                Assert.AreEqual(left, right);
                Assert.AreEqual(mood is RobotMood.Wink or RobotMood.Laugh, left > 0);
            }
        }
    }
}
#endif
