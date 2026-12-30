using System;
using System.Numerics;

namespace WhoPutThatThere
{
    // 맵 조각은 설치 코인과 소유자가 없다. 진행·표시·재예측이 공유하는 30Hz 상태만 처리한다.
    internal static class MapTrapRules
    {
        internal const int Count = TileKind.Wreck - TileKind.Taffy + 1;
        internal const int Immunity = 24;
        internal const int BreakFree = 9;

        // 경고, 발동, 휴식, 붙잡힌 뒤 효과가 유지되는 시간은 모두 틱 단위다.
        private readonly struct Pattern
        {
            internal readonly int Alert, End, Period, Duration;
            internal readonly float Radius, Height;

            internal Pattern(int alert, int active, int idle, int duration, float radius, float height)
            {
                Alert = alert;
                End = alert + active;
                Period = End + idle;
                Duration = duration;
                Radius = radius;
                Height = height;
            }
        }

        private static readonly Pattern[] Data =
        {
            new Pattern(21, 53, 35, 20, 1.16f, .42f), // 엿가락
            new Pattern(24, 33, 39, 24, 1.32f, .68f), // 시계 감옥
            new Pattern(21, 62, 35, 45, 1.32f, 1.15f), // 방울 감옥
            new Pattern(17, 24, 29, 21, 1.24f, .56f), // 네온 전격
            new Pattern(24, 46, 39, 19, 1.38f, 1.05f), // 역풍 엔진
            new Pattern(22, 42, 40, 24, 1.60f, 1.00f), // 자석 코일
            new Pattern(20, 54, 32, 12, 1.50f, 3.00f), // 하강 기류
            new Pattern(26, 20, 34, 16, 1.18f, .62f), // 용암 간헐천
            new Pattern(18, 44, 32, 32, 1.12f, .58f), // 팝콘 폭죽
            new Pattern(23, 49, 35, 27, 1.54f, 1.00f), // 소용돌이
            new Pattern(20, 32, 36, 12, 1.22f, .55f), // 선로 전환기
            new Pattern(27, 22, 39, 17, 1.35f, .85f) // 철거 추
        };

        private static ref readonly Pattern Get(TileKind kind) => ref Data[kind - TileKind.Taffy];
        internal static float Radius(TileKind kind) => Get(kind).Radius;
        internal static int Duration(TileKind kind) => Get(kind).Duration;
        internal static float Phase(TileKind kind, int tick)
        {
            int period = Get(kind).Period;
            return Math.Max(0, tick) % period / (float)period;
        }

        internal static bool Warning(TileKind kind, int tick) =>
            tick >= 0 && tick % Get(kind).Period < Get(kind).Alert;

        internal static bool Active(TileKind kind, int tick)
        {
            ref readonly var rule = ref Get(kind);
            int at = tick % rule.Period;
            return at >= rule.Alert && at < rule.End;
        }

        // 캡슐의 발이 원기둥을 통과하는 순간을 찾는다. 상하층, 가장자리의 빗맞음과 고속 통과를 구분한다.
        private static float Entry(in CourseTile tile, Vector3 from, Vector3 delta)
        {
            ref readonly var rule = ref Get(tile.Kind);
            float bottom = tile.Kind == TileKind.Downdraft ? .20f : -.20f;
            float y = from.Y - tile.Height;
            float low = 0, high = 1;
            if (Math.Abs(delta.Y) < 1e-6f)
            {
                if (y < bottom || y > rule.Height) return float.PositiveInfinity;
            }
            else
            {
                float a = (bottom - y) / delta.Y, b = (rule.Height - y) / delta.Y;
                low = Math.Max(0, Math.Min(a, b));
                high = Math.Min(1, Math.Max(a, b));
                if (low > high) return float.PositiveInfinity;
            }

            float x = from.X - tile.X, z = from.Z - tile.Z;
            float d = delta.X * delta.X + delta.Z * delta.Z;
            float dot = x * delta.X + z * delta.Z;
            float c = x * x + z * z - rule.Radius * rule.Radius;
            if (d < 1e-8f) return c <= 0 ? low : float.PositiveInfinity;
            float h = dot * dot - d * c;
            if (h < 0) return float.PositiveInfinity;
            float root = MathF.Sqrt(h);
            float first = Math.Max(low, (-dot - root) / d);
            return first <= Math.Min(high, (-dot + root) / d) ? first : float.PositiveInfinity;
        }

