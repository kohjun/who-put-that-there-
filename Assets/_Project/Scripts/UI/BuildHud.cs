using UnityEngine;

namespace WhoPutThatThere
{
    // 선택 화면과 설치 화면은 BuildController의 입력 소유권을 공유한다.
    internal sealed partial class BuildHud
    {
        private static readonly Color Ink = new Color32(28, 42, 79, 247);
        private static readonly Color Shade = new Color32(12, 24, 51, 152);
        private static readonly Color Gold = new Color32(255, 207, 65, 255);
        private static readonly Color Mint = new Color32(115, 255, 217, 255);
        private static readonly Color Paper = new Color32(255, 253, 239, 255);
        private static readonly Color Red = new Color32(255, 123, 119, 255);

        private readonly BuildController build;
        private readonly Font font;
        private GUIStyle label;
        private int lastTime = -1, lastCount = -1, lastDone = -1;
        private string timer, progress, denial, lastMessage;
        private float scale, w, h, denialUntil;

        internal BuildHud(BuildController controller, Font korean)
        {
            build = controller;
            font = korean;
        }

        private static float Scale => Mathf.Min(Screen.width / 1280f, Screen.height / 720f);

        // IMGUI보다 Update가 먼저 실행되므로 버튼을 누른 자리에 장치가 놓이지 않게 한다.
        internal bool OverControls(Vector3 mouse) => build.Lab != null ?
            DialogOpen || mouse.x < 242 * Scale || mouse.y > Screen.height - 139 * Scale ||
            (mapOpen && build.Room.Layout.IsCustom && mouse.x > Screen.width - 245 * Scale &&
             mouse.y > Screen.height - 385 * Scale) ||
            mouse.y < (Time.unscaledTime < denialUntil ? 165 : 113) * Scale :
            mouse.y < (Time.unscaledTime < denialUntil ? 120 : 80) * Scale ||
            mouse.y > Screen.height - (build.Room.Layout?.IsCustom == true ? 139 : 96) * Scale ||
            (build.Room.CreditBuild && mouse.x > Screen.width - 330 * Scale && mouse.y > Screen.height - 145 * Scale) ||
            (mouse.x < 330 * Scale && mouse.y > Screen.height - 165 * Scale);

        internal void ShowNotice(string message)
        {
            denial = message;
            denialUntil = string.IsNullOrEmpty(message) ? 0 : Time.unscaledTime + 2.5f;
        }

        internal void ClearNotice() => denialUntil = 0;

