using System;
using System.Collections.Generic;
using UnityEngine;
using NVector3 = System.Numerics.Vector3;
using Object = UnityEngine.Object;

namespace WhoPutThatThere
{
    // 방 하나의 레이스만 담당한다. 호스트는 모든 모터를, 참가자는 자신의 모터만 시뮬레이션한다.
    public sealed class NetworkRace : IDisposable
    {
        public const float Step = 1f / RoomSession.TickRate;
        private const float BlendTime = Step * RoomSession.SnapshotInterval;
        private readonly RoomSession room;
        private readonly RaceCourse course;
        private readonly CourseDevices devices;
        private readonly TrapInteraction interaction;
        private int predictedTick;
        private int standingOnPad;
        private readonly bool hasPad;
        private RunnerCorrection correction;
        private RoomReplay replay;
        private readonly RunnerVisual[] visuals = new RunnerVisual[RoomSession.Capacity];
        private readonly PlayerMotor[] runners = new PlayerMotor[RoomSession.Capacity];
        private readonly Transform[] presentation = new Transform[RoomSession.Capacity];
        private readonly int[] respawns = new int[RoomSession.Capacity];
        private readonly RunnerPose[] blendFrom = new RunnerPose[RoomSession.Capacity];
        // 원격 주자는 과거 두 자세를 보간하지만 발판은 로컬 입력을 예측한 시각에 그린다.
        // 같은 발판에 서 있는 동안 두 자세를 발판 좌표로 보간해 열차 끝에서 밀려 보이지 않게 한다.
        private struct RiderBlend
        {
            private Transform display;
            private bool continuing;
            private Vector3 from, to;

            internal void Sample(CourseTerrain terrain, Vector3 visible, in RunnerPose pose, bool relocated)
            {
                var next = terrain.RiderFrame(PlayerMotor.ToUnity(pose.Position), out to);
                continuing = next && next == display && !relocated;
                display = next;
                if (continuing) from = display.InverseTransformPoint(visible);
            }

            internal bool OnPlatform => display;
            internal NVector3 Position(NVector3 start, NVector3 end, float amount)
            {
                if (!display) return NVector3.Lerp(start, end, amount);
                if (!continuing) return NVector3.Lerp(start, PlayerMotor.ToNumerics(display.TransformPoint(to)), amount);
                return PlayerMotor.ToNumerics(display.TransformPoint(Vector3.Lerp(from, to, amount)));
            }
        }

        private readonly RiderBlend[] riders = new RiderBlend[RoomSession.Capacity];
        private readonly Queue<MoveInput> predictions = new Queue<MoveInput>();
        private readonly int local;
        private int tick;
        private int lastSnapshot, lastAcknowledged;
        private float blendAge, blendDuration = BlendTime;

        // 패킷이 예정보다 일찍 오면 아직 화면에 그리지 못한 구간도 다음 보간에 포함한다.
        // 예를 들어 2틱 중 1틱만 그렸다면 다음 2틱까지 총 3틱 동안 이동한다.
        // 지각·유실 시에는 최대 1틱의 지연만 허용하고 마지막 확정 위치를 넘어가지 않는다.
        internal static float BlendWindow(int previous, int next, float remaining = 0)
        {
            if (previous <= 0) return BlendTime;
            float duration = (next - previous) * Step + Mathf.Max(0, remaining);
            return Mathf.Clamp(duration, BlendTime, BlendTime + Step);
        }

        internal void SetAudience(Vector3 eye, int spectating)
        {
            for (int i = 0; i < visuals.Length; ++i)
            {
                if (i == local || !visuals[i]) continue;
                var distanceSq = (runners[i].transform.position - eye).sqrMagnitude;
                visuals[i].SetDistance(i == spectating ? 0 : distanceSq);
            }
        }
        // 장치 연출은 마지막 수신 시각 대신 현재 화면의 장치 위치를 산출한 틱을 따른다.
        internal int DeviceTick => room.IsHost ? tick : predictedTick;
        public int RaceId { get; }
        public event Action LocalRespawned;

