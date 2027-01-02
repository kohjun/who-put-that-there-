using UnityEngine;

namespace WhoPutThatThere
{
    // 플레이어별 최근 두 접촉을 보관한다. 예측 모터나 카메라 대상 변경은 발동 근거로 사용하지 않는다.
    internal sealed class DeviceSignals : System.IDisposable
    {
        private struct Contact
        {
            public DeviceKind Kind;
            public int Tick, Device;
            public Vector3 Feet, Direction, Entrance;
            public float Remaining;
        }

        private const int VisibleLimit = 48;
        private const float Radius = 28f;
        private const float Duration = .38f;
        private readonly ImpactWake[] wakes = new ImpactWake[RoomSession.Capacity];
        private readonly ImpactCascade[] bursts = new ImpactCascade[RoomSession.Capacity];
        private readonly Contact[] contacts = new Contact[RoomSession.Capacity * 2];
        // 경기 중 설치 좌표는 고정된다. 시점이 4m 이동하기 전에는 후보를 재사용하고
        // 실제 거리·시야·활성 여부는 매번 다시 검사한다. 포털 양쪽과 최대 이동 폭도 포함한다.
        private const float Margin = 4;
        private readonly int[] candidates = new int[RoomSession.MaxDevices];
        private Vector3 origin;
        private int sampled = -1;
        internal int Candidates { get; private set; }
        internal int Scans { get; private set; }
        private readonly int[] nearby = new int[VisibleLimit];
        private readonly float[] distances = new float[VisibleLimit];
        private readonly SignalMesh mesh;
        private readonly MapTrapSignals traps;
        private readonly DeviceStrokes strokes;
        private readonly DeviceFragments fragments = new DeviceFragments();
        private readonly RunnerVisual[] arms = new RunnerVisual[RoomSession.Capacity];
        private int race = -1;
        private RoomSession current;
        internal int ContactCount { get; private set; }

        public DeviceSignals(Transform parent)
        {
            mesh = new SignalMesh(parent);
            strokes = new DeviceStrokes(mesh);
            traps = new MapTrapSignals(parent, mesh);
        }

        public void Clear()
        {
            if (current == null) return;
            current = null;
            sampled = -1;
            Scans = Candidates = 0;
            ContactCount = 0;
            System.Array.Clear(wakes, 0, wakes.Length);
            System.Array.Clear(bursts, 0, bursts.Length);
            System.Array.Clear(contacts, 0, contacts.Length);
            System.Array.Clear(arms, 0, arms.Length);
            traps.Clear();
            mesh.Hide();
        }

        public void Dispose()
        {
            traps.Dispose();
            mesh.Dispose();
        }

        private void Observe(RoomSession room, int slot)
        {
            var runner = room.Players[slot];
            if (runner == null || (uint)runner.LastDevice >= room.Devices.Count) return;
            int tick = runner.LastDeviceTick;
            ref var last = ref contacts[slot * 2];
            if (tick <= last.Tick || room.SnapshotTick - tick > RoomSession.TickRate / 5) return;
            var d = room.Devices[runner.LastDevice];
            // 낙하·폭발·분출은 여러 주자가 함께 밟아도 장치별로 한 번만 표시한다.
            if (d.Kind == DeviceKind.FakeFloor || d.Kind == DeviceKind.Mine || d.Kind == DeviceKind.Lava) return;
            bool continuous = d.Kind is DeviceKind.MovingPlatform or DeviceKind.IceFloor or DeviceKind.Fan or
                DeviceKind.Conveyor or DeviceKind.Turntable or DeviceKind.BlackHole or DeviceKind.BlinkPlatform or
                DeviceKind.StickyFloor;
            if (continuous && runner.LastDevice == last.Device && last.Tick > 0 && tick - last.Tick < 7) return;
            var force = PlayerMotor.ToUnity(runner.Pose.Planar);
            var forward = PlayerMotor.ToUnity(DeviceEffects.Forward(d.Rotation));
            contacts[slot * 2 + 1] = last;
            last = new Contact
            {
                Kind = d.Kind,
                Tick = tick,
                Device = runner.LastDevice,
                Feet = PlayerMotor.ToUnity(runner.Pose.Position),
                Direction = force.sqrMagnitude > .02f ? force.normalized : forward,
                Entrance = PlayerMotor.ToUnity(d.Position),
                Remaining = Duration
            };
            ContactCount++;
        }

        internal static bool CouldReach(Vector3 eye, in PlacedDevice device, in DeviceSpec spec)
        {
            float limit = Radius + Margin;
            if (device.Kind == DeviceKind.TeleportPortal &&
                (PlayerMotor.ToUnity(device.Exit) - eye).sqrMagnitude <= limit * limit) return true;
            // 흔들리는 추는 발사 원점에서 아래로 매달렸다가 위로 회전한다.
            if (device.Kind == DeviceKind.Pendulum) limit += Mathf.Abs(PendulumLogic.Height) + 2 * spec.ArmLength;
            else if (device.Kind == DeviceKind.RotatingHammer) limit += 1 + spec.ArmLength;
            else if (device.Kind == DeviceKind.Cannon) limit += spec.Travel + spec.Depth + Mathf.Abs(CannonLogic.Height);
            else limit += spec.Travel;
            return (PlayerMotor.ToUnity(device.Position) - eye).sqrMagnitude <= limit * limit;
        }

