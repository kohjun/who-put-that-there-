using UnityEngine;
using static WhoPutThatThere.MultiplayerHud;
using static WhoPutThatThere.UiLanguage;

namespace WhoPutThatThere
{
    // 저장하기 전까지는 무대의 복제본만 바꾼다. 취소해도 라이브 모터와 방 명단은 그대로다.
    internal sealed class OutfitMenu : System.IDisposable
    {
        internal const int Width = 1100, Height = 654;
        internal static string Title => T("로봇 꾸미기", "Customize");
        private static readonly string[] Heads = { "기본", "날개", "별", "귀", "왕관", "헤드셋", "새싹", "리본" };
        private static readonly string[] Eyes = { "기본", "웃음", "집중", "놀람", "하트" };
        private static readonly string[] Suits = { "기본", "줄무늬", "번개", "구조대", "비트", "체커" };
        private static readonly string[] EnglishHeads = { "Plain", "Wings", "Star", "Ears", "Crown", "Headset", "Sprout", "Bow" };
        private static readonly string[] EnglishEyes = { "Bright", "Smile", "Focus", "Amazed", "Hearts" };
        private static readonly string[] EnglishSuits = { "Plain", "Stripes", "Bolt", "Rescue", "Beat", "Check" };
        private static readonly string[] Actions = { "인사", "환호", "꾸벅" };
        private static readonly string[] EnglishActions = { "Wave", "Cheer", "Bow" };

        private readonly SoloTrial practice;
        private readonly GUIStyle label;
        private readonly OutfitPreview preview;
        private readonly System.Random random = new System.Random();
        private byte draft;
        private string id;
        private RobotGesture gesture;
        private float start;

        internal OutfitMenu(SoloTrial solo, Font font, int color = 0)
        {
            practice = solo;
            label = new GUIStyle { font = font, richText = false, clipping = TextClipping.Clip };
            preview = new OutfitPreview(solo.Runner, color, solo.Outfit);
            Show(solo.Outfit);
        }

        private void Show(byte style)
        {
            draft = style;
            id = "NO. " + (style + 1).ToString("000") + "   /   " + RoomOutfit.Count;
            preview.Show(style);
        }

        internal bool Draw()
        {
            Panel(0, 0, Width, Height, Ink, 32);
            Panel(22, 22, 420, 610, Well, 23);
            Panel(41, 40, 113, 33, Gold, 12);
            Text(41, 31, 113, T("미리보기", "PREVIEW"), 16, Ink);
            Text(255, 31, 166, id, 17, Paper);
            if (preview.Texture)
            {
                float elapsed = Time.unscaledTime - start;
                if (elapsed >= RoomSession.GestureDuration) gesture = RobotGesture.Idle;
                if (Event.current.type == EventType.Repaint)
                    preview.Animate(gesture, gesture == RobotGesture.Idle ? Time.unscaledTime : elapsed);
                GUI.DrawTexture(new Rect(43, 76, 378, 403), preview.Texture, ScaleMode.ScaleToFit);
                if (Button(42, 489, 117, T("왼쪽", "Left"), Ink)) preview.Turn(-45);
                if (Button(169, 489, 126, T("정면", "Front"), Ink)) preview.Front();
                if (Button(305, 489, 117, T("오른쪽", "Right"), Ink)) preview.Turn(45);
                for (int i = 0; i < 3; ++i)
                {
                    var action = (RobotGesture)(i + 1);
                    if (Button(42 + i * 130, 553, 120, (English ? EnglishActions : Actions)[i],
                        gesture == action ? Gold : Ink))
                    {
                        gesture = action;
                        start = Time.unscaledTime;
                    }
                }
            }
            else Text(42, 268, 380, T("미리 보기를 사용할 수 없어요.", "Preview unavailable"), 19, Paper);

            Text(477, 26, 322, Title, 31, Gold, true);
            if (Button(805, 26, 123, T("기본형", "Default"), Well)) Show(0);
            if (Button(942, 26, 122, T("무작위", "Shuffle"), Mint))
                Show((byte)((draft + random.Next(1, RoomOutfit.Count)) % RoomOutfit.Count));

            int head = Row(103, T("머리 장식", "Headgear"), English ? EnglishHeads : Heads, RoomOutfit.Head(draft), 4);
            int eyes = Row(282, T("눈 모양", "Expression"), English ? EnglishEyes : Eyes, RoomOutfit.Eyes(draft), 5);
            int suit = Row(401, T("작업복 무늬", "Uniform"), English ? EnglishSuits : Suits, RoomOutfit.Suit(draft), 6);
            byte next = RoomOutfit.Encode(head, eyes, suit);
            if (next != draft) Show(next);

            Text(477, 505, 586, T("대기실과 레이스에서 F6 인사    F7 환호    F8 꾸벅",
                "Lobby and race      F6 Wave    F7 Cheer    F8 Bow"), 17, Muted, true);
            bool cancel = Button(477, 565, 219, T("취소", "Cancel"), Well);
            bool save = Button(712, 565, 352, T("저장하고 적용", "Save and apply"), Gold);
            if (save)
            {
                practice.ApplyOutfit(draft);
                GamePreferences.SaveOutfit(draft);
            }
            return save || cancel;
        }

        private int Row(int y, string name, string[] options, int selected, int columns)
        {
            Text(477, y - 9, 520, name, 20, Paper, true);
            int step = 600 / columns;
            for (int i = 0; i < options.Length; ++i)
                if (Button(477 + i % columns * step, y + 39 + i / columns * 62,
                    step - 12, options[i], i == selected ? Mint : Well))
                    selected = i;
            return selected;
        }

        private bool Button(int x, int y, int width, string caption, Color color)
        {
            var rect = new Rect(x, y, width, 50);
            bool hover = rect.Contains(Event.current.mousePosition);
            int top = hover && GUIUtility.hotControl != 0 ? y + 3 : y;
            Panel(x, y + 4, width, 50, Shade, 15);
            Panel(x, top, width, 50, hover ? Color.Lerp(color, Paper, .18f) : color, 15);
            Text(x, top, width, caption, width < 100 ? 16 : 18, color == Well || color == Ink ? Paper : Ink);
            if (!GUI.Button(rect, GUIContent.none, GUIStyle.none)) return false;
            practice.GetComponent<RaceAudio>()?.Select();
            return true;
        }

        private void Text(int x, int y, int width, string text, int size, Color color, bool left = false)
        {
            if (Event.current.type != EventType.Repaint) return;
            label.fontSize = size;
            label.alignment = left ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
            label.normal.textColor = color;
            GUI.Label(new Rect(x, y, width, 50), text, label);
        }

        public void Dispose() => preview.Dispose();
    }
}
