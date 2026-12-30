using UnityEngine;
using Copy = WhoPutThatThere.WorkshopText;
using static WhoPutThatThere.MultiplayerHud;

namespace WhoPutThatThere
{
    internal sealed partial class BuildHud
    {
        private int lastTiles = -1, lastDevices = -1;
        private string groupCount;

        private void DrawSelectionPanel(WorkshopControls lab)
        {
            var group = lab.VisibleGroup;
            if (lastTiles != group.TileCount || lastDevices != group.DeviceCount)
            {
                lastTiles = group.TileCount;
                lastDevices = group.DeviceCount;
                groupCount = Copy.GroupCount(lastTiles, lastDevices);
            }
            bool active = !lab.SelectionHeld && group.Count > 0;
            bool moving = lab.Transforming;
            bool shaping = lab.GetShape(out var shape);
            string title = shaping ? $"{Copy.TileLabel(shape)}    {shape.Height} m" : lab.Drag.Dragging ? UiLanguage.T("영역 선택 중", "Selecting area") :
                !moving ? UiLanguage.T("선택한 항목", "Selection") :
                lab.Copies > 1 ? UiLanguage.T("반복 복사", "Repeat copies") :
                lab.Copying ? UiLanguage.T("복사 위치 선택", "Place copy") : UiLanguage.T("이동 위치 선택", "Move selection");
            Text(26, 132, 196, 30, title, 18, Ink);
            if (!shaping) Text(26, 162, 196, 30, groupCount, 16, Muted);
            int first = shaping ? 165 : 203, step = shaping ? 36 : 45, height = shaping ? 32 : 39;
            bool move = Chip(26, first, 94, height, UiLanguage.T("이동  M", "Move  M"), moving && !lab.Copying ? Mint : Well, active);
            bool copy = Chip(128, first, 94, height, UiLanguage.T("복사  C", "Copy  C"), lab.Copying && lab.Copies == 1 ? Mint : Well, active && lab.CopyLimit >= 1);
            bool rotate = Chip(26, first + step, 94, height, UiLanguage.T("회전  R", "Rotate  R"), Well, active);
            bool repeat = Chip(128, first + step, 94, height, UiLanguage.T("반복  N", "Repeat  N"), lab.Copies > 1 ? Mint : Well, active && lab.CopyLimit >= 2);
            bool lower = Chip(26, first + 2 * step, 94, height, UiLanguage.T("높이 -1", "Lower 1 m"), Well, active && group.TileCount > 0);
            bool raise = Chip(128, first + 2 * step, 94, height, UiLanguage.T("높이 +1", "Raise 1 m"), Well, active && group.TileCount > 0);
            bool delete = Chip(26, first + 3 * step, 94, height, UiLanguage.T("삭제  Del", "Delete  Del"), Coral, active && !moving);
            bool cancel = Chip(128, first + 3 * step, 94, height, moving ? UiLanguage.T("변경 취소", "Cancel") : UiLanguage.T("선택 해제", "Deselect"), Well, active);
            if (lab.Copying)
            {
                bool fewer = Chip(26, 384, 38, 36, "−", Well, lab.Copies > 1, 20);
                Text(64, 384, 120, 36, english ? $"Copies {lab.Copies}" : $"복사본 {lab.Copies}개", 16, Ink);
                bool more = Chip(184, 384, 38, 36, "+", Well, lab.Copies < lab.CopyLimit, 20);
                if (fewer || more) lab.AdjustCopies(fewer ? -1 : 1);
                Text(26, 425, 196, 36, english ?
                    $"Tiles +{group.TileCount * lab.Copies}    Devices +{group.DeviceCount * lab.Copies}" :
                    $"조각 +{group.TileCount * lab.Copies}     장치 +{group.DeviceCount * lab.Copies}", 16, Teal);
            }
            else if (shaping) DrawShapePanel(lab, shape, 308);
            else if (lab.GetSizeTarget(out var tile)) DrawDimensions(lab, tile);
            else if (!moving) Text(26, 397, 196, 36, UiLanguage.T("크기 변경은 조각 하나만", "Resize one tile at a time"), 16, Muted);
            if (repeat) lab.BeginTransform(true, 3);
            else if (move || copy) lab.BeginTransform(copy);
            else if (rotate) lab.RotateSelection();
            else if (lower || raise) lab.ShiftHeight(lower ? -1 : 1);
            else if (delete) lab.DeleteGroup();
            else if (cancel)
            {
                if (moving) lab.StopTransform();
                else lab.SelectTool();
            }
        }

        private void DrawSelection(WorkshopControls lab)
        {
            var selected = lab.VisibleGroup;
            if (lab.Drag.Dragging) DrawSelectionBox(lab.Drag);
            var source = build.Room.Layout;
            var next = lab.Preview;
            Color preview = lab.PreviewValid ? Mint : Coral;
            int copyTile = source.Tiles.Count, copyDevice = source.Devices.Count;
            for (int i = 0; i < source.Tiles.Count; i++)
            {
                if (!selected.HasTile(i)) continue;
                TraceTile(source.Tiles[i], Gold, false);
                if (next == null) continue;
                int first = lab.Copying ? copyTile++ : i;
                for (int n = 0; n < lab.Copies; n++)
                    TraceTile(next.Tiles[first + n * selected.TileCount], preview, true);
            }
            for (int i = 0; i < source.Devices.Count; i++)
            {
                if (!selected.HasDevice(i)) continue;
                TraceDevice(source.Devices[i], Gold, false);
                if (next == null) continue;
                int first = lab.Copying ? copyDevice++ : i;
                for (int n = 0; n < lab.Copies; n++)
                    TraceDevice(next.Devices[first + n * selected.DeviceCount], preview, true, source.Devices[i]);
            }
            if ((uint)lab.HoverTile < source.Tiles.Count && !selected.HasTile(lab.HoverTile))
                TraceTile(source.Tiles[lab.HoverTile], Paper, false);
            if ((uint)lab.HoverDevice < source.Devices.Count && !selected.HasDevice(lab.HoverDevice))
                TraceDevice(source.Devices[lab.HoverDevice], Paper, false);
            if (selected.Count == 0) return;
            var pivot = ScreenPoint(PlayerMotor.ToUnity(selected.Pivot(source, build.Ceiling, build.SingleLayer)));
            Dot(pivot, 6, Ink);
            Dot(pivot, 4, Gold);
        }