        private void Scan(RoomSession room, Vector3 eye)
        {
            if (sampled == room.Devices.Count && (eye - origin).sqrMagnitude <= Margin * Margin) return;
            origin = eye;
            sampled = room.Devices.Count;
            Scans++;
            Candidates = 0;
            for (int i = 0; i < sampled; ++i)
            {
                var d = room.Devices[i];
                if (sampled <= VisibleLimit || CouldReach(eye, d, room.Spec(d.Kind))) candidates[Candidates++] = i;
            }
        }

        // 출구 쪽 관전자도 포함한다. 맵 전체 크기와 무관하게 카메라 주변 48개만 그린다.
        private int Nearest(RoomSession room, Vector3 eye, Vector3 look, int tick, float fraction)
        {
            Scan(room, eye);
            int count = 0;
            for (int candidate = 0; candidate < Candidates; ++candidate)
            {
                int i = candidates[candidate];
                var d = room.Devices[i];
                int activated = room.TriggerTicks[i];
                if (activated >= 0 || d.Kind == DeviceKind.Cannon)
                    fragments.Collect(i, d, room.Spec(d.Kind), tick, fraction, activated);
                // 접촉 때만 표시하는 장치는 주변 경고 수를 깎지 않는다.
                if (d.Kind is DeviceKind.JumpPad or DeviceKind.IceFloor or DeviceKind.SpeedPad or
                    DeviceKind.Banana or DeviceKind.StickyFloor or DeviceKind.Bumper) continue;
                if (d.Kind is DeviceKind.Mine or DeviceKind.FakeFloor)
                {
                    int trigger = room.TriggerTicks[i];
                    if (trigger < 0 || tick - trigger >= DeviceEffects.Ticks(room.Spec(d.Kind).Delay) + 13)
                        continue;
                }

                var offset = PlayerMotor.ToUnity(d.Position) - eye;
                if (d.Kind == DeviceKind.TeleportPortal)
                {
                    var exit = PlayerMotor.ToUnity(d.Exit) - eye;
                    if (exit.sqrMagnitude < offset.sqrMagnitude || Vector3.Dot(offset, look) < -2f) offset = exit;
                }
                else if (d.Kind is DeviceKind.Cannon or DeviceKind.Laser or DeviceKind.MovingWall or
                    DeviceKind.Fan or DeviceKind.Punch or DeviceKind.MovingPlatform)
                {
                    // 발사점이 카메라 뒤에 있어도 장치 이동 구간까지의 최단 거리로 판별한다.
                    var dir = PlayerMotor.ToUnity(DeviceEffects.Forward(d.Rotation));
                    offset += dir * Mathf.Clamp(-Vector3.Dot(offset, dir), 0f, room.Spec(d.Kind).Travel);
                }
                float range = offset.sqrMagnitude;
                if (range > Radius * Radius || Vector3.Dot(offset, look) < -8f) continue;
                int index = count;
                while (index > 0 && distances[index - 1] > range)
                {
                    if (index < VisibleLimit)
                    {
                        distances[index] = distances[index - 1];
                        nearby[index] = nearby[index - 1];
                    }
                    index--;
                }
                if (index == VisibleLimit) continue;
                nearby[index] = i;
                distances[index] = range;
                if (count < VisibleLimit) count++;
            }
            return count;
        }

        // 공중에서 바로 아래 지면만 가리킨다. 아직 도착하지 않은 기차나 사라진 지붕에는 그리지 않는다.
        internal static bool Landing(SignalMesh target, PlayerMotor motor)
        {
            if (!motor || motor.IsGrounded || motor.IsHanging) return false;
            Vector3 feet = motor.transform.position;
            if (!Physics.Raycast(feet + Vector3.up * .04f, Vector3.down, out var hit, 16f,
                    motor.GroundMask, QueryTriggerInteraction.Ignore) || hit.distance < .65f || hit.normal.y < .95f)
                return false;
            Vector3 at = hit.point + Vector3.up * .09f;
            Color mint = new Color32(65, 255, 207, 245);
            target.Arc(at, .44f, 0, 360, .14f, new Color32(12, 31, 62, 230), 16);
            target.Arc(at + Vector3.up * .02f, .44f, 0, 360, .069f, mint, 16);
            for (int i = 1; i < 5; i++)
                target.Spark(Vector3.Lerp(at, feet, i * .2f), .055f, mint);
            return true;
        }

