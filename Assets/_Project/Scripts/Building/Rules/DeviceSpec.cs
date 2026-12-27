using System;
using System.Numerics;

namespace WhoPutThatThere
{
    public enum DeviceKind : byte
    {
        MovingPlatform, RotatingHammer, TeleportPortal, FakeFloor, JumpPad, IceFloor
    }

    public struct PlacedDevice
    {
        public DeviceKind Kind;
        public int Owner, Round, Rotation;
        public Vector3 Position, Exit;
    }

    // 단위는 미터, 초, 각도다. 실제 대전에서는 방장의 에셋 값을 참가자에게 전달한다.
    [Serializable]
    public struct DeviceSpec
    {
        public const int Count = 6;
        public float Width, Depth, Travel, Speed, ArmLength, AngularSpeed;
        public float Force, Lift, Stun, Cooldown, Delay, Restore, Steering, Braking;

        public static DeviceSpec Default(DeviceKind kind)
        {
            var data = new DeviceSpec { Width = 1.8f, Depth = 1.8f };
            switch (kind)
            {
                case DeviceKind.MovingPlatform:
                    data.Travel = 3f;
                    data.Speed = 2.5f;
                    break;
                case DeviceKind.RotatingHammer:
                    data.Width = data.Depth = 1.6f;
                    data.ArmLength = 2.5f;
                    data.AngularSpeed = 145;
                    data.Force = 11;
                    data.Lift = 5;
                    data.Stun = .32f;
                    data.Cooldown = .8f;
                    break;
                case DeviceKind.TeleportPortal:
                    data.Cooldown = 1;
                    break;
                case DeviceKind.FakeFloor:
                    data.Delay = .6f;
                    data.Restore = 3;
                    break;
                case DeviceKind.JumpPad:
                    data.Force = 7;
                    data.Lift = 14;
                    data.Cooldown = .75f;
                    break;
                case DeviceKind.IceFloor:
                    data.Steering = .15f;
                    data.Braking = .06f;
                    break;
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
            return data;
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        public bool Valid(DeviceKind kind)
        {
            // 카드 패킷은 장치별 미사용 필드까지 보낸다. 수신 쪽이 거절할 값은 방을 열기 전에 알린다.
            if (!Finite(Travel) || !Finite(Speed) || !Finite(ArmLength) || !Finite(AngularSpeed) ||
                !Finite(Force) || !Finite(Lift) || !Finite(Stun) || !Finite(Cooldown) ||
                !Finite(Delay) || !Finite(Restore) || !Finite(Steering) || !Finite(Braking)) return false;
            if (!(Width >= .5f && Width <= 8 && Depth >= .5f && Depth <= 8)) return false;
            switch (kind)
            {
                case DeviceKind.MovingPlatform: return Travel > 0 && Travel <= 12 && Speed > 0 && Speed <= 15;
                case DeviceKind.RotatingHammer:
                    return ArmLength > 0 && ArmLength <= 6 && Math.Abs(AngularSpeed) > 0 &&
                           Math.Abs(AngularSpeed) <= 720 && Stun >= 0 && Stun <= 10 &&
                           Force > 0 && Force <= 60 && Lift >= 0 && Lift <= 40 && Cooldown >= .1f && Cooldown <= 60;
                case DeviceKind.TeleportPortal: return Cooldown >= .1f && Cooldown <= 60;
                case DeviceKind.FakeFloor: return Delay > 0 && Delay <= 30 && Restore > 0 && Restore <= 60;
                case DeviceKind.JumpPad:
                    return Force >= 0 && Force <= 60 && Lift > 0 && Lift <= 40 && Cooldown >= .1f && Cooldown <= 60;
                case DeviceKind.IceFloor: return Steering >= 0 && Steering <= 1 && Braking >= 0 && Braking <= 1;
                default: return false;
            }
        }
    }
}
