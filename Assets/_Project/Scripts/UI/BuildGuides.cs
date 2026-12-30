using UnityEngine;
using static WhoPutThatThere.MultiplayerHud;

namespace WhoPutThatThere
{
    internal sealed partial class BuildHud
    {
        private const int Radius = 4;
        private const int Columns = Radius * 2 + 1;
        private readonly Vector3[] cells = new Vector3[Columns * Columns];
        private int cellCount;
        private (Vector3 target, Vector3 entry, DeviceKind kind, int rotation, bool exit, int devices, CourseLayout map, float ceiling, bool single) lastGrid;

        private void DrawZone()
        {
            // 정사영 카메라로 투영해 줌과 회전에도 선 두께를 유지한다.
            var center = new Vector3((BuildField.Left + BuildField.Right) / 2, 0,
                (BuildField.NearZ + BuildField.FarZ) / 2);
            if (build.Room.Layout?.IsCustom == true)
            {
                if (!build.Flying)
                    Outline(new Vector3(0, build.LayerHeight, 0), Vector3.right * CourseLayout.MaxX,
                        Vector3.forward * CourseLayout.MaxZ, Mint);
            }
            else Outline(center, Vector3.right * ((BuildField.Right - BuildField.Left) / 2),
                Vector3.forward * ((BuildField.FarZ - BuildField.NearZ) / 2), Mint);

            bool tracks = false;
            var devices = build.Room.Devices;
            for (int i = 0; i < devices.Count; ++i)
            {
                var device = devices[i];
                if (!build.Layers.Contains(device.Position.Y) || device.Kind != DeviceKind.MovingPlatform &&
                    device.Kind != DeviceKind.MovingWall) continue;
                tracks = true;
                DrawTrack(PlayerMotor.ToUnity(device.Position), device.Rotation, Gold, device.Kind);
            }

            if (build.HasTarget)
            {
                DrawCells();
                DrawTarget();
            }
            if (build.Lab != null) return;
            if (build.Room.Layout?.IsCustom == true)
            {
                ToyUi.Gauge(w / 2 - 246, 97, 492, 36, Paper, 14);
                string mode = build.SingleLayer ? UiLanguage.T("현재 층만", "Current floor") :
                    float.IsInfinity(build.Ceiling) ? UiLanguage.T("전체 층", "All floors") : UiLanguage.T("위층 숨김", "Overhead off");
                Text(w / 2 - 246, 97, 130, 36, mode, 16, Teal);
                Text(w / 2 - 116, 97, 192, 36, UiLanguage.T("H 위층    J 현재 층", "H Above    J Floor"), 16, Ink);
                Text(w / 2 + 76, 97, 170, 36, $"PgUp PgDn   {build.LayerHeight} m", 16, Ink);
            }
            ToyUi.Gauge(24, 97, 302, tracks ? 64 : 36, Paper, 16);
            // 글자색을 판독하지 않아도 실제 설치 격자와 이동 범위를 대조할 수 있게 한다.
            Dot(new Vector2(52, 115), 6, Ink);
            Dot(new Vector2(52, 115), 4, Mint);
            Text(78, 97, 234, 36, BuildText.Cells, 16, Ink, TextAnchor.MiddleLeft);
            if (!tracks) return;
            Line(new Vector2(40, 143), new Vector2(64, 143), Ink, 6);
            Line(new Vector2(41, 143), new Vector2(63, 143), Gold, 3);
            Text(78, 125, 234, 36, BuildText.Tracks, 16, Ink, TextAnchor.MiddleLeft);
        }

        private void DrawCells()
        {
            // 격자가 바뀔 때만 주변 0.5m 간격 후보를 검사한다. 포털은 입구까지 포함해 재검사한다.
            var key = (build.Target, build.Entrance, build.Kind, build.Rotation,
                build.PickingExit, build.Room.Devices.Count, build.Room.Layout, build.Ceiling, build.SingleLayer);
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
                Dot(point, radius, Ink);
                Dot(point, radius * .64f, Mint);
            }
        }

        private void DrawTarget()
        {
            var kind = build.Kind;
            var spec = build.Room.Spec(kind);
            var color = build.Valid ? Mint : Coral;
            var forward = PlayerMotor.ToUnity(DeviceEffects.Forward(build.Rotation));
            var right = Vector3.Cross(Vector3.up, forward);
            var at = build.Target;
            if (kind == DeviceKind.MovingPlatform || kind == DeviceKind.MovingWall)
            {
                DrawTrack(at, build.Rotation, color, kind);
                return;
            }

            Outline(at, right * (spec.Width * .5f), forward * (spec.Depth * .5f), color);
            if (build.PickingExit && build.Layers.Contains(build.Entrance.y))
            {
                Outline(build.Entrance, right * (spec.Width * .5f), forward * (spec.Depth * .5f), Mint);
                Arrow(ScreenPoint(build.Entrance), ScreenPoint(at), color);
            }
            else if (kind == DeviceKind.JumpPad && spec.Force > 0)
            {
                // 진행 방향만 나타낸다. 실제 도착점은 공중 조작과 장애물에 따라 달라진다.
                Arrow(ScreenPoint(at), ScreenPoint(at + forward * (spec.Depth * .5f + 1.25f)), color);
            }
            else if (kind == DeviceKind.Cannon || kind == DeviceKind.Fan || kind == DeviceKind.Conveyor ||
                     kind == DeviceKind.Laser || kind == DeviceKind.Punch || kind == DeviceKind.SpeedPad ||
                     kind == DeviceKind.Banana)
            {
                float distance = spec.Travel > 0 ? spec.Travel : spec.Depth * .5f + .5f;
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
            else if (kind == DeviceKind.RotatingHammer || kind == DeviceKind.Turntable || kind == DeviceKind.Mine ||
                     kind == DeviceKind.BlackHole || kind == DeviceKind.Saw)
            {
                // 회전 방향 또는 지뢰의 폭발 반경을 표시한다.
                var turn = Quaternion.Euler(0, Mathf.Sign(spec.AngularSpeed) * 15, 0);
                var arm = forward * (kind == DeviceKind.Turntable || kind == DeviceKind.Saw
                    ? spec.Width * .5f : spec.ArmLength);
                Vector2 from = ScreenPoint(at + arm);
                for (int i = 0; i < 24; ++i)
                {
                    arm = turn * arm;
                    Vector2 to = ScreenPoint(at + arm);
                    Line(from, to, color, 2);
                    if (kind != DeviceKind.Mine && kind != DeviceKind.BlackHole && (i == 5 || i == 17)) Head(to, (to - from).normalized, color, 6);
                    from = to;
                }
            }
        }

        private void DrawTrack(Vector3 at, int rotation, Color color, DeviceKind kind = DeviceKind.MovingPlatform)
        {
            var spec = build.Room.Spec(kind);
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
