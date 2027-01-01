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
            // NUnit은 인스턴스를 재사용한다. 파괴된 Unity 렌더러를 감싼 객체가 남지 않도록 한다.
            signals = null;
            mesh = null;
            Object.Destroy(fixture);
        }

        [Test]
        public void CapsRespectForeshorteningAndArcJointsRemainOpen()
        {
            fixture.transform.rotation = Quaternion.identity;
            mesh = new SignalMesh(fixture.transform);
            mesh.Begin(fixture.transform);
            mesh.Stroke(Vector3.zero, new Vector3(1, 0, 3), .25f, Color.white);
            mesh.Stroke(Vector3.zero, Vector3.forward, .25f, Color.red);
            mesh.Arc(Vector3.zero, 2, 10, 80, .1f, Color.yellow, 5);
            mesh.Submit();
            var geometry = fixture.GetComponentInChildren<MeshFilter>().sharedMesh;
            var strokes = new List<Vector3>();
            geometry.GetUVs(0, strokes);
            Assert.AreEqual(7 * 4, geometry.vertexCount);
            if (VisualBudget.Economy)
            {
                Assert.That(strokes, Is.Empty);
                return;
            }
            Assert.AreEqual(geometry.vertexCount, strokes.Count);
            for (int i = 0; i < strokes.Count; ++i)
                Assert.That(strokes[i].z, Is.EqualTo(i < 4 ? .25f : i < 8 ? 1f : -1f).Within(.0001f));
        }

        [Test]
        public void DistantDevicesAreSkippedUntilViewMovesButExitAndMovingHazardsStay()
        {
            using var room = new RoomSession();
            Assert.IsTrue(room.StartLab(CourseLayout.Template(), out string reason), reason);
            room.SetLabPlaying(true);
            var items = (List<PlacedDevice>)room.Devices;
            var far = System.Numerics.Vector3.UnitZ * 112;
            items.Add(new PlacedDevice { Kind = DeviceKind.TeleportPortal, Position = far,
                Exit = System.Numerics.Vector3.UnitZ * 8 });
            items.Add(new PlacedDevice { Kind = DeviceKind.MovingWall, Rotation = 2,
                Position = System.Numerics.Vector3.UnitZ * 32 });
            while (items.Count < RoomSession.MaxDevices)
                items.Add(new PlacedDevice { Kind = DeviceKind.IceFloor, Position = far });
            signals = new DeviceSignals(fixture.transform);
            for (int i = 0; i <= 30; ++i)
            {
                fixture.transform.position = Vector3.forward * (i / 8f);
                signals.Tick(room, fixture.transform, .01f);
            }
            Assert.AreEqual(1, signals.Scans);
            Assert.AreEqual(2, signals.Candidates);
            fixture.transform.position = Vector3.forward * 110;
            signals.Tick(room, fixture.transform, .01f);
            Assert.AreEqual(2, signals.Scans);
            Assert.AreEqual(RoomSession.MaxDevices - 1, signals.Candidates);
            signals.Clear();
            signals.Tick(room, fixture.transform, .01f);
            Assert.AreEqual(1, signals.Scans);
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

        private Mesh Draw(PlacedDevice device, DeviceSpec spec, int tick, int trigger = -1)
        {
            mesh ??= new SignalMesh(fixture.transform);
            mesh.Begin(fixture.transform);
            new DeviceStrokes(mesh).Device(device, spec, tick, trigger);
            mesh.Submit();
            return fixture.GetComponentInChildren<MeshFilter>().sharedMesh;
        }

        private Vector3 StartOfStroke(Mesh geometry, int index)
        {
            var v = geometry.vertices;
            return fixture.transform.TransformPoint((v[index * 4] + v[index * 4 + 1]) * .5f);
        }

        [TestCase(DeviceKind.Crusher)]
        [TestCase(DeviceKind.Laser)]
        [TestCase(DeviceKind.ElectricFloor)]
        public void CountdownEndsExactlyAtTheNextActiveTick(DeviceKind kind)
        {
            var device = new PlacedDevice { Kind = kind, Rotation = 1 };
            var spec = DeviceSpec.Default(kind);
            spec.Delay = .34f;
            spec.Restore = 1.37f;
            spec.Width = 2.2f;
            spec.Depth = 3.6f;
            int period = DeviceEffects.Ticks(spec.Delay) + DeviceEffects.Ticks(spec.Restore);
            int first = period - DeviceStrokes.WarningTicks;
            Draw(device, spec, first - 1);
            Assert.That(mesh.Count, Is.Zero);
            var model = Draw(device, spec, first);
            var start = model.vertices;
            Assert.That(mesh.Count, Is.Positive);
            float side = kind == DeviceKind.Laser ? FactoryHazards.LaserHalfWidth : spec.Width * .5f;
            Assert.That(StartOfStroke(model, 0).z, Is.EqualTo(side).Within(.001f));
            Draw(device, spec, period - 1);
            Assert.That(start.SequenceEqual(model.vertices), Is.False);
            Assert.That(FactoryHazards.Active(spec, period - 1, out _), Is.False);
            int hints = mesh.Count;
            Draw(device, spec, period);
            Assert.That(FactoryHazards.Active(spec, period, out _), Is.True);
            Assert.That(mesh.Count, Is.Positive.And.Not.EqualTo(hints));
            Draw(device, spec, first + period * 5);
            Assert.That(start.SequenceEqual(model.vertices), Is.True, "관전 전환 후에도 같은 위상을 표시한다.");
        }

        [TestCase(145f)]
        [TestCase(-145f)]
        [TestCase(720f)]
        public void HammerArrowLiesOnTheFutureArcForEitherDirection(float speed)
        {
            var d = new PlacedDevice { Kind = DeviceKind.RotatingHammer, Rotation = 3 };
            var spec = DeviceSpec.Default(d.Kind);
            spec.AngularSpeed = speed;
            spec.ArmLength = 4;
            const int tick = 147;
            var geometry = Draw(d, spec, tick);
            int steps = 2;
            while (steps + 2 <= RoomSession.TickRate / 3 &&
                (steps + 2) * Mathf.Abs(speed) <= 120 * RoomSession.TickRate) steps += 2;
            float expected = RotatingHammerLogic.Yaw(270, speed, tick + steps);
            var tip = StartOfStroke(geometry, steps / 2);
            var target = SignalMesh.Radial(expected) * spec.ArmLength + Vector3.up * .14f;
            Assert.That(Vector3.Distance(tip, target), Is.LessThan(.001f));
        }

        [TestCase(130f)]
        [TestCase(-130f)]
        public void SwingTrailStartsAtTheActualBobInBothDirections(float speed)
        {
            var d = new PlacedDevice { Kind = DeviceKind.Pendulum, Rotation = 1 };
            var spec = DeviceSpec.Default(d.Kind);
            spec.ArmLength = 5;
            spec.AngularSpeed = speed;
            const int tick = 14;
            var geometry = Draw(d, spec, tick);
            float angle = PendulumLogic.Swing(spec, tick) * Mathf.Deg2Rad;
            var expected = Vector3.right * (spec.ArmLength * Mathf.Sin(angle)) +
                Vector3.up * (PendulumLogic.Height + spec.ArmLength * (1 - Mathf.Cos(angle)));
            Assert.That(Vector3.Distance(StartOfStroke(geometry, 0), expected), Is.LessThan(.001f));
        }

        [Test]
        public void HeadOnBeamRetainsAreaWhenLookingDownItsAxis()
        {
            mesh = new SignalMesh(fixture.transform);
            mesh.Begin(fixture.transform);
            mesh.Stroke(Vector3.zero, fixture.transform.forward * 4, .08f, Color.red);
            mesh.Submit();
            var v = fixture.GetComponentInChildren<MeshFilter>().sharedMesh.vertices;
            Assert.That(Vector3.Cross(v[1] - v[0], v[2] - v[0]).magnitude, Is.GreaterThan(.001f));
        }

        [Test]
        public void ReturningPunchChangesToMintButWallStaysRed()
        {
            var d = new PlacedDevice { Kind = DeviceKind.Punch };
            var spec = DeviceSpec.Default(d.Kind);
            int far = DeviceEffects.Ticks(spec.Travel / spec.Speed);
            bool Red(Mesh model) => model.colors32.Any(c => c.r > 245 && c.g < 70);
            Assert.That(Red(Draw(d, spec, far)), Is.True);
            Assert.That(Red(Draw(d, spec, far + 1)), Is.False);
            d.Kind = DeviceKind.MovingWall;
            Assert.That(Red(Draw(d, spec, far + 1)), Is.True);
        }

        [Test]
        public void MineWarnsAtFullRadiusWhileItsFuseContracts()
        {
            var d = new PlacedDevice { Kind = DeviceKind.Mine };
            var spec = DeviceSpec.Default(d.Kind);
            const int trigger = 92;
            int blast = trigger + DeviceEffects.Ticks(spec.Delay);
            var early = Draw(d, spec, trigger, trigger);
            float initial = StartOfStroke(early, 20).z;
            Draw(d, spec, blast - 1, trigger);
            Assert.That(StartOfStroke(early, 20).z, Is.LessThan(initial));
            Assert.That(StartOfStroke(early, 0).z, Is.EqualTo(spec.ArmLength).Within(.001f));
            Draw(d, spec, blast, trigger);
            Assert.That(StartOfStroke(early, 0).z, Is.EqualTo(spec.ArmLength).Within(.001f));
        }

        [Test]
        public void EveryDeviceFitsTheReservedBudgetAtEachPhase()
        {
            mesh = new SignalMesh(fixture.transform);
            var strokes = new DeviceStrokes(mesh);
            for (int i = 0; i < DeviceSpec.Count; i++)
            {
                var d = new PlacedDevice { Kind = (DeviceKind)i };
                var spec = DeviceSpec.Default(d.Kind);
                for (int tick = 0; tick <= RoomSession.TickRate * 4; tick++)
                {
                    mesh.Begin(fixture.transform);
                    strokes.Device(d, spec, tick, 0);
                    if (mesh.Count > 32) Assert.Fail($"{d.Kind} at {tick} exceeds the quad budget");
                }
            }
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
