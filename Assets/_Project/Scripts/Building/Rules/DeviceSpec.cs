using System;
using System.Numerics;

namespace WhoPutThatThere
{
    public enum DeviceKind : byte
    {
        MovingPlatform, RotatingHammer, TeleportPortal, FakeFloor, JumpPad, IceFloor,
        Fan, Conveyor, Cannon, Mine, Turntable, Pendulum,
        Punch, Crusher, ElectricFloor, SpeedPad, Banana, BlackHole, Lava,
        BlinkPlatform, Laser, Saw, StickyFloor, Bumper, MovingWall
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
        public const int Count = (int)DeviceKind.MovingWall + 1;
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
                case DeviceKind.Fan:
                    data.Width = 2;
                    data.Travel = 5;
                    data.Speed = 7;
                    break;
                case DeviceKind.Conveyor:
                    data.Depth = 3.2f;
                    data.Speed = 5;
                    break;
                case DeviceKind.Cannon:
                    data.Travel = 9;
                    data.Speed = 12;
                    data.Force = 10;
                    data.Lift = 4;
                    data.Stun = .35f;
                    data.Cooldown = 1.2f;
                    break;
                case DeviceKind.Mine:
                    data.Width = data.Depth = 1.2f;
                    data.ArmLength = 2.6f;
                    data.Delay = .2f;
                    data.Cooldown = 4;
                    data.Force = 8;
                    data.Lift = 11;
                    data.Stun = .4f;
                    break;
                case DeviceKind.Turntable:
                    data.Width = data.Depth = 3.6f;
                    data.AngularSpeed = 160;
                    break;
                case DeviceKind.Pendulum:
                    data.ArmLength = 2.8f;
                    data.AngularSpeed = 130;
                    data.Force = 12;
                    data.Lift = 6;
                    data.Stun = .35f;
                    data.Cooldown = .8f;
                    break;
                case DeviceKind.Punch:
                    data.Travel = 3;
                    data.Speed = 6;
                    data.Force = 13;
                    data.Lift = 3;
                    data.Stun = .3f;
                    data.Cooldown = .75f;
                    break;
                case DeviceKind.Crusher:
                    data.Delay = .5f;
                    data.Restore = 1.5f;
                    data.Stun = .65f;
                    data.Cooldown = 1;
                    break;
                case DeviceKind.ElectricFloor:
                    data.Delay = .8f;
                    data.Restore = 1.2f;
                    data.Stun = .55f;
                    data.Cooldown = 1;
                    break;
                case DeviceKind.SpeedPad:
                    data.Force = 18;
                    data.Cooldown = .6f;
                    break;
                case DeviceKind.Banana:
                    data.Width = data.Depth = 1.2f;
                    data.Force = 9;
                    data.Stun = .55f;
                    data.Cooldown = 1;
                    break;
                case DeviceKind.BlackHole:
                    data.ArmLength = 3.8f;
                    data.Speed = 5.5f;
                    break;
                case DeviceKind.Lava:
                    break;
                case DeviceKind.BlinkPlatform:
                    data.Delay = 2.4f;
                    data.Restore = 1;
                    break;
                case DeviceKind.Laser:
                    data.Travel = 6;
                    data.Delay = 1;
                    data.Restore = 1;
                    data.Force = 8;
                    data.Lift = 2;
                    data.Stun = .3f;
                    data.Cooldown = 1;
                    break;
                case DeviceKind.Saw:
                    data.Width = data.Depth = 2;
                    data.AngularSpeed = 290;
                    data.Force = 10;
                    data.Lift = 3;
                    data.Stun = .3f;
                    data.Cooldown = .7f;
                    break;
                case DeviceKind.StickyFloor:
                    data.Steering = .32f;
                    break;
                case DeviceKind.Bumper:
                    data.Depth = .7f;
                    data.Force = 12;
                    data.Lift = 4;
                    data.Stun = .17f;
                    data.Cooldown = .4f;
                    break;
                case DeviceKind.MovingWall:
                    data.Depth = .65f;
                    data.Travel = 4;
                    data.Speed = 3;
                    data.Force = 8;
                    data.Lift = 1;
                    data.Stun = .22f;
                    data.Cooldown = .45f;
                    break;
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
            return data;
        }

        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

        private bool Cycles() => Delay >= .1f && Delay <= 60 && Restore >= .1f && Restore <= 60;
        private bool Spins() => Math.Abs(AngularSpeed) > 0 && Math.Abs(AngularSpeed) <= 720;
        private bool Hits() => Stun >= 0 && Stun <= 10 && Force > 0 && Force <= 60 &&
            Lift >= 0 && Lift <= 40 && Cooldown >= .1f && Cooldown <= 60;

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
                case DeviceKind.Pendulum:
                    return ArmLength > 0 && ArmLength <= 6 && Spins() && Hits();
                case DeviceKind.Fan:
                    return Travel > 0 && Travel <= 12 && Speed > 0 && Speed <= 15;
                case DeviceKind.Conveyor: return Speed > 0 && Speed <= 15;
                case DeviceKind.Cannon:
                    return Travel > Depth * .5f && Travel <= 24 && Speed >= 1 && Speed <= 60 && Hits();
                case DeviceKind.Mine:
                    return ArmLength >= .5f && ArmLength <= 6 && Delay > 0 && Delay <= 10 && Hits();
                case DeviceKind.Turntable: return Width == Depth && Spins();
                case DeviceKind.TeleportPortal: return Cooldown >= .1f && Cooldown <= 60;
                case DeviceKind.FakeFloor: return Delay > 0 && Delay <= 30 && Restore > 0 && Restore <= 60;
                case DeviceKind.JumpPad:
                    return Force >= 0 && Force <= 60 && Lift > 0 && Lift <= 40 && Cooldown >= .1f && Cooldown <= 60;
                case DeviceKind.IceFloor: return Steering >= 0 && Steering <= 1 && Braking >= 0 && Braking <= 1;
                case DeviceKind.Punch:
                case DeviceKind.MovingWall:
                    return Travel > 0 && Travel <= 12 && Speed > 0 && Speed <= 15 && Hits();
                case DeviceKind.Crusher:
                case DeviceKind.ElectricFloor:
                    return Cycles() && Stun > 0 && Stun <= 10 && Cooldown >= .1f && Cooldown <= 60;
                case DeviceKind.SpeedPad:
                    return Force > 0 && Force <= 60 && Cooldown >= .1f && Cooldown <= 60;
                case DeviceKind.Banana:
                case DeviceKind.Bumper: return Hits();
                case DeviceKind.BlackHole:
                    return ArmLength >= .5f && ArmLength <= 6 && Speed > 0 && Speed <= 15;
                case DeviceKind.Lava: return true;
                case DeviceKind.BlinkPlatform: return Cycles();
                case DeviceKind.Laser: return Travel > 0 && Travel <= 24 && Cycles() && Hits();
                case DeviceKind.Saw: return Width == Depth && Spins() && Hits();
                case DeviceKind.StickyFloor: return Steering > 0 && Steering < 1;
                default: return false;
            }
        }
    }
}
