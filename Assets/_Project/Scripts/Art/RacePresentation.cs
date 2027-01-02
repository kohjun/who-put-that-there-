using UnityEngine;

namespace WhoPutThatThere
{
    // 렌더 프레임에서 이미 결정된 결과만 읽는다. 예측 보정 중에는 입력이나 판정을 재생하지 않는다.
    [DisallowMultipleComponent, DefaultExecutionOrder(70)]
    public sealed class RacePresentation : MonoBehaviour
    {
        private SoloTrial practice;
        private LocalMultiplayer multiplayer;
        private SkyFactoryMotion factory;
        private RaceParticles particles;
        private DeviceSignals signals;
        private CheerDisplay bell;
        private LandmarkTrail trail;
        private Camera lens;
        private RunnerShade shade;
        private readonly CourseSight sight = new();
        private readonly DeckShelter shelter = new();
        private bool racing, grounded;
        private RunnerPose previous;
        private int finishedMask;
        private float trailTimer;
        private Vector3 lastFeet;

        public static void Attach(SoloTrial trial)
        {
            if (!trial || !trial.Course) return;
            if (!trial.TryGetComponent<RacePresentation>(out var view))
                view = trial.gameObject.AddComponent<RacePresentation>();
            if (view.practice) return;
            view.practice = trial;
            view.lens = Camera.main;
            view.factory = new SkyFactoryMotion(trial.Course.transform, view.lens);
            if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null)
                view.shade = new RunnerShade(view.transform);
            var surface = trial.Course.GetComponentInChildren<MeshRenderer>();
            if (surface && surface.sharedMaterial)
                view.particles = new RaceParticles(view.transform, surface.sharedMaterial);
        }