        internal void Draw()
        {
            scale = Scale;
            if (scale <= 0) return;
            w = Screen.width / scale;
            h = Screen.height / scale;
            label ??= new GUIStyle { font = font, alignment = TextAnchor.MiddleCenter, richText = false };
            var previous = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1));
            try
            {
                // 호스트의 거절 사유와 현재 커서 위치의 판정을 구분한다.
                if (lastMessage != build.Room.BuildMessage)
                {
                    lastMessage = build.Room.BuildMessage;
                    if (!string.IsNullOrEmpty(lastMessage)) ShowNotice(lastMessage);
                }
                if (build.Lab != null)
                {
                    DrawWorkshop(build.Lab);
                    return;
                }
                int selection = -1;
                bool editing = build.CanEdit;
                if (editing && build.Choosing)
                    selection = build.Room.CreditBuild ? DrawShop() : DrawCards();
                else if (Event.current.type == EventType.Repaint)
                {
                    if (editing) DrawZone();
                    DrawStatus(editing);
                }
                bool skip = DrawHeader(editing);
                if (Application.isFocused)
                {
                    if (skip) build.Room.SkipBuild();
                    else if (selection >= 0) build.Select(selection);
                }
            }
            finally { GUI.matrix = previous; }
        }

        private bool DrawHeader(bool editing)
        {
            var room = build.Room;
            int seconds = Mathf.Max(0, Mathf.CeilToInt((float)room.BuildRemaining));
            if (lastTime != seconds)
            {
                lastTime = seconds;
                timer = BuildText.Timer(seconds);
            }
            if (lastCount != room.Count || lastDone != room.BuiltCount)
            {
                lastCount = room.Count;
                lastDone = room.BuiltCount;
                progress = BuildText.Progress(lastDone, lastCount, room.Round);
            }
            Box(24, 20, 302, 69, Ink, 19);
            Text(24, 23, 302, 34, progress, 20, Paper);
            Text(24, 55, 302, 27, room.IsHost ? BuildText.Host : BuildText.Guest, 15, Mint);
            Box(w - 321, 20, 108, 64, seconds <= 5 ? Red : Gold, 21);
            Text(w - 321, 20, 108, 64, timer, 27, Ink);
            if (!editing) return false;
            if (room.CreditBuild)
            {
                if (build.Choosing)
                {
                    Box(w / 2 - 250, 20, 500, 69, Ink, 20);
                    Text(w / 2 - 250, 20, 500, 69, Balance(), 24, Gold);
                }
                else
                {
                    var list = new Rect(w - 321, 97, 297, 43);
                    bool over = list.Contains(Event.current.mousePosition);
                    Box(list.x, list.y, list.width, list.height, over ? Paper : Ink, 15);
                    Text(list.x, list.y, list.width, list.height, "장치 목록  ·  Tab", 17, over ? Ink : Mint);
                    if (GUI.Button(list, GUIContent.none, GUIStyle.none) && Application.isFocused) build.ClearPreview();
                }
            }
            var skip = new Rect(w - 201, 20, 177, 64);
            bool hover = skip.Contains(Event.current.mousePosition);
            Box(skip.x, skip.y, skip.width, skip.height, hover ? Paper : Ink, 21);
            Text(skip.x, skip.y, skip.width, skip.height, room.CreditBuild ? BuildText.Done : BuildText.Skip, 18, hover ? Ink : Paper);
            return GUI.Button(skip, GUIContent.none, GUIStyle.none);
        }

        private int DrawCards()
        {
            Box(0, 0, w, h, Shade, 0);
            float top = h / 2 - 125;
            Text(0, top - 90, w, 62, BuildText.Pick, 33, Paper);
            Text(0, top + 321, w, 40, BuildText.Tip, 18, Paper);
            int chosen = -1;
            var cards = build.Local.Cards;
            for (int i = 0; i < cards.Length; ++i)
            {
                DeviceKind kind = cards[i];
                var rect = new Rect(w / 2 - 510 + i * 350, top, 320, 298);
                bool hover = rect.Contains(Event.current.mousePosition);
                float x = rect.x, y = rect.y - (hover ? 7 : 0);
                Color accent = hover ? Gold : Mint;
                bool gap = kind == DeviceKind.MovingPlatform || kind == DeviceKind.FakeFloor || kind == DeviceKind.BlinkPlatform;
                Box(x, y + 7, 320, 298, Shade, 28);
                Box(x, y, 320, 298, accent, 28);
                Box(x + 4, y + 4, 312, 290, Ink, 25);
                Box(x + 19, y + 19, 36, 36, accent, 12);
                Text(x + 19, y + 19, 36, 36, BuildText.Keys[i], 19, Ink);
                if (Event.current.type == EventType.Repaint) DrawIcon(x + 160, y + 66, kind);
                Text(x, y + 117, 320, 39, BuildText.Names[(int)kind], 25, Paper);
                Text(x, y + 164, 320, 56, BuildText.Descriptions[(int)kind], 17, Paper);
                Box(x + 78, y + 239, 164, 36, accent, 17);
                Text(x + 78, y + 239, 164, 36, gap ? BuildText.Gap : BuildText.Deck, 17, Ink);
                if (GUI.Button(rect, GUIContent.none, GUIStyle.none)) chosen = i;
            }
            return chosen;
        }

        private static void DrawIcon(float x, float y, DeviceKind kind)
        {
            switch (kind)
            {
                case DeviceKind.MovingPlatform:
                    Box(x - 47, y + 4, 65, 20, Gold, 7);
                    Box(x - 21, y - 18, 62, 7, Paper, 3);
                    Line(new Vector2(x + 28, y - 28), new Vector2(x + 43, y - 14), Paper, 7);
                    Line(new Vector2(x + 28, y), new Vector2(x + 43, y - 14), Paper, 7);
                    break;
                case DeviceKind.RotatingHammer:
                    Line(new Vector2(x - 24, y + 24), new Vector2(x + 19, y - 18), Gold, 13);
                    Line(new Vector2(x, y - 36), new Vector2(x + 39, y + 3), Red, 29);
                    Box(x - 38, y + 10, 28, 28, Paper, 14);
                    break;
                case DeviceKind.TeleportPortal:
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Box(x + side * 29 - 23, y - 34, 46, 68, side == 1 ? Gold : Mint, 23);
                        Box(x + side * 29 - 14, y - 25, 28, 50, Ink, 14);
                    }
                    break;
                case DeviceKind.FakeFloor:
                    Box(x - 48, y - 17, 43, 18, Paper, 6);
                    Box(x + 5, y - 3, 43, 18, Red, 6);
                    Box(x - 3, y + 20, 11, 11, Gold, 4);
                    break;
                case DeviceKind.JumpPad:
                    Box(x - 43, y + 18, 86, 15, Gold, 6);
                    for (int j = -33; j <= -10; j += 23)
                    {
                        Line(new Vector2(x - 20, y + j + 16), new Vector2(x, y + j), Mint, 9);
                        Line(new Vector2(x, y + j), new Vector2(x + 20, y + j + 16), Mint, 9);
                    }
                    break;
                case DeviceKind.Fan:
                    for (int i = 0; i < 4; ++i)
                    {
                        float angle = i * Mathf.PI * .5f + .4f;
                        Vector2 blade = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                        Line(new Vector2(x,y) + blade * 7, new Vector2(x,y) + blade * 27, Mint, 17);
                    }
                    Box(x - 9, y - 9, 18, 18, Gold, 9);
                    break;
                case DeviceKind.Conveyor:
                    Box(x - 46, y + 2, 92, 24, Gold, 12);
                    for (int j = -30; j <= 30; j += 20)
                        Box(x + j - 7, y + 7, 14, 14, Ink, 7);
                    Arrow(new Vector2(x - 36, y - 13), new Vector2(x + 36, y - 13), Mint);
                    break;
                case DeviceKind.Cannon:
                    Line(new Vector2(x - 29, y + 7), new Vector2(x + 8, y - 10), Red, 30);
                    Box(x - 32, y + 1, 32, 32, Gold, 16);
                    Box(x + 24, y - 34, 22, 22, Paper, 11);
                    break;
                case DeviceKind.Mine:
                    Box(x - 40, y, 80, 25, Red, 12);
                    Box(x - 16, y - 10, 32, 10, Paper, 4);
                    for (int j = -1; j <= 1; ++j)
                        Line(new Vector2(x + j * 17, y - 18), new Vector2(x + j * 27, y - 30), Gold, 5);
                    break;
                case DeviceKind.Turntable:
                    Box(x - 34, y - 34, 68, 68, Mint, 34);
                    Box(x - 21, y - 21, 42, 42, Ink, 21);
                    Box(x - 9, y - 9, 18, 18, Gold, 9);
                    Head(new Vector2(x + 25, y - 7), Vector2.up, Ink, 12);
                    break;
                case DeviceKind.Pendulum:
                    Box(x - 43, y - 34, 86, 10, Gold, 5);
                    Line(new Vector2(x, y - 29), new Vector2(x + 22, y + 13), Paper, 6);
                    Box(x + 3, y - 5, 38, 38, Red, 19);
                    break;
                case DeviceKind.Punch:
                    Box(x - 43, y - 14, 34, 28, Mint, 6);
                    Box(x - 19, y - 26, 58, 47, Red, 21);
                    Box(x - 8, y + 7, 25, 22, Gold, 10);
                    break;
                case DeviceKind.Crusher:
                    Box(x - 8, y - 29, 16, 21, Gold, 3);
                    Box(x - 40, y - 12, 80, 19, Red, 5);
                    Box(x - 40, y + 23, 80, 8, Paper, 3);
                    break;
                case DeviceKind.ElectricFloor:
                    Line(new Vector2(x + 7, y - 29), new Vector2(x - 13, y + 2), Gold, 12);
                    Box(x - 17, y - 6, 35, 12, Gold, 4);
                    Line(new Vector2(x + 14, y), new Vector2(x - 8, y + 29), Gold, 12);
                    break;
                case DeviceKind.SpeedPad:
                    for (int j = -29; j <= 15; j += 22)
                    {
                        Line(new Vector2(x + j, y - 21), new Vector2(x + j + 15, y), Mint, 9);
                        Line(new Vector2(x + j, y + 21), new Vector2(x + j + 15, y), Mint, 9);
                    }
                    break;
                case DeviceKind.Banana:
                    Box(x - 6, y - 27, 12, 38, Gold, 6);
                    for (int j = -1; j <= 1; ++j)
                        Line(new Vector2(x, y + 3), new Vector2(x + 31 * j, y + (j == 0 ? 30 : 16)), Gold, 13);
                    break;
                case DeviceKind.BlackHole:
                    Box(x - 30, y - 30, 60, 60, Paper, 30);
                    Box(x - 24, y - 24, 48, 48, Ink, 24);
                    for (int j = -1; j <= 1; j += 2)
                        Arrow(new Vector2(x + j * 49, y), new Vector2(x + j * 13, y), Mint);
                    break;
                case DeviceKind.Lava:
                    Box(x - 39, y + 6, 78, 20, Red, 8);
                    for (int j = -1; j <= 1; ++j)
                        Box(x + 21 * j - 7, y - (j == 0 ? 30 : 14), 14, 29, Gold, 7);
                    break;
                case DeviceKind.BlinkPlatform:
                    for (int j = -1; j <= 1; ++j)
                        Box(x + j * 29 - 12, y - 7, 24, 14, j == 0 ? Mint : Paper, 7);
                    Box(x - 38, y + 17, 76, 6, Mint, 3);
                    break;
                case DeviceKind.Laser:
                    Box(x - 43, y - 19, 21, 38, Gold, 5);
                    Box(x - 23, y - 4, 66, 8, Red, 4);
                    Box(x - 23, y - 1, 66, 2, Paper, 1);
                    break;
                case DeviceKind.Saw:
                    for (int i = 0; i < 8; ++i)
                    {
                        float angle = i * Mathf.PI * .25f;
                        var tooth = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 27;
                        Box(x + tooth.x - 6, y + tooth.y - 6, 12, 12, Gold, 3);
                    }
                    Box(x - 24, y - 24, 48, 48, Red, 24);
                    Box(x - 8, y - 8, 16, 16, Ink, 8);
                    break;
                case DeviceKind.StickyFloor:
                    Box(x - 39, y + 3, 78, 24, Mint, 10);
                    Box(x - 31, y - 20, 22, 22, Mint, 11);
                    Box(x + 6, y - 28, 15, 15, Mint, 8);
                    break;
                case DeviceKind.Bumper:
                    Box(x + 15, y - 31, 15, 62, Mint, 7);
                    Line(new Vector2(x - 27, y - 22), new Vector2(x + 9, y), Paper, 7);
                    Arrow(new Vector2(x + 9, y), new Vector2(x - 27, y + 22), Gold);
                    break;
                case DeviceKind.MovingWall:
                    Box(x - 11, y - 29, 22, 58, Gold, 5);
                    for (int j = -1; j <= 1; j += 2)
                        Arrow(new Vector2(x + j * 16, y), new Vector2(x + j * 42, y), Paper);
                    break;
                case DeviceKind.IceFloor:
                    Box(x - 44, y - 26, 88, 52, Mint, 12);
                    for (int j = -18; j <= 18; j += 18)
                        Line(new Vector2(x + j - 10, y + 15), new Vector2(x + j + 10, y - 15), Paper, 8);
                    break;
            }
        }

        private void DrawStatus(bool editing)
        {
            Box(w / 2 - 294, 20, 588, 69, Ink, 19);
            if (!editing)
            {
                string notice = build.Room.BuildPending ? BuildText.Pending :
                    build.Local.Built ? BuildText.Wait : BuildText.Dealing;
                Text(w / 2 - 294, 20, 588, 69, notice, 20, Mint);
                return;
            }
            string title = build.Kind == DeviceKind.TeleportPortal
                ? build.PickingExit ? BuildText.Exit : BuildText.Entry
                : BuildText.Names[(int)build.Kind];
            if (build.Room.CreditBuild) title = PurchaseLabel(title);
            string status = !build.HasTarget ? BuildText.Aim : !build.Valid ? build.Reason :
                build.Kind == DeviceKind.TeleportPortal && !build.PickingExit ? BuildText.ConfirmEntry : BuildText.Valid;
            Text(w / 2 - 294, 23, 588, 32, title, 20, Paper);
            Text(w / 2 - 294, 55, 588, 27, status, 16, !build.HasTarget || build.Valid ? Mint : Red);
            Box(w / 2 - 543, h - 69, 1086, 49, Ink, 22);
            Text(w / 2 - 543, h - 69, 1086, 49, build.Room.CreditBuild ? BuildText.ShopControls : BuildText.Controls, 17, Paper);
            if (Time.unscaledTime >= denialUntil) return;
            Box(w / 2 - 252, h - 116, 504, 38, Red, 18);
            Text(w / 2 - 252, h - 116, 504, 38, denial, 16, Ink);
        }

        private void Outline(Vector3 center, Vector3 right, Vector3 forward, Color color)
        {
            var a = ScreenPoint(center - right - forward);
            var b = ScreenPoint(center + right - forward);
            var c = ScreenPoint(center + right + forward);
            var d = ScreenPoint(center - right + forward);
            Line(a, b, color, 2);
            Line(b, c, color, 2);
            Line(c, d, color, 2);
            Line(d, a, color, 2);
        }

        private Vector2 ScreenPoint(Vector3 world)
        {
            var position = build.Lens.WorldToScreenPoint(world);
            if (position.z <= build.Lens.nearClipPlane) return new Vector2(float.NaN, float.NaN);
            return new Vector2(position.x / scale, h - position.y / scale);
        }

        private static void Line(Vector2 a, Vector2 b, Color color, float width)
        {
            if (float.IsNaN(a.x) || float.IsNaN(b.x)) return;
            var old = GUI.matrix;
            Vector2 delta = b - a;
            float angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
            GUI.matrix = old * Matrix4x4.TRS(a, Quaternion.Euler(0, 0, angle), Vector3.one);
            Box(-width / 2, -width / 2, delta.magnitude + width, width, color, width / 2);
            GUI.matrix = old;
        }

        private static void Box(float x, float y, float width, float height, Color tint, float radius)
        {
            if (Event.current.type != EventType.Repaint || !float.IsFinite(x) || !float.IsFinite(y)) return;
            GUI.DrawTexture(new Rect(x, y, width, height), Texture2D.whiteTexture,
                ScaleMode.StretchToFill, true, 0, tint, 0, radius);
        }

        private void Text(float x, float y, float width, float height, string value, int size, Color tint)
        {
            if (Event.current.type != EventType.Repaint) return;
            label.normal.textColor = tint;
            label.fontSize = size;
            GUI.Label(new Rect(x, y, width, height), value, label);
        }
    }
}
