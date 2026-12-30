#if UNITY_EDITOR
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using NVector3 = System.Numerics.Vector3;

namespace WhoPutThatThere.Tests
{
    public sealed class TransitFeedbackTests
    {
        [Test]
        public void AllTransitClipsAreUniqueResidentMonoSamples()
        {
            using var bank = new SfxBank();
            var seen = new HashSet<AudioClip>();
            foreach (TransitCue cue in System.Enum.GetValues(typeof(TransitCue)))
            {
                var clip = bank.Cue(cue);
                Assert.That(clip, Is.Not.Null);
                Assert.That(clip.name, Is.EqualTo(cue.ToString()));
                Assert.That(seen.Add(clip), Is.True);
                Assert.That(clip.frequency, Is.EqualTo(48000));
                Assert.That(clip.channels, Is.EqualTo(1));
                Assert.That(clip.length, Is.InRange(.2f, 1.5f));
                Assert.That(Resources.Load<AudioClip>("Transit/" + cue), Is.SameAs(clip));
            }
            Assert.That(seen.Count, Is.EqualTo(7));
        }

        [Test]
        public void AudioUsesMotionBoundariesAndSkipsRepeatedOrObsoleteTicks()
        {
            var gear = CourseTile.At(TileKind.Rotor, 0, 0);
            var train = CourseTile.At(TileKind.Train, 31, 62, 0, 1);
            var tower = CourseTile.At(TileKind.Tower, 0, 15);
            var second = CourseTile.At(TileKind.Tower, 0, 15, 0, 1);
            Assert.That(TransitSound.Crossing(gear, 59, 61, out _), Is.EqualTo(TransitCue.GearLatch));
            Assert.That(TransitSound.Crossing(train, 79, 82, out var p), Is.EqualTo(TransitCue.RailJoint));
            Assert.That(p.x, Is.GreaterThan(32));
            Assert.That(p.z, Is.EqualTo(62).Within(.001f));
            Assert.That(TransitSound.Crossing(train, 131, 134, out _), Is.EqualTo(TransitCue.SteamBrake));
            Assert.That(TransitSound.Crossing(train, 281, 284, out _), Is.EqualTo(TransitCue.SteamBrake));
            Assert.That(TransitSound.Crossing(tower, 124, 126, out _), Is.EqualTo(TransitCue.TowerStrain));
            Assert.That(TransitSound.Crossing(tower, 158, 160, out _), Is.EqualTo(TransitCue.FacadeBreak));
            Assert.That(TransitSound.Crossing(second, 98, 100, out _), Is.EqualTo(TransitCue.FacadeBreak));
            Assert.That(TransitSound.Crossing(tower, 215, 218, out _), Is.EqualTo(TransitCue.TowerRise));
            var sounds = new TransitSound();
            Assert.That(sounds.Advance(160, out int recent), Is.True);
            Assert.That(recent, Is.EqualTo(154));
            Assert.That(sounds.Advance(158, out _), Is.False);
            Assert.That(sounds.Advance(160, out _), Is.False);
            Assert.That(sounds.Advance(162, out int resume), Is.True);
            Assert.That(TransitSound.Crossing(tower, resume, 162, out _), Is.Null);
            sounds.Clear();
            Assert.That(sounds.Advance(125, out _), Is.True);
        }

        [Test]
        public void ShardsAndDustReturnToTheSameTrajectoryAfterRewind()
        {
            var parent = new GameObject("Tower");
            try
            {
                using var model = new KineticModel(parent.transform, KineticKind.Tower);
                var dust = parent.transform.Find("KineticModel/DustBillow");
                var fragment = parent.transform.Find("KineticModel/Masonry");
                void At(int tick)
                {
                    var state = new KineticMotion(KineticKind.Tower, 0, tick);
                    parent.transform.position = Vector3.down * (14 * state.Failure);
                    model.Tick(state.Phase, state.Failure);
                }
                At(158);
                Assert.That(fragment.gameObject.activeSelf, Is.False);
                At(173);
                Assert.That(fragment.gameObject.activeSelf && dust.gameObject.activeSelf, Is.True);
                var shard = fragment.localToWorldMatrix;
                var cloud = dust.localToWorldMatrix;
                Assert.That(dust.position.y, Is.InRange(-1f, .8f));
                At(184);
                Assert.That(fragment.position.y, Is.LessThan(shard.m13));
                At(223);
                Assert.That(fragment.gameObject.activeSelf || dust.gameObject.activeSelf, Is.False);
                At(173);
                Assert.That(fragment.localToWorldMatrix, Is.EqualTo(shard));
                Assert.That(dust.localToWorldMatrix, Is.EqualTo(cloud));
                At(0);
                Assert.That(dust.gameObject.activeSelf || fragment.gameObject.activeSelf, Is.False);
                Assert.That(parent.GetComponentsInChildren<Collider>(true), Is.Empty);
            }
            finally { Object.Destroy(parent); }
        }

