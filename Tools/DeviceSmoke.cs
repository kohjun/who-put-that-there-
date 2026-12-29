using System;
using System.Diagnostics;
using System.Numerics;

namespace WhoPutThatThere.Tools
{
    internal static partial class RoomSmoke
    {
        // 참가자에게는 기본값을 준다. 호스트의 설정을 수신해야만 두 프로세스의 기대값이 맞는다.
        private static void CustomizeDevices(DeviceSpec[] specs)
        {
            specs[(int)DeviceKind.MovingPlatform].Speed = 3;
            specs[(int)DeviceKind.RotatingHammer].AngularSpeed = -150;
            specs[(int)DeviceKind.TeleportPortal].Cooldown = 1.25f;
            specs[(int)DeviceKind.FakeFloor].Delay = .5f;
            specs[(int)DeviceKind.JumpPad].Lift = 17;
            specs[(int)DeviceKind.IceFloor].Steering = .2f;
            specs[(int)DeviceKind.Fan].Speed = 9;
            specs[(int)DeviceKind.Conveyor].Speed = 6;
            specs[(int)DeviceKind.Cannon].Speed = 15;
            specs[(int)DeviceKind.Cannon].Cooldown = .8f;
            specs[(int)DeviceKind.Mine].Delay = .1f;
            specs[(int)DeviceKind.Turntable].AngularSpeed = -120;
            specs[(int)DeviceKind.Pendulum].AngularSpeed = -90;
            specs[(int)DeviceKind.Punch].Force = 14;
            specs[(int)DeviceKind.Crusher].Stun = .75f;
            specs[(int)DeviceKind.ElectricFloor].Stun = .45f;
            specs[(int)DeviceKind.SpeedPad].Force = 20;
            specs[(int)DeviceKind.Banana].Force = 7;
            specs[(int)DeviceKind.BlackHole].Speed = 4;
            specs[(int)DeviceKind.Lava].Width = 1.5f;
            specs[(int)DeviceKind.BlinkPlatform].Delay = 2;
            specs[(int)DeviceKind.Laser].Force = 11;
            specs[(int)DeviceKind.Saw].AngularSpeed = -270;
            specs[(int)DeviceKind.StickyFloor].Steering = .25f;
            specs[(int)DeviceKind.Bumper].Lift = 7;
            specs[(int)DeviceKind.MovingWall].Force = 10;
        }

        // 두 창 모두 실제로 받은 패에서만 고른다. 두 슬롯이 각각 모든 종류을 설치할 때까지 같은 방을 재사용한다.
        private static void DevicePractice(LocalPair pair)
        {
            var seen = new int[2];
            const int all = (1 << DeviceSpec.Count) - 1;
            int session = 0;
            while (seen[0] != all || seen[1] != all)
            {
                Check(++session <= 32, "시드 1265 카드 종류");
                if (session > 1)
                {
                    if (Room.IsHost)
                    {
                        Wait(() => Room.CanStart, "재준비");
                        Room.StartRace();
                    }
                    else Room.ToggleReady();
                }
                Wait(() =>
                {
                    pair.Advance(.001);
                    return Room.State == RoomState.Building && Player(Room.LocalSlot).Cards.Length == 3;
                }, "장치 연습 시작");
                int slot = Room.LocalSlot;
                var hand = Player(slot).Cards;
                Check(!Room.IsMatch && Room.Devices.Count <= 1 && !Player(slot).Built, "연습 초기화");
                Check(hand[0] != hand[1] && hand[1] != hand[2] && hand[0] != hand[2], "서로 다른 세 장");
                if (!Room.IsHost) Check(Player(0).Cards.Length == 0, "패 비공개");
                var pick = hand[0];
                foreach (var kind in hand)
                    if ((seen[slot] & (1 << (int)kind)) == 0) { pick = kind; break; }
                float x = slot == 0 ? -7 : 7;
                int rotation = slot == 0 ? 1 : 3;
                float z = pick == DeviceKind.MovingPlatform || pick == DeviceKind.FakeFloor ||
                          pick == DeviceKind.BlinkPlatform ? 34 : 23;
                Check(Room.CanPlace(pick, x, z, rotation, x, 29, out var preview, out var reason), reason);
                Room.Place(pick, x, z, rotation, x, 29);
                Wait(() => Room.State == RoomState.Racing, "설치 승인 " + pick);
                Check(Room.Devices.Count == 2 && Room.BuiltCount == 2 && !Room.BuildPending, "한 명당 한 장치");
                var sim = new DeviceSimulation(Room);
                for (int owner = 0; owner < 2; owner++)
                {
                    int index = Room.Devices[0].Owner == owner ? 0 : 1;
                    var device = Room.Devices[index];
                    Check(device.Owner == owner && device.Round == 1 && device.Position.Y == .7f, "소유권·높이");
                    if (owner == slot) Check(device.Equals(preview), "미리보기와 승인 결과");
                    // 두 사람 모두 포털을 골랐다면 공용 재사용 대기 시간이 지난 뒤 두 번째에 진입한다.
                    CheckActivation(sim, index, 6 + owner * 42);
                    seen[owner] |= 1 << (int)device.Kind;
                    // 두 번째 스냅샷 또는 대기실 복귀가 첫 번째 판독보다 앞서지 않게 한다.
                    if (Room.IsHost) Wait(() => Player(1).Consume().Sequence == owner + 1, "장치 수신 확인");
                    else Room.Submit(new MoveInput(owner + 1, 0, 0, MoveButtons.None));
                }
                if (Room.IsHost) Room.ReturnToLobby();
                Wait(() => Room.State == RoomState.Lobby, "장치 연습 종료");
                Check(Room.Devices.Count == 0 && Room.BuiltCount == 0, "장치·설치 상태 해제");
            }
            // 마지막 대기실 명단까지 상대가 읽고 준비 신호를 보내야 소켓을 닫는다.
            if (Room.IsHost)
            {
                Wait(() => Room.CanStart, "마지막 복귀 확인");
                Wait(() => Room.Count == 1, "참가자 종료", allowDeparture: true);
            }
            else
            {
                Room.ToggleReady();
                Wait(() => Player(1).Ready, "마지막 준비 확인");
            }
            Console.WriteLine($"PID {Process.GetCurrentProcess().Id}  슬롯 {Room.LocalSlot}  연습 {session}회  " +
                $"양쪽 각 {DeviceSpec.Count}종  본인·상대 판정 {session * 4}건  스냅샷 {session * 2}건  통과");
        }

