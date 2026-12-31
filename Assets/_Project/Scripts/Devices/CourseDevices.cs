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
        private int filtered;
        private LayerFilter layers = new LayerFilter(float.PositiveInfinity);
        private PlacedDevice[] edited;
        private int[] tints;
        public DeviceSimulation Simulation { get; private set; }

        public CourseDevices(RoomSession session) => room = session;

        public void AddApproved()
        {
            if (room.IsLab && edited == null)
            {
                edited = new PlacedDevice[RoomSession.MaxPresetDevices];
                tints = new int[edited.Length];
            }
            while (count < room.Devices.Count)
            {
                int i = count++;
                ShowDevice(i, false);
            }
        }

        // 삭제와 되돌리기가 있는 편집기 전용이다. 경기 순번이나 작동 상태는 재배열하지 않는다.
        internal void RefreshWorkshop()
        {
            if (!room.IsLab || edited == null) return;
            while (count > room.Devices.Count)
            {
                --count;
                Remove(views[count]);
                Remove(exits[count]);
                views[count] = exits[count] = null;
            }
            portalCount = filtered = 0;
            hasSurface = false;
            for (int i = 0; i < count; ++i) ShowDevice(i, true);
        }

        private void ShowDevice(int i, bool reuse)
        {
            var device = room.Devices[i];
            bool portal = device.Kind == DeviceKind.TeleportPortal;
            // 포털을 삭제하면 뒤쪽 쌍의 색상 순서도 달라진다.
            int tint = portal ? portalCount++ : device.Owner;
            if (device.Kind == DeviceKind.MovingPlatform || device.Kind == DeviceKind.FakeFloor ||
                device.Kind == DeviceKind.BlinkPlatform) hasSurface = true;

            bool samePrefab = reuse && edited[i].Kind == device.Kind && tints[i] == tint;
            if (samePrefab && edited[i].Position == device.Position && edited[i].Exit == device.Exit &&
                edited[i].Rotation == device.Rotation) return;
            if (!samePrefab)
            {
                if (reuse)
                {
                    Remove(views[i]);
                    Remove(exits[i]);
                }
                var spec = room.Spec(device.Kind);
                views[i] = DeviceView.Spawn(device.Kind, spec, tint, false, false);
                exits[i] = portal ? DeviceView.Spawn(device.Kind, spec, tint, true, false) : null;
            }
            views[i].Show(PlayerMotor.ToUnity(device.Position), 90f * device.Rotation, true, false, true);
            if (portal) exits[i].Show(PlayerMotor.ToUnity(device.Exit), 90f * device.Rotation, true, false, true);
            if (edited == null) return;
            edited[i] = device;
            tints[i] = tint;
        }

        // 상층의 포털 입구가 가려져도 아래층 출구는 편집할 수 있다.
        public void SetCeiling(float maxHeight, bool currentOnly = false)
        {
            var next = new LayerFilter(maxHeight, currentOnly);
            if (!layers.SameAs(next)) filtered = 0;
            layers = next;
            while (filtered < count)
            {
                int i = filtered++;
                var device = room.Devices[i];
                SetVisible(views[i], layers.Contains(device.Position.Y));
                SetVisible(exits[i], layers.Contains(device.Exit.Y));
            }
        }

        private static void SetVisible(DeviceView view, bool visible)
        {
            if (view && view.gameObject.activeSelf != visible) view.gameObject.SetActive(visible);
        }

        public void BeginRace()
        {
            AddApproved();
            SetCeiling(float.PositiveInfinity);
            Simulation = new DeviceSimulation(room);
            SetTick(0);
        }

        public void SetTick(int tick, bool movedTerrain = false)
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
            if (hasSurface || movedTerrain) Physics.SyncTransforms();
        }

        // 호스트가 한 틱의 모든 접촉을 확정하거나 참가자의 예측을 복원한 뒤 한 번만 그린다.
        internal void PresentReactions(int tick, float fraction)
        {
            float frame = Mathf.Clamp01(fraction);
            for (int i = 0; i < count; ++i)
            {
                int trigger = room.TriggerTicks[i];
                views[i].React(tick, frame, trigger);
                exits[i]?.React(tick, frame, trigger);
            }
        }

        public void Move(PlayerMotor motor, PlayerCommand input, bool boosted = false, bool protectedRunner = false) =>
            MovePowered(motor, input, boosted, protectedRunner, LandmarkPower.None);

        internal void MovePowered(PlayerMotor motor, PlayerCommand input, bool boosted, bool protectedRunner, LandmarkPower power)
        {
            if (protectedRunner)
            {
                motor.SetGrip(1, 1);
                motor.SimulatePowered(input, NetworkRace.Step, default, boosted, power);
                return;
            }
            var push = motor.AdvanceTrap(room.Layout, ref input);
            var wind = Simulation.EnvironmentVelocity(motor.CapturePose(), out var steering, out var braking, out var pace);
            motor.SetGrip(steering, braking);
            if (pace < 1) input = new PlayerCommand(input.Direction * pace, input.Sprint, input.JumpPressed, input.DivePressed);
            motor.SimulatePowered(input, NetworkRace.Step, PlayerMotor.ToUnity(wind) + push, boosted, power);
        }

        public void Dispose()
        {
            for (int i = 0; i < count; i++)
            {
                Remove(views[i]);
                Remove(exits[i]);
            }
            count = filtered = portalCount = 0;
            hasSurface = false;
            Simulation = null;
        }

        private static void Remove(DeviceView view)
        {
            if (!view) return;
            view.gameObject.SetActive(false);
            Object.Destroy(view.gameObject);
        }
    }
}
