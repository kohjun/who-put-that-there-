using System;
using System.Numerics;

namespace WhoPutThatThere
{
    public struct DeviceMotion
    {
        public Vector3 Position;
        public float Yaw;
        public bool Solid, Shaking;
    }

    // 설치 하나당 인스턴스 하나를 생성한다. 소유자도 다른 참가자와 똑같이 판정한다.
    public sealed class DeviceEffects
    {
        private readonly PlacedDevice placement;
        private readonly DeviceSpec spec;
        private readonly float halfX, halfZ;
        private const float FloorTolerance = .15f;
        private readonly int[] nextHit = new int[RoomSession.Capacity];
        private readonly int[] bumperContactUntil;
        public int TriggerTick { get; set; } = -1;

        public DeviceEffects(PlacedDevice placement, DeviceSpec spec)
        {
            this.placement = placement;
            this.spec = spec;
            if (placement.Kind == DeviceKind.Bumper) bumperContactUntil = new int[RoomSession.Capacity];
            bool turned = (placement.Rotation & 1) != 0;
            halfX = (turned ? spec.Depth : spec.Width) * .5f;
            halfZ = (turned ? spec.Width : spec.Depth) * .5f;
        }

        // 누적 프레임 시간 대신 기준 틱으로 위치와 붕괴 상태를 복원한다.
        public DeviceMotion At(int tick)
        {
            var motion = new DeviceMotion { Position = placement.Position, Yaw = placement.Rotation * 90f };
            switch (placement.Kind)
            {
                case DeviceKind.MovingWall:
                    motion.Position += Forward(placement.Rotation) * MovingPlatformLogic.Offset(spec, tick);
                    break;
                case DeviceKind.BlinkPlatform:
                case DeviceKind.Laser:
                case DeviceKind.Crusher:
                case DeviceKind.ElectricFloor:
                    motion.Solid = FactoryHazards.Active(spec, tick, out motion.Shaking);
                    break;
                case DeviceKind.MovingPlatform:
                    motion.Position += Forward(placement.Rotation) * MovingPlatformLogic.Offset(spec, tick);
                    motion.Solid = true;
                    break;
                case DeviceKind.RotatingHammer:
                case DeviceKind.Turntable:
                case DeviceKind.Saw:
                    motion.Yaw = RotatingHammerLogic.Yaw(motion.Yaw, spec.AngularSpeed, tick);
                    break;
                case DeviceKind.Mine:
                    MineLogic.Evaluate(spec, TriggerTick, tick, out motion.Solid, out motion.Shaking);
                    break;
                case DeviceKind.FakeFloor:
                    FakeFloorLogic.Evaluate(spec, TriggerTick, tick, out motion.Solid, out motion.Shaking);
                    break;
            }
            return motion;
        }

        public bool OnIce(RunnerPose pose) => placement.Kind == DeviceKind.IceFloor && StandingOn(pose);

        // 입력 가속도와 분리한 외부 이동이다. 실제 충돌은 캐릭터 모터가 함께 해결한다.
        public Vector3 FieldVelocity(in RunnerPose pose)
        {
            switch (placement.Kind)
            {
                case DeviceKind.BlackHole:
                    return FactoryHazards.Pull(spec, pose.Position - placement.Position);
                case DeviceKind.Fan:
                    return FanLogic.Velocity(placement, spec, pose);
                case DeviceKind.Conveyor when StandingOn(pose):
                    return ConveyorLogic.Velocity(placement.Rotation, spec);
                case DeviceKind.Turntable when StandingOn(pose):
                    return TurntableLogic.Velocity(pose.Position - placement.Position, spec);
                default: return Vector3.Zero;
            }
        }

        internal bool ArmMine(int tick, in RunnerPose start, in RunnerPose end)
        {
            if (!MineLogic.Armed(spec, TriggerTick, tick) || EntryTime(start, end) > 1f) return false;
            TriggerTick = tick;
            return true;
        }

        // 이전 위치를 직접 제공하지 않는 호출자는 모터에서 얻은 한 틱의 변위를 쓴다.
        internal static RunnerPose Previous(int tick, RunnerPose pose)
        {
            if (tick > 0) pose.Position -= pose.Velocity / RoomSession.TickRate;
            return pose;
        }