        // 겹치는 테두리는 가장 먼저 들어간 조각을 우선하고 동률은 저장 순서로 결정한다.
        internal static bool Catch(CourseLayout layout, int[] indices, int tick, in RunnerPose start, ref RunnerPose pose)
        {
            if (pose.TrapTicks > 0 || pose.TrapCooldown > 0 || pose.Ledge > 0) return false;
            int best = -1;
            float time = float.PositiveInfinity;
            var delta = pose.Position - start.Position;
            foreach (int index in indices)
            {
                var tile = layout.Tiles[index];
                if (!Active(tile.Kind, tick)) continue;
                float entry = Entry(tile, start.Position, delta);
                if (entry >= time) continue;
                time = entry;
                best = index;
            }
            if (best < 0) return false;
            pose.TrapIndex = best;
            pose.Trap = layout.Tiles[best].Kind;
            pose.TrapTicks = Duration(pose.Trap);
            pose.Coyote = pose.Buffer = pose.Dive = pose.Recovery = 0;
            return true;
        }

        internal static void Release(ref RunnerPose pose)
        {
            pose.Trap = default;
            pose.TrapIndex = pose.TrapTicks = 0;
            pose.TrapCooldown = Immunity;
        }

        private static Vector3 Heading(int rotation) => rotation switch
        {
            0 => Vector3.UnitZ,
            1 => Vector3.UnitX,
            2 => -Vector3.UnitZ,
            _ => -Vector3.UnitX
        };

        // 위치를 직접 바꾸지 않는다. 아래 속도는 모터가 지붕·벽·천장에 대해 충돌 검사한다.
        internal static Vector3 Advance(CourseLayout layout, ref RunnerPose pose, bool jump, out bool locked)
        {
            locked = false;
            if (pose.TrapTicks <= 0)
            {
                if (pose.TrapCooldown > 0) pose.TrapCooldown--;
                return Vector3.Zero;
            }
            var tile = layout.Tiles[pose.TrapIndex];
            var direction = Heading(tile.Rotation);
            var right = new Vector3(direction.Z, 0, -direction.X);
            int age = Duration(tile.Kind) - pose.TrapTicks;
            var toCenter = new Vector3(tile.X - pose.Position.X, 0, tile.Z - pose.Position.Z);
            var wind = Vector3.Zero;
            switch (tile.Kind)
            {
                case TileKind.Taffy:
                    locked = true;
                    pose.Planar = age < 15 ? Vector3.Zero : direction * 10f;
                    if (age == 15) pose.Vertical = 3.6f;
                    break;
                case TileKind.ClockLock:
                    locked = true;
                    pose.Planar = Vector3.Zero;
                    break;
                case TileKind.Bubble:
                    locked = true;
                    pose.Planar = Vector3.Zero;
                    pose.Vertical = 2.35f;
                    if (jump) pose.TrapTicks -= BreakFree;
                    break;
                case TileKind.Neon:
                    wind = right * ((age / 7) % 2 == 0 ? 8f : -8f);
                    break;
                case TileKind.Jet:
                    wind = direction * (11f - age * .21f);
                    break;
                case TileKind.Magnet:
                    float distance = toCenter.Length();
                    if (distance > .001f) wind = toCenter * Math.Min(19f, 11f / distance);
                    break;
                case TileKind.Downdraft:
                    pose.Vertical = Math.Min(-12f, pose.Vertical);
                    pose.Coyote = 0;
                    break;
                case TileKind.Geyser:
                    if (age == 0) { pose.Vertical = 13f; pose.Planar += direction * 4f; }
                    break;
                case TileKind.Popcorn:
                    if (age % 14 == 0)
                    {
                        pose.Vertical = 5.4f;
                        pose.Planar += right * (age == 14 ? -4f : 3f);
                    }
                    break;
                case TileKind.Vortex:
                    // 회전 반경 안쪽으로 당기면서 축의 접선 방향으로 흘려보낸다.
                    var radius = toCenter.Length();
                    var inward = radius < .02f ? direction : toCenter / radius;
                    wind = new Vector3(inward.Z, 0, -inward.X) * 7f + inward * ((radius - .9f) * 5f);
                    break;
                case TileKind.Switch:
                    wind = direction * 10f;
                    break;
                case TileKind.Wreck:
                    if (age == 0)
                    {
                        pose.Planar += direction * 12f;
                        pose.Vertical = 5f;
                        pose.Stun = Math.Max(pose.Stun, .32f);
                    }
                    break;
            }
            if (locked) pose.Buffer = pose.Coyote = 0;
            if (pose.Vertical > 0f) pose.Grounded = false;
            if (--pose.TrapTicks <= 0) Release(ref pose);
            return wind;
        }
    }
}
