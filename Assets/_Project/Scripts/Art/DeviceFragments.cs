using UnityEngine;
using static UnityEngine.Vector3;

namespace WhoPutThatThere
{
    // 접촉 자체와 같은 틱을 사용한다. 주자별 신호와 달리 한 장치에 두 명이 부딪혀도 한 번만 그린다.
    internal sealed class DeviceFragments
    {
        internal const int Cost = 40;
        private const int Limit = 8;
        private struct Sample
        {
            internal int Index;
            internal Vector3 Origin, Impulse;
            internal float Range, Phase;
            internal bool Exit;
        }

        private readonly Sample[] nearest = new Sample[Limit];
        internal int Count { get; private set; }
        private int limit;
        private Vector3 eye, look;

        internal void Begin(Vector3 camera, Vector3 direction, bool economy)
        {
            Count = 0;
            eye = camera;
            look = direction;
            limit = economy ? 3 : Limit;
        }

        private void Offer(int id, Vector3 origin, float phase, bool exit = false, Vector3 impulse = default)
        {
            var offset = origin - eye;
            float range = offset.sqrMagnitude;
            if (range > 12 * 12 || Dot(offset, look) < -.8f) return;
            int index = Count;
            while (index > 0 && nearest[index - 1].Range > range)
            {
                if (index < limit) nearest[index] = nearest[index - 1];
                --index;
            }
            if (index >= limit) return;
            nearest[index] = new Sample
            {
                Index = id, Origin = origin, Range = range, Phase = phase, Exit = exit, Impulse = impulse
            };
            if (Count < limit) ++Count;
        }

        // 점멸이나 주자 표시 시점이 아니라 개별 장치의 호스트 기록으로 충격원을 복원한다.
        internal void Collect(int id, in PlacedDevice device, in DeviceSpec spec, int tick, float fraction, int trigger)
        {
            int age = tick - trigger;
            int lifetime = RoomSession.ReboundTicks;
            if (device.Kind == DeviceKind.Cannon)
            {
                CannonLogic.Shot(spec, 0, out _, out int period);
                age = tick % period;
                lifetime = Mathf.Min(10, period);
            }
            else
            {
                if (trigger < 0) return;
                if (device.Kind == DeviceKind.FakeFloor || device.Kind == DeviceKind.Mine)
                {
                    age -= DeviceEffects.Ticks(spec.Delay);
                    lifetime = Mathf.Min(lifetime, DeviceEffects.Ticks(
                        device.Kind == DeviceKind.Mine ? spec.Cooldown : spec.Restore));
                }
            }
            if (age < 0 || age >= lifetime) return;
            float phase = (age + fraction) / lifetime;
            if (phase >= 1) return;
            var at = PlayerMotor.ToUnity(device.Position);
            var forward = PlayerMotor.ToUnity(DeviceEffects.Forward(device.Rotation));
            Vector3 impulse = forward;
            switch (device.Kind)
            {
                case DeviceKind.MovingPlatform:
                case DeviceKind.Punch:
                case DeviceKind.MovingWall:
                    float offset = MovingPlatformLogic.Offset(spec, trigger);
                    at += forward * offset;
                    if (trigger > 0 && offset < MovingPlatformLogic.Offset(spec, trigger - 1)) impulse = -forward;
                    break;
                case DeviceKind.RotatingHammer:
                    float yaw = RotatingHammerLogic.Yaw(90 * device.Rotation, spec.AngularSpeed, trigger);
                    Vector3 arm = SignalMesh.Radial(yaw);
                    at += up * .85f + arm * spec.ArmLength;
                    impulse = Cross(up, arm) * Mathf.Sign(spec.AngularSpeed);
                    break;
                case DeviceKind.Pendulum:
                    float angle = PendulumLogic.Swing(spec, trigger) * Mathf.Deg2Rad;
                    at += forward * (Mathf.Sin(angle) * spec.ArmLength) +
                        up * (PendulumLogic.Height + spec.ArmLength * (1 - Mathf.Cos(angle)));
                    float previous = PendulumLogic.Swing(spec, Mathf.Max(0, trigger - 1)) * Mathf.Deg2Rad;
                    if (angle < previous || (angle == previous && spec.AngularSpeed < 0)) impulse = -forward;
                    break;
                case DeviceKind.Cannon:
                    at += forward * (.5f * spec.Depth) + up * CannonLogic.Height;
                    break;
                case DeviceKind.TeleportPortal:
                    Offer(id, PlayerMotor.ToUnity(device.Exit), phase, true);
                    break;
            }
            Offer(id, at, phase, impulse: impulse);
        }

        // 같은 시선에 여러 충격이 겹치면 가장 앞의 것만 자세히 그린다.
        // 실제 위험 예고와 주자별 피격 표시는 이 장식 예산에 포함되지 않는다.
        internal bool Simplify(int index)
        {
            ref Sample current = ref nearest[index];
            if (current.Range > 8 * 8) return true;
            var ray = current.Origin - eye;
            for (int i = 0; i < index; ++i)
            {
                ref Sample closer = ref nearest[i];
                float alignment = Dot(ray, closer.Origin - eye);
                if (alignment > 0 && alignment * alignment > .96f * current.Range * closer.Range) return true;
            }
            return false;
        }

        internal void Draw(RoomSession room, DeviceStrokes strokes, SignalMesh mesh, bool economy)
        {
            for (int i = 0; i < Count && mesh.Count <= SignalMesh.MaxQuads - Cost; ++i)
            {
                ref Sample sample = ref nearest[i];
                var device = room.Devices[sample.Index];
                strokes.Breakup(device, room.Spec(device.Kind), sample.Origin, sample.Phase,
                    sample.Exit, economy || Simplify(i), sample.Impulse);
            }
        }
    }
}
