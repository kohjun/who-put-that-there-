using System.Numerics;

namespace WhoPutThatThere
{
    // 장치의 설치 순서와 무관하게 바닥 → 발사 → 타격 → 순간이동 순으로 합성한다.
    public sealed class DeviceSimulation
    {
        private readonly RoomSession room;
        private readonly DeviceEffects[] effects;
        private readonly DeviceGrid grid;
        private readonly int[] traps;
        private readonly int[] lastPressure;

        // 바닥·바람은 여러 주자가 계속 밟고 있어도 첫 진입에만 반동을 준다.
        // 각 장치의 작동 시각은 마지막 득점 장치와 별도로 남겨 같은 틱의 연쇄도 보인다.
        private void Press(int index, int tick)
        {
            if (lastPressure[index] < 0 || tick - lastPressure[index] > 1)
                room.TriggerTicks[index] = tick;
            lastPressure[index] = tick;
        }

        // 전기·미끄럼이 기존 속도를 바꾼 다음 타격체의 힘을 더한다. 승인 순번 자체는 유지한다.
        private static int StrikeOrder(DeviceKind kind) => kind switch
        {
            DeviceKind.ElectricFloor => -4,
            DeviceKind.Banana => -3,
            DeviceKind.Crusher => -2,
            DeviceKind.Bumper => -1,
            _ => (int)kind
        };
        private readonly int[] lethalTicks = new int[RoomSession.Capacity];
        private readonly int[] portalUntil = new int[RoomSession.Capacity];

        // 접지 기록은 제외하고 새 작동이 있었던 틱만 즉시 전송에 쓴다.
        public int LastActivationTick { get; private set; } = -1;

        public DeviceSimulation(RoomSession room)
        {
            this.room = room;
            // 주행 중 맵은 불변이다. 한 번 추린 번호만 검사해 매 틱 160개 조각을 순회하지 않는다.
            var tiles = room.Layout?.Tiles;
            int count = 0;
            if (tiles != null)
                foreach (var tile in tiles)
                    if (tile.IsTrap) count++;
            traps = count == 0 ? System.Array.Empty<int>() : new int[count];
            if (count > 0)
                for (int i = tiles.Count - 1; i >= 0; --i)
                    if (tiles[i].IsTrap) traps[--count] = i;
            System.Array.Fill(lethalTicks, -1);
            effects = new DeviceEffects[room.Devices.Count];
            lastPressure = new int[effects.Length];
            System.Array.Fill(lastPressure, -1);
            for (int i = 0; i < effects.Length; i++)
            {
                var device = room.Devices[i];
                effects[i] = new DeviceEffects(device, room.Spec(device.Kind)) { TriggerTick = room.TriggerTicks[i] };
            }
            grid = new DeviceGrid(room, System.Collections.Generic.Comparer<int>.Create((a, b) =>
            {
                int order = StrikeOrder(room.Devices[a].Kind).CompareTo(StrikeOrder(room.Devices[b].Kind));
                return order != 0 ? order : a.CompareTo(b);
            }));
        }

        public DeviceMotion Motion(int index, int tick)
        {
            effects[index].TriggerTick = room.TriggerTicks[index];
            return effects[index].At(tick);
        }

        public void Grip(RunnerPose pose, out float steering, out float braking) =>
            EnvironmentVelocity(pose, out steering, out braking);

        public bool LethalHit(int tick, int slot) => tick >= 0 && (uint)slot < lethalTicks.Length &&
            lethalTicks[slot] == tick;

        public Vector3 EnvironmentVelocity(in RunnerPose pose, out float steering, out float braking) =>
            EnvironmentVelocity(pose, out steering, out braking, out _);

        public Vector3 EnvironmentVelocity(in RunnerPose pose, out float steering, out float braking, out float pace)
        {
            steering = braking = pace = 1;
            var velocity = Vector3.Zero;
            var contacts = grid.At(pose.Position).Contacts;
            for (int n = 0; n < contacts.Count; ++n)
            {
                int i = contacts[n];
                if (effects[i].OnIce(pose))
                {
                    var ice = room.Spec(DeviceKind.IceFloor);
                    steering = ice.Steering;
                    braking = ice.Braking;
                }
                else if (room.Devices[i].Kind == DeviceKind.StickyFloor && effects[i].SupportedBy(pose, 0))
                    pace = room.Spec(DeviceKind.StickyFloor).Steering;
                else velocity += effects[i].FieldVelocity(pose);
            }
            // 한 칸에 바람을 집중시켜도 한 틱에 멀리 떨어진 발판까지 건너뛰지 않게 한다.
            const float limit = 24;
            return velocity.LengthSquared() > limit * limit ? Vector3.Normalize(velocity) * limit : velocity;
        }