        public NetworkRace(RoomSession session, RaceCourse map, PlayerMotor localRunner, CourseDevices placed = null)
        {
            room = session;
            if (room.IsHost)
                interaction = new TrapInteraction(room, HasReach);
            devices = placed ?? new CourseDevices(session);
            devices.BeginRace();
            local = room.LocalSlot;
            course = map;
            hasPad = CheerPad.Supported(room.Layout);
            ParkTerrain();
            RaceId = room.RaceId;
            // 비활성 부모 아래 복제해서 소유자 입력의 OnEnable이 한 번도 실행되지 않게 한다.
            var staging = new GameObject("RemoteStaging");
            staging.SetActive(false);
            for (int slot = 0; slot < runners.Length; slot++)
            {
                var member = room.Players[slot];
                if (member == null) continue;
                var motor = localRunner;
                if (slot != local)
                {
                    motor = Object.Instantiate(localRunner, staging.transform, false);
                    motor.name = "RemoteRunner_" + slot;
                    var copied = motor.GetComponent<LocalPlayerInput>();
                    if (copied)
                    {
                        copied.enabled = false;
                        Object.Destroy(copied);
                    }
                    // 비활성 상태에서 권한 구성을 끝내야 복제 직후에도 로컬 카메라나 물리를 건드리지 않는다.
                    foreach (var camera in motor.GetComponentsInChildren<RaceCamera>(true)) camera.enabled = false;
                    foreach (var lens in motor.GetComponentsInChildren<Camera>(true)) lens.enabled = false;
                    foreach (var listener in motor.GetComponentsInChildren<AudioListener>(true)) listener.enabled = false;
                    motor.GetComponent<CharacterController>().enabled = room.IsHost;
                    motor.transform.SetParent(null, true);
                }
                runners[slot] = motor;
                Spawn(slot);
                var model = motor.GetComponentInChildren<RunnerVisual>();
                visuals[slot] = model;
                model.SetTint(RunnerColors.Get(member.Color));
                model.SetOutfit(member.Outfit);
                if (room.IsHost && slot != local)
                {
                    // 호스트의 판정 캡슐은 현재 틱에 두고 모델만 직전 틱에서 보간한다.
                    var pivot = new GameObject("RemotePresentation").transform;
                    pivot.SetParent(motor.transform, false);
                    model.transform.SetParent(pivot, false);
                    presentation[slot] = pivot;
                    blendFrom[slot] = motor.CapturePose();
                }
            }
            Object.Destroy(staging);
            // 복제 완료 후 설치한다. 나중 순번 원격 캐릭터로 로컬 표시 기준점이 복사되지 않는다.
            if (!room.IsHost && room.IsMatch)
            {
                correction = new RunnerCorrection(localRunner);
                presentation[local] = correction.Root;
            }
        }

        public PlayerMotor Runner(int slot) => runners[slot];

        public Transform DisplayRoot(int slot) =>
            presentation[slot] ? presentation[slot] : runners[slot]?.transform;

        private void Spawn(int slot, bool afterFall = false)
        {
            if (afterFall && room.TryCheckpoint(slot, out var point, out int turn))
            {
                runners[slot].Respawn(PlayerMotor.ToUnity(point), Quaternion.Euler(0, turn * 90, 0));
                return;
            }
            // 4열 4행, 앞줄 중앙 두 칸부터 배정한다.
            int column = slot % 4;
            float x = (column % 2 == 0 ? -1 : 1) * (column < 2 ? 1f : 3f);
            Vector3 offset = new Vector3(x, 0, -1.55f * (slot / 4));
            // 제작 중인 코스는 중앙 다리에 맞춰 시험한다. 실험실의 기본 점프 발판은 왼쪽 첫 칸에 있다.
            if (room.IsLab && room.Layout.IsCustom) offset = Vector3.zero;
            runners[slot].Respawn(course.Spawn.TransformPoint(offset), course.Spawn.rotation);
        }

