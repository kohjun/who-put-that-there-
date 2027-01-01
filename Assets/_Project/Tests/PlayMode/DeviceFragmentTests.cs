using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace WhoPutThatThere.Tests
{
    public sealed class DeviceFragmentTests
    {
        private GameObject parent;
        private SignalMesh mesh;
        private DeviceStrokes strokes;
        private readonly DeviceFragments effects = new DeviceFragments();

        [SetUp]
        public void Prepare()
        {
            parent = new GameObject("Fragments");
            parent.transform.SetPositionAndRotation(new Vector3(3, 3, -4), Quaternion.Euler(25, -33, 0));
            mesh = new SignalMesh(parent.transform);
            strokes = new DeviceStrokes(mesh);
        }

        [TearDown]
        public void Release()
        {
            mesh.Dispose();
            Object.Destroy(parent);
        }

        private Vector3[] Render(PlacedDevice device, DeviceSpec spec, float phase, bool economy)
        {
            mesh.Begin(parent.transform);
            strokes.Breakup(device, spec, Vector3.zero, phase, false, economy);
            mesh.Submit();
            Assert.That(mesh.Count, Is.InRange(1, DeviceFragments.Cost), device.Kind.ToString());
            return parent.GetComponentInChildren<MeshFilter>().sharedMesh.vertices;
        }

        [TestCase(false)]
        [TestCase(true)]
        public void EveryReactionHasDistinctRepeatableGeometryInsideTheLimit(bool economy)
        {
            var all = new List<Vector3[]>();
            for (int index = 0; index < DeviceSpec.Count; ++index)
            {
                var d = new PlacedDevice { Kind = (DeviceKind)index, Rotation = 1 };
                var s = DeviceSpec.Default(d.Kind);
                var pose = Render(d, s, .31f, economy);
                Assert.That(pose.All(v => v.sqrMagnitude < 300), Is.True, d.Kind.ToString());
                Assert.That(all.Any(other => other.SequenceEqual(pose)), Is.False, d.Kind.ToString());
                all.Add(pose);
                Assert.That(Render(d, s, .72f, economy).SequenceEqual(pose), Is.False, d.Kind.ToString());
                Assert.That(Render(d, s, .31f, economy).SequenceEqual(pose), Is.True, d.Kind.ToString());
            }
            Assert.That(parent.GetComponentsInChildren<MeshRenderer>().Length, Is.EqualTo(1));
            Assert.That(parent.GetComponentsInChildren<Collider>(), Is.Empty);
            Assert.That(parent.GetComponentsInChildren<Rigidbody>(), Is.Empty);
        }

        [Test]
        public void OverlappingHitsKeepOneFullBurstAndIndependentSightLinesStayDetailed()
        {
            var d = new PlacedDevice { Kind = DeviceKind.Bumper };
            var spec = DeviceSpec.Default(d.Kind);
            effects.Begin(Vector3.zero, Vector3.forward, false);
            foreach (var point in new[] { (0, 9), (0, 6), (3, 3), (0, 3) })
            {
                d.Position.X = point.Item1;
                d.Position.Z = point.Item2;
                effects.Collect(0, d, spec, 1, 0, 1);
            }
            Assert.That(effects.Count, Is.EqualTo(4));
            Assert.That(effects.Simplify(0), Is.False);
            Assert.That(effects.Simplify(1), Is.False);
            Assert.That(effects.Simplify(2), Is.True);
            Assert.That(effects.Simplify(3), Is.True);
        }

        [TestCase(DeviceKind.RotatingHammer)]
        [TestCase(DeviceKind.Pendulum)]
        [TestCase(DeviceKind.MovingWall)]
        public void StrikeStreaksFollowTheImpulseOnBothLegs(DeviceKind kind)
        {
            var d = new PlacedDevice { Kind = kind };
            foreach (var impulse in new[] { Vector3.forward, Vector3.back })
            {
                mesh.Begin(parent.transform);
                strokes.Breakup(d, DeviceSpec.Default(kind), Vector3.zero, .42f, false, false, impulse);
                mesh.Submit();
                var vertices = parent.GetComponentInChildren<MeshFilter>().sharedMesh.vertices;
                Assert.That(vertices.Length, Is.Positive);
                for (int i = 0; i < vertices.Length; i += 4)
                {
                    var head = parent.transform.TransformPoint((vertices[i] + vertices[i + 1]) * .5f);
                    var tail = parent.transform.TransformPoint((vertices[i + 2] + vertices[i + 3]) * .5f);
                    Assert.That(Vector3.Dot(head - tail, impulse), Is.Positive);
                }
            }
        }

        [Test]
        public void BrokenPlateFallsFromItsRotatedFootprint()
        {
            var d = new PlacedDevice { Kind = DeviceKind.FakeFloor, Rotation = 1 };
            var s = DeviceSpec.Default(d.Kind);
            s.Depth = 3.7f;
            mesh.Begin(parent.transform);
            strokes.Device(d, s, DeviceEffects.Ticks(s.Delay) - 1, 0);
            mesh.Submit();
            var cracks = parent.GetComponentInChildren<MeshFilter>().sharedMesh.vertices
                .Select(v => parent.transform.TransformPoint(v)).ToArray();
            Assert.That(cracks.Max(v => Mathf.Abs(v.x)), Is.EqualTo(s.Depth * .49f).Within(.05f));
            Assert.That(cracks.Max(v => Mathf.Abs(v.z)), Is.EqualTo(s.Width * .49f).Within(.05f));
            var vertices = Render(d, s, 0, true).Select(v => parent.transform.TransformPoint(v)).ToArray();
            Assert.That(vertices.Max(v => Mathf.Abs(v.x)), Is.EqualTo(s.Depth * .5f).Within(.1f));
            Assert.That(vertices.Max(v => Mathf.Abs(v.z)), Is.EqualTo(s.Width * .5f).Within(.1f));
            var falling = Render(d, s, .81f, true);
            Assert.That(falling.Max(v => parent.transform.TransformPoint(v).y), Is.LessThan(-1));
        }

        [TestCase(DeviceKind.Mine)]
        [TestCase(DeviceKind.FakeFloor)]
        public void BurstsRespectTheDelayAndEndBeforeTheSurfaceReturns(DeviceKind kind)
        {
            var d = new PlacedDevice { Kind = kind };
            var spec = DeviceSpec.Default(kind);
            spec.Delay = .2f;
            spec.Restore = spec.Cooldown = .1f;
            const int trigger = 23;
            int drop = trigger + DeviceEffects.Ticks(spec.Delay);
            for (int tick = trigger - 1; tick <= drop + RoomSession.ReboundTicks; tick++)
            {
                effects.Begin(parent.transform.position, parent.transform.forward, false);
                effects.Collect(0, d, spec, tick, .5f, trigger);
                int active = tick >= drop && tick < drop + DeviceEffects.Ticks(spec.Restore) ? 1 : 0;
                Assert.That(effects.Count, Is.EqualTo(active), $"tick {tick}");
            }
        }

        [TestCase(false, 8)]
        [TestCase(true, 3)]
        public void NearestEffectsRespectEconomyAndCameraRange(bool economy, int count)
        {
            var d = new PlacedDevice { Kind = DeviceKind.Bumper };
            var spec = DeviceSpec.Default(d.Kind);
            effects.Begin(Vector3.zero, Vector3.forward, economy);
            effects.Collect(0, d, spec, 0, 0, -1);
            effects.Collect(0, d, spec, 0, 0, 1);
            d.Position.Z = -10;
            effects.Collect(0, d, spec, 1, 0, 1);
            d.Position.Z = 13;
            effects.Collect(0, d, spec, 1, 0, 1);
            Assert.That(effects.Count, Is.Zero);
            for (int i = 12; i >= 1; --i)
            {
                d.Position.Z = i;
                effects.Collect(i, d, spec, 1, 0, 1);
            }
            Assert.That(effects.Count, Is.EqualTo(count));
            effects.Begin(Vector3.zero, Vector3.forward, economy);
            Assert.That(effects.Count, Is.Zero);
        }

        [Test]
        public void InvisibleEntranceCannotSuppressTheExitAndCannonNeedsNoHit()
        {
            var d = new PlacedDevice { Kind = DeviceKind.TeleportPortal };
            d.Position.Z = 25;
            d.Exit.Z = 2;
            effects.Begin(Vector3.zero, Vector3.forward, true);
            effects.Collect(0, d, DeviceSpec.Default(d.Kind), 9, 0, 4);
            Assert.That(effects.Count, Is.EqualTo(1));
            d.Kind = DeviceKind.Cannon;
            d.Position.Z = 2;
            var spec = DeviceSpec.Default(d.Kind);
            CannonLogic.Shot(spec, 0, out _, out int period);
            effects.Collect(1, d, spec, period - 1, .5f, -1);
            Assert.That(effects.Count, Is.EqualTo(1));
            effects.Collect(1, d, spec, period, .5f, -1);
            Assert.That(effects.Count, Is.EqualTo(2));
        }
    }
}
