using UnityEngine;

namespace WhoPutThatThere
{
    // 한 주자에게 연속 작용한 서로 다른 장치를 표시한다. 소유자별 보너스 점수와는 별도다.
    internal struct ImpactCascade
    {
        private const int Window = RoomSession.TickRate * 3 / 2;
        private const float Duration = .41f;
        private int relocations, seenTick, source, trap, lastTick;
        private float remaining;
        private bool pushed;
        private Vector3 origin;
        internal int Depth { get; private set; }
        internal bool Active => remaining > 0;

        internal void Observe(RoomPlayer runner, int tick, DeviceKind? kind, float delta)
        {
            if (runner == null || runner.Done)
            {
                this = default;
                return;
            }
            int moved = runner.Respawns + runner.Warps;
            if (moved != relocations)
            {
                this = default;
                relocations = moved;
                seenTick = runner.LastDeviceTick;
            }
            remaining = Mathf.Max(0, remaining - delta);
            if (tick - lastTick > Window) Depth = 0;
            int stamp = runner.LastDeviceTick;
            if (kind.HasValue && stamp > seenTick && stamp <= tick)
            {
                seenTick = stamp;
                // 멈춘 클라이언트가 뒤늦게 수신한 이전 접촉과 단순 탑승은 제외한다.
                if (tick - stamp <= RoomSession.TickRate / 5 &&
                    kind is not (DeviceKind.MovingPlatform or DeviceKind.BlinkPlatform or DeviceKind.TeleportPortal))
                {
                    bool launch = kind is DeviceKind.SpeedPad or DeviceKind.JumpPad;
                    Link(1 + runner.LastDevice, stamp, !launch, runner.Pose);
                }
            }
            // 맵 함정은 슬롯 번호가 아닌 맵 조각 번호를 음수로 구별한다.
            var pose = runner.Pose;
            int next = pose.TrapTicks > 0 ? -1 - pose.TrapIndex : 0;
            if (next != 0 && next != trap) Link(next, tick, true, pose);
            if (next != 0 && pose.TrapPushed && !pushed)
                Link(int.MinValue, tick, true, pose);
            trap = next;
            pushed = next != 0 && pose.TrapPushed;
        }

        private void Link(int id, int at, bool impact, in RunnerPose pose)
        {
            if (at < lastTick) return;
            if (Depth == 0 || at - lastTick > Window) Depth = 1;
            else if (id != source)
            {
                Depth = Mathf.Min(3, Depth + 1);
                if (impact)
                {
                    origin = PlayerMotor.ToUnity(pose.Position) + Vector3.up * 1.03f;
                    remaining = Duration;
                }
            }
            source = id;
            lastTick = at;
        }

        internal void Draw(SignalMesh target, Transform camera, bool economy)
        {
            if (!Active || (origin - camera.position).sqrMagnitude > 22 * 22 ||
                Vector3.Dot(camera.forward, origin - camera.position) < .4f) return;
            // 충격 위치를 고정하고 파편만 바깥으로 뻗어 나간다. 얼굴과 발판의 경고선을 비워 둔다.
            float t = 1 - remaining / Duration;
            byte alpha = (byte)(245 * Mathf.Clamp01((1 - t) * 2.25f));
            Color32 dark = new(24, 42, 75, alpha);
            Color32 light = new(255, 249, 214, alpha);
            Color32 accent = Depth >= 3 ? new Color32(255, 96, 61, alpha) : new Color32(255, 191, 29, alpha);
            float wave = t * (2 - t);
            float radius = .59f + .62f * wave;
            int count = economy ? 6 : Depth >= 3 ? 12 : 9;
            var right = camera.right;
            var up = camera.up;
            for (int i = 0; i < count; ++i)
            {
                var radial = SignalMesh.Radial(i * (360f / count) + 19);
                var dir = right * radial.x + up * (radial.z * .86f);
                float span = (.28f + .09f * (i % 3)) * (1 - t);
                Vector3 from = origin + dir * radius;
                Vector3 to = from + dir * span;
                if (!economy) target.Stroke(from - .028f * dir, to + .072f * dir, .19f * (1 - t), dark, .05f);
                target.Stroke(from, to, .133f * (1 - t), i % 3 == 0 ? light : accent, .03f);
            }
            if (economy) return;
            for (int i = 0; i < 2; ++i)
                target.Arc(origin, radius * .86f, i * 180 + wave * 90, 91 * (1 - t), .061f, light, 6, true);
        }
    }
}
