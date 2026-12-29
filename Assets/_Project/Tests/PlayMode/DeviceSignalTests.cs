using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace WhoPutThatThere.Tests
{
    public sealed class DeviceSignalTests
    {
        private GameObject fixture;
        private DeviceSignals signals;
        private SignalMesh mesh;

        [SetUp]
        public void Prepare()
        {
            fixture = new GameObject("SignalFixture");
            fixture.transform.rotation = Quaternion.Euler(19, 23, 0);
        }

        [TearDown]
        public void Release()
        {
            signals?.Dispose();
            mesh?.Dispose();
            Object.Destroy(fixture);
        }

        [Test]
        public void EachDeviceHasItsOwnGeometryWithoutPhysicalObjects()
        {
            Assert.That(Resources.Load<Shader>("VFX/DeviceSignals"), Is.Not.Null);
            mesh = new SignalMesh(fixture.transform);
            var strokes = new DeviceStrokes(mesh);
            var signatures = new List<Vector3[]>();
            for (int i = 0; i < DeviceSpec.Count; ++i)
            {
                var kind = (DeviceKind)i;
                var device = new PlacedDevice { Kind = kind, Exit = System.Numerics.Vector3.UnitX * 6f };
                var spec = DeviceSpec.Default(kind);
                mesh.Begin(fixture.transform);
                int sample = 4 + (kind is DeviceKind.FakeFloor or DeviceKind.Mine ? DeviceEffects.Ticks(spec.Delay) : 0);
                strokes.Device(device, spec, sample, 1);
                strokes.Contact(kind, Vector3.right, Vector3.forward, Vector3.zero, .17f);
                Assert.That(mesh.Count, Is.GreaterThan(0), kind.ToString());
                mesh.Submit();
                var geometry = fixture.GetComponentInChildren<MeshFilter>().sharedMesh;
                var vertices = geometry.vertices;
                foreach (var v in vertices)
                    Assert.That(v.sqrMagnitude, Is.LessThan(400f), kind.ToString());
                Assert.That(signatures.Any(previous => previous.SequenceEqual(vertices)), Is.False, kind.ToString());
                signatures.Add(vertices);
            }
            Assert.That(fixture.GetComponentsInChildren<MeshRenderer>(), Has.Length.EqualTo(1));
            Assert.That(fixture.GetComponentsInChildren<Collider>(), Is.Empty);
        }

        [Test]
        public void ConfirmedLaunchIsNotRepeatedByRenderingOrChangingView()
        {
            using var room = new RoomSession();
            Assert.That(room.StartLab(CourseLayout.Template(), out var reason), Is.True, reason);
            room.Place(DeviceKind.JumpPad, 0, 13, 0, 0, 0);
            Assert.That(room.Devices.Count, Is.EqualTo(1), room.BuildMessage);
            room.SetLabPlaying(true);
            signals = new DeviceSignals(fixture.transform);
            signals.Tick(room, fixture.transform, 0f);
            Assert.That(signals.ContactCount, Is.Zero);

            var pose = new RunnerPose { Grounded = true, Position = room.Devices[0].Position };
            var simulation = new DeviceSimulation(room);
            simulation.Resolve(1, 0, ref pose, out _);
            room.SetResult(0, pose, false, false, false);
            room.Publish(1);
            signals.Tick(room, fixture.transform, .2f);
            var display = fixture.GetComponentInChildren<MeshRenderer>();
            Assert.That(display.enabled, Is.True);
            fixture.transform.Rotate(0, -41, 0);
            signals.Tick(room, fixture.transform, .2f);
            room.Publish(3);
            signals.Tick(room, fixture.transform, .2f);
            Assert.That(signals.ContactCount, Is.EqualTo(1));
            Assert.That(display.enabled, Is.False);
            room.SetLabPlaying(true);
            signals.Tick(room, fixture.transform, .2f);
            Assert.That(signals.ContactCount, Is.Zero);
        }

        [Test]
        public void RecoveryRingFollowsHostExpiryEvenOnAnEmptyCourse()
        {
            using var room = new RoomSession();
            Assert.That(room.StartLab(CourseLayout.Template(), out var reason), Is.True, reason);
            room.SetLabPlaying(true);
            room.SetResult(0, default, true, false, false, 3);
            int end = room.Players[0].ProtectedUntil;
            Assert.That(end, Is.GreaterThan(3));
            signals = new DeviceSignals(fixture.transform);
            room.Publish(end);
            signals.Tick(room, fixture.transform, .05f);
            var display = fixture.GetComponentInChildren<MeshRenderer>();
            Assert.That(display.enabled, Is.True);
            room.Publish(end + 1);
            signals.Tick(room, fixture.transform, .05f);
            Assert.That(display.enabled, Is.False);
        }

        [Test]
        public void TightBudgetRetainsExistingGeometryAndAllowsReuse()
        {
            mesh = new SignalMesh(fixture.transform);
            mesh.Begin(fixture.transform);
            for (int i = 0; i < SignalMesh.MaxQuads + 10; ++i)
                mesh.Stroke(Vector3.zero, Vector3.right, .2f, i == 0 ? Color.red : Color.blue);
            mesh.Submit();
            var rendered = fixture.GetComponentInChildren<MeshFilter>().sharedMesh;
            Assert.That(rendered.vertexCount, Is.EqualTo(SignalMesh.MaxQuads * 4));
            Assert.That(rendered.colors32[0], Is.EqualTo((Color32)Color.red));
            mesh.Begin(fixture.transform);
            mesh.Stroke(Vector3.zero, Vector3.right, .2f, Color.white);
            mesh.Submit();
            Assert.That(rendered.vertexCount, Is.EqualTo(4));
        }

        [Test]
        public void MineAndFakeFloorReconstructTheirOwnTimeWindows()
        {
            mesh = new SignalMesh(fixture.transform);
            var strokes = new DeviceStrokes(mesh);
            foreach (var kind in new[] { DeviceKind.Mine, DeviceKind.FakeFloor })
            {
                var device = new PlacedDevice { Kind = kind };
                var spec = DeviceSpec.Default(kind);
                int trigger = 10;
                int release = trigger + DeviceEffects.Ticks(spec.Delay);
                mesh.Begin(fixture.transform);
                strokes.Device(device, spec, trigger - 1, trigger);
                Assert.That(mesh.Count, Is.Zero);
                strokes.Device(device, spec, trigger, trigger);
                int warning = mesh.Count;
                Assert.That(warning, Is.Positive);
                mesh.Begin(fixture.transform);
                strokes.Device(device, spec, release + 1, trigger);
                Assert.That(mesh.Count, Is.Positive.And.Not.EqualTo(warning));
                mesh.Begin(fixture.transform);
                strokes.Device(device, spec, release + RoomSession.TickRate, trigger);
                Assert.That(mesh.Count, Is.Zero);
            }
        }
    }
}