        // 위치는 시험용이다. 판정, 장치 설정, 소유권, 발동 틱과 최종 자세는 게임과 같은 경로로 전달한다.
        private static void CheckActivation(DeviceSimulation sim, int index, int tick)
        {
            var device = Room.Devices[index];
            var spec = Room.Spec(device.Kind);
            if (tick == 48 && (device.Kind == DeviceKind.Punch || device.Kind == DeviceKind.Laser ||
                device.Kind == DeviceKind.Crusher || device.Kind == DeviceKind.ElectricFloor)) tick = 66;
            var initial = new RunnerPose { Grounded = true, Position = sim.Motion(index, tick).Position };
            int direction = device.Rotation == 1 ? 1 : -1;
            switch (device.Kind)
            {
                case DeviceKind.Punch: initial.Position.X += direction * 1.2f; break;
                case DeviceKind.Laser: initial.Position.X += direction * 3; break;
                case DeviceKind.BlackHole: initial.Position.Z += 1; break;
                case DeviceKind.StickyFloor: initial.Planar = Vector3.UnitZ * 4; break;
                case DeviceKind.Fan: initial.Position.X += direction * 2; break;
                case DeviceKind.Turntable: initial.Position.Z += 1; break;
                case DeviceKind.Cannon:
                    Check(CannonLogic.Shot(spec, tick, out float distance, out _), "포탄 비행");
                    initial.Position.X += direction * distance;
                    break;
                case DeviceKind.Pendulum:
                    double angle = PendulumLogic.Swing(spec, tick) * Math.PI / 180;
                    initial.Position.X += direction * spec.ArmLength * (float)Math.Sin(angle);
                    break;
                case DeviceKind.Mine when Room.IsHost:
                    var trigger = initial;
                    Check(!sim.Resolve(tick - 3, 0, initial, ref trigger, out _), "지뢰 예고");
                    break;
            }
            var velocity = sim.EnvironmentVelocity(initial, out _, out _, out float pace);
            if (Room.IsHost)
            {
                for (int i = 0; i < 2; ++i)
                {
                    var pose = initial;
                    pose.Position += (velocity + initial.Planar * pace) / RoomSession.TickRate;
                    sim.Resolve(tick, i, initial, ref pose, out bool warped);
                    Check(sim.LethalHit(tick, i) == (device.Kind == DeviceKind.Lava), "용암 복귀 판정");
                    Check(warped == (device.Kind == DeviceKind.TeleportPortal), "순간이동 여부");
                    Room.SetResult(i, pose, false, false, false, tick);
                }
                Room.Publish(tick);
            }
            else
            {
                var prediction = initial;
                Check(!sim.Resolve(tick, 1, ref prediction, out _) && prediction.Equals(initial), "참가자 판정 금지");
                Wait(() => Room.SnapshotTick == tick, "장치 스냅샷");
            }

            for (int i = 0; i < 2; i++)
            {
                var player = Player(i);
                var pose = player.Pose;
                Check(player.LastDevice == index && player.LastDeviceTick == tick, "최근 접촉 장치와 시점");
                var motion = sim.Motion(index, tick);
                switch (device.Kind)
                {
                    case DeviceKind.Punch:
                        Check(pose.Planar.X == direction * 14 && pose.Stun > 0, "펀치 발사");
                        break;
                    case DeviceKind.Crusher:
                        Check(pose.Vertical == -12 && pose.Stun == .75f, "압축기 압박");
                        break;
                    case DeviceKind.ElectricFloor:
                        Check(pose.Stun == .45f && pose.Grounded, "전기 바닥 기절");
                        break;
                    case DeviceKind.SpeedPad:
                        Check(pose.Planar.X == direction * 20 && pose.Grounded, "가속 발판 돌진");
                        break;
                    case DeviceKind.Banana:
                        Check(pose.Yaw == 180 && pose.Planar.X == direction * 7, "바나나 미끄럼");
                        break;
                    case DeviceKind.BlackHole:
                        Check(spec.Speed == 4 && pose.Position.Z < initial.Position.Z && velocity.Z < 0, "블랙홀 흡인");
                        break;
                    case DeviceKind.Lava:
                        Check(spec.Width == 1.5f, "용암 설정");
                        break;
                    case DeviceKind.BlinkPlatform:
                        Check(motion.Solid && !sim.Motion(index, 60).Solid && sim.Motion(index, 90).Solid, "발판 점멸");
                        break;
                    case DeviceKind.Laser:
                        Check(motion.Solid && Math.Abs(pose.Planar.Z) == 11, "레이저 타격");
                        break;
                    case DeviceKind.Saw:
                        Check(spec.AngularSpeed == -270 && pose.Vertical == spec.Lift, "톱날 타격");
                        break;
                    case DeviceKind.StickyFloor:
                        Check(pace == .25f && pose.Position.Z > initial.Position.Z, "끈끈이 제동");
                        break;
                    case DeviceKind.Bumper:
                        Check(pose.Vertical == 7 && pose.Planar.X == direction * spec.Force, "탄성 벽 반사");
                        break;
                    case DeviceKind.MovingWall:
                        Check(Math.Abs(pose.Planar.X) == 10 && motion.Position == pose.Position, "이동 벽 밀기");
                        break;
                    case DeviceKind.MovingPlatform:
                        // 3m를 초속 3m로 왕복한다. 6틱째는 전진, 48틱째는 복귀 중이다.
                        var at = device.Position + Vector3.UnitX * (direction * (tick == 6 ? .6f : 1.2f));
                        Check(motion.Solid && motion.Position == at && pose.Position == at &&
                              sim.Motion(index, tick + 60).Position == at, "왕복 위치");
                        break;
                    case DeviceKind.RotatingHammer:
                        Check(motion.Yaw == (device.Rotation * 90 - tick * 5 + 360) % 360 && pose.Stun == spec.Stun &&
                              pose.Vertical == spec.Lift && Math.Abs(pose.Planar.Length() - spec.Force) < .001f,
                              "망치 각도와 피격");
                        break;
                    case DeviceKind.TeleportPortal:
                        Check(spec.Cooldown == 1.25f && player.Warps > 0 &&
                              pose.Position == device.Exit + Vector3.UnitY * .1f, "포털 출구");
                        break;
                    case DeviceKind.FakeFloor:
                        Check(Room.TriggerTicks[index] == tick && motion.Shaking && motion.Solid &&
                              !sim.Motion(index, tick + 15).Solid && sim.Motion(index, tick + 105).Solid,
                              "균열·붕괴·복구");
                        break;
                    case DeviceKind.JumpPad:
                        Check(!pose.Grounded && pose.Vertical == 17 && pose.Planar.X == direction * spec.Force,
                              "방향 발사");
                        break;
                    case DeviceKind.IceFloor:
                        sim.Grip(pose, out float steering, out float braking);
                        Check(steering == .2f && braking == spec.Braking, "얼음 마찰");
                        pose.Position += Vector3.UnitZ * 2;
                        sim.Grip(pose, out steering, out braking);
                        Check(steering == 1 && braking == 1, "얼음 이탈");
                        break;
                    case DeviceKind.Fan:
                    case DeviceKind.Conveyor:
                        float speed = device.Kind == DeviceKind.Fan ? 9 : 6;
                        Check(spec.Speed == speed && velocity == Vector3.UnitX * (speed * direction) &&
                              pose.Position == initial.Position + velocity / RoomSession.TickRate, "바람·벨트 이송");
                        break;
                    case DeviceKind.Turntable:
                        Check(spec.AngularSpeed == -120 && motion.Yaw == (device.Rotation * 90 - tick * 4 + 360) % 360 &&
                              velocity.X < 0 && Vector3.Distance(pose.Position,
                                  initial.Position + velocity / RoomSession.TickRate) < .0001f, "원판 회전과 이송");
                        break;
                    case DeviceKind.Cannon:
                        Check(spec.Speed == 15 && spec.Cooldown == .8f && pose.Planar.X == direction * spec.Force &&
                              pose.Vertical == spec.Lift && pose.Stun == spec.Stun, "포탄 타격");
                        break;
                    case DeviceKind.Mine:
                        Check(spec.Delay == .1f && Room.TriggerTicks[index] == tick - 3 && motion.Shaking &&
                              !motion.Solid && pose.Vertical == spec.Lift && pose.Planar.X == direction * spec.Force &&
                              sim.Motion(index, tick + 120).Solid, "지뢰 폭발과 재장전");
                        break;
                    case DeviceKind.Pendulum:
                        Check(spec.AngularSpeed == -90 && Math.Abs(pose.Planar.X) == spec.Force &&
                              pose.Vertical == spec.Lift && pose.Stun == spec.Stun, "진자 타격");
                        break;
                }
            }
        }
    }
}
