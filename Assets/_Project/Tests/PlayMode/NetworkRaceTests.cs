#if UNITY_EDITOR
using System;
using System.Diagnostics;
using System.Threading;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace WhoPutThatThere.Tests
{
    public sealed class NetworkRaceTests
    {
        private RoomSession host, client;
        private NetworkRace serverWorld, clientWorld;
        private GameObject stage;
        private RaceCourse course;

        [SetUp]
        public void Start()
        {
            host = new RoomSession();
            client = new RoomSession();
            host.SelectOutfit(35);
            client.SelectOutfit(9);
            host.Host("가람", 0, 0);
            client.Join("하늘", 1, host.Port);
            PollUntil(() => client.State == RoomState.Lobby);
            StartRound(false);

            // 두 화면의 모터가 같은 좌표계의 실제 발판을 사용한다. 플레이어끼리는 충돌하지 않는다.
            stage = new GameObject("NetworkRaceFixture");
            stage.transform.position = Vector3.right * 300;
            course = Spawn<RaceCourse>("Environment/SkyFactory");
            serverWorld = new NetworkRace(host, course, Spawn<PlayerMotor>("Characters/WhoPutThatThereRunner"));
            clientWorld = new NetworkRace(client, course, Spawn<PlayerMotor>("Characters/WhoPutThatThereRunner"));
            Physics.SyncTransforms();
        }

        private void StartRound(bool match)
        {
            client.ToggleReady();
            PollUntil(() => host.CanStart);
            if (match) host.StartMatch();
            else host.StartRace();
            PollUntil(() => client.State == RoomState.Building &&
                client.Players[1].Cards.Length == (host.CreditBuild ? DeviceSpec.Count : 3));
            host.SkipBuild();
            client.SkipBuild();
            PollUntil(() => client.State == (match ? RoomState.Countdown : RoomState.Racing));
        }

        private T Spawn<T>(string path) where T : Component
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/" + path + ".prefab");
            Assert.That(prefab, Is.Not.Null, "Setup Project를 먼저 실행하세요.");
            return Object.Instantiate(prefab, stage.transform, false).GetComponent<T>();
        }

        private void PollUntil(Func<bool> done)
        {
            var timer = Stopwatch.StartNew();
            while (!done())
            {
                client.Poll(.001);
                host.Poll(.001);
                if (timer.ElapsedMilliseconds > 3000) Assert.Fail("네트워크 동기화 시간 초과");
                Thread.Sleep(1);
            }
        }

        [Test]
        public void RemoteRunnerStartsOneSharedBoostButHoldingThePadCannotRepeatIt()
        {
            var start = course.Spawn;
            Vector3 foot = CheerPad.Center(start);
            var guest = serverWorld.Runner(1);
            guest.Respawn(foot + Vector3.up * .05f, start.rotation);
            for (int i = 0; i < 10; i++) serverWorld.Simulate(default, false);
            Assert.IsTrue(guest.IsGrounded);
            int when = host.CheerTick;
            Assert.That(when, Is.InRange(1, 10));
            PollUntil(() => client.SnapshotTick == 10);
            Assert.AreEqual(when, client.CheerTick);
            Assert.IsTrue(CheerPad.Affects(when, 10, start, serverWorld.Runner(0).transform.position));
            Assert.IsFalse(CheerPad.Affects(when, 10, start, start.position + Vector3.forward * 29));
            Assert.IsFalse(CheerPad.Touching(start, foot + Vector3.up, guest.CapturePose()));

            var control = Spawn<PlayerMotor>("Characters/WhoPutThatThereRunner");
            control.Respawn(start.position, start.rotation);
            for (int i = 0; i < 10; ++i) control.Simulate(default, NetworkRace.Step);
            var jump = new PlayerCommand(Vector3.zero, false, true, false);
            control.Simulate(jump, NetworkRace.Step);
            serverWorld.Simulate(jump, false);
            Assert.Greater(serverWorld.Runner(0).CapturePose().Vertical, control.CapturePose().Vertical);
            for (int i = 0; i < CheerClock.Recharge; ++i)
            {
                serverWorld.Simulate(default, false);
                host.Poll(0);
                client.Poll(0);
            }
            Assert.AreEqual(when, host.CheerTick);
            guest.Respawn(start.position, start.rotation);
            serverWorld.Simulate(default, false);
            guest.Respawn(foot + Vector3.up * .05f, start.rotation);
            for (int i = 0; i < 10; i++) serverWorld.Simulate(default, false);
            Assert.Greater(host.CheerTick, when + CheerClock.Recharge);
        }

        [TestCase(0)]
        [TestCase(1)]
        public void SharedPowerHasExactlyFiveSecondsOfPlayableInputs(int after)
        {
            var spawn = course.Spawn;
            serverWorld.Runner(1).Respawn(CheerPad.Center(spawn) + Vector3.up * .05f, spawn.rotation);
            for (int tick = 0; tick < 10; tick++) serverWorld.Simulate(default, false);
            Assert.Greater(host.CheerTick, 0);
            var control = Spawn<PlayerMotor>("Characters/WhoPutThatThereRunner");
            control.Respawn(spawn.position, spawn.rotation);
            int last = host.CheerTick + CheerClock.Duration;
            for (int tick = 11; tick < last + after; ++tick)
            {
                serverWorld.Simulate(default, false);
                control.Simulate(default, NetworkRace.Step);
                host.Poll(0);
                client.Poll(0);
            }
            var jump = new PlayerCommand(Vector3.zero, false, true, false);
            serverWorld.Simulate(jump, false);
            control.Simulate(jump, NetworkRace.Step);
            float delta = serverWorld.Runner(0).CapturePose().Vertical - control.CapturePose().Vertical;
            if (after == 0) Assert.Greater(delta, 1f);
            else Assert.That(delta, Is.EqualTo(0f).Within(.001f));
        }

        [Test]
        public void AllSixteenSlotsHaveDistinctSupportedSpawnPointsOnSkyFactory()
        {
            var more = new RoomSession[RoomSession.Capacity - 2];
            try
            {
                host.ReturnToLobby();
                PollUntil(() => client.State == RoomState.Lobby);
                client.ToggleReady();
                for (int i = 0; i < more.Length; i++)
                {
                    var next = more[i] = new RoomSession();
                    next.Join("로봇" + i, i + 2, host.Port);
                    PollUntil(() =>
                    {
                        next.Poll(.001);
                        return next.State == RoomState.Lobby;
                    });
                    next.ToggleReady();
                    next.Poll(.001);
                }
                PollUntil(() => host.CanStart && host.Count == RoomSession.Capacity);
                var local = serverWorld.Runner(0);
                serverWorld.Dispose();
                host.StartLocalPractice();
                serverWorld = new NetworkRace(host, course, local);
                Physics.SyncTransforms();
                for (int tick = 0; tick < 10; tick++) serverWorld.Simulate(default, false);
                for (int i = 0; i < host.Count; i++)
                {
                    var motor = serverWorld.Runner(i);
                    Assert.That(motor.IsGrounded, Is.True, "출발 광장 접지 " + i);
                    Assert.That(host.Players[i].Falls, Is.Zero);
                    for (int j = 0; j < i; j++)
                        Assert.That(Vector3.Distance(motor.transform.position, serverWorld.Runner(j).transform.position),
                            Is.GreaterThan(1f), "출발 간격 " + i + ", " + j);
                }
            }
            finally
            {
                foreach (var peer in more) peer?.Dispose();
            }
        }

        [Test]
        public void HostAndGuestDisplayBothOutfitsAfterInstantiatingRemoteModels()
        {
            foreach (var world in new[] { serverWorld, clientWorld })
            {
                var first = world.Runner(0).GetComponentInChildren<RunnerVisual>();
                var second = world.Runner(1).GetComponentInChildren<RunnerVisual>();
                Assert.That(first.Outfit, Is.EqualTo(35));
                Assert.That(second.Outfit, Is.EqualTo(9));
            }
        }

        [Test]
        public void TwoOwnersMoveJumpAndSeeEachOther()
        {
            Assert.That(clientWorld.Runner(0).GetComponent<CharacterController>().enabled, Is.False);
            Assert.That(serverWorld.Runner(1).GetComponent<CharacterController>().enabled, Is.True);
            Vector3 first = serverWorld.Runner(0).transform.position;
            Vector3 second = clientWorld.Runner(1).transform.position;
            for (int tick = 1; tick <= 14; tick++)
            {
                clientWorld.Simulate(new PlayerCommand(Vector3.forward, false, tick == 8, false), false);
                client.Poll(.001);
                host.Poll(.001);
                serverWorld.Simulate(new PlayerCommand(Vector3.left, false, false, false), false);
                if (tick % RoomSession.SnapshotInterval != 0) continue;
                PollUntil(() => client.SnapshotTick == tick);
                clientWorld.Synchronize();
                clientWorld.Interpolate(NetworkRace.Step * RoomSession.SnapshotInterval);
            }
            var remote = clientWorld.Runner(0).transform;
            var guest = serverWorld.Runner(1).transform;
            Assert.That(remote.position.x, Is.LessThan(first.x - 1f));
            Assert.That(guest.position.z, Is.GreaterThan(second.z + 1));
            Assert.That(guest.position.y, Is.GreaterThan(second.y + .4f));
            Assert.That(Vector3.Distance(remote.position, serverWorld.Runner(0).transform.position), Is.LessThan(.01f));
            Assert.That(Vector3.Distance(guest.position, clientWorld.Runner(1).transform.position), Is.LessThan(.4f));
        }

        [Test]
        public void LocalPracticeReplacesOldRaceWithoutCloningCameraOrInputAuthority()
        {
            var local = clientWorld.Runner(1);
            host.ReturnToLobby();
            PollUntil(() => client.State == RoomState.Lobby);
            client.ToggleReady();
            PollUntil(() => host.CanStart);
            host.StartLocalPractice();
            PollUntil(() => client.State == RoomState.Racing);
            Vector3 original = local.transform.position;
            clientWorld.Simulate(new PlayerCommand(Vector3.forward, true, false, true), false);
            Assert.That(local.transform.position, Is.EqualTo(original), "이전 레이스에서 새 경기 입력을 보내면 안 됩니다.");
            clientWorld.Dispose();
            local.gameObject.SetActive(false);
            var controls = local.gameObject.AddComponent<LocalPlayerInput>();
            controls.enabled = false; // 실제 씬도 생성 중에는 외부 입력을 끈다.
            var rig = new GameObject("OptionalCamera");
            rig.SetActive(false);
            rig.transform.SetParent(local.transform, false);
            rig.AddComponent<RaceCamera>();
            rig.AddComponent<AudioListener>();
            local.gameObject.SetActive(true);

            clientWorld = new NetworkRace(client, course, local);
            var remote = clientWorld.Runner(0);
            var copied = remote.GetComponent<LocalPlayerInput>();
            Assert.That(!copied || !copied.enabled, Is.True);
            Assert.That(remote.GetComponentInChildren<RaceCamera>(true).enabled, Is.False);
            Assert.That(remote.GetComponentInChildren<Camera>(true).enabled, Is.False);
            Assert.That(remote.GetComponentInChildren<AudioListener>(true).enabled, Is.False);
            Assert.That(remote.GetComponent<CharacterController>().enabled, Is.False);
            Assert.That(rig.GetComponent<Camera>().enabled, Is.True);
            Assert.That(local.GetComponent<LocalPlayerInput>(), Is.SameAs(controls));
        }

        [Test]
        public void HostBlendsOnlyTheModelAndClientSnapsOnRespawn()
        {
            var guest = serverWorld.Runner(1);
            var from = guest.transform.position;
            guest.ApplyKnockback(Vector3.forward * 8, 0);
            serverWorld.Simulate(new PlayerCommand(Vector3.left, false, false, false), false);
            var to = guest.transform.position;
            Assert.That(to.z, Is.GreaterThan(from.z));
            serverWorld.Interpolate(0, .5f);
            Assert.That(Vector3.Distance(serverWorld.DisplayRoot(1).position, (from + to) * .5f), Is.LessThan(.001f));
            Assert.That(guest.transform.position, Is.EqualTo(to));

            var remote = clientWorld.Runner(0);
            var start = remote.transform.position;
            serverWorld.Simulate(new PlayerCommand(Vector3.left, false, false, false), false);
            PollUntil(() => client.SnapshotTick == 2);
            clientWorld.Synchronize();
            clientWorld.Interpolate(NetworkRace.Step);
            var target = serverWorld.Runner(0).transform;
            Assert.That(Vector3.Distance(remote.transform.position, (start + target.position) * .5f), Is.LessThan(.001f));
            float halfYaw = Mathf.DeltaAngle(0, target.eulerAngles.y) * .5f;
            Assert.That(halfYaw, Is.LessThan(0f));
            Assert.That(Mathf.DeltaAngle(remote.transform.eulerAngles.y, halfYaw), Is.EqualTo(0f).Within(.01f));

            serverWorld.Simulate(default, false);
            serverWorld.Simulate(default, true);
            PollUntil(() => client.SnapshotTick == 4);
            clientWorld.Synchronize();
            clientWorld.Interpolate(0);
            Assert.That(remote.transform.position, Is.EqualTo(start));
        }

        [Test]
        public void EarlySnapshotPreservesUnfinishedRemoteTravelAndStopsAtConfirmedPose()
        {
            var remote = clientWorld.Runner(0);
            var start = remote.transform.position;
            var pose = serverWorld.Runner(0).CapturePose();
            void Send(int tick)
            {
                pose.Position = PlayerMotor.ToNumerics(start + Vector3.forward * (.2f * tick));
                host.SetResult(0, pose, false, false, false, tick);
                host.Publish(tick);
                PollUntil(() => client.SnapshotTick == tick);
                clientWorld.Synchronize();
            }
            Send(2);
            clientWorld.Interpolate(NetworkRace.Step);
            Assert.That(remote.transform.position.z, Is.EqualTo(start.z + .2f).Within(.002f));
            Send(4);
            clientWorld.Interpolate(NetworkRace.Step);
            Assert.That(remote.transform.position.z, Is.EqualTo(start.z + .4f).Within(.002f));
            clientWorld.Interpolate(NetworkRace.Step);
            Assert.That(remote.transform.position.z, Is.EqualTo(start.z + .6f).Within(.002f));
            for (int tick = 6; tick <= 12; tick += 2)
            {
                Send(tick);
                clientWorld.Interpolate(NetworkRace.Step * 2);
            }
            Assert.That(remote.transform.position.z, Is.EqualTo(start.z + 2.4f).Within(.002f));
            clientWorld.Interpolate(NetworkRace.Step * 4);
            Assert.That(remote.transform.position.z, Is.EqualTo(start.z + 2.4f).Within(.002f));
        }

        [Test]
        public void DelayedSnapshotsBlendWithoutChangingHostOrReplayingReset()
        {
            var move = new PlayerCommand(Vector3.forward, true, false, false);
            var remote = clientWorld.Runner(0);
            for (int i = 0; i < 2; ++i) serverWorld.Simulate(move, false);
            PollUntil(() => client.SnapshotTick == 2);
            clientWorld.Synchronize();
            clientWorld.Interpolate(NetworkRace.Step * 2);
            var start = remote.transform.position;
            // 4틱의 패킷은 읽되 화면을 갱신하기 전에 6틱 패킷까지 함께 도착한다.
            for (int i = 0; i < 4; ++i) serverWorld.Simulate(move, false);
            PollUntil(() => client.SnapshotTick == 6);
            clientWorld.Synchronize();
            var end = serverWorld.Runner(0).transform.position;
            Assert.Greater(end.z, start.z);
            clientWorld.Interpolate(NetworkRace.Step * 1.5f);
            Assert.Less(Vector3.Distance(remote.transform.position, Vector3.Lerp(start, end, .5f)), .002f);
            clientWorld.Interpolate(NetworkRace.Step * 1.51f);
            Assert.Less(Vector3.Distance(remote.transform.position, end), .002f);
            Assert.AreEqual(end, serverWorld.Runner(0).transform.position);
            serverWorld.Simulate(move, false);
            serverWorld.Simulate(default, true);
            PollUntil(() => client.SnapshotTick == 8);
            clientWorld.Synchronize();
            clientWorld.Interpolate(0);
            Assert.Less(Vector3.Distance(remote.transform.position, serverWorld.Runner(0).transform.position), .002f);
            Assert.AreEqual(NetworkRace.Step * 2, NetworkRace.BlendWindow(6, 8));
        }

        [Test]
        public void RemotePoseRateHoldsAtBoundaryUntilCameraClosesTheGap()
        {
            var motor = clientWorld.Runner(0);
            var visual = motor.GetComponentInChildren<RunnerVisual>();
            var pose = motor.CapturePose();
            pose.Grounded = true;
            motor.DisplayPose(pose);
            visual.Animate(.02f);
            float near = VisualBudget.Economy ? 12 : 22;
            int Frames(float ratio)
            {
                visual.SetDistance(near * near * ratio * ratio);
                int count = 0;
                for (int i = 0; i < 12; ++i)
                    if (visual.PoseStep(1f / 60) > 0) ++count;
                return count;
            }
            Assert.AreEqual(12, Frames(.8f));
            Assert.AreEqual(6, Frames(1.01f));
            Assert.AreEqual(6, Frames(.99f));
            Assert.AreEqual(3, Frames(2.01f));
            Assert.AreEqual(3, Frames(1.99f));
            Assert.AreEqual(6, Frames(1.7f));
            Assert.AreEqual(12, Frames(.88f));
        }

        [Test]
        public void DistantAnimationSamplesLessOftenUntilSpectatedOrHit()
        {
            var motor = clientWorld.Runner(0);
            var visual = motor.GetComponentInChildren<RunnerVisual>();
            var pose = motor.CapturePose();
            pose.Grounded = true;
            motor.DisplayPose(pose);
            visual.Animate(.02f);
            float step = 1f / 60;
            var far = motor.transform.position + Vector3.forward * 80;
            clientWorld.SetAudience(far, -1);
            int poses = 0;
            for (int i = 0; i < 60; ++i)
                if (visual.PoseStep(step) > 0) ++poses;
            Assert.AreEqual(15, poses);
            clientWorld.SetAudience(far, 0);
            Assert.AreEqual(step, visual.PoseStep(step));
            clientWorld.SetAudience(far, -1);
            Assert.AreEqual(0, visual.PoseStep(step));
            pose.Stun = .2f;
            motor.DisplayPose(pose);
            Assert.AreEqual(2 * step, visual.PoseStep(step));
            pose.Stun = 0;
            motor.DisplayPose(pose);
            visual.Perform(RobotGesture.Cheer);
            Assert.AreEqual(step, visual.PoseStep(step));
        }

        [TestCase(1, 0)]
        [TestCase(5, 0)]
        [TestCase(20, 6)]
        public void FinishWithoutAContinuousApproachGoesDirectlyToSpectating(int frames, int jump)
        {
            var runner = serverWorld.Runner(0);
            var goal = course.Goal;
            var center = goal.transform.TransformPoint(goal.center);
            var shots = new RaceShots();
            var rig = new GameObject("ShortTape");
            rig.transform.SetParent(stage.transform);
            rig.AddComponent<Camera>().enabled = false;
            var camera = rig.AddComponent<RaceCamera>();
            camera.Configure(runner.transform);
            camera.Snap();
            runner.Respawn(center - Vector3.forward * jump, Quaternion.identity);
            for (int i = 0; i < frames; i++)
            {
                shots.Track(runner.transform, goal, false, true, NetworkRace.Step);
                shots.Present(camera);
            }
            runner.Respawn(center, Quaternion.identity);
            Assert.IsFalse(shots.Track(runner.transform, goal, true, true, NetworkRace.Step));
            Assert.IsFalse(shots.Playing);
        }

        [Test]
        public void FinishReplayLeavesSimulationAndGuestResultsAlone()
        {
            var runner = serverWorld.Runner(0);
            var lens = new GameObject("FinishLens");
            lens.transform.SetParent(stage.transform);
            lens.AddComponent<Camera>().enabled = false;
            var view = lens.AddComponent<RaceCamera>();
            view.Configure(runner.transform);
            var goal = course.Goal;
            var center = goal.transform.TransformPoint(goal.center);
            runner.Respawn(new Vector3(center.x, course.Spawn.position.y, center.z - 7), Quaternion.identity);
            view.Snap();
            var shots = view.Shots;
            int tick = 0;
            while (!host.Players[0].Done && tick < 60)
            {
                ++tick;
                serverWorld.Simulate(new PlayerCommand(Vector3.forward, true, false, false), false);
                bool done = host.Players[0].Done;
                shots.Track(runner.transform, goal, done, true, NetworkRace.Step);
                shots.Present(view);
            }
            Assert.AreEqual(1, host.Players[0].FinishPlace);
            Assert.IsTrue(shots.Playing);
            var finish = runner.transform.position;
            var display = runner.GetComponentInChildren<RunnerVisual>().transform;
            var rest = display.localPosition;
            shots.Track(runner.transform, goal, true, true, .36f);
            shots.Present(view);
            Assert.IsTrue(shots.ShowingRun);
            Assert.Less(shots.Feet.z, finish.z - 1);
            Vector3 replayPose = display.position;
            Assert.IsFalse(shots.RestoreForCapture());
            shots.Restore();
            Assert.IsTrue(shots.RestoreForCapture());
            Assert.Less((display.position - replayPose).magnitude, .001f);
            Assert.AreEqual(finish, runner.transform.position);
            // 연습 레이스는 짝수 틱에만 발행한다. 리플레이를 보는 사이에도 방은 계속 진행한다.
            if (tick % RoomSession.SnapshotInterval != 0) serverWorld.Simulate(default, false);
            PollUntil(() => client.Players[0].FinishPlace == 1);
            Assert.AreEqual(host.Players[0].Score, client.Players[0].Score);
            view.Look(Vector2.right);
            Assert.IsFalse(shots.Playing);
            Assert.AreEqual(rest, display.localPosition);
            Assert.IsFalse(shots.Track(runner.transform, goal, true, true, .5f));
        }

        [Test]
        public void GuestResetSnapsImmediatelyAndDoesNotRepeatWhenAcknowledged()
        {
            var local = clientWorld.Runner(1);
            var spawn = local.transform.position;
            local.Respawn(spawn + Vector3.forward * 30, Quaternion.identity);
            int snaps = 0;
            clientWorld.LocalRespawned += () => ++snaps;
            clientWorld.Simulate(default, true);
            Assert.That(local.transform.position, Is.EqualTo(spawn));
            Assert.That(snaps, Is.EqualTo(1), "로컬 T 입력 프레임에 카메라를 함께 이동한다.");

            PollUntil(() =>
            {
                serverWorld.Simulate(default, false);
                return client.Players[1].Acknowledged >= 1;
            });
            clientWorld.Synchronize();
            Assert.That(client.Players[1].Respawns, Is.EqualTo(1));
            Assert.That(snaps, Is.EqualTo(1), "호스트 확인이 두 번째 시점 초기화를 일으키면 안 된다.");

            serverWorld.Runner(1).Respawn(course.Spawn.position + Vector3.down * 15, Quaternion.identity);
            PollUntil(() =>
            {
                serverWorld.Simulate(default, false);
                return client.Players[1].Respawns == 2;
            });
            clientWorld.Synchronize();
            Assert.That(snaps, Is.EqualTo(2), "자동 추락 복귀는 호스트 확인 후 적용한다.");
        }

        [Test]
        public void LocalModelCatchesUpWithoutMovingTheCapsuleOrCrossingWalls()
        {
            var motor = clientWorld.Runner(1);
            var visual = motor.GetComponentInChildren<RunnerVisual>();
            var parent = visual.transform.parent;
            int sibling = visual.transform.GetSiblingIndex();
            var at = motor.transform.position;
            using (var follow = new RunnerCorrection(motor))
            {
                float visible = follow.Reconcile(at + Vector3.forward * .6f);
                Assert.That(visible, Is.LessThan(.001f));
                Assert.That(motor.transform.position, Is.EqualTo(at), "표시 보정은 캡슐에 영향을 주지 않는다.");
                motor.transform.rotation = Quaternion.Euler(0, 90, 0);
                follow.Advance(.05f);
                var gap = follow.Root.position - at;
                Assert.That(gap.x, Is.EqualTo(0).Within(.001f));
                Assert.That(gap.z, Is.EqualTo(.6f / Mathf.Exp(1)).Within(.001f));
                follow.Advance(.3f);
                Assert.That(follow.Root.localPosition, Is.EqualTo(Vector3.zero));
                Assert.That(follow.Reconcile(at + Vector3.right * 2.87f), Is.EqualTo(2.02f).Within(.001f));
                follow.Snap();
                Assert.That(follow.Root.position, Is.EqualTo(at));
                var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                wall.transform.SetParent(stage.transform, true);
                wall.transform.position = motor.Center + Vector3.right * .65f;
                wall.transform.localScale = new Vector3(.1f, 3, 3);
                Physics.SyncTransforms();
                Assert.That(follow.Reconcile(at + Vector3.right * .8f), Is.EqualTo(.8f).Within(.001f));
                Assert.That(follow.Root.position, Is.EqualTo(at), "벽 너머로 모델을 보내면 안 된다.");
            }
            Assert.That(visual.transform.parent, Is.SameAs(parent));
            Assert.That(visual.transform.GetSiblingIndex(), Is.EqualTo(sibling));
        }

        [TestCase(.49f)]
        [TestCase(-.49f)]
        public void HeightChangeInFlightBlendsButRespectsTheCeilingAndFloor(float height)
        {
            var motor = clientWorld.Runner(1);
            var at = motor.transform.position + Vector3.up * 20;
            var pose = new RunnerPose { Position = PlayerMotor.ToNumerics(at) };
            motor.RestorePose(pose);
            using var display = new RunnerCorrection(motor);
            var correction = new Vector3(.54f, height, 0);
            Assert.Less(display.Reconcile(at + correction), .001f);
            Assert.Less(Mathf.Abs(display.LastVerticalStep), .001f);
            Assert.AreEqual(at, motor.transform.position);
            display.Advance(.05f);
            Assert.That(display.Root.position.y - at.y, Is.EqualTo(height / Mathf.Exp(1)).Within(.001f));
            display.Snap();
            pose.Grounded = true;
            motor.RestorePose(pose);
            Assert.That(display.Reconcile(at + correction), Is.EqualTo(.34f).Within(.001f));
            display.Snap();
            pose.Grounded = false;
            motor.RestorePose(pose);
            var slab = GameObject.CreatePrimitive(PrimitiveType.Cube);
            slab.transform.SetParent(stage.transform, true);
            slab.transform.position = motor.Center + Vector3.up * Mathf.Sign(height) * 1.1f;
            slab.transform.localScale = new Vector3(4, .1f, 4);
            Physics.SyncTransforms();
            Assert.That(display.Reconcile(at + correction), Is.EqualTo(correction.magnitude).Within(.001f));
            Assert.AreEqual(at, display.Root.position);
            Assert.AreEqual(at, motor.transform.position);
        }

        [Test]
        public void CriticalResponseIsIndependentOfFrameRateAndNeverOvershootsOnReversal()
        {
            var motor = clientWorld.Runner(1);
            var origin = motor.transform.position;
            using var display = new RunnerCorrection(motor);
            var correction = Vector3.forward * .6f;
            display.Reconcile(origin + correction);
            display.Advance(.01f);
            float initial = display.Root.position.z - origin.z;
            Assert.Greater(initial, .6f * Mathf.Exp(-.01f / .05f), "첫 프레임 이동량을 기존 지수 보정보다 작게 한다.");
            Assert.Less(initial, .6f);
            display.Advance(.04f);
            var fine = display.Root.position;
            display.Snap();
            display.Reconcile(origin + correction);
            display.Advance(.05f);
            Assert.Less(Vector3.Distance(display.Root.position, fine), .001f);
            display.Reconcile(origin - correction);
            float gap = display.Root.position.z - origin.z;
            Assert.Less(gap, 0);
            for (int i = 0; i < 24; ++i)
            {
                display.Advance(.01f);
                float next = display.Root.position.z - origin.z;
                Assert.GreaterOrEqual(next, gap);
                Assert.LessOrEqual(next, 0);
                gap = next;
            }
            Assert.AreEqual(origin, display.Root.position);
            Assert.AreEqual(origin, motor.transform.position);
        }

        [Test]
        public void MatchSnapshotSmoothsOnlyLocalDisplayAndClearsOffsetOnRespawnAndWarp()
        {
            host.ReturnToLobby();
            PollUntil(() => client.State == RoomState.Lobby);
            StartRound(true);
            var motor = clientWorld.Runner(1);
            clientWorld.Dispose();
            clientWorld = new NetworkRace(client, course, motor);
            host.Poll(RoomSession.CountdownDuration);
            PollUntil(() => client.State == RoomState.Racing);
            var display = clientWorld.DisplayRoot(1);
            Assert.That(display, Is.Not.SameAs(motor.transform));
            var at = motor.transform.position;
            clientWorld.Simulate(default, false);
            PollUntil(() => host.Players[1].Consume().Sequence == 1);
            void Send(int tick, float offset, bool fall = false)
            {
                var pose = motor.CapturePose();
                pose.Position = PlayerMotor.ToNumerics(at + Vector3.right * offset);
                host.SetResult(1, pose, fall, false, false, tick);
                host.Publish(tick);
                PollUntil(() => client.SnapshotTick == tick);
                clientWorld.Synchronize();
            }
            Send(2, .5f);
            Assert.That(Vector3.Distance(display.position, at), Is.LessThan(.1f));
            Assert.That(motor.transform.position.x, Is.EqualTo(at.x + .5f).Within(.001f));
            Assert.That(client.Timing.MaxCorrectionCm, Is.GreaterThanOrEqualTo(50));
            Assert.That(client.Timing.MaxVisualStepCm, Is.Zero);
            Send(4, 0, true);
            Assert.That(display.position, Is.EqualTo(at));
            Send(6, .5f);
            host.Players[1].Warps++;
            Send(8, 2);
            Assert.That(display.position, Is.EqualTo(motor.transform.position));
            Assert.That(client.Timing.MaxCorrectionCm, Is.LessThan(60));
        }

        [Test]
        public void LeavingWithInactiveModelStillReleasesRemoteRunners()
        {
            var local = clientWorld.Runner(1);
            var remote = clientWorld.Runner(0);
            var visual = local.GetComponentInChildren<RunnerVisual>();
            visual.gameObject.SetActive(false);
            Assert.DoesNotThrow(() => clientWorld.Dispose());
            Assert.That(remote.gameObject.activeSelf, Is.False);
            Assert.DoesNotThrow(() => clientWorld.Dispose());
        }

        [Test]
        public void DiveThroughEdgeOfGoalSettlesInsteadOfRespawningAfterFinish()
        {
            var winner = serverWorld.Runner(0);
            winner.Respawn(course.Goal.transform.position + new Vector3(9f, 1.5f, 0), Quaternion.identity);
            serverWorld.Simulate(new PlayerCommand(Vector3.right, false, false, true), false);
            Assert.That(host.Players[0].FinishPlace, Is.EqualTo(1));
            float crossing = winner.transform.position.x;
            for (int i = 1; i < 48; ++i) serverWorld.Simulate(default, false);
            PollUntil(() => client.SnapshotTick == 48);
            clientWorld.Synchronize();
            clientWorld.Interpolate(NetworkRace.Step * RoomSession.SnapshotInterval);
            Assert.That(winner.IsGrounded, Is.True);
            Assert.That(winner.transform.position.x, Is.EqualTo(crossing).Within(.01f));
            Assert.That(course.ContainsGoal(clientWorld.Runner(0).Center), Is.True);
            Assert.That(client.Players[0].Respawns, Is.Zero);
        }

        [Test]
        public void DefaultRaceReturnsGuestToRaisedCheckpointAndBothWorldsUseFinalBoost()
        {
            host.ReturnToLobby();
            PollUntil(() => client.State == RoomState.Lobby);
            var options = MatchOptions.Default;
            options.RaceSeconds = 60;
            Assert.That(host.SetOptions(options), Is.True);
            var track = CourseRoutes.Climb();
            Assert.That(host.SelectCourse(track, out var reason), Is.True, reason);
            PollUntil(() => client.RaceId == host.RaceId && client.Layout != null);
            Assert.That(client.Options, Is.EqualTo(options));
            StartRound(true);

            var local = serverWorld.Runner(0);
            var predicted = clientWorld.Runner(1);
            serverWorld.Dispose();
            clientWorld.Dispose();
            // 사용자 코스와 방에 저장하는 위치는 동일한 월드 좌표계를 쓴다.
            stage.transform.position = Vector3.zero;
            using var terrain = new CourseTerrain(course);
            terrain.Apply(track);
            serverWorld = new NetworkRace(host, course, local);
            clientWorld = new NetworkRace(client, course, predicted);
            host.Poll(RoomSession.CountdownDuration);
            PollUntil(() => client.State == RoomState.Racing);
            Assert.That(host.BoostActive && client.BoostActive, Is.True);

            int index = track.Tiles.FindIndex(t => t.Kind == TileKind.Checkpoint);
            var checkpoint = track.Tiles[index];
            var center = new Vector3(checkpoint.X, checkpoint.Height + .12f, checkpoint.Z);
            var guest = serverWorld.Runner(1);
            var normal = Spawn<PlayerMotor>("Characters/WhoPutThatThereRunner");
            normal.Respawn(center, Quaternion.identity);
            local.Respawn(center, Quaternion.identity);
            guest.Respawn(center, Quaternion.identity);
            Physics.SyncTransforms();
            for (int tick = 0; tick < 8; ++tick)
            {
                normal.Simulate(default, NetworkRace.Step);
                serverWorld.Simulate(default, false);
            }
            PollUntil(() => client.SnapshotTick == 8);
            clientWorld.Synchronize();
            Assert.That(client.Players[1].CheckpointIndex, Is.EqualTo(index));
            Assert.That(guest.IsGrounded && predicted.IsGrounded && normal.IsGrounded, Is.True);

            int snaps = 0;
            clientWorld.LocalRespawned += () => ++snaps;
            guest.Respawn(Vector3.up * (course.FallY - 2), Quaternion.identity);
            serverWorld.Simulate(default, false);
            PollUntil(() => client.SnapshotTick == 9);
            clientWorld.Synchronize();
            Assert.That(client.Players[1].Respawns, Is.EqualTo(1));
            Assert.That(client.Players[1].Done, Is.False);
            Assert.That(snaps, Is.EqualTo(1));
            Assert.That(Vector3.Distance(guest.transform.position, center), Is.LessThan(.01f));
            Assert.That(Vector3.Distance(predicted.transform.position, center), Is.LessThan(.01f));

            for (int tick = 0; tick < 9; ++tick) serverWorld.Simulate(default, false);
            PollUntil(() => client.SnapshotTick == 18);
            clientWorld.Synchronize();
            var jump = new PlayerCommand(Vector3.zero, false, true, false);
            normal.Simulate(jump, NetworkRace.Step);
            serverWorld.Simulate(jump, false);
            clientWorld.Simulate(jump, false);
            float ordinary = normal.CapturePose().Vertical;
            Assert.That(ordinary, Is.GreaterThan(0));
            Assert.That(local.CapturePose().Vertical, Is.GreaterThan(ordinary));
            Assert.That(predicted.CapturePose().Vertical, Is.EqualTo(local.CapturePose().Vertical).Within(.01f));
            Assert.That(snaps, Is.EqualTo(1));
        }

        [Test]
        public void CountdownDoesNotMoveAndFirstTickResultReachesClientBeforeSettlement()
        {
            var local = serverWorld.Runner(0);
            host.ReturnToLobby();
            PollUntil(() => client.State == RoomState.Lobby);
            Assert.That(host.SetOptions(MatchOptions.Classic), Is.True);
            PollUntil(() => client.Options.Elimination);
            StartRound(true);
            serverWorld.Dispose();
            serverWorld = new NetworkRace(host, course, local);
            Vector3 start = local.transform.position;
            serverWorld.Simulate(new PlayerCommand(Vector3.forward, true, false, true), false);
            Assert.That(local.transform.position, Is.EqualTo(start));
            host.Poll(RoomSession.CountdownDuration);
            PollUntil(() => client.State == RoomState.Racing);
            local.Respawn(course.Goal.transform.position + Vector3.up * .1f, Quaternion.identity);
            serverWorld.Runner(1).Respawn(course.Spawn.position + Vector3.down * 15, Quaternion.identity);
            serverWorld.Simulate(default, false);
            Assert.That(host.SnapshotTick, Is.EqualTo(1));
            PollUntil(() => client.State == RoomState.RoundResult);
            Assert.That(client.Players[0].FinishPlace, Is.EqualTo(1));
            Assert.That(client.Players[0].Pose.Position, Is.EqualTo(local.CapturePose().Position));
            Assert.That(client.Players[1].Eliminated, Is.True);
            Assert.That(client.Players[1].Falls, Is.EqualTo(1));
        }

        [Test]
        public void HostAdjudicatesFallAndFinishAndRemovesDisconnectedPeer()
        {
            var runner = serverWorld.Runner(1);
            runner.Respawn(course.Spawn.position + Vector3.down * 15, Quaternion.identity);
            serverWorld.Simulate(default, false);
            runner.Respawn(course.Goal.transform.position + Vector3.up * .1f, Quaternion.identity);
            serverWorld.Simulate(default, false);
            PollUntil(() => client.SnapshotTick == 2);
            clientWorld.Synchronize();
            Assert.That(client.Players[1].Falls, Is.EqualTo(1));
            Assert.That(client.Players[1].FinishPlace, Is.EqualTo(1));
            Assert.That(course.ContainsGoal(clientWorld.Runner(1).Center), Is.True);

            client.Leave();
            PollUntil(() => host.State == RoomState.Lobby);
            serverWorld.Dispose();
            Assert.That(runner.gameObject.activeSelf, Is.False);
        }

        [TearDown]
        public void Stop()
        {
            serverWorld?.Dispose();
            clientWorld?.Dispose();
            host?.Dispose();
            client?.Dispose();
            if (!stage) return;
            stage.SetActive(false);
            Object.Destroy(stage);
        }
    }
}
#endif
