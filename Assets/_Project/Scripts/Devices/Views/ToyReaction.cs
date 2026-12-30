using UnityEngine;

namespace WhoPutThatThere
{
    // 호스트의 접촉 시각을 외장 변형으로 바꾼다. 물리 루트와 충돌체, 타격축은 건드리지 않는다.
    // 축에 붙은 고무는 그 축의 로컬 크기만 바꿔 망치 회전·피스톤 위치와 독립적으로 움직인다.
    internal sealed class ToyReaction
    {
        private readonly DeviceKind kind;
        private readonly DeviceSpec spec;
        private readonly Transform part;
        private readonly Vector3 size, origin;
        private readonly int cycle, wait;
        private readonly bool exit;
        private bool deformed;

        internal ToyReaction(DeviceKind kind, in DeviceSpec spec, Transform mount, Transform body, bool exit)
        {
            this.kind = kind;
            this.spec = spec;
            this.exit = exit;
            part = kind switch
            {
                DeviceKind.SpeedPad => body.Find("Rush"),
                DeviceKind.Conveyor => body.Find("BeltMarks"),
                DeviceKind.Laser => body.Find("Lens"),
                // 압력판 자체의 예고 크기는 MineView가 결정한다.
                DeviceKind.Mine => body,
                _ => mount
            };
            if (!part) part = mount;
            size = part.localScale;
            origin = part.localPosition;
            wait = DeviceEffects.Ticks(spec.Delay);
            cycle = wait + DeviceEffects.Ticks(spec.Restore);
            if (kind == DeviceKind.Cannon)
                CannonLogic.Shot(spec, 0, out _, out cycle);
        }

        // 감쇠 진동의 해를 시각으로 바로 평가한다. 패킷 보정으로 시간을 되감아도 변형이 누적되지 않는다.
        // 초기 압축과 반대 방향 복원 뒤 끝부분의 작은 흔들림만 부드럽게 멈춘다.
        private static float Spring(float ticks)
        {
            if (ticks < 0 || ticks >= RoomSession.ReboundTicks) return 0;
            float t = ticks / RoomSession.TickRate;
            float angle = 28f * t;
            float tail = Mathf.Clamp01((RoomSession.ReboundTicks - ticks) / 4f);
            return Mathf.Exp(-7f * t) * (.65f * Mathf.Cos(angle) + Mathf.Sin(angle)) * tail;
        }

