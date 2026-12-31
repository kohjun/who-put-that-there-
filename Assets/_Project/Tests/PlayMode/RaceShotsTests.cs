using NUnit.Framework;
using UnityEngine;

namespace WhoPutThatThere.Tests
{
    public sealed class RaceShotsTests
    {
        private GameObject stage;
        private Transform root, model, hand;
        private RaceCamera rig;

        [SetUp]
        public void Create()
        {
            stage = new GameObject("FinishFixture");
            stage.transform.position = new Vector3(680, 80, 610);
            Transform Child(string name, Transform parent)
            {
                var part = new GameObject(name).transform;
                part.SetParent(parent, false);
                return part;
            }
            root = Child("Motor", stage.transform);
            model = Child("Visual", root);
            hand = Child("Glove", model);
            var lens = Child("Lens", stage.transform).gameObject.AddComponent<Camera>();
            lens.enabled = false;
            rig = lens.gameObject.AddComponent<RaceCamera>();
            rig.Configure(root);
            rig.Snap();
        }

        [TearDown]
        public void Cleanup() => Object.Destroy(stage);

        [TestCase(15)]
        [TestCase(30)]
        [TestCase(120)]
        public void TapeInterpolatesRecordedPoseAndRestoresWithoutMovingCapsule(int hz)
        {
            var tape = new FinishTape(model);
            for (int i = 0; i <= 2 * hz; i++)
            {
                float t = i / (float)hz;
                root.localPosition = Vector3.forward * (6 * t);
                hand.localScale = Vector3.one * (1 + t);
                hand.localRotation = Quaternion.Euler(0, 0, 60 * t);
                tape.Add(t, root, i == 2 * hz);
            }

            Assert.That(tape.Span, Is.InRange(.85f, .89f));
            Vector3 finish = root.position;
            Assert.IsTrue(tape.Show(.5f, out var sample));
            Assert.That(sample.position.z, Is.EqualTo(finish.z - 2.64f).Within(.02f));
            Assert.That(model.position.z, Is.EqualTo(sample.position.z).Within(.002f));
            Assert.That(hand.localScale.x, Is.EqualTo(2.56f).Within(.001f));
            Assert.That(hand.localEulerAngles.z, Is.EqualTo(93.6f).Within(.1f));
            Assert.AreEqual(finish, root.position);
            tape.Restore();
            Assert.AreEqual(Vector3.zero, model.localPosition);
            Assert.AreEqual(Vector3.one * 3, hand.localScale);
            tape.Restore();
            Assert.AreEqual(finish, root.position);
        }

        [Test]
        public void TapeDropsTeleportsAndDoesNotAnimatePhysicsChildren()
        {
            var tape = new FinishTape(model);
            for (int i = 0; i < 12; i++) tape.Add(i * .05f, root);
            root.position += 18 * Vector3.left;
            tape.Add(.6f, root);
            Assert.IsFalse(tape.Show(.5f, out _));
            hand.gameObject.AddComponent<BoxCollider>();
            Assert.IsFalse(new FinishTape(model).Valid);
        }

        [Test]
        public void StartSweepReturnsToAimAndHonoursMouseAndZeroSetting()
        {
            var eye = rig.transform.position;
            var forward = rig.transform.rotation;
            rig.Shots.Grid(rig, root, 2.8);
            Assert.Greater(Vector3.Distance(eye, rig.transform.position), 5);
            Assert.That(rig.Yaw, Is.EqualTo(0));
            rig.Place(0);
            rig.Shots.Grid(rig, root, .15);
            Assert.AreEqual(eye, rig.transform.position);
            Assert.That(Quaternion.Angle(forward, rig.transform.rotation), Is.LessThan(.1f));
            rig.Look(Vector2.right);
            rig.Place(0);
            eye = rig.transform.position;
            rig.Shots.Grid(rig, root, 2.5);
            Assert.AreEqual(eye, rig.transform.position);
            rig.Snap();
            eye = rig.transform.position;
            rig.Reaction = 0;
            rig.Shots.Grid(rig, root, 3);
            Assert.AreEqual(eye, rig.transform.position);
        }

        [Test]
        public void WallKeepsFinishLensOnNearSide()
        {
            var wall = new GameObject("Wall");
            wall.transform.SetParent(stage.transform, false);
            wall.transform.localPosition = new Vector3(0, 1, 3);
            wall.AddComponent<BoxCollider>().size = new Vector3(6, 6, .4f);
            Physics.SyncTransforms();
            rig.Frame(root.position + Vector3.up, Vector3.forward * 5, 0);
            Assert.That(rig.transform.position.z - root.position.z, Is.InRange(1f, 2.8f));
        }

        [Test]
        public void FootprintBoundsRetainEdgesAndRejectDistantSides()
        {
            var planes = new Plane[6];
            GeometryUtility.CalculateFrustumPlanes(rig.GetComponent<Camera>(), planes);
            Assert.IsTrue(RunnerShade.InView(planes, root.position));
            Assert.IsFalse(RunnerShade.InView(planes, rig.transform.position - rig.transform.forward * 6));
            Assert.IsFalse(RunnerShade.InView(planes, root.position + rig.transform.right * 130));
        }
    }
}