        public bool Resolve(int tick, int slot, ref RunnerPose pose, out bool warped) =>
            Resolve(tick, slot, DeviceEffects.Previous(tick, pose), ref pose, out warped);

        public bool Resolve(int tick, int slot, in RunnerPose start, ref RunnerPose pose, out bool warped) =>
            Resolve(tick, slot, start, ref pose, out warped, Vector3.Zero);

        // 이동 발판이 옮긴 거리까지 포함해 틱 시작 위치에서 검사한다.
        // 반환값은 모터에 새 위치나 속도를 써야 하는지 나타낸다. 바닥 붕괴는 공용 상태만 바꾼다.
        public bool Resolve(int tick, int slot, in RunnerPose start, ref RunnerPose pose, out bool warped,
            Vector3 supportMomentum)
        {
            warped = false;
            if (!room.IsHost || room.State != RoomState.Racing || tick < 0 || (uint)slot >= RoomSession.Capacity)
                return false;
            var player = room.Players[slot];
            if (player == null || player.Done) return false;
            bool protectedRunner = player.ProtectedUntil > 0 && tick <= player.ProtectedUntil;
            // 착지 보정이나 제자리 점프만으로 바닥 장치의 이동 점수를 주지 않는다.
            Vector3 travel = pose.Position - start.Position;
            bool moved = travel.X * travel.X + travel.Z * travel.Z > .000001f;
            int last = -1;
            int pad = -1, portal = -1, lava = -1;
            float lavaAt = float.PositiveInfinity;
            float padAt = float.PositiveInfinity, portalAt = float.PositiveInfinity;
            var nearby = grid.Sweep(start.Position, pose.Position);
            for (int n = 0; n < nearby.Contacts.Count; ++n)
            {
                int i = nearby.Contacts[n];
                var effect = effects[i];
                var type = room.Devices[i].Kind;
                // 보호 중에도 포털과 발사대는 이용할 수 있어야 복귀 지점에서 탈출할 수 있다.
                if (protectedRunner && type != DeviceKind.TeleportPortal && type != DeviceKind.JumpPad &&
                    type != DeviceKind.SpeedPad) continue;
                switch (type)
                {
                    case DeviceKind.Lava:
                        SelectFirst(i, effect.EntryTime(start, pose), ref lava, ref lavaAt);
                        break;
                    case DeviceKind.StickyFloor:
                        if (moved && effect.SupportedBy(start, tick))
                        {
                            Press(i, tick);
                            room.RecordHit(i, slot, tick);
                            last = i;
                        }
                        break;
                    case DeviceKind.IceFloor:
                        if (moved && effect.OnIce(start)) room.RecordHit(i, slot, tick);
                        if (effect.SupportedBy(pose, tick))
                        {
                            Press(i, tick);
                            last = i;
                        }
                        break;
                    case DeviceKind.BlackHole:
                    case DeviceKind.Fan:
                    case DeviceKind.Conveyor:
                    case DeviceKind.Turntable:
                        if (moved && effect.FieldVelocity(start) != Vector3.Zero)
                        {
                            Press(i, tick);
                            last = i;
                            room.RecordHit(i, slot, tick);
                        }
                        break;
                    case DeviceKind.Mine:
                        if (effect.ArmMine(tick, start, pose))
                        {
                            room.TriggerTicks[i] = effect.TriggerTick;
                            LastActivationTick = tick;
                        }
                        break;
                    case DeviceKind.BlinkPlatform:
                        if (effect.SupportedBy(pose, tick))
                        {
                            Press(i, tick);
                            last = i;
                        }
                        if (tick > 0 && effect.SupportedBy(start, tick - 1) && !effect.At(tick).Solid)
                        {
                            room.RecordHit(i, slot, tick);
                            last = i;
                        }
                        break;
                    case DeviceKind.MovingPlatform:
                        if (effect.SupportedBy(pose, tick))
                        {
                            Press(i, tick);
                            last = i;
                        }
                        break;
                    case DeviceKind.FakeFloor:
                        if (!effect.TouchFakeFloor(tick, start, pose, out bool triggered)) break;
                        last = i;
                        if (triggered)
                        {
                            room.RecordHit(i, slot, tick);
                            room.TriggerTicks[i] = effect.TriggerTick;
                            LastActivationTick = tick;
                        }
                        break;
                    // 한 틱에 같은 종류의 장치를 여럿 지나도 가장 먼저 밟은 하나만 작동한다.
                    case DeviceKind.SpeedPad:
                    case DeviceKind.JumpPad:
                        if (effect.Ready(tick, slot))
                            SelectFirst(i, effect.EntryTime(start, pose), ref pad, ref padAt);
                        break;
                    case DeviceKind.TeleportPortal:
                        if (tick >= portalUntil[slot] && effect.Ready(tick, slot))
                            SelectFirst(i, effect.EntryTime(start, pose), ref portal, ref portalAt);
                        break;
                }
            }

            // 빠른 진입 시 먼저 밟은 발사대·포털이 용암을 벗어날 기회를 준다.
            if (lava >= 0 && lavaAt <= padAt && lavaAt <= portalAt)
            {
                room.RecordHit(lava, slot, tick);
                player.LastDevice = lava;
                // 즉시 복귀하면 주자의 LastDevice가 지워진다. 분출 위치는 기존 장치 스냅샷에 남긴다.
                room.TriggerTicks[lava] = tick;
                player.LastDeviceTick = LastActivationTick = lethalTicks[slot] = tick;
                return true;
            }
            // 뒤의 충격으로 공중에 떠도 이번 이동에서 이미 밟은 바닥은 취소하지 않는다.
            bool touchedGround = pose.Grounded;
            bool changed = pad >= 0 && effects[pad].Apply(tick, slot, start, ref pose, ref portalUntil[slot], out _);
            if (changed)
            {
                room.TriggerTicks[pad] = tick;
                last = pad;
            }
            bool riding = pose.Grounded;

            // 타격체마다 같은 이동 선분을 검사하고, 실제로 나중에 부딪힌 장치에 귀속한다.
            float lastStrike = -1f;
            for (int n = 0; !protectedRunner && n < nearby.Strikes.Count; ++n)
            {
                int i = nearby.Strikes[n];
                if (!effects[i].Apply(tick, slot, start, ref pose, ref portalUntil[slot], out float hitTime, touchedGround))
                    continue;
                // 지뢰의 기폭 시각을 덮어쓰면 폭발이 반복된다. 포신의 반동은 발사 주기로 계산한다.
                if (room.Devices[i].Kind is not (DeviceKind.Mine or DeviceKind.Cannon))
                    room.TriggerTicks[i] = tick;
                room.RecordHit(i, slot, tick);
                changed = true;
                if (hitTime >= lastStrike)
                {
                    lastStrike = hitTime;
                    last = i;
                }
            }
            // 발판에서 타격으로 들어 올린 경우만 관성을 넘긴다. 점프 발판은 발사 속도를
            // 직접 정하고, 이미 공중으로 점프한 경우에는 모터가 이탈 속도를 반영했다.
            if (riding && lastStrike >= 0 && pose.Vertical > 0f)
            {
                pose.Planar += supportMomentum;
                pose.Velocity += supportMomentum;
            }
            if (portal >= 0 && effects[portal].Apply(tick, slot, start, ref pose, ref portalUntil[slot], out _))
            {
                room.TriggerTicks[portal] = tick;
                last = portal;
                changed = true;
                warped = true;
                player.Warps++;
            }
            // 망치·발사·순간이동이 들어오면 잡힌 상태를 풀어 기존 장치의 속도와 출구를 보존한다.
            // 중립 함정에는 플레이어 소유권과 타격 점수를 만들지 않는다.
            if (changed && pose.TrapTicks > 0) MapTrapRules.Release(ref pose);
            if (!changed && !protectedRunner && traps.Length != 0)
                changed = MapTrapRules.Catch(room.Layout, traps, tick, start, ref pose);
            if (changed) LastActivationTick = tick;
            if (last >= 0)
            {
                player.LastDevice = last;
                player.LastDeviceTick = tick;
            }
            return changed;
        }

        private static void SelectFirst(int index, float entry, ref int selected, ref float earliest)
        {
            if (entry >= earliest) return;
            selected = index;
            earliest = entry;
        }
    }
}