        private void DrawSelectionBox(CourseDrag drag)
        {
            float x = drag.Min.X / scale, y = h - drag.Max.Y / scale;
            float width = (drag.Max.X - drag.Min.X) / scale, height = (drag.Max.Y - drag.Min.Y) / scale;
            Color edge = drag.Additive ? Mint : Ink;
            Box(x, y, width, height, new Color(edge.r, edge.g, edge.b, .16f), 0);
            Box(x - 1, y - 1, width + 2, 2, edge, 0);
            Box(x - 1, y + height - 1, width + 2, 2, edge, 0);
            Box(x - 1, y, 2, height, edge, 0);
            Box(x + width - 1, y, 2, height, edge, 0);
        }

        private void TraceTile(CourseTile tile, Color tint, bool preview)
        {
            if (tile.IsShaped)
            {
                TraceShape(tile, tint);
                return;
            }
            // 회전 후에도 로컬 +Z 가장자리가 높은 쪽이다.
            var center = new Vector3(tile.X, tile.Height + tile.Rise * .5f + tile.BarrierHeight, tile.Z);
            var forward = PlayerMotor.ToUnity(DeviceEffects.Forward(tile.Rotation));
            var right = Vector3.Cross(Vector3.up, forward) * (tile.LocalWidth * .5f);
            var along = (forward * tile.Length + Vector3.up * tile.Rise) * .5f;
            TraceBox(center, right, along, tint, preview);
            Arrow(ScreenPoint(center), ScreenPoint(center + along.normalized * Mathf.Min(1.4f, along.magnitude)), tint);
        }

        private void TraceDevice(PlacedDevice d, Color tint, bool preview, PlacedDevice? original = null)
        {
            // 높이 이동 미리보기에서도 처음에 보이던 포털 끝만 따라간다.
            var source = original ?? d;
            var spec = build.Room.Spec(d.Kind);
            var dir = PlayerMotor.ToUnity(DeviceEffects.Forward(d.Rotation));
            var right = Vector3.Cross(Vector3.up, dir) * (spec.Width * .5f);
            var forward = dir * (spec.Depth * .5f);
            var center = PlayerMotor.ToUnity(d.Position);
            bool entryVisible = build.Layers.Contains(source.Position.Y);
            if (entryVisible) TraceBox(center, right, forward, tint, preview);
            if (d.Kind == DeviceKind.TeleportPortal)
            {
                if (!build.Layers.Contains(source.Exit.Y)) return;
                var exit = PlayerMotor.ToUnity(d.Exit);
                TraceBox(exit, right, forward, tint, preview);
                if (entryVisible) Arrow(ScreenPoint(center), ScreenPoint(exit), tint);
            }
            else if (d.Kind == DeviceKind.MovingPlatform) DrawTrack(center, d.Rotation, tint);
            else if (d.Kind == DeviceKind.JumpPad || d.Kind == DeviceKind.RotatingHammer)
            {
                float length = d.Kind == DeviceKind.JumpPad ? spec.Depth : spec.ArmLength;
                Arrow(ScreenPoint(center), ScreenPoint(center + dir * length), tint);
            }
        }

        // 직교 투영한 설치 면적을 채운다. 확대·축소해도 윤곽선 너비는 UI 기준으로 고정한다.
        private void TraceBox(Vector3 center, Vector3 right, Vector3 forward, Color tint, bool preview)
        {
            var a = ScreenPoint(center - right - forward);
            var b = ScreenPoint(center + right - forward);
            var c = ScreenPoint(center + right + forward);
            var d = ScreenPoint(center - right + forward);
            if (preview && !build.Flying && float.IsFinite(a.x) && float.IsFinite(b.x) && float.IsFinite(d.x))
            {
                var matrix = GUI.matrix;
                var quad = Matrix4x4.identity;
                quad.SetColumn(0, new Vector4(b.x - a.x, b.y - a.y, 0, 0));
                quad.SetColumn(1, new Vector4(d.x - a.x, d.y - a.y, 0, 0));
                quad.SetColumn(3, new Vector4(a.x, a.y, 0, 1));
                GUI.matrix = matrix * quad;
                Box(0, 0, 1, 1, new Color(tint.r, tint.g, tint.b, .32f), 0);
                GUI.matrix = matrix;
            }
            Line(a, b, Ink, 5);
            Line(b, c, Ink, 5);
            Line(c, d, Ink, 5);
            Line(d, a, Ink, 5);
            Line(a, b, tint, 3);
            Line(b, c, tint, 3);
            Line(c, d, tint, 3);
            Line(d, a, tint, 3);
        }
    }
}
