using UnityEngine;

namespace WhoPutThatThere
{
    internal sealed partial class BuildHud
    {
        private const int Radius = 4;
        private const int Columns = Radius * 2 + 1;
        private readonly Vector3[] cells = new Vector3[Columns * Columns];
        private int cellCount;
        private (Vector3 target, Vector3 entry, DeviceKind kind, int rotation, bool exit, int devices) lastGrid;

        private void DrawZone()
        {
            // 정사영 카메라로 투영해 줌과 회전에도 선 두께를 유지한다.
            var center = new Vector3((BuildField.Left + BuildField.Right) / 2, 0,
                (BuildField.NearZ + BuildField.FarZ) / 2);
            Outline(center, Vector3.right * ((BuildField.Right - BuildField.Left) / 2),
                Vector3.forward * ((BuildField.FarZ - BuildField.NearZ) / 2), Mint);

            bool tracks = false;
            var devices = build.Room.Devices;
            for (int i = 0; i < devices.Count; ++i)
            {
                var device = devices[i];
                if (device.Kind != DeviceKind.MovingPlatform) continue;
                tracks = true;
                DrawTrack(PlayerMotor.ToUnity(device.Position), device.Rotation, Gold);
            }

            if (build.HasTarget)
            {
                DrawCells();
                DrawTarget();
            }
            if (build.Lab != null) return;
            Box(24, 97, 302, tracks ? 64 : 36, Ink, 16);
            Text(24, 97, 302, 36, BuildText.Cells, 16, Mint);
            if (tracks) Text(24, 125, 302, 36, BuildText.Tracks, 16, Gold);
        }

        private void DrawCells()
        {
            // 격자가 바뀔 때만 주변 0.5m 간격 후보를 검사한다. 포털은 입구까지 포함해 재검사한다.
            var key = (build.Target, build.Entrance, build.Kind, build.Rotation,
                build.PickingExit, build.Room.Devices.Count);
            if (lastGrid != key)
            {
                lastGrid = key;
                cellCount = 0;
                for (int x = -Radius; x <= Radius; x++)
                for (int z = -Radius; z <= Radius; z++)
                {
                    if (x == 0 && z == 0) continue;
                    Vector3 at = build.Target + new Vector3(x, 0, z) * BuildField.Grid;
                    if (build.CheckPoint(at, out Vector3 valid, out _)) cells[cellCount++] = valid;
                }
            }
            float step = h * BuildField.Grid / (2 * build.Lens.orthographicSize);
            float radius = Mathf.Clamp(step * .32f, 1.2f, 3.5f);
            for (int i = 0; i < cellCount; ++i)
            {
                var point = ScreenPoint(cells[i]);
                Dot(point, radius, Shade);
                Dot(point, radius * .64f, Mint);
            }
        }

        private void DrawTarget()
        {
            var kind = build.Kind;
            var spec = build.Room.Spec(kind);
            var color = build.Valid ? Mint : Red;
            var forward = PlayerMotor.ToUnity(DeviceEffects.Forward(build.Rotation));
            var right = Vector3.Cross(Vector3.up, forward);
            var at = build.Target;
            if (kind == DeviceKind.MovingPlatform)
            {
                DrawTrack(at, build.Rotation, color);
                return;
            }

            Outline(at, right * (spec.Width * .5f), forward * (spec.Depth * .5f), color);
            if (build.PickingExit)
            {
                Outline(build.Entrance, right * (spec.Width * .5f), forward * (spec.Depth * .5f), Mint);
                Arrow(ScreenPoint(build.Entrance), ScreenPoint(at), color);
            }
            else if (kind == DeviceKind.JumpPad && spec.Force > 0)
            {
                // 진행 방향만 나타낸다. 실제 도착점은 공중 조작과 장애물에 따라 달라진다.
                Arrow(ScreenPoint(at), ScreenPoint(at + forward * (spec.Depth * .5f + 1.25f)), color);
            }
            else if (kind == DeviceKind.Cannon || kind == DeviceKind.Fan || kind == DeviceKind.Conveyor)
            {
                float distance = kind == DeviceKind.Conveyor ? spec.Depth * .5f : spec.Travel;
                if (kind == DeviceKind.Fan)
                    Outline(at + forward * (.5f * distance), right * (spec.Width * .5f),
                        forward * (distance * .5f), color);
                Arrow(ScreenPoint(at), ScreenPoint(at + forward * distance), color);
            }
            else if (kind == DeviceKind.Pendulum)
            {
                var travel = forward * (spec.ArmLength * Mathf.Sin(60 * Mathf.Deg2Rad));
                Arrow(ScreenPoint(at - travel), ScreenPoint(at + travel), color, true);
            }
            else if (kind == DeviceKind.RotatingHammer || kind == DeviceKind.Turntable || kind == DeviceKind.Mine)
            {
                // 회전 방향 또는 지뢰의 폭발 반경을 표시한다.
                var turn = Quaternion.Euler(0, Mathf.Sign(spec.AngularSpeed) * 15, 0);
                var arm = forward * (kind == DeviceKind.Turntable ? spec.Width * .5f : spec.ArmLength);
                Vector2 from = ScreenPoint(at + arm);
                for (int i = 0; i < 24; ++i)
                {
                    arm = turn * arm;
                    Vector2 to = ScreenPoint(at + arm);
                    Line(from, to, color, 2);
                    if (kind != DeviceKind.Mine && (i == 5 || i == 17)) Head(to, (to - from).normalized, color, 6);
                    from = to;
                }
            }
        }

        private void DrawTrack(Vector3 at, int rotation, Color color)
        {
            var spec = build.Room.Spec(DeviceKind.MovingPlatform);
            var forward = PlayerMotor.ToUnity(DeviceEffects.Forward(rotation));
            var offset = forward * spec.Travel;
            var side = Vector3.Cross(Vector3.up, forward) * (spec.Width * .5f);
            Outline(at + offset * .5f, side, forward * ((spec.Depth + spec.Travel) * .5f), color);
            Arrow(ScreenPoint(at), ScreenPoint(at + offset), color, true);
        }

        private static void Dot(Vector2 point, float radius, Color color) =>
            Box(point.x - radius, point.y - radius, 2 * radius, 2 * radius, color, radius);

        private static void Arrow(Vector2 from, Vector2 to, Color color, bool bothWays = false)
        {
            var delta = to - from;
            float size = Mathf.Min(8, delta.magnitude * .25f);
            if (size < 1) return;
            Line(from, to, Ink, 4);
            Line(from, to, color, 2);
            Head(to, delta.normalized, color, size);
            if (bothWays) Head(from, -delta.normalized, color, size);
        }

        private static void Head(Vector2 end, Vector2 direction, Color color, float size)
        {
            var tail = end - direction * size;
            var wing = Vector2.Perpendicular(direction) * (size * .65f);
            Line(tail + wing, end, color, 3);
            Line(tail - wing, end, color, 3);
        }
    }
}
