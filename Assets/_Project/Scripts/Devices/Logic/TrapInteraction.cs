using System;
using System.Numerics;

namespace WhoPutThatThere
{
    // 시각/음향은 상대편의 입력이 아니라 호스트가 승인한 짧은 기록으로 재생한다.
    internal readonly struct TrapContact
    {
        internal readonly int Actor, Ticks;
        internal readonly TileKind Trap;
        internal readonly bool Shove;

        internal TrapContact(int actor, TileKind trap, bool shove, int ticks)
        {
            Actor = actor;
            Trap = trap;
            Shove = shove;
            Ticks = ticks;
        }
    }

    internal sealed class TrapInteraction
    {
        internal const int SignalTicks = 24;
        private const int BufferTicks = 8;
        private const float Reach = 3.6f, MaxHeight = 3.5f;
        private const MoveButtons Actions = MoveButtons.Rescue | MoveButtons.Shove;
        private readonly RoomSession room;
        private readonly Func<int, int, bool> clearPath;

        private struct Intent
        {
            internal int Until;
            internal bool Shove;
        }
        private readonly Intent[] requests = new Intent[RoomSession.Capacity];
        private readonly int[] winner = new int[RoomSession.Capacity];

        internal TrapInteraction(RoomSession room, Func<int, int, bool> clearPath)
        {
            this.room = room;
            this.clearPath = clearPath;
        }

        private static bool Eligible(RoomPlayer p, int tick) =>
            p != null && !p.Done && p.ActionCooldown == 0 && p.ProtectedUntil < tick &&
            p.Pose.TrapTicks == 0 && p.Pose.Stun <= 0 && p.Pose.Ledge <= 0 && p.Pose.Dive <= 0;

        // 거리와 높이를 따로 제한해 머리 위의 방울은 닿고 바로 위층의 주자는 제외한다.
        internal static int FindTarget(RoomSession room, int actor, int tick)
        {
            if (room.State != RoomState.Racing || (uint)actor >= RoomSession.Capacity) return -1;
            var self = room.Players[actor];
            if (!Eligible(self, tick)) return -1;
            int found = -1;
            float best = float.MaxValue;
            for (int i = 0; i < RoomSession.Capacity; i++)
            {
                var p = room.Players[i];
                if (p == null || i == actor || p.Done || p.ProtectedUntil >= tick || p.Pose.TrapTicks <= 0) continue;
                var delta = p.Pose.Position - self.Pose.Position;
                if (Math.Abs(delta.Y) > MaxHeight || delta.X * delta.X + delta.Z * delta.Z > Reach * Reach) continue;
                float d = delta.LengthSquared();
                if (d >= best) continue;
                found = i;
                best = d;
            }
            return found;
        }

        // 전 주자의 물리 처리가 끝난 같은 시점에서만 후보를 비교한다. 순간이동 전 입력은 넘기지 않는다.
        internal void Record(int actor, MoveButtons buttons, int tick, bool relocated)
        {
            var p = room.Players[actor];
            if (p.ActionCooldown > 0) p.ActionCooldown--;
            var c = p.Contact;
            if (c.Ticks > 0)
                p.Contact = relocated || p.Done || c.Ticks == 1 || room.Players[c.Actor] == null
                    ? default : new TrapContact(c.Actor, c.Trap, c.Shove, c.Ticks - 1);
            if (relocated || !Eligible(p, tick) || (buttons & MoveButtons.Reset) != 0)
                requests[actor] = default;
            else if ((buttons & Actions) != 0)
                requests[actor] = new Intent
                {
                    Until = tick + BufferTicks - 1,
                    Shove = (buttons & Actions) == MoveButtons.Shove
                };
        }

        private float Distance(int actor, int target) =>
            Vector3.DistanceSquared(room.Players[actor].Pose.Position, room.Players[target].Pose.Position);

        // 동시에 같은 상대에게 손을 뻗으면 구조, 가까운 주자, 낮은 슬롯 순이다.
        // 한 번 겨냥한 입력은 경쟁에서 져도 다른 사람에게 자동으로 넘어가지 않는다.
        internal int Resolve(int tick)
        {
            if (!room.IsHost || room.State != RoomState.Racing || tick < 1) return 0;
            int mask = 0;
            for (int i = 0; i < requests.Length; ++i)
            {
                if (requests[i].Until < tick) continue;
                int target = FindTarget(room, i, tick);
                if (target < 0) continue;
                requests[i].Until = 0;
                bool shove = requests[i].Shove;
                if ((shove && room.Players[target].Pose.TrapPushed) || !clearPath(i, target)) continue;
                int other = winner[target];
                if ((mask & (1 << target)) != 0 &&
                    (requests[other].Shove != shove ? shove : Distance(other, target) <= Distance(i, target))) continue;
                winner[target] = i;
                mask |= 1 << target;
            }

            for (int target = 0; mask != 0 && target < winner.Length; target++)
            {
                if ((mask & (1 << target)) == 0) continue;
                int actor = winner[target];
                bool shove = requests[actor].Shove;
                var source = room.Players[actor];
                var recipient = room.Players[target];
                var pose = recipient.Pose;
                var away = pose.Position - source.Pose.Position;
                away.Y = 0;
                if (away.LengthSquared() > .0001f) away = Vector3.Normalize(away);
                else
                {
                    float yaw = source.Pose.Yaw * (MathF.PI / 180);
                    away = new Vector3(MathF.Sin(yaw), 0, MathF.Cos(yaw));
                }
                recipient.Contact = new TrapContact(actor, pose.Trap, shove, SignalTicks);
                source.ActionCooldown = SignalTicks;
                MapTrapRules.React(room.Layout, ref pose, away, shove);
                recipient.Pose = pose;
            }
            return mask;
        }
    }
}
