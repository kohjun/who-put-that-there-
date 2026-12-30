using UnityEngine;
using static UnityEngine.Vector3;
using static WhoPutThatThere.SignalMesh;

namespace WhoPutThatThere
{
    // 리본은 지나온 궤적, 점선과 화살표는 앞으로 지날 곳이다. 한 장치에 최대 32개 면을 쓴다.
    internal sealed partial class DeviceStrokes
    {
        internal const int WarningTicks = RoomSession.TickRate * 3 / 5;
        private const int Lead = RoomSession.TickRate / 3;

        private void Dashes(Vector3 start, Vector3 dir, float length, Color tint)
        {
            for (int i = 0; i < 8; ++i)
                mesh.Stroke(start + dir * (length * i / 8), start + dir * (length * (i + .6f) / 8), .066f, tint);
        }

        private void HammerGuide(Vector3 floor, int turn, in DeviceSpec s, int tick)
        {
            // 속도가 빠르더라도 선이 한 바퀴를 감아 다음 통과 방향을 가리지 않게 한다.
            float initial = turn * 90;
            var ahead = Radial(RotatingHammerLogic.Yaw(initial, s.AngularSpeed, tick));
            float sign = Mathf.Sign(s.AngularSpeed);
            for (int i = 2; i <= Lead && i * Mathf.Abs(s.AngularSpeed) <= 120 * RoomSession.TickRate; i += 2)
            {
                var next = Radial(RotatingHammerLogic.Yaw(initial, s.AngularSpeed, tick + i));
                mesh.Stroke(floor + ahead * s.ArmLength, floor + Lerp(ahead, next, .7f) * s.ArmLength,
                    .105f, Fade(Honey, 1 - .4f * i / Lead));
                ahead = next;
            }
            Arrow(floor + ahead * s.ArmLength, Cross(up, ahead) * sign, .24f, Honey);
            // 머리뿐 아니라 자루도 타격한다. 얇은 점선으로 미래의 자루 위치를 표시한다.
            for (int i = 1; i < 5; ++i)
                mesh.Stroke(floor + ahead * (i * s.ArmLength / 5),
                    floor + ahead * ((i + .55f) * s.ArmLength / 5), .052f, Fade(Honey, .75f));
        }

        private static Vector3 Bob(Vector3 pivot, Vector3 dir, in DeviceSpec s, int tick)
        {
            float angle = PendulumLogic.Swing(s, tick) * Mathf.Deg2Rad;
            return pivot + s.ArmLength * (dir * Mathf.Sin(angle) - up * Mathf.Cos(angle));
        }

        private void SwingGuide(Vector3 pos, Vector3 dir, in DeviceSpec s, int tick)
        {
            var pivot = pos + up * (PendulumLogic.Height + s.ArmLength);
            var current = Bob(pivot, dir, s, tick);
            var previous = current;
            for (int i = 1; i < 8 && i <= tick; ++i)
            {
                var at = Bob(pivot, dir, s, tick - i);
                mesh.Stroke(previous, at, .125f, Fade(Honey, 1f - i / 8f));
                previous = at;
            }
            // 원호의 높이를 유지하고, 진행 방향이 바뀌는 지점에서는 반대편까지 직선으로 잇지 않는다.
            previous = current;
            for (int i = 2; i <= Lead; i += 2)
            {
                var next = Bob(pivot, dir, s, tick + i);
                var travel = next - previous;
                mesh.Stroke(previous, Lerp(previous, next, .65f), .066f, Fade(Cream, .85f));
                if (travel.sqrMagnitude > .00001f && (i == 4 || i == Lead))
                    Arrow(new Vector3(next.x, pos.y + .14f, next.z), dir * Mathf.Sign(Dot(travel, dir)), .21f, Honey);
                previous = next;
            }
            mesh.Arc(new Vector3(current.x, pos.y + .14f, current.z), PendulumLogic.Radius,
                0, 360, .047f, Fade(Red, .75f), 12);
        }

        // 공통 판정의 직전·현재 위치에서 상판 방향과 예고선을 함께 결정한다.
        internal static bool Returning(in DeviceSpec s, int tick, out float offset)
        {
            offset = MovingPlatformLogic.Offset(s, tick);
            return offset < MovingPlatformLogic.Offset(s, Mathf.Max(0, tick - 1));
        }

        internal static bool PrimingPunch(in DeviceSpec s, float distance) =>
            distance <= s.Speed * Lead / RoomSession.TickRate;

        internal static bool Charging(in DeviceSpec s, int tick, out float progress)
        {
            int pause = DeviceEffects.Ticks(s.Restore);
            int period = DeviceEffects.Ticks(s.Delay) + pause;
            return Charging(period - tick % period, pause, out progress);
        }

        private static bool Charging(int left, int pause, out float progress)
        {
            int lead = Mathf.Min(WarningTicks, pause);
            progress = Mathf.Clamp01(1f - left / (float)lead);
            return left <= lead;
        }