        // 보간된 두 캐릭터의 위치를 잇되 신호의 종류와 남은 시간은 호스트가 확정한다.
        private void Interaction(RoomSession room, RoomPlayer receiver, Transform model, Transform camera,
            LocalMultiplayer game, NetworkRace preview)
        {
            var action = receiver.Contact;
            if (action.Ticks <= 0 || (uint)action.Actor >= room.Players.Length) return;
            var actor = room.Players[action.Actor];
            if (actor == null || actor.Done) return;
            var source = game ? game.Runner(action.Actor) : preview?.DisplayRoot(action.Actor);
            var from = source ? source.position : PlayerMotor.ToUnity(actor.Pose.Position);
            var to = model ? model.position : PlayerMotor.ToUnity(receiver.Pose.Position);
            if ((to - camera.position).sqrMagnitude > Radius * Radius || (to - from).sqrMagnitude > 14 * 14) return;
            if (source)
            {
                ref var visual = ref arms[action.Actor];
                if (!visual) visual = source.GetComponentInChildren<RunnerVisual>();
                if (visual) visual.ReachForTrap(action.Shove, action.Ticks, to - from);
            }
            traps.Link(camera, from, to, action.Shove, action.Ticks);
        }

        public void Tick(RoomSession room, Transform camera, float delta, LocalMultiplayer game = null,
            NetworkRace preview = null)
        {
            if (room != current || room.RaceId != race)
            {
                Clear();
                current = room;
                race = room.RaceId;
            }
            mesh.Begin(camera);
            Vector3 eye = camera.position;
            // 움직이는 모델의 궤적만 표시 틱을 따른다. 접촉과 보호는 호스트 기록에서 읽는다.
            int tick = game ? game.DeviceTick : room.SnapshotTick;
            for (int slot = 0; slot < RoomSession.Capacity; ++slot)
            {
                Observe(room, slot);
                var runner = room.Players[slot];
                DeviceKind? kind = runner != null && (uint)runner.LastDevice < room.Devices.Count
                    ? room.Devices[runner.LastDevice].Kind : null;
                wakes[slot].Observe(runner, room.SnapshotTick, delta);
                bursts[slot].Observe(runner, room.SnapshotTick, kind, delta);
                var visual = runner == null ? null : game ? game.Runner(slot) : preview?.DisplayRoot(slot);
                if (runner != null && !runner.Done && runner.Contact.Ticks > 0)
                    Interaction(room, runner, visual, camera, game, preview);
                traps.Draw(slot, runner, visual, eye, delta);
                if (runner == null || runner.Done || runner.ProtectedUntil <= 0 ||
                    room.SnapshotTick > runner.ProtectedUntil) continue;
                Vector3 feet = visual ? visual.position : PlayerMotor.ToUnity(runner.Pose.Position);
                if ((feet - eye).sqrMagnitude <= Radius * Radius) strokes.Protection(feet, room.SnapshotTick);
            }
            for (int i = 0; i < contacts.Length; ++i)
            {
                ref Contact effect = ref contacts[i];
                if (effect.Remaining <= 0) continue;
                if ((eye - effect.Feet).sqrMagnitude <= Radius * Radius ||
                    (eye - effect.Entrance).sqrMagnitude <= Radius * Radius)
                    strokes.Contact(effect.Kind, effect.Feet, effect.Direction, effect.Entrance, 1f - effect.Remaining / Duration);
                effect.Remaining -= delta;
            }

            if (game && game.Spectating < 0 && room.State == RoomState.Racing)
                Landing(mesh, game.Practice ? game.Practice.Runner : null);

            bool economy = VisualBudget.Economy;
            fragments.Begin(eye, camera.forward, economy);
            int count = Nearest(room, eye, camera.forward, tick, game ? game.DeviceFraction : 0);
            for (int n = 0; n < count && mesh.Count < SignalMesh.MaxQuads - 32; ++n)
            {
                int id = nearby[n];
                var d = room.Devices[id];
                // 경고 종료, 지지면 소실과 파편이 같은 표시 틱을 사용한다. 발동 기록은 호스트만 쓴다.
                strokes.Device(d, room.Spec(d.Kind), tick, room.TriggerTicks[id]);
            }
            // 조작에 필요한 선과 함정 예고가 먼저다. 여유가 있는 만큼만 연쇄를 보탠다.
            for (int n = 0; n < bursts.Length && mesh.Count <= SignalMesh.MaxQuads - 36; ++n)
            {
                int slot = (Mathf.Max(0, room.LocalSlot) + n) % bursts.Length;
                if (bursts[slot].Active) bursts[slot].Draw(mesh, camera, economy);
            }
            for (int n = 0; n < wakes.Length && mesh.Count <= SignalMesh.MaxQuads - 20; ++n)
            {
                int slot = (Mathf.Max(0, room.LocalSlot) + n) % wakes.Length;
                if (!wakes[slot].Active || bursts[slot].Active) continue;
                var root = game ? game.Runner(slot) : preview?.DisplayRoot(slot);
                var feet = root ? root.position : PlayerMotor.ToUnity(room.Players[slot].Pose.Position);
                wakes[slot].Draw(mesh, camera, feet, economy);
            }
            // 화면을 채우는 장식 파편은 경고선과 주자별 반응 뒤에 남은 예산만 쓴다.
            fragments.Draw(room, strokes, mesh, economy);
            mesh.Submit();
        }
    }
}
