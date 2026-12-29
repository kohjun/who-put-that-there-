using UnityEngine;
using static WhoPutThatThere.MultiplayerHud;

namespace WhoPutThatThere
{
    // 선택 화면과 설치 화면은 BuildController의 입력 소유권을 공유한다.
    internal sealed partial class BuildHud
    {
        private static readonly Color Red = new Color32(255, 123, 119, 255);

        private readonly BuildController build;
        private readonly Font font;
        private GUIStyle label;
        private bool english;
        private readonly GUIContent measureCard = new GUIContent();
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
            if (english != UiLanguage.English)
            {
                english = UiLanguage.English;
                lastTime = lastCount = credits = -1;
                System.Array.Clear(priceTags, 0, priceTags.Length);
            }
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
                    DrawWallet(w / 2);
                }
                else
                {
                    var list = new Rect(w - 321, 97, 297, 43);
                    bool over = list.Contains(Event.current.mousePosition);
                    Box(list.x, list.y, list.width, list.height, over ? Paper : Ink, 15);
                    Text(list.x, list.y, list.width, list.height, UiLanguage.T("장치 목록  ·  Tab", "Devices  ·  Tab"), 17, over ? Ink : Mint);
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
                bool gap = DeviceShelf.NeedsGap(kind);
                Box(x, y + 7, 320, 298, Shade, 28);
                Box(x, y, 320, 298, accent, 28);
                Box(x + 4, y + 4, 312, 290, Ink, 25);
                Box(x + 19, y + 19, 36, 36, accent, 12);
                Text(x + 19, y + 19, 36, 36, BuildText.Keys[i], 19, Ink);
                DeviceIcons.Draw(new Rect(x + 103, y + 6, 114, 114), kind);
                Text(x, y + 117, 320, 39, BuildText.Names[(int)kind], 25, Paper);
                Text(x, y + 164, 320, 56, BuildText.Descriptions[(int)kind], 17, Paper);
                Box(x + 78, y + 239, 164, 36, accent, 17);
                Text(x + 78, y + 239, 164, 36, gap ? BuildText.Gap : BuildText.Deck, 17, Ink);
                if (GUI.Button(rect, GUIContent.none, GUIStyle.none)) chosen = i;
            }
            return chosen;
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
            DeviceIcons.Draw(new Rect(w / 2 - 288, 24, 60, 60), build.Kind);
            Text(w / 2 - 223, 23, 508, 32, title, 19, Paper);
            Text(w / 2 - 223, 55, 508, 27, status, 16, !build.HasTarget || build.Valid ? Mint : Red);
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
            if (value != null && value.Length * size > width)
            {
                measureCard.text = value;
                float measured = label.CalcSize(measureCard).x;
                if (measured > width) label.fontSize = Mathf.Max(12, Mathf.FloorToInt(size * (width - 2) / measured));
            }
            GUI.Label(new Rect(x, y, width, height), value, label);
        }
    }
}