        private void Slide(DeviceKind kind, in DeviceSpec s, int tick, Vector3 floor, Vector3 dir, Vector3 side)
        {
            bool returning = Returning(s, tick, out float offset);
            var push = returning ? -dir : dir;
            bool punch = kind == DeviceKind.Punch;
            bool safe = kind == DeviceKind.MovingPlatform || (punch && returning);
            float radius = kind == DeviceKind.MovingPlatform ? 0f : FactoryHazards.EdgeRadius;
            float half = punch ? FactoryHazards.PunchRadius : s.Depth * .5f + radius;
            var front = floor + dir * offset + push * half;
            float remaining = returning ? offset : s.Travel - offset;
            for (int i = -1; i <= 1; i += 2)
            {
                var root = front + side * (i * s.Width * .5f) - push * radius;
                var tip = root + side * (i * radius);
                if (!safe)
                {
                    // 모서리는 실제 충돌 경계처럼 1/4원으로 잇는다.
                    var start = root + push * radius;
                    for (int j = 1; j <= 4; j++)
                    {
                        float angle = j * (Mathf.PI / 8);
                        var end = root + radius * (push * Mathf.Cos(angle) + side * (i * Mathf.Sin(angle)));
                        mesh.Stroke(start, end, .085f, Red);
                        start = end;
                    }
                }
                mesh.Stroke(tip, tip - push * .96f, .06f, Fade(safe ? Mint : Honey, .75f), .02f);
                if (kind == DeviceKind.MovingPlatform) continue;
                if (remaining > .01f)
                {
                    float ahead = Mathf.Min(remaining, s.Speed * Lead / RoomSession.TickRate);
                    Arrow(tip + push * ahead, push, .22f, safe ? Mint : Red);
                }
                if (!safe)
                    mesh.Stroke(tip, tip + up * (punch ? 1.25f : 1.4f), .069f, Fade(Red, .8f), .3f);
            }
            if (!safe) mesh.Stroke(front - side * (s.Width * .5f), front + side * (s.Width * .5f), .085f, Red);
            // 되감기는 주먹은 안전하다. 후퇴가 끝나기 직전부터 다음 타격선을 바닥에만 예고한다.
            if (punch && returning && PrimingPunch(s, remaining))
            {
                Dashes(floor, dir, s.Travel + half, Honey);
                Arrow(floor + dir * (s.Travel + half), dir, .24f, Honey);
            }
        }

        private void Timed(DeviceKind kind, in DeviceSpec s, int tick, Vector3 floor, Vector3 dir, Vector3 side)
        {
            bool active = FactoryHazards.Active(s, tick, out bool warning);
            int duration = DeviceEffects.Ticks(s.Delay);
            int pause = DeviceEffects.Ticks(s.Restore);
            int phase = tick % (duration + pause);
            int remaining = duration + pause - phase;
            if (kind == DeviceKind.BlinkPlatform)
            {
                if (warning || (!active && remaining <= 9))
                    for (int i = 0; i < 4; i++)
                        mesh.Arc(floor, s.Width * .44f, i * 90f + 14, 62f, .052f, active ? Red : Mint, 4);
                return;
            }
            float charge = 1;
            if (!active && !Charging(remaining, pause, out charge)) return;
            if (kind == DeviceKind.Laser)
            {
                // 대기 중에는 바닥의 두 점선을 유지하고 광선이 실제로 켜진 틱부터 실선으로 바꾼다.
                for (int i = -1; i <= 1; i += 2)
                {
                    var edge = floor + side * (i * FactoryHazards.LaserHalfWidth);
                    if (active) mesh.Stroke(edge, edge + dir * s.Travel, .047f, Fade(Red, .7f));
                    else Dashes(edge, dir, s.Travel, Fade(Honey, .55f + charge * .45f));
                }
                if (active)
                {
                    var beam = floor + up * .41f;
                    mesh.Spark(beam + dir * s.Travel, .17f, Honey);
                    mesh.Spark(beam + dir * s.Travel * (phase / (float)duration), .11f, Cream);
                }
                else Arrow(floor + dir * s.Travel * charge, dir, .23f, Honey);
                return;
            }

            var tint = active ? Red : Honey;
            // 90도 회전과 직사각형 옵션도 반영한다. 모서리의 ㄱ 표시는 실제 판정 경계에 고정한다.
            for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
            {
                var corner = floor + side * (x * s.Width * .5f) + dir * (z * s.Depth * .5f);
                mesh.Stroke(corner, corner - side * (x * s.Width * .24f), .094f, tint);
                mesh.Stroke(corner, corner - dir * (z * s.Depth * .24f), .094f, tint);
                if (!active)
                {
                    if (kind == DeviceKind.Crusher)
                    {
                        var tip = corner + up * (1.84f - charge * 1.64f);
                        mesh.Stroke(tip, tip + up * .23f + side * .16f, .08f, Honey);
                        mesh.Stroke(tip, tip + up * .23f - side * .16f, .08f, Honey);
                    }
                    else
                    {
                        var point = Lerp(corner, floor, .14f + .54f * charge);
                        Arrow(point, (floor - point).normalized, .19f, Honey);
                    }
                }
            }
            if (!active) return;
            if (kind == DeviceKind.Crusher)
            {
                if (phase < 9) Spray(floor, phase / 9f, 1.2f, 10, Honey);
            }
            else
            {
                var center = floor + up * .18f;
                var kink = dir * (.32f * Mathf.Sin(tick * .81f)) + up * .19f;
                Bolt(center - side * s.Width * .41f, center + side * s.Width * .41f, kink, Cream);
            }
        }
    }
}