        private void LateUpdate()
        {
            if (!practice || !practice.Runner)
            {
                sight.Stop();
                shelter.Dispose();
                return;
            }
            if (!practice.enabled && !multiplayer) multiplayer = GetComponent<LocalMultiplayer>();
            var room = !practice.enabled && multiplayer && multiplayer.enabled ? multiplayer.Room : null;
            bool running = room != null ? room.State == RoomState.Racing
                : practice.enabled && practice.Clock.State != TrialClock.Stage.Ready;
            var landmark = !running ? LandmarkSignal.Ambient(Time.time) :
                room != null ? LandmarkSignal.Race(room.IsHost ? multiplayer.DeviceTick : room.SnapshotTick,
                    room.Players, room.Layout) :
                LandmarkSignal.Solo(Time.time, practice.Runner.CapturePose(),
                    practice.Clock.State == TrialClock.Stage.Finished);
            // 원경은 받은 자세로 재현하되 로컬 응원과 발판은 이동 판정과 같은 예측 틱에 꺼진다.
            int at = room == null ? practice.RaceTick : multiplayer.DeviceTick;
            int start = room?.CheerTick ?? practice.CheerTick;
            bool show = room == null ? practice.enabled && practice.Clock.State != TrialClock.Stage.Finished :
                room.State is RoomState.Countdown or RoomState.Racing && CheerPad.Supported(room.Layout);
            if (show && CheerClock.Active(start, at)) landmark = landmark.Encourage(at - start);
            factory.Tick(Time.time, room?.State == RoomState.Building, room?.Layout, landmark);

            // 설치·편집 중 숨긴 층과 이전 방의 차폐는 다음 주행에 남기지 않는다.
            var live = room != null && room.State is RoomState.Countdown or RoomState.Racing;
            shelter.Show(live ? room.Layout : null, practice.Course ? practice.Course.transform : null);

            if (live && practice.Course)
            {
                var runner = multiplayer.Spectating < 0 ? practice.Runner.transform : multiplayer.Runner(multiplayer.Spectating);
                sight.Track(lens, practice.Course.Terrain, runner);
            }
            else sight.Stop();

            if (show && lens && factory.District != null)
            {
                bell ??= new CheerDisplay(transform);
                bell.Show(factory.District, practice.Course.Spawn, lens.transform, start, at);
            }
            else bell?.Hide();
            if (show && running && lens && CheerClock.Active(start, at))
            {
                trail ??= new LandmarkTrail(transform);
                trail.Draw(lens.transform, practice, multiplayer, room, at - start);
            }
            else trail?.Hide();

            bool result = room?.State == RoomState.RoundResult || room?.State == RoomState.FinalResult;
            if (room == null ? practice.enabled : running || room.State == RoomState.Countdown)
            {
                Vector3? replay = null;
                if (room == null && practice.Replay) replay = practice.ReplayFeet;
                else if (room != null && multiplayer.Replay) replay = multiplayer.ReplayFeet;
                shade?.Tick(practice.Runner, room, multiplayer, replay);
            }
            else shade?.Hide();
            // 장치 연출은 전용 메시를 써서 16명이 한꺼번에 완주해도 가려지지 않는다.
            if (running && room != null && multiplayer.Lens)
            {
                signals ??= new DeviceSignals(transform);
                signals.Tick(room, multiplayer.Lens.transform, Time.deltaTime, multiplayer);
            }
            else signals?.Clear();
            if (particles == null) return;
            if (!running && !result)
            {
                racing = false;
                finishedMask = 0;
                particles.Clear();
                return;
            }

            var motor = practice.Runner;
            Vector3 feet = motor.transform.position;
            bool playing = false;
            if (room == null)
            {
                playing = practice.Clock.State == TrialClock.Stage.Running;
                if (!playing) Finish(0, feet);
            }
            else
            {
                int finishers = 0;
                for (int i = 0; i < room.Players.Length; ++i)
                    if (room.Players[i]?.FinishPlace > 0 && (finishedMask & (1 << i)) == 0) finishers++;
                for (int i = 0; i < room.Players.Length; i++)
                {
                    var member = room.Players[i];
                    if (member == null) continue;
                    if (i == room.LocalSlot) playing = running && !member.Done;
                    if (member.FinishPlace <= 0 || (finishedMask & (1 << i)) != 0) continue;
                    // 결과 화면으로 넘어간 프레임에는 캐릭터가 이미 출발점으로 돌아갈 수 있다.
                    var p = member.Pose.Position;
                    Finish(i, new Vector3(p.X, p.Y, p.Z), finishers);
                }
            }

            if (playing)
            {
                bool continuous = racing && (feet - lastFeet).sqrMagnitude < 16f;
                if (!racing) particles.Ring(feet, 12, 2f);
                var pose = motor.CapturePose();
                if (continuous && !grounded && motor.IsGrounded)
                    particles.Touchdown(feet, RunnerMotion.Touchdown(previous));
                if (continuous && grounded && !motor.IsGrounded && motor.Velocity.y > 2f)
                    particles.Ring(lastFeet, 7, 1.2f);
                if (continuous && RunnerMotion.Strike(pose, previous.Stun, previous.Velocity))
                    particles.Impact(feet + Vector3.up * 1.26f, PlayerMotor.ToUnity(pose.Velocity - previous.Velocity));

                trailTimer -= Time.deltaTime;
                if (trailTimer <= 0f && (motor.IsDiving || (motor.IsGrounded && motor.Velocity.sqrMagnitude > 44f)))
                {
                    particles.Trail(feet, -motor.transform.forward, motor.IsDiving);
                    trailTimer = motor.IsDiving ? .026f : .065f;
                }
                grounded = motor.IsGrounded;
                previous = pose;
                lastFeet = feet;
            }
            racing = playing;
            particles.Tick(Time.deltaTime);
        }

        private void Finish(int slot, Vector3 position, int group = 1)
        {
            int bit = 1 << slot;
            if ((finishedMask & bit) != 0) return;
            finishedMask |= bit;
            particles.Celebrate(position, group);
        }

        private void OnDisable()
        {
            trail?.Hide();
            bell?.Hide();
            sight.Stop();
            factory?.Restore();
            shelter.Dispose();
            shade?.Hide();
            particles?.Clear();
            signals?.Clear();
        }

        private void OnDestroy()
        {
            trail?.Dispose();
            bell?.Dispose();
            factory?.Dispose();
            shelter.Dispose();
            shade?.Dispose();
            particles?.Dispose();
            signals?.Dispose();
        }
    }
}