        [Test]
        public void BrakeJetsAndSpringTravelAreConfinedToTheChassis()
        {
            var parent = new GameObject("Train");
            try
            {
                parent.transform.SetPositionAndRotation(new Vector3(12, 4, 139), Quaternion.Euler(0, 90, 0));
                var start = parent.transform.localToWorldMatrix;
                using var model = new KineticModel(parent.transform, KineticKind.Train);
                var jet = parent.transform.Find("KineticModel/BrakeJet");
                var car = parent.transform.Find("KineticModel/Skyliner");
                model.Tick(.25f, 0);
                Assert.That(jet.gameObject.activeSelf, Is.False);
                Assert.That(Mathf.Abs(car.localPosition.y), Is.InRange(.012f, .014f));
                model.Tick(.5f, 0);
                Assert.That(jet.gameObject.activeSelf, Is.True);
                Assert.That(car.localPosition.magnitude, Is.LessThan(.001f));
                model.Tick(.75f, 0);
                Assert.That(jet.gameObject.activeSelf, Is.False);
                Assert.That(parent.transform.localToWorldMatrix, Is.EqualTo(start));
            }
            finally { Object.Destroy(parent); }
        }

        [TestCase(30)]
        [TestCase(60)]
        [TestCase(120)]
        public void CameraPulseHasOnePeakAndDiscardsOldHits(int fps)
        {
            float dt = 1f / fps;
            var reaction = new CameraReaction();
            var landed = new RunnerPose { Grounded = true };
            var falling = new RunnerPose { Vertical = -25, Velocity = -NVector3.UnitY * 25 };
            reaction.Step(falling, dt);
            float peak = 0;
            for (int i = 0; i < fps / 2; i++)
            {
                var shift = reaction.Step(landed, dt);
                peak = Mathf.Max(peak, -shift.y);
                Assert.That(shift.y, Is.InRange(-.113f, 0f));
            }
            Assert.That(peak, Is.InRange(.095f, .113f));
            Assert.That(reaction.Step(landed, dt), Is.EqualTo(Vector3.zero));
            var hit = new RunnerPose { Stun = .4f, Velocity = NVector3.UnitX * 32 };
            var kick = reaction.Step(hit, dt);
            Assert.That(kick.x, Is.InRange(-.121f, -.001f));
            hit.Position = NVector3.UnitY * 20;
            Assert.That(reaction.Step(hit, dt), Is.EqualTo(Vector3.zero));
        }

        [Test]
        public void CameraSettingDisablesTranslationWithoutChangingLookOrVelocity()
        {
            var pivot = new GameObject("TestCamera");
            var player = new GameObject("TestMotor");
            try
            {
                var runner = player.AddComponent<PlayerMotor>();
                runner.GetComponent<CharacterController>().enabled = false;
                var ground = new RunnerPose { Position = new NVector3(500, 80, 500), Grounded = true };
                runner.DisplayPose(ground);
                var camera = pivot.AddComponent<Camera>();
                camera.enabled = false;
                camera.nearClipPlane = .06f;
                var view = pivot.AddComponent<RaceCamera>();
                view.Configure(player.transform);
                view.Snap();
                var initial = pivot.transform.position;
                var rotation = pivot.transform.rotation;
                float fov = camera.fieldOfView;
                var hit = ground;
                hit.Stun = .3f;
                hit.Velocity = NVector3.UnitX * 15;
                runner.DisplayPose(hit);
                view.Place(.042f);
                Assert.That(pivot.transform.position.x, Is.LessThan(initial.x - .025f));
                var wall = new GameObject("Wall");
                wall.transform.SetParent(player.transform, false);
                wall.transform.localPosition = new Vector3(-.31f, 1.22f, 0);
                wall.AddComponent<BoxCollider>().size = new Vector3(.06f, 2, 1);
                Physics.SyncTransforms();
                view.Place(.01f);
                Assert.That(Mathf.Abs(pivot.transform.position.x - initial.x), Is.LessThan(.001f));
                wall.SetActive(false);
                view.Reaction = 0;
                view.Place(.01f);
                Assert.That(Vector3.Distance(pivot.transform.position, initial), Is.LessThan(.001f));
                Assert.That(pivot.transform.rotation, Is.EqualTo(rotation));
                Assert.That(camera.fieldOfView, Is.EqualTo(fov));
                Assert.That(runner.CapturePose().Velocity, Is.EqualTo(hit.Velocity));
            }
            finally
            {
                Object.Destroy(pivot);
                Object.Destroy(player);
            }
        }
    }
}
#endif