        public bool Apply(int tick, int slot, ref RunnerPose pose, ref int portalUntil, bool authority)
        {
            if (!authority || (uint)slot >= RoomSession.Capacity || tick < 0) return false;
            var start = Previous(tick, pose);
            if (placement.Kind == DeviceKind.Mine) ArmMine(tick, start, pose);
            return Apply(tick, slot, start, ref pose, ref portalUntil, out _);
        }

        internal bool Apply(int tick, int slot, in RunnerPose start, ref RunnerPose pose,
            ref int portalUntil, out float hitTime, bool? touchedGround = null)
        {
            hitTime = 0f;
            if ((uint)slot >= RoomSession.Capacity || (tick < nextHit[slot] && bumperContactUntil == null))
                return false;

            switch (placement.Kind)
            {
                case DeviceKind.Bumper:
                    // 같은 범퍼에 끼인 동안은 쿨다운이 지나도 기절을 연장하지 않는다.
                    // 떨어진 뒤 재진입하거나 다른 범퍼와 접촉하면 기존 재사용 시간 규칙을 쓴다.
                    var bounce = pose;
                    if (!FactoryHazards.TryStrike(placement, spec, tick, start, ref bounce, out hitTime)) return false;
                    bool held = hitTime == 0 && bumperContactUntil[slot] != 0 && tick <= bumperContactUntil[slot];
                    bumperContactUntil[slot] = tick + 1;
                    if (held || tick < nextHit[slot]) return false;
                    pose = bounce;
                    break;
                case DeviceKind.Punch:
                case DeviceKind.Crusher:
                case DeviceKind.Laser:
                case DeviceKind.Saw:
                case DeviceKind.MovingWall:
                    if (!FactoryHazards.TryStrike(placement, spec, tick, start, ref pose, out hitTime))
                        return false;
                    break;
                case DeviceKind.Banana:
                case DeviceKind.ElectricFloor:
                case DeviceKind.SpeedPad:
                    if (placement.Kind == DeviceKind.ElectricFloor && !FactoryHazards.Active(spec, tick, out _))
                        return false;
                    var contact = pose;
                    contact.Grounded = touchedGround ?? pose.Grounded;
                    hitTime = EntryTime(start, contact);
                    if (hitTime > 1) return false;
                    FactoryHazards.GroundEffect(placement, spec, ref pose);
                    break;
                case DeviceKind.RotatingHammer:
                    if (!RotatingHammerLogic.TryStrike(placement, spec, tick, start.Position, ref pose, out hitTime))
                        return false;
                    break;
                case DeviceKind.Pendulum:
                    if (!PendulumLogic.TryStrike(placement, spec, tick, start.Position, ref pose, out hitTime))
                        return false;
                    break;
                case DeviceKind.Cannon:
                    if (!CannonLogic.TryStrike(placement, spec, tick, start.Position, ref pose,
                        out int nextShot, out hitTime)) return false;
                    // 한 포탄이 여러 명에게 맞을 수는 있지만 같은 사람은 한 번만 타격한다.
                    nextHit[slot] = nextShot;
                    return true;
                case DeviceKind.Mine:
                    if (!MineLogic.Blast(spec, TriggerTick, tick) ||
                        !MineLogic.TryStrike(placement, spec, ref pose)) return false;
                    hitTime = 1;
                    break;
                case DeviceKind.TeleportPortal:
                    if (tick < portalUntil || EntryTime(start, pose) > 1f) return false;
                    TeleportPortalLogic.Transit(placement, ref pose);
                    // 같은 슬롯은 목적지에서 다른 포털까지 즉시 발동시키지 않는다.
                    portalUntil = tick + Ticks(spec.Cooldown);
                    break;
                case DeviceKind.FakeFloor:
                    return TouchFakeFloor(tick, start, pose, out bool triggered) && triggered;
                case DeviceKind.JumpPad:
                    if (EntryTime(start, pose) > 1f) return false;
                    JumpPadLogic.Launch(Forward(placement.Rotation), spec, ref pose);
                    break;
                default:
                    // 이동 발판은 실제 충돌체가 탑승자를 운반하고, 얼음은 이동 전 마찰을 바꾼다.
                    return false;
            }

            nextHit[slot] = tick + Ticks(spec.Cooldown);
            return true;
        }