        internal void Sample(int tick, float fraction, int trigger)
        {
            float age = trigger < 0 ? -1 : tick - trigger + fraction;
            float hit = Spring(age);
            float windup = 0;
            switch (kind)
            {
                case DeviceKind.Cannon:
                    // 포탄이 목표에 닿는 순간이 아니라 포구를 떠난 순간에 포신을 뒤로 민다.
                    int shotAge = tick % cycle;
                    hit = Spring(shotAge + fraction);
                    windup = Mathf.SmoothStep(0, 1,
                        1 - (cycle - shotAge - fraction) / Mathf.Min(cycle, DeviceStrokes.WarningTicks));
                    break;
                case DeviceKind.Punch:
                    bool returning = DeviceStrokes.Returning(spec, tick, out float offset);
                    if (returning && DeviceStrokes.PrimingPunch(spec, offset))
                        windup = 1 - Mathf.Clamp01(offset / Mathf.Max(.001f, spec.Speed / 3f));
                    else if (!returning)
                    {
                        // 당긴 장갑을 풀 때 첫 몇 틱만 길이 방향으로 늘어난다.
                        float progress = offset / Mathf.Max(.001f, spec.Speed * .2f);
                        if (progress < 1) windup = -.53f * Mathf.Sin(progress * Mathf.PI);
                    }
                    break;
                case DeviceKind.Crusher:
                case DeviceKind.Laser:
                case DeviceKind.ElectricFloor:
                case DeviceKind.BlinkPlatform:
                    int phase = tick % cycle;
                    float action = Spring(phase + fraction);
                    if (phase < wait)
                        hit = Mathf.Clamp(hit * .62f + action, -.55f, 1f);
                    else
                    {
                        hit = 0;
                        if (DeviceStrokes.Charging(spec, tick, out float charge))
                            windup = Mathf.SmoothStep(0, 1, charge);
                    }
                    break;
                case DeviceKind.Mine:
                    if (age >= 0 && age < wait) windup = age / wait;
                    if (age >= wait) hit = Spring(age - wait);
                    break;
                case DeviceKind.FakeFloor:
                    if (age >= cycle) hit = -Spring(age - cycle);
                    break;
            }

            if (hit == 0 && windup == 0)
            {
                if (deformed)
                {
                    part.localScale = size;
                    if (kind is DeviceKind.SpeedPad or DeviceKind.Cannon) part.localPosition = origin;
                    deformed = false;
                }
                return;
            }
            deformed = true;
            Vector3 scale;
            switch (kind)
            {
                case DeviceKind.Bumper:
                    // 과녁이 납작해졌다가 주자를 튕긴 방향으로 다시 부푼다.
                    scale = new Vector3(1 + .14f * hit, 1 + .23f * hit, 1 - .43f * hit);
                    break;
                case DeviceKind.MovingWall:
                    scale = new Vector3(1 + .04f * hit, 1 + .09f * hit, 1 - .21f * hit);
                    break;
                case DeviceKind.Punch:
                    scale = Depth(.32f * hit + .24f * windup);
                    break;
                case DeviceKind.RotatingHammer:
                    scale = new Vector3(1 - .27f * hit, 1 + .14f * hit, 1 + .13f * hit);
                    break;
                case DeviceKind.Pendulum:
                    scale = Depth(.28f * hit);
                    break;
                case DeviceKind.Cannon:
                    scale = Depth(.2f * hit + .09f * windup);
                    part.localPosition = origin + Vector3.back * (.28f * hit + .08f * windup);
                    break;
                case DeviceKind.Crusher:
                    scale = Height(.26f * hit - .12f * windup);
                    break;
                case DeviceKind.Laser:
                    scale = Vector3.one * (1 + .46f * hit + .38f * windup);
                    break;
                case DeviceKind.SpeedPad:
                    // 압축된 화살표 묶음이 패드 위에서 진행 방향으로 쏠린다.
                    scale = new Vector3(1 + .11f * hit, 1, 1 - .32f * hit);
                    part.localPosition = origin + new Vector3(0, .15f * Mathf.Abs(hit), .29f * hit);
                    break;
                case DeviceKind.JumpPad:
                    scale = Height(.46f * hit);
                    scale.y += Mathf.Max(0, -hit) * 6f;
                    break;
                case DeviceKind.TeleportPortal:
                    scale = Height((exit ? -.21f : .21f) * hit);
                    break;
                case DeviceKind.Banana:
                    scale = Height(.72f * hit);
                    break;
                case DeviceKind.Lava:
                    scale = new Vector3(1, 1 + 2.1f * hit, 1);
                    break;
                case DeviceKind.Mine:
                    scale = new Vector3(1, 1 - .36f * windup + .75f * hit, 1);
                    break;
                case DeviceKind.StickyFloor:
                    scale = Height(.62f * hit);
                    scale.y += Mathf.Max(0, -hit) * 2.2f;
                    break;
                case DeviceKind.BlackHole:
                    scale = new Vector3(1 - .48f * hit, 1, 1 - .48f * hit);
                    break;
                case DeviceKind.Fan:
                    scale = Depth(.19f * hit);
                    break;
                case DeviceKind.Conveyor:
                    scale = new Vector3(1 - .23f * hit, 1, 1);
                    break;
                case DeviceKind.ElectricFloor:
                    scale = new Vector3(1, 1 + .88f * hit, 1);
                    break;
                case DeviceKind.Saw:
                    scale = new Vector3(1, 1 + .21f * hit, 1);
                    break;
                case DeviceKind.IceFloor:
                    scale = new Vector3(1, 1 + .34f * hit, 1);
                    break;
                case DeviceKind.MovingPlatform:
                case DeviceKind.FakeFloor:
                case DeviceKind.BlinkPlatform:
                case DeviceKind.Turntable:
                    // 탑승자의 발밑 기준점과 판의 폭을 고정하고 두께만 바꾼다.
                    scale = new Vector3(1, 1 - .26f * hit - .14f * windup, 1);
                    break;
                default:
                    scale = Vector3.one;
                    break;
            }
            part.localScale = Vector3.Scale(size, scale);
        }

        private static Vector3 Depth(float v) => new Vector3(1 + .47f * v, 1 + .47f * v, 1 - v);
        private static Vector3 Height(float v) => new Vector3(1 + .29f * v, 1 - v, 1 + .29f * v);
    }
}
