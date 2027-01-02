using UnityEngine;

namespace WhoPutThatThere
{
    // 단발 충돌의 시작점은 방장이 확정한 틱에 남기고 꼬리만 보간된 주자를 따른다.
    // 시뮬레이션 재실행, 중복 수신, 관전 전환이 두 번째 폭발을 만들지 않는다.
    internal struct ImpactWake
    {
        private int sampled, respawns, warps;
        private bool ready;
        private float stun, age, magnitude;
        private System.Numerics.Vector3 velocity;
        private Vector3 direction, center;
        internal const float Duration = .34f;
        internal bool Active => magnitude > 0 && age < Duration;
        internal Vector3 Direction => direction;

        internal void Observe(RoomPlayer player, int tick, float dt)
        {
            if (player == null || player.Done)
            {
                this = default;
                return;
            }
            age = Mathf.Min(Duration, age + Mathf.Max(0, dt));
            if (ready && tick < sampled) return;
            bool reset = !ready || player.Respawns != respawns || player.Warps != warps;
            if (reset) magnitude = 0;
            else if (tick == sampled) return;
            var pose = player.Pose;
            if (!reset && tick - sampled <= RoomSession.TickRate / 5 && RunnerMotion.Strike(pose, stun, velocity))
            {
                var impulse = PlayerMotor.ToUnity(pose.Velocity - velocity);
                if (impulse.sqrMagnitude > 16)
                {
                    int stamp = player.LastDeviceTick;
                    age = stamp > sampled && stamp <= tick ? (tick - stamp) / (float)RoomSession.TickRate : 0;
                    magnitude = Mathf.Clamp01(impulse.magnitude / 15);
                    direction = impulse.normalized;
                    center = PlayerMotor.ToUnity(pose.Position) + Vector3.up * .89f;
                }
            }
            velocity = pose.Velocity;
            stun = pose.Stun;
            sampled = tick;
            warps = player.Warps;
            respawns = player.Respawns;
            ready = true;
        }

        internal void Draw(SignalMesh mesh, Transform camera, Vector3 feet, bool economy)
        {
            var delta = center - camera.position;
            if (!Active || delta.sqrMagnitude > 22 * 22 || Vector3.Dot(delta, camera.forward) < .5f) return;
            float t = age / Duration, fade = 1 - t;
            float force = (.48f + .52f * magnitude) * fade;
            Vector3 side = Vector3.Cross(camera.forward, direction);
            side = side.sqrMagnitude < .025f ? camera.right : side.normalized;
            var cream = new Color32(255, 252, 217, (byte)(235 * force));
            var gold = new Color32(255, 171, 35, (byte)(250 * force));
            // 충격 방향에 수직인 두 반원을 그린다. 가운데는 비워 얼굴과 다음 발판이 보이게 한다.
            var across = Vector3.Cross(direction, side);
            float radius = .39f + .71f * magnitude * t * (2 - t);
            var at = center + direction * (.46f * t);
            int count = economy ? 4 : 8;
            for (int sign = -1; sign <= 1; sign += 2)
            {
                Vector3 previous = default;
                for (int i = 0; i <= count; i++)
                {
                    float a = (i / (float)count - .5f) * 2.25f;
                    var p = at + (side * Mathf.Cos(a) + across * Mathf.Sin(a)) * (sign * radius);
                    if (i != 0)
                        mesh.Stroke(previous, p, (.053f + .07f * Mathf.Cos(a)) * force, i <= count / 2 ? cream : gold);
                    previous = p;
                }
                // 멀리 날아간 주자나 포털 너머까지 리본을 끌지 않는다.
                Vector3 end = feet + Vector3.up * .75f;
                if (economy || (end - center).sqrMagnitude > 36) continue;
                var wing = side * (.43f * sign);
                mesh.Stroke(end + wing, end + wing * 1.6f - direction * (force * 1.46f), .077f * force, cream, .05f);
                mesh.Stroke(end + wing * 1.3f, end + wing * 2.1f - direction * (.88f * force), .102f * force, gold, .06f);
            }
        }
    }
}