        // 수신 처리가 끝난 뒤, 다음 입력을 예측하기 전에 호출한다.
        public void Synchronize()
        {
            bool updated = !room.IsHost && room.SnapshotTick != lastSnapshot;
            if (updated)
            {
                predictedTick = room.SnapshotTick;
                AdvanceCourse(predictedTick);
                // 로컬 슬롯의 미확인 입력을 재실행하기 전에 모든 원격 접점을 같은 시각에서 읽는다.
                for (int slot = 0; slot < runners.Length; slot++)
                {
                    var remote = room.Players[slot];
                    if (slot == local || !runners[slot] || remote == null) continue;
                    if (course.Terrain != null && remote.Pose.Grounded)
                        riders[slot].Sample(course.Terrain, runners[slot].transform.position, remote.Pose,
                            respawns[slot] != remote.Respawns + remote.Warps);
                    else riders[slot] = default;
                }
            }
            for (int i = 0; i < runners.Length; ++i)
            {
                var motor = runners[i];
                if (!motor) continue;
                var member = room.Players[i];
                if (member == null)
                {
                    Remove(i);
                    continue;
                }
                if (!room.IsLab && visuals[i])
                {
                    var action = room.Gesture(i, out float age);
                    if (member.Done)
                        action = member.FinishPlace > 0 ? RobotGesture.Victory : RobotGesture.Defeat;
                    visuals[i].Perform(action, age);
                }
                if (!updated) continue;

                int discontinuities = member.Respawns + member.Warps;
                int newRelocations = discontinuities - respawns[i];
                respawns[i] = discontinuities;
                if (i == local)
                {
                    var predicted = motor.transform.position;
                    bool interrupted = !motor.CanControl || !motor.IsGrounded || motor.SupportMomentum.sqrMagnitude > .0001f;
                    motor.RestorePose(member.Pose);
                    MoveInput confirmed = default;
                    // 직접 누른 T는 예측 시점에 이미 카메라를 옮겼다. 응답이 늦게 도착해도
                    // 그 사이 플레이어가 조정한 시점과 새로 누른 버튼을 다시 초기화하지 않는다.
                    while (predictions.Count > 0 && predictions.Peek().Sequence <= member.Acknowledged)
                    {
                        confirmed = predictions.Dequeue();
                        if (!room.IsMatch && (confirmed.Buttons & MoveButtons.Reset) != 0) --newRelocations;
                    }
                    if (member.Done) predictions.Clear();
                    int repeated = correction == null ? 0 : replay.Repeated(room.SnapshotTick - lastSnapshot,
                        member.Acknowledged, confirmed, predictions, member.Pose, interrupted || newRelocations > 0);
                    int omit = repeated;
                    foreach (var pending in predictions)
                    {
                        if (omit > 0) { --omit; continue; }
                        Predict(pending);
                    }
                    if (correction != null)
                    {
                        if (newRelocations > 0 || member.Done || room.Timing.Samples == 0) correction.Snap();
                        else
                        {
                            float distance = Vector3.Distance(predicted, motor.transform.position);
                            float visible = correction.Reconcile(predicted);
                            room.Timing.Correction(distance, visible, repeated, room.SnapshotTick - lastSnapshot,
                                member.Acknowledged - lastAcknowledged, predictions.Count,
                                predicted.y - motor.transform.position.y, correction.LastVerticalStep);
                        }
                    }
                    lastAcknowledged = member.Acknowledged;
                    if (newRelocations > 0) LocalRespawned?.Invoke();
                }
                else
                {
                    if (newRelocations > 0) motor.DisplayPose(member.Pose);
                    blendFrom[i] = motor.CapturePose();
                }
            }
            if (!updated) return;
            float remaining = blendDuration - blendAge;
            // 수신이 정상 주기로 돌아오면 한 구간에서 최대 1/4틱씩만 따라잡는다.
            // 한 번 빨리 온 패킷으로 모든 후속 화면이 계속 늦어지지 않게 한다.
            if (blendAge >= BlendTime && room.SnapshotTick - lastSnapshot == RoomSession.SnapshotInterval)
                remaining -= Step * .25f;
            blendDuration = BlendWindow(lastSnapshot, room.SnapshotTick, remaining);
            lastSnapshot = room.SnapshotTick;
            blendAge = 0;
        }

        public void Interpolate(float delta, float fraction = 1f)
        {
            course.Terrain?.PresentSurfaces(DeviceTick, fraction, room.MachineClock);
            devices.PresentReactions(DeviceTick, fraction);
            if (room.IsHost)
            {
                for (int slot = 0; slot < presentation.Length; slot++)
                {
                    if (!presentation[slot]) continue;
                    var from = blendFrom[slot];
                    var target = runners[slot].transform;
                    presentation[slot].SetPositionAndRotation(
                        Vector3.Lerp(PlayerMotor.ToUnity(from.Position), target.position, fraction),
                        Quaternion.Euler(0, Mathf.LerpAngle(from.Yaw, target.eulerAngles.y, fraction), 0));
                }
                return;
            }
            if (lastSnapshot == 0) return;
            correction?.Advance(delta);
            bool settled = blendAge >= blendDuration;
            blendAge += Mathf.Max(0, delta);
            float t = Mathf.Clamp01(blendAge / blendDuration);
            for (int i = 0; i < runners.Length; i++)
            {
                // 같은 끝 자세를 매 렌더마다 다시 쓰지 않는다. 움직이는 발판 위에서는 계속 갱신한다.
                if (i == local || !runners[i] || (settled && !riders[i].OnPlatform)) continue;
                var pose = room.Players[i].Pose;
                pose.Position = riders[i].Position(blendFrom[i].Position, pose.Position, t);
                pose.Yaw = Mathf.LerpAngle(blendFrom[i].Yaw, pose.Yaw, t);
                runners[i].DisplayPose(pose);
            }
        }

