using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace WhoPutThatThere.Tests
{
    public sealed class MapTrapFeedbackTests
    {
        private GameObject fixture;
        private SignalMesh mesh;
        private MapTrapSignals reactions;
        private RoomPlayer runner;

        [SetUp]
        public void SetUp()
        {
            fixture = new GameObject("TrapFeedbackTest");
            mesh = new SignalMesh(fixture.transform);
            reactions = new MapTrapSignals(fixture.transform, mesh);
            runner = new RoomPlayer();
        }

        [TearDown]
        public void CleanUp()
        {
            reactions?.Dispose();
            mesh?.Dispose();
            Object.Destroy(fixture);
            reactions = null;
            mesh = null;
        }

        private void Sample(TileKind kind = default, float dt = .016f, Transform model = null)
        {
            runner.Pose = kind == default ? default : new RunnerPose
            {
                Trap = kind,
                TrapTicks = MapTrapRules.Duration(kind) / 2
            };
            mesh.Begin(fixture.transform);
            reactions.Draw(0, runner, model, Vector3.zero, dt);
            mesh.Submit();
        }

        [Test]
        public void DistinctSignalsAreBoundedAndDoNotAffectCollisions()
        {
            var geometry = new List<Vector3[]>();
            for (int i = 0; i < MapTrapRules.Count; i++)
            {
                var kind = (TileKind)((int)TileKind.Taffy + i);
                reactions.Clear();
                Sample(kind);
                Assert.That(mesh.Count, Is.InRange(1, 24), kind.ToString());
                var vertices = fixture.transform.Find("DeviceSignals").GetComponent<MeshFilter>().sharedMesh.vertices;
                Assert.That(vertices.All(v => v.sqrMagnitude < 12), Is.True, kind.ToString());
                Assert.That(geometry.Any(previous => previous.SequenceEqual(vertices)), Is.False, kind.ToString());
                geometry.Add(vertices);
                Assert.That(runner.Pose.TrapTicks, Is.EqualTo(MapTrapRules.Duration(kind) / 2));
            }
            Assert.That(fixture.GetComponentsInChildren<Collider>(true), Is.Empty);
        }

        [Test]
        public void BubbleTracksDisplayRootAndPopsOnlyOnce()
        {
            var model = new GameObject("InterpolatedRoot").transform;
            model.SetParent(fixture.transform);
            model.position = new Vector3(4f, 2f, -2f);
            Sample(TileKind.Bubble, model: model);
            var bubble = fixture.transform.Find("BubbleCage");
            Assert.That(bubble, Is.Not.Null);
            Assert.That(bubble.position, Is.EqualTo(model.position + Vector3.up * 1.1f));
            var material = bubble.GetComponent<MeshRenderer>().sharedMaterial;
            Assert.That(material.shader, Is.SameAs(Resources.Load<Shader>("VFX/BubbleCage")));
            if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
                Assert.That(material.renderQueue, Is.GreaterThan(2500));
#if UNITY_EDITOR
            Assert.That(UnityEditor.ShaderUtil.ShaderHasError(material.shader), Is.False);
#endif
            var sphere = bubble.GetComponent<MeshFilter>().sharedMesh;
            var v = sphere.vertices;
            var indices = sphere.triangles;
            for (int i = 0; i < indices.Length; i += 3)
            {
                var a = v[indices[i]];
                Vector3 n = Vector3.Cross(v[indices[i + 1]] - a, v[indices[i + 2]] - a);
                if (Vector3.Dot(a, n) <= 0f) Assert.Fail("방울 표면이 안쪽을 향합니다.");
            }
            Sample(dt: .32f, model: model);
            Assert.That(bubble.gameObject.activeSelf, Is.False);
            Assert.That(mesh.Count, Is.Positive);
            Sample(model: model);
            Assert.That(mesh.Count, Is.Zero);
            Sample(TileKind.Bubble, model: model);
            Assert.That(fixture.GetComponentsInChildren<MeshRenderer>(true), Has.Length.EqualTo(2));
            runner.Respawns++;
            Sample(model: model);
            Assert.That(bubble.gameObject.activeSelf, Is.False);
            Assert.That(mesh.Count, Is.Zero);
        }

        [Test]
        public void SixteenCagesReuseFilmAndClearTogether()
        {
            runner.Pose = new RunnerPose { Trap = TileKind.Bubble, TrapTicks = 37 };
            mesh.Begin(fixture.transform);
            for (int slot = 0; slot < RoomSession.Capacity; ++slot)
                reactions.Draw(slot, runner, null, Vector3.zero, .016f);
            Assert.That(mesh.Count, Is.LessThan(SignalMesh.MaxQuads / 4));
            var bubbles = fixture.GetComponentsInChildren<MeshRenderer>().Where(r => r.name == "BubbleCage").ToArray();
            Assert.That(bubbles.Length, Is.EqualTo(RoomSession.Capacity));
            Assert.That(bubbles.All(x => x.sharedMaterial == bubbles[0].sharedMaterial), Is.True);
            reactions.Clear();
            Assert.That(bubbles.Any(x => x.gameObject.activeSelf), Is.False);
        }

        [Test]
        public void WarningsRespectFloorAndProtection()
        {
            var map = CourseLayout.Empty();
            map.Tiles.Add(CourseTile.At(TileKind.Wreck, 0, 0, 16));
            map.Tiles.Add(CourseTile.At(TileKind.Bubble, 0, 3, 8));
            var pose = new RunnerPose { Position = System.Numerics.Vector3.UnitY * 8 };
            Assert.That(MapTrapText.Nearby(map, pose, 10), Is.EqualTo(TileKind.Bubble));
            Assert.That(MapTrapText.Nearby(map, pose, 42), Is.EqualTo(TileKind.Bubble));
            Assert.That(MapTrapText.Nearby(map, pose, 96), Is.EqualTo(default(TileKind)));
            pose.TrapCooldown = 1;
            Assert.That(MapTrapText.Nearby(map, pose, 42), Is.EqualTo(default(TileKind)));
        }

        [Test]
        public void HelpAndShoveDrawDistinctLinksWithoutDuplicatingSound()
        {
            using var bank = new SfxBank();
            const int ticks = TrapInteraction.SignalTicks;
            var shove = new TrapContact(0, TileKind.Bubble, true, ticks);
            var help = new TrapContact(1, TileKind.Bubble, false, ticks);
            var later = new TrapContact(0, TileKind.Bubble, true, ticks - 2);
            var hit = RaceAudio.ActionCue(bank, default, shove);
            var save = RaceAudio.ActionCue(bank, shove, help);
            Assert.That(hit, Is.Not.Null);
            Assert.That(save, Is.Not.Null.And.Not.SameAs(hit));
            Assert.That(RaceAudio.ActionCue(bank, shove, later), Is.Null);
            Assert.That(RaceAudio.ActionCue(bank, help, help), Is.Null);
            Assert.That(RaceAudio.ActionCue(bank, default, new TrapContact(0, TileKind.Bubble, true, 1)), Is.Null);
            foreach (var action in new[] { shove, help })
            {
                mesh.Begin(fixture.transform);
                reactions.Link(fixture.transform, Vector3.zero, Vector3.forward * 2f, action.Shove, action.Ticks);
                mesh.Submit();
                Assert.That(mesh.Count, Is.InRange(1, 24));
                var colors = fixture.transform.Find("DeviceSignals").GetComponent<MeshFilter>().sharedMesh.colors32;
                Assert.That(colors.Any(c => action.Shove ? c.r > 245 && c.g < 100 : c.g > 245 && c.r < 80), Is.True);
            }
            mesh.Begin(fixture.transform);
            reactions.Link(fixture.transform, Vector3.zero, Vector3.right, true, 0);
            Assert.That(mesh.Count, Is.Zero);
        }

        [Test]
        public void LocalActorTargetAndObserverSeeOnlyLiveActions()
        {
            using var room = new RoomSession();
            room.Players[0] = new RoomPlayer();
            room.Players[1] = new RoomPlayer
            {
                Pose = new RunnerPose { Position = System.Numerics.Vector3.UnitX * 2 },
                Contact = new TrapContact(0, TileKind.Taffy, true, TrapInteraction.SignalTicks)
            };
            room.Players[2] = new RoomPlayer();
            Assert.That(TrapActionHud.Result(room, 0), Is.EqualTo(1));
            Assert.That(TrapActionHud.Result(room, 1), Is.EqualTo(1));
            Assert.That(TrapActionHud.Result(room, 2), Is.EqualTo(-1));
            Assert.That(TrapActionHud.Result(room, -1), Is.EqualTo(-1));
            var stage = new GameObject("ActionStage").transform;
            stage.SetParent(fixture.transform);
            using var signals = new DeviceSignals(stage);
            signals.Tick(room, fixture.transform, .02f);
            var renderer = stage.Find("DeviceSignals").GetComponent<MeshRenderer>();
            Assert.That(renderer.enabled, Is.True);
            room.Players[0] = null;
            signals.Tick(room, fixture.transform, .02f);
            Assert.That(renderer.enabled, Is.False);
            Assert.That(TrapActionHud.Result(room, 1), Is.EqualTo(-1));
        }

        [Test]
        public void TrapNamesInstructionsAndContactSoundsCoverEveryKind()
        {
            using var bank = new SfxBank();
            var language = UiLanguage.English;
            var names = new HashSet<string>();
            var actions = new HashSet<string>();
            var clips = new HashSet<AudioClip>();
            try
            {
                for (int i = 0; i < MapTrapRules.Count; ++i)
                {
                    var kind = (TileKind)((int)TileKind.Taffy + i);
                    foreach (bool english in new[] { false, true })
                    {
                        UiLanguage.English = english;
                        Assert.That(MapTrapText.Name(kind), Is.Not.Empty);
                        Assert.That(names.Add(MapTrapText.Name(kind)), Is.True);
                        Assert.That(MapTrapText.Avoid(kind), Is.Not.Empty);
                        Assert.That(MapTrapText.Hint(kind), Is.Not.Empty);
                        Assert.That(MapTrapText.Rescue(kind), Is.Not.Empty);
                        Assert.That(MapTrapText.Shove(kind), Is.Not.Empty);
                        Assert.That(actions.Add(MapTrapText.Rescue(kind)), Is.True);
                        Assert.That(actions.Add(MapTrapText.Shove(kind)), Is.True);
                    }
                    var clip = RaceAudio.TrapTransition(bank, default, kind);
                    Assert.That(clip, Is.Not.Null);
                    Assert.That(clips.Add(clip), Is.True);
                    Assert.That(RaceAudio.TrapTransition(bank, kind, kind), Is.Null);
                }
                Assert.That(RaceAudio.TrapTransition(bank, TileKind.Bubble, default), Is.Not.Null);
                Assert.That(RaceAudio.TrapTransition(bank, default, default), Is.Null);
            }
            finally { UiLanguage.English = language; }
        }
    }
}