        // 흔들리는 동안 스쳐 지나간 참가자도 접촉을 기록한다. 최초 발동 시각은 유지한다.
        internal bool TouchFakeFloor(int tick, in RunnerPose start, in RunnerPose end, out bool triggered)
        {
            triggered = false;
            if (EntryTime(start, end) > 1f) return false;
            var motion = At(tick);
            if (!motion.Solid) return false;
            if (!motion.Shaking)
            {
                TriggerTick = tick;
                triggered = true;
            }
            return true;
        }

        public bool SupportedBy(in RunnerPose pose, int tick)
        {
            if (!pose.Grounded) return false;
            if (placement.Kind == DeviceKind.IceFloor || placement.Kind == DeviceKind.StickyFloor)
                return StandingOn(pose);
            if (placement.Kind != DeviceKind.MovingPlatform && placement.Kind != DeviceKind.FakeFloor &&
                placement.Kind != DeviceKind.BlinkPlatform)
                return false;
            var motion = At(tick);
            return motion.Solid && Inside(pose.Position - motion.Position);
        }

        private bool StandingOn(in RunnerPose pose) => pose.Grounded && Inside(pose.Position - placement.Position);

        private bool Inside(Vector3 offset, float top = FloorTolerance) =>
            offset.Y >= -FloorTolerance && offset.Y <= top &&
            Math.Abs(offset.X) <= halfX && Math.Abs(offset.Z) <= halfZ;

        internal bool Ready(int tick, int slot) => tick >= nextHit[slot];

        // 이동 선분이 회전된 설치 범위에 처음 닿는 시각(0~1)을 구한다.
        // 공중에서 지나친 바닥은 발동하지 않고, 착지한 위치만 검사한다.
        internal float EntryTime(in RunnerPose start, in RunnerPose end)
        {
            bool portal = placement.Kind == DeviceKind.TeleportPortal;
            if (!portal && !end.Grounded) return float.PositiveInfinity;
            var from = start.Position - placement.Position;
            var to = end.Position - placement.Position;
            float top = portal ? 1.5f : FloorTolerance;
            if (!portal && (!start.Grounded || Math.Abs(from.Y) > FloorTolerance))
                return Inside(to) ? 1f : float.PositiveInfinity;
            // 쿨다운 직후 이미 영역을 벗어난 플레이어에게 재발동하지 않는다.
            if (Inside(from, top)) return Inside(to, top) ? 0f : float.PositiveInfinity;

            float entry = 0f, leave = 1f;
            return Clip(from.X, to.X, -halfX, halfX, ref entry, ref leave) &&
                   Clip(from.Z, to.Z, -halfZ, halfZ, ref entry, ref leave) &&
                   Clip(from.Y, to.Y, -FloorTolerance, top, ref entry, ref leave)
                ? entry : float.PositiveInfinity;
        }

        internal static bool Clip(float from, float to, float low, float high, ref float entry, ref float leave)
        {
            if (from == to) return from >= low && from <= high;
            float a = (low - from) / (to - from);
            float b = (high - from) / (to - from);
            entry = Math.Max(entry, Math.Min(a, b));
            leave = Math.Min(leave, Math.Max(a, b));
            return entry <= leave;
        }

        internal static int Ticks(float seconds)
        {
            // Mono가 중간 결과를 double로 보존하면 0.6f × 30은 18보다 조금 크다.
            // 정수 틱의 시각을 설정값과 같은 float로 비교해 실제 초과분만 올림한다.
            int whole = (int)((double)seconds * RoomSession.TickRate);
            float boundary = (float)((double)whole / RoomSession.TickRate);
            return Math.Max(1, seconds > boundary ? whole + 1 : whole);
        }

        internal static Vector3 Forward(int rotation) => (rotation & 3) switch
        {
            0 => Vector3.UnitZ,
            1 => Vector3.UnitX,
            2 => -Vector3.UnitZ,
            _ => -Vector3.UnitX
        };
    }
}