        public void Simulate(PlayerCommand command, bool reset)
        {
            // 카운트다운이나 이전 레이스의 호출은 입력 순번도 소비하지 않는다.
            if (room.State != RoomState.Racing || room.RaceId != RaceId || !runners[local]) return;
            tick++;
            var buttons = (command.Sprint ? MoveButtons.Sprint : 0) |
                          (command.JumpPressed ? MoveButtons.Jump : 0) |
                          (command.DivePressed ? MoveButtons.Dive : 0) |
                          (command.RescuePressed ? MoveButtons.Rescue : 0) |
                          (command.ShovePressed ? MoveButtons.Shove : 0) |
                          (reset ? MoveButtons.Reset : 0);
            var input = new MoveInput(tick, command.Direction.x, command.Direction.z, buttons);
            if (room.IsHost)
            {
                AdvanceCourse(tick);
                bool resolved = false;
                int contacts = 0;
                for (int i = 0; i < runners.Length; ++i)
                {
                    var player = room.Players[i];
                    if (!runners[i] || player == null) continue;
                    bool done = player.Done;
                    var next = i == local ? input : player.Consume();
                    int before = player.Warps + player.Respawns;
                    HostStep(i, next);
                    if (hasPad && !player.Done && before == player.Warps + player.Respawns &&
                        CheerPad.Touching(course.Spawn, runners[i].transform.position, player.Pose))
                        contacts |= 1 << i;
                    interaction?.Record(i, next.Buttons, tick, before != player.Warps + player.Respawns,
                        PlayerMotor.ToNumerics(runners[i].SupportMomentum));
                    resolved |= !done && (player.Done || player.Respawns != respawns[i]);
                    respawns[i] = player.Respawns;
                }
                // 모든 이동과 피격을 먼저 확정해 앞 슬롯의 주자도 같은 틱에 뒤 슬롯을 구할 수 있다.
                // 모든 주자가 같은 이동 조건으로 틱을 끝낸 뒤 한 번만 발동한다.
                if ((contacts & ~standingOnPad) != 0) room.Cheer(tick);
                standingOnPad = contacts;
                int reacted = interaction?.Resolve(tick) ?? 0;
                if (reacted != 0)
                    for (int slot = 0; slot < runners.Length; ++slot)
                        if ((reacted & (1 << slot)) != 0)
                            runners[slot].RestorePose(room.Players[slot].Pose);
                // 한 틱에 여러 명이 장치를 밟거나 피격돼도 완성된 상태를 한 번만 보낸다.
                if (room.CheerTick == tick || reacted != 0 || tick % RoomSession.SnapshotInterval == 0 || (room.IsMatch && resolved) ||
                    devices.Simulation.LastActivationTick == tick) room.Publish(tick);
            }
            else if (!room.Players[local].Done)
            {
                room.Submit(input);
                predictions.Enqueue(input);
                // 호스트가 장시간 응답하지 않아도 재실행 비용은 제한한다.
                if (predictions.Count > RoomSession.TickRate) predictions.Dequeue();
                Predict(input);
                if (reset && !room.IsMatch) LocalRespawned?.Invoke();
            }
            else if (predictedTick < lastSnapshot + RoomSession.SnapshotInterval)
            {
                // 관전자는 입력을 보내지 않는다. 패킷 사이에도 왕복·회전·붕괴는 한 틱씩 진행한다.
                AdvanceCourse(++predictedTick);
            }
        }

        internal static bool ClearPath(PlayerMotor helper, Vector3 feet) =>
            helper && !Physics.Linecast(helper.Center, feet + Vector3.up, helper.GroundMask, QueryTriggerInteraction.Ignore);

        private bool HasReach(int actor, int target) => runners[target] &&
            ClearPath(runners[actor], PlayerMotor.ToUnity(room.Players[target].Pose.Position));

        private void ParkTerrain()
        {
            if (!course || course.Terrain == null) return;
            bool moved = course.Terrain.MoveSurfaces(0);
            course.Terrain.PresentSurfaces(0, 1);
            if (moved) Physics.SyncTransforms();
        }

