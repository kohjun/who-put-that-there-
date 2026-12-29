using System;
using UnityEngine;
using Object = UnityEngine.Object;

namespace WhoPutThatThere
{
    // 승인한 장치만 실제 맵에 만든다. 설치 화면의 장치 인스턴스를 레이스에서도 그대로 쓴다.
    public sealed class CourseDevices : IDisposable
    {
        private readonly RoomSession room;
        private readonly DeviceView[] views = new DeviceView[RoomSession.MaxDevices];
        private readonly DeviceView[] exits = new DeviceView[RoomSession.MaxDevices];
        private int count, portalCount;
        private bool hasSurface;
        public DeviceSimulation Simulation { get; private set; }

        public CourseDevices(RoomSession session) => room = session;

        public void AddApproved()
        {
            while (count < room.Devices.Count)
            {
                int i = count++;
                var device = room.Devices[i];
                var spec = room.Spec(device.Kind);
                // 같은 사람이 여러 라운드에 놓은 포털도 입구와 출구를 구별할 수 있게 한다.
                int tint = device.Kind == DeviceKind.TeleportPortal ? portalCount++ : device.Owner;
                views[i] = DeviceView.Spawn(device.Kind, spec, tint, false, false);
                views[i].Show(PlayerMotor.ToUnity(device.Position), 90f * device.Rotation, true, false, true);
                if (device.Kind == DeviceKind.MovingPlatform || device.Kind == DeviceKind.FakeFloor)
                    hasSurface = true;
                if (device.Kind != DeviceKind.TeleportPortal) continue;
                exits[i] = DeviceView.Spawn(device.Kind, spec, tint, true, false);
                exits[i].Show(PlayerMotor.ToUnity(device.Exit), 90f * device.Rotation, true, false, true);
            }
        }

        public void BeginRace()
        {
            AddApproved();
            Simulation = new DeviceSimulation(room);
            SetTick(0);
        }

        public void SetTick(int tick)
        {
            for (int i = 0; i < count; i++)
            {
                var kind = room.Devices[i].Kind;
                if (kind == DeviceKind.TeleportPortal || kind == DeviceKind.JumpPad || kind == DeviceKind.IceFloor)
                    continue;
                var motion = Simulation.Motion(i, tick);
                views[i].Show(PlayerMotor.ToUnity(motion.Position), motion.Yaw, motion.Solid, motion.Shaking, true, tick);
            }
            // 발판을 전부 움직인 다음 한 번만 물리에 반영한다. 플레이어별로 동기화하지 않는다.
            if (hasSurface) Physics.SyncTransforms();
        }

        public void Move(PlayerMotor motor, PlayerCommand input, bool boosted = false)
        {
            var wind = Simulation.EnvironmentVelocity(motor.CapturePose(), out var steering, out var braking);
            motor.SetGrip(steering, braking);
            motor.Simulate(input, NetworkRace.Step, externalVelocity: PlayerMotor.ToUnity(wind), boosted: boosted);
        }

        public void Dispose()
        {
            for (int i = 0; i < count; i++)
            {
                Remove(views[i]);
                Remove(exits[i]);
            }
            count = portalCount = 0;
        }

        private static void Remove(DeviceView view)
        {
            if (!view) return;
            view.gameObject.SetActive(false);
            Object.Destroy(view.gameObject);
        }
    }
}
