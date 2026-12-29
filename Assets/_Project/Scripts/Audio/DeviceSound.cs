using UnityEngine;

namespace WhoPutThatThere
{
    // 피격은 호스트가 확정한 접촉만, 접근 예고는 기존 공통 시계와 장치 사양만 이용한다.
    internal sealed class DeviceSound
    {
        internal struct Contact
        {
            private int index, last;

            public bool Begin(DeviceKind kind, int id, int tick, int now)
            {
                if (tick <= last || tick > now || kind is DeviceKind.FakeFloor or DeviceKind.Mine or DeviceKind.Lava)
                    return false;
                bool continuous = kind is DeviceKind.MovingPlatform or DeviceKind.IceFloor or DeviceKind.Fan or
                    DeviceKind.Conveyor or DeviceKind.Turntable or DeviceKind.BlackHole or DeviceKind.BlinkPlatform or
                    DeviceKind.StickyFloor;
                bool entry = !continuous || index != id || last == 0 || tick - last >= 7;
                // 계속 밟고 있다면 재생하지 않아도 마지막 틱은 갱신해야 한다.
                last = tick;
                index = id;
                return entry && now - tick <= RoomSession.TickRate / 5;
            }
        }

        private readonly Contact[] contacts = new Contact[RoomSession.Capacity];
        private readonly bool[] warning = new bool[RoomSession.MaxDevices];
        private readonly int[] fired = new int[RoomSession.MaxDevices];
        private int observed = -1;

        public void Clear()
        {
            System.Array.Clear(contacts, 0, contacts.Length);
            System.Array.Clear(warning, 0, warning.Length);
            System.Array.Fill(fired, -1);
            observed = -1;
        }

        public DeviceKind? Hit(RoomSession room, int slot)
        {
            var p = room.Players[slot];
            if ((uint)p.LastDevice >= room.Devices.Count) return null;
            var kind = room.Devices[p.LastDevice].Kind;
            return contacts[slot].Begin(kind, p.LastDevice, p.LastDeviceTick, room.SnapshotTick) ? kind : null;
        }

        // 지뢰, 가짜 바닥, 용암은 밟은 사람의 수가 아니라 장치가 발동한 횟수대로 울린다.
        internal bool Trigger(int index, int trigger, int delay, int tick)
        {
            if (trigger < 0 || trigger <= fired[index] || tick - trigger < delay) return false;
            fired[index] = trigger;
            return tick - trigger - delay <= RoomSession.TickRate / 5;
        }

        internal static bool Approaching(in PlacedDevice d, in DeviceSpec spec, Vector3 offset, int tick)
        {
            switch (d.Kind)
            {
                case DeviceKind.RotatingHammer:
                    if (offset.magnitude > spec.ArmLength + 1.8f || spec.AngularSpeed == 0) return false;
                    float yaw = RotatingHammerLogic.Yaw(d.Rotation * 90, spec.AngularSpeed, tick);
                    float target = Mathf.Atan2(offset.x, offset.z) * Mathf.Rad2Deg;
                    float arc = Mathf.Repeat((target - yaw) * Mathf.Sign(spec.AngularSpeed), 360);
                    return arc <= Mathf.Abs(spec.AngularSpeed) * .19f;
                case DeviceKind.Cannon:
                    return !CannonLogic.Shot(spec, tick, out _, out int next) && next - tick <= 7;
                case DeviceKind.BlinkPlatform:
                    FactoryHazards.Active(spec, tick, out bool soon);
                    return soon;
                case DeviceKind.ElectricFloor:
                case DeviceKind.Laser:
                case DeviceKind.Crusher:
                    int period = DeviceEffects.Ticks(spec.Delay) + DeviceEffects.Ticks(spec.Restore);
                    return !FactoryHazards.Active(spec, tick, out _) && period - tick % period <= 10;
                default:
                    return false;
            }
        }

        public void Nearby(RoomSession room, Vector3 focus, Vector3? beforeFall, SfxBank bank, SfxVoices voices)
        {
            int tick = room.SnapshotTick;
            if (observed == tick) return;
            observed = tick;
            for (int i = 0; i < room.Devices.Count; ++i)
            {
                var d = room.Devices[i];
                Vector3 at = PlayerMotor.ToUnity(d.Position);
                Vector3 offset = focus - at;
                bool close = offset.sqrMagnitude <= 100f;
                bool soon = false;
                if (d.Kind is DeviceKind.Mine or DeviceKind.FakeFloor or DeviceKind.Lava)
                {
                    int start = room.TriggerTicks[i];
                    int delay = d.Kind == DeviceKind.Lava ? 0 : DeviceEffects.Ticks(room.Spec(d.Kind).Delay);
                    bool fellHere = d.Kind == DeviceKind.Lava && beforeFall.HasValue &&
                                    (beforeFall.Value - at).sqrMagnitude < 9f;
                    if (Trigger(i, start, delay, tick) && (close || fellHere))
                        voices.Play(bank.Device(d.Kind), fellHere || offset.sqrMagnitude < 9f ? SoundPriority.Alert :
                            SoundPriority.Nearby, .72f, fellHere ? null : at, .035f);
                    soon = close && start >= 0 && tick - start < delay;
                }
                else if (close) soon = Approaching(d, room.Spec(d.Kind), offset, tick);
                if (soon && !warning[i])
                {
                    var cue = d.Kind == DeviceKind.RotatingHammer ? Accent.Whoosh : Accent.Warning;
                    voices.Play(bank.Cue(cue), SoundPriority.Warning, .33f, at, .04f);
                }
                warning[i] = soon;
            }
        }
    }
}
