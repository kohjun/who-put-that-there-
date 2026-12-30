using NUnit.Framework;
using UnityEngine;
using Vec = System.Numerics.Vector3;

namespace WhoPutThatThere.Tests
{
    public sealed class ImpactPresentationTests
    {
        [Test]
        public void ChainsUseDistinctRecentContactsAndNeverReplayOldPackets()
        {
            var eventFx = new ImpactCascade();
            var p = new RoomPlayer { LastDevice = 0, LastDeviceTick = 2 };
            eventFx.Observe(p, 2, DeviceKind.SpeedPad, .01f);
            Assert.That(eventFx.Depth, Is.EqualTo(1));
            p.LastDeviceTick = 3;
            eventFx.Observe(p, 3, DeviceKind.SpeedPad, .01f);
            Assert.That(eventFx.Active, Is.False);
            p.LastDeviceTick = 10;
            p.LastDevice = 1;
            eventFx.Observe(p, 10, DeviceKind.Bumper, .01f);
            Assert.That(eventFx.Depth, Is.EqualTo(2));
            Assert.That(eventFx.Active, Is.True);
            eventFx.Observe(p, 26, DeviceKind.Bumper, .5f);
            Assert.That(eventFx.Active, Is.False);
            p.LastDevice = 2;
            p.LastDeviceTick = 11;
            eventFx.Observe(p, 27, DeviceKind.Bumper, .01f);
            Assert.That(eventFx.Depth, Is.EqualTo(2));
            p.Warps++;
            eventFx.Observe(p, 28, null, .01f);
            Assert.That(eventFx.Depth, Is.Zero);
            p.Pose = new RunnerPose { TrapTicks = 10, TrapIndex = 3 };
            eventFx.Observe(p, 30, null, .01f);
            p.Pose = new RunnerPose { TrapTicks = 8, TrapIndex = 3, TrapPushed = true };
            eventFx.Observe(p, 32, null, .01f);
            Assert.That(eventFx.Active, Is.True);
            p.Respawns++;
            p.Pose = default;
            eventFx.Observe(p, 33, null, .01f);
            Assert.That(eventFx.Active, Is.False);
            p.LastDeviceTick = 55;
            eventFx.Observe(p, 55, DeviceKind.Bumper, .01f);
            eventFx.Observe(p, 115, DeviceKind.Bumper, .01f);
            Assert.That(eventFx.Depth, Is.Zero);
            Assert.That(p.Score, Is.Zero);
        }

        [Test]
        public void CameraReactsOncePerCatchAndPushAndClearsOnRelocation()
        {
            var reaction = new CameraReaction();
            reaction.Step(default, .02f);
            var pose = new RunnerPose { TrapTicks = 45, TrapIndex = 4 };
            Assert.That(reaction.Step(pose, .04f).y, Is.LessThan(0f));
            for (int i = 0; i < 20; ++i)
                Assert.That(reaction.Step(pose, .02f).magnitude, Is.LessThanOrEqualTo(.0681f));
            Assert.That(reaction.Step(pose, .02f).sqrMagnitude, Is.Zero);
            pose.TrapPushed = true;
            Assert.That(reaction.Step(pose, .04f).y, Is.LessThan(0f));
            pose.Position = Vec.UnitZ * 6;
            Assert.That(reaction.Step(pose, .02f).sqrMagnitude, Is.Zero);
        }

        [Test]
        public void BurstHasALowerCostModeAndSkipsOffscreenRunners()
        {
            var go = new GameObject("BurstView");
            var mesh = new SignalMesh(go.transform);
            try
            {
                var burst = new ImpactCascade();
                var p = new RoomPlayer { LastDevice = 0, LastDeviceTick = 10,
                    Pose = new RunnerPose { Position = Vec.UnitZ * 6 } };
                burst.Observe(p, 10, DeviceKind.SpeedPad, .01f);
                p.LastDevice = 1;
                p.LastDeviceTick = 20;
                burst.Observe(p, 20, DeviceKind.Bumper, .01f);
                mesh.Begin(go.transform);
                burst.Draw(mesh, go.transform, false);
                Assert.That(mesh.Count, Is.EqualTo(30));
                mesh.Begin(go.transform);
                burst.Draw(mesh, go.transform, true);
                Assert.That(mesh.Count, Is.EqualTo(6));
                go.transform.rotation = Quaternion.Euler(0, 180, 0);
                mesh.Begin(go.transform);
                burst.Draw(mesh, go.transform, false);
                Assert.That(mesh.Count, Is.Zero);
            }
            finally
            {
                mesh.Dispose();
                Object.Destroy(go);
            }
        }

        [Test]
        public void SoleShadeDoesNotHangBeyondDeckEdgesOrOverAVoid()
        {
            var stage = new GameObject("ShadeStage");
            try
            {
                var deck = new GameObject("Deck");
                deck.transform.SetParent(stage.transform);
                deck.transform.position = new Vector3(500, 249.75f, 500);
                deck.AddComponent<BoxCollider>().size = new Vector3(2, .5f, 3);
                var motor = new GameObject("Feet").AddComponent<PlayerMotor>();
                motor.transform.SetParent(stage.transform);
                motor.GetComponent<CharacterController>().enabled = false;
                motor.transform.position = new Vector3(500.9f, 250.04f, 500);
                Physics.SyncTransforms();
                using var shade = new RunnerShade(stage.transform);
                shade.Tick(motor, null, null);
                var surface = stage.transform.Find("SoleShades");
                var renderer = surface.GetComponent<MeshRenderer>();
                Assert.That(renderer.enabled, Is.True);
                var mesh = surface.GetComponent<MeshFilter>().sharedMesh;
                Assert.That(mesh.bounds.max.x, Is.LessThanOrEqualTo(501.001f));
                motor.transform.position += Vector3.right * 2;
                shade.Tick(motor, null, null);
                Assert.That(renderer.enabled, Is.False);
            }
            finally { Object.Destroy(stage); }
        }
    }
}