        // 수신 위치 복원 전에 발판부터 되돌린다. 재예측·관전도 호스트와 같은 시간 함수를 사용한다.
        private void AdvanceCourse(int at)
        {
            bool moved = course.Terrain?.MoveSurfaces(at, room.MachineClock) == true;
            devices.SetTick(at, moved);
        }

        private void HostStep(int slot, MoveInput input)
        {
            var motor = runners[slot];
            var start = motor.CapturePose();
            if (slot != local) blendFrom[slot] = start;
            var player = room.Players[slot];
            if (player.Eliminated || (player.Done && motor.IsGrounded)) return;
            bool active = !player.Done;
            bool reset = !room.IsMatch && active && (input.Buttons & MoveButtons.Reset) != 0;
            Vector3 before = motor.Center;
            if (!reset) Move(motor, active ? ToCommand(input) : default, tick, player, active);
            bool fell = motor.transform.position.y < course.FallY;
            bool finished = active && !reset && !fell && course.CrossedGoal(before, motor.Center);
            if ((fell && !room.EliminationRace) || reset)
            {
                Spawn(slot, fell && !reset);
                if (slot == local) LocalRespawned?.Invoke();
                else blendFrom[slot] = motor.CapturePose();
            }
            var pose = motor.CapturePose();
            if (finished)
            {
                pose = motor.SettleAtGoal(course.Goal);
            }
            else if (active && !reset && !fell &&
                     devices.Simulation.Resolve(tick, slot, start, ref pose, out bool warped,
                         PlayerMotor.ToNumerics(motor.SupportMomentum)))
            {
                if (devices.Simulation.LethalHit(tick, slot))
                {
                    if (!room.EliminationRace)
                    {
                        Spawn(slot, true);
                        pose = motor.CapturePose();
                        if (slot == local) LocalRespawned?.Invoke();
                        else blendFrom[slot] = pose;
                    }
                    room.SetResult(slot, pose, true, false, false, tick);
                    return;
                }
                motor.RestorePose(pose);
                if (warped)
                {
                    if (slot == local) LocalRespawned?.Invoke();
                    else blendFrom[slot] = pose;
                }
            }
            room.SetResult(slot, pose, fell, reset, finished, tick);
        }

        // 서버와 로컬 재예측이 같은 틱에서 같은 능력을 적용한다. 막판 강화와 기본 증가는 한 번만 곱한다.
        private void Move(PlayerMotor motor, PlayerCommand command, int at, RoomPlayer player, bool active)
        {
            // T의 모든 이동이 끝나고 발동하므로 T+1부터 T+150까지 150개 입력을 강화한다.
            bool cheer = active && CheerPad.Affects(room.CheerTick, at - 1, course.Spawn, motor.transform.position);
            devices.MovePowered(motor, command, active && (room.BoostActive || cheer), at <= player.ProtectedUntil,
                cheer ? room.Power : LandmarkPower.None);
        }

        private void Predict(MoveInput input)
        {
            // 보정 시점의 발판에서 출발해 미확인 명령마다 정확히 한 틱씩 움직인다.
            AdvanceCourse(++predictedTick);
            if (!room.IsMatch && (input.Buttons & MoveButtons.Reset) != 0) Spawn(local);
            else Move(runners[local], ToCommand(input), predictedTick, room.Players[local], true);
        }

        private static PlayerCommand ToCommand(MoveInput input) =>
            new PlayerCommand(new Vector3(input.X, 0f, input.Z),
                (input.Buttons & MoveButtons.Sprint) != 0, (input.Buttons & MoveButtons.Jump) != 0,
                (input.Buttons & MoveButtons.Dive) != 0);

        private void Remove(int slot)
        {
            if (slot != local && runners[slot])
            {
                runners[slot].gameObject.SetActive(false);
                Object.Destroy(runners[slot].gameObject);
            }
            visuals[slot] = null;
            runners[slot] = null;
            presentation[slot] = null;
        }

        public void Dispose()
        {
            correction?.Dispose();
            correction = null;
            presentation[local] = null;
            devices.Dispose();
            ParkTerrain();
            if (runners[local])
            {
                runners[local].SetGrip(1, 1);
                // 씬 전환 시 로봇 모델이 먼저 비활성화되더라도 원격 캐릭터 정리를 끝낸다.
                var model = runners[local].GetComponentInChildren<RunnerVisual>(true);
                if (model)
                {
                    model.Perform(RobotGesture.Idle);
                    model.ClearTint();
                }
            }
            for (int i = 0; i < runners.Length; ++i) Remove(i);
        }
    }
}
