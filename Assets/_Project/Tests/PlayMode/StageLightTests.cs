#if UNITY_EDITOR
using NUnit.Framework;
using UnityEngine;
using V = System.Numerics.Vector3;

namespace WhoPutThatThere.Tests
{
    public sealed class StageLightTests
    {
        [Test]
        public void CanopySeparatesFloorsAndDoesNotBakeMovingDecks()
        {
            var map = CourseLayout.Empty();
            map.Tiles.Clear();
            map.Tiles.Add(CourseTile.At(TileKind.Deck, 0, 0).Sized(12, 12));
            map.Tiles.Add(CourseTile.At(TileKind.Rotor, 0, 0, 8));
            Assert.IsNull(DeckShelter.Bake(map));
            map.Tiles.Add(CourseTile.At(TileKind.Deck, 0, 0, 6).Sized(6, 6));
            var field = DeckShelter.Bake(map);
            Assert.That(field.Nearest(Vector3.zero), Is.GreaterThan(50));
            Assert.Zero(field.Nearest(Vector3.up * 6));
            Assert.Zero(field.Nearest(Vector3.right * 7));
            Assert.LessOrEqual(field.Data.Length, 128 * 96 * 128);
        }

        [Test]
        public void ToeLiftShortensContactAndHandsReleaseIndependently()
        {
            var boot = new GameObject("Sole").transform;
            var palm = new GameObject("Hand").transform;
            try
            {
                palm.position = Vector3.up * .235f;
                var flat = new GroundPatch(boot, palm, Vector3.zero, Vector3.up, Vector3.forward);
                Assert.AreEqual(1f, flat.Load);
                Assert.AreEqual(1f, flat.Boot(Vector3.zero).w);
                Assert.AreEqual(Vector2.zero, flat.Palm(Vector3.zero, Vector3.right, Vector3.forward));
                boot.rotation = Quaternion.Euler(-30, 0, 0);
                palm.position = Vector3.up;
                var tilt = new GroundPatch(boot, palm, Vector3.zero, Vector3.up, Vector3.forward);
                Assert.Zero(tilt.PalmLoad);
                Assert.Greater(tilt.Boot(Vector3.zero).y, 0);
                Assert.Greater(tilt.Boot(Vector3.forward).y - tilt.Boot(Vector3.zero).y, flat.Boot(Vector3.forward).y);
                boot.position = Vector3.up;
                Assert.Zero(new GroundPatch(boot, null, Vector3.zero, Vector3.up, Vector3.forward).Load);
            }
            finally
            {
                Object.Destroy(boot.gameObject);
                Object.Destroy(palm.gameObject);
            }
        }

        [Test]
        public void AngularKickMirrorsTheStruckSideAndLeavesRestPoseStill()
        {
            Vector3 lever = Vector3.down * .12f;
            var left = ImpactRig.Swing(1, new Vector3(9, 3, 4), lever);
            var right = ImpactRig.Swing(2, new Vector3(-9, 3, 4), lever);
            Assert.That(Vector3.Distance(left, new Vector3(right.x, -right.y, -right.z)), Is.LessThan(.001f));
            Assert.Greater(left.magnitude, ImpactRig.Swing(2, new Vector3(9, 3, 4), lever).magnitude);
            for (int i = 0; i < 13; i++) Assert.AreEqual(Vector3.zero, ImpactRig.Swing(i, Vector3.zero, lever));
        }

        [TestCase(false, 20)]
        [TestCase(true, 8)]
        public void ImpactDrawsOncePerStrikeAndClearsOnWarp(bool economy, int limit)
        {
            var eye = new GameObject("Eye").transform;
            var mesh = new SignalMesh(eye);
            try
            {
                var wake = new ImpactWake();
                var runner = new RoomPlayer { Pose = new RunnerPose { Position = V.UnitZ * 6 } };
                wake.Observe(runner, 1, .016f);
                var hit = new RunnerPose { Position = V.UnitZ * 6, Velocity = new V(10, 5, 0), Stun = .35f };
                runner.Pose = hit;
                wake.Observe(runner, 3, .016f);
                Assert.IsTrue(wake.Active);
                Assert.Greater(wake.Direction.x, .8f);
                mesh.Begin(eye);
                wake.Draw(mesh, eye, Vector3.forward * 6, economy);
                Assert.That(mesh.Count, Is.InRange(1, limit));
                wake.Observe(runner, 3, ImpactWake.Duration);
                Assert.IsFalse(wake.Active);
                runner.Pose = default;
                wake.Observe(runner, 4, .016f);
                runner.Pose = hit;
                wake.Observe(runner, 5, .016f);
                Assert.IsTrue(wake.Active);
                runner.Warps++;
                wake.Observe(runner, 6, .016f);
                Assert.IsFalse(wake.Active);
            }
            finally
            {
                mesh.Dispose();
                Object.Destroy(eye.gameObject);
            }
        }
    }
}
#endif
