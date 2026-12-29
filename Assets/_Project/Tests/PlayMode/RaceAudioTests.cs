using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace WhoPutThatThere.Tests
{
    public sealed class RaceAudioTests
    {
        [Test]
        public void AllSamplesLoadWithDistinctMonoClipsAndFourAlternates()
        {
            using var bank = new SfxBank();
            var clips = new HashSet<AudioClip>();
            foreach (SoundCue cue in System.Enum.GetValues(typeof(SoundCue))) clips.Add(bank.Cue(cue));
            foreach (Accent cue in System.Enum.GetValues(typeof(Accent))) clips.Add(bank.Cue(cue));
            foreach (DeviceKind kind in System.Enum.GetValues(typeof(DeviceKind))) clips.Add(bank.Device(kind));
            for (int i = 0; i < 3; ++i)
            {
                clips.Add(bank.Cue(Accent.Step));
                clips.Add(bank.Cue(SoundCue.Lock));
            }
            Assert.That(clips.Count, Is.EqualTo(51));
            foreach (var clip in clips)
            {
                Assert.That(clip, Is.Not.Null);
                Assert.That(clip.frequency, Is.EqualTo(48000), clip.name);
                Assert.That(clip.channels, Is.EqualTo(1), clip.name);
                Assert.That(clip.length, Is.InRange(.05f, 1.5f), clip.name);
                Assert.That(Resources.Load<AudioClip>("SFX/" + clip.name), Is.SameAs(clip));
            }
        }

        [Test]
        public void VoiceBudgetRejectsDuplicatesAndReservesAlertsWithoutAnAudioDriver()
        {
            using var bank = new SfxBank();
            using var voices = new SfxVoices();
            var step = bank.Cue(Accent.Step);
            var remote = voices.Reserve(step, SoundPriority.Step, .2f, Vector3.left, .04f, 1f);
            Assert.That(remote.spatialBlend, Is.GreaterThan(.8f));
            Assert.That(remote.transform.position, Is.EqualTo(Vector3.left));
            Assert.That(remote.pitch, Is.InRange(.96f, 1.04f));
            Assert.That(voices.Reserve(step, SoundPriority.Step, .2f, Vector3.left, 0, 1.04f), Is.Null);
            for (int i = 1; i < SfxVoices.Limit; ++i)
                Assert.That(voices.Reserve(bank.Device((DeviceKind)i), SoundPriority.Personal,
                    .5f, null, 0, 1.05f), Is.Not.Null);
            Assert.That(voices.Reserve(bank.Cue(Accent.Score), SoundPriority.Step, .2f, null, 0, 1.06f), Is.Null);
            var alert = voices.Reserve(bank.Cue(SoundCue.Finish), SoundPriority.Alert, .8f, null, 0, 1.06f);
            Assert.That(alert, Is.SameAs(remote));
            Assert.That(alert.spatialBlend, Is.Zero);
            Assert.That(voices.Reserve(step, SoundPriority.Step, .2f, null, 0, 3f), Is.Not.Null);
        }

        [Test]
        public void ContinuousContactDoesNotRetriggerWhileStandingOrReplayingSnapshots()
        {
            var contact = new DeviceSound.Contact();
            Assert.That(contact.Begin(DeviceKind.IceFloor, 0, 1, 1), Is.True);
            for (int tick = 1; tick < 30; ++tick)
                Assert.That(contact.Begin(DeviceKind.IceFloor, 0, tick, tick), Is.False);
            Assert.That(contact.Begin(DeviceKind.IceFloor, 1, 30, 30), Is.True);
            Assert.That(contact.Begin(DeviceKind.IceFloor, 1, 54, 54), Is.True);
            Assert.That(contact.Begin(DeviceKind.JumpPad, 2, 55, 66), Is.False);
            Assert.That(contact.Begin(DeviceKind.JumpPad, 2, 67, 67), Is.True);
            Assert.That(contact.Begin(DeviceKind.Mine, 3, 68, 68), Is.False);
        }

        [Test]
        public void TriggeredEffectsRespectDelaysDroppedSnapshotsAndRestart()
        {
            var devices = new DeviceSound();
            devices.Clear();
            Assert.That(devices.Trigger(3, 7, 6, 12), Is.False);
            Assert.That(devices.Trigger(3, 7, 6, 15), Is.True);
            Assert.That(devices.Trigger(3, 7, 6, 16), Is.False);
            Assert.That(devices.Trigger(4, 7, 6, 27), Is.False);
            Assert.That(devices.Trigger(3, 99, 0, 99), Is.True);
            devices.Clear();
            Assert.That(devices.Trigger(3, 7, 6, 13), Is.True);
        }

        [Test]
        public void HammerWarnsOnlyAheadOfItsSignedSweep()
        {
            var d = new PlacedDevice { Kind = DeviceKind.RotatingHammer };
            var spec = DeviceSpec.Default(d.Kind);
            var target = new Vector3(.5f, 0, 2);
            Assert.That(DeviceSound.Approaching(d, spec, target, 0), Is.True);
            Assert.That(DeviceSound.Approaching(d, spec, target * 5, 0), Is.False);
            spec.AngularSpeed *= -1;
            Assert.That(DeviceSound.Approaching(d, spec, target, 0), Is.False);
            target.x *= -1;
            Assert.That(DeviceSound.Approaching(d, spec, target, 0), Is.True);
        }

        [Test]
        public void MotionDetectsSecondJumpButDefersMultiplayerImpactsToDeviceConfirmation()
        {
            var airborne = new RunnerPose { Velocity = System.Numerics.Vector3.UnitY * 7 };
            var second = airborne;
            second.AirJumpUsed = true;
            Assert.That(RaceAudio.Motion(airborne, second, false), Is.EqualTo(SoundCue.Jump));
            Assert.That(RaceAudio.Motion(second, second, false), Is.Null);
            var stunned = second;
            stunned.Stun = .3f;
            Assert.That(RaceAudio.Motion(second, stunned, false), Is.Null);
            Assert.That(RaceAudio.Motion(second, stunned, true), Is.EqualTo(SoundCue.Impact));
        }
    }
}
