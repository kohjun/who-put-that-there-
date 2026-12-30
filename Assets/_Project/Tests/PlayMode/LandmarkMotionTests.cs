#if UNITY_EDITOR
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using Vec = System.Numerics.Vector3;

namespace WhoPutThatThere.Tests
{
    public sealed class LandmarkMotionTests
    {
        [Test]
        public void RemoteJumpsAndCheckpointsCountButIdleRespawnAndExpiredHitsDoNot()
        {
            var remote = new RoomPlayer();
            var runners = new RoomPlayer[RoomSession.Capacity];
            runners[0] = new RoomPlayer { Pose = new RunnerPose { Grounded = true } };
            runners[runners.Length - 1] = remote;
            var layout = CourseLayout.Empty();
            layout.Tiles.Add(CourseTile.At(TileKind.Checkpoint, 0, 32));
            LandmarkSignal At(int tick) => LandmarkSignal.Race(tick, runners, layout);
            Assert.That(At(3).Cheer, Is.Zero);
            remote.Pose = new RunnerPose { Vertical = 1, Velocity = Vec.UnitY };
            Assert.That(At(4).Cheer, Is.GreaterThan(.8f));
            remote.Pose = new RunnerPose { Grounded = true, Position = Vec.UnitZ * 32 };
            remote.CheckpointIndex = 2;
            Assert.That(At(5).Cheer, Is.EqualTo(1));
            remote.Pose = new RunnerPose { Grounded = true };
            remote.LastDevice = 0;
            remote.LastDeviceTick = 10;
            Assert.That(At(9).Impact, Is.Zero);
            Assert.That(At(10).Impact, Is.EqualTo(1));
            Assert.That(At(10 + RoomSession.TickRate).Cheer, Is.Zero);
            remote.FinishPlace = 1;
            Assert.That(At(41).Cheer, Is.GreaterThan(0));
            Assert.That(At(41).Impact, Is.Zero);
        }

        [Test]
        public void ThirteenLandmarksReactAndReplayWithoutDriftOrChangingTheMesh()
        {
            var remote = new RoomPlayer { Pose = new RunnerPose { Stun = .4f, Position = Vec.UnitX * 12 } };
            var signal = LandmarkSignal.Race(23, new[] { remote }, null);
            for (int i = 0; i < 13; ++i)
            {
                int extra = i - OfficialCourses.Count - 1;
                var map = extra < 0 ? OfficialCourses.Create((CourseTheme)i) :
                    extra < ChallengeCourses.Count ? ChallengeCourses.Create(extra) :
                    KineticCourses.Create(extra - ChallengeCourses.Count);
                var rig = new LandmarkMotion();
                var mesh = LandmarkMesh.Create(map.Theme, CourseTerrain.ProfileFor(map), rig);
                try
                {
                    rig.Bind(mesh);
                    var bounds = mesh.bounds;
                    var uv = mesh.uv;
                    rig.Pose(LandmarkSignal.Ambient(signal.Seconds), false);
                    var idle = mesh.vertices;
                    rig.Pose(LandmarkSignal.Ambient(0), false);
                    Assert.IsFalse(idle.SequenceEqual(mesh.vertices), map.Name);
                    // 대기 애니메이션과 첫 대전 틱 번호가 우연히 같아도 새 반응을 표시한다.
                    rig.Pose(LandmarkSignal.Ambient(signal.Seconds), false);
                    rig.Pose(signal, true);
                    var active = mesh.vertices;
                    Assert.IsFalse(idle.SequenceEqual(active), map.Name);
                    for (int tick = 30; tick < 900; tick += 37)
                    {
                        rig.Pose(LandmarkSignal.Solo(tick / 30f, remote.Pose, false), false);
                        Assert.IsTrue(mesh.vertices.All(bounds.Contains), map.Name);
                    }
                    rig.Pose(signal, true);
                    Assert.IsTrue(active.SequenceEqual(mesh.vertices), map.Name);
                    Assert.AreEqual(bounds, mesh.bounds, map.Name);
                    Assert.IsTrue(uv.SequenceEqual(mesh.uv), map.Name);
                    Assert.IsTrue(mesh.normals.All(n => Mathf.Abs(1 - n.magnitude) < .005f), map.Name);
                }
                finally { Object.Destroy(mesh); }
            }
        }
    }
}
#endif
