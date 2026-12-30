using UnityEngine;
using static WhoPutThatThere.MultiplayerHud;
using static WhoPutThatThere.UiLanguage;

namespace WhoPutThatThere
{
    // 저장하기 전까지는 무대의 복제본만 바꾼다. 취소해도 라이브 모터와 방 명단은 그대로다.
    internal sealed class OutfitMenu : System.IDisposable
    {
        internal const int Width = (int)RoomLayout.Width, Height = 654;
        private const int Inset = 36, Controls = 456, Content = Width - Controls - Inset;
        private const int Gap = 12;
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
        private readonly MenuFocus focus = new MenuFocus();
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
            id = English ? $"Style {style + 1} of {RoomOutfit.Count}" : $"{RoomOutfit.Count}개 중 {style + 1}번째";
            preview.Show(style);
        }

        internal bool Draw()
        {
            focus.Begin(0);
            Panel(0, 0, Width, Height, Cloud, 22);
            Panel(Inset, Inset, 384, Height - 2 * Inset, Paper, 20);
            Text(Inset, 43, 384, id, 16, Muted);
            if (preview.Texture)
            {
                float elapsed = Time.unscaledTime - start;
                if (elapsed >= RoomSession.GestureDuration) gesture = RobotGesture.Idle;
                if (Event.current.type == EventType.Repaint)
                    preview.Animate(gesture, gesture == RobotGesture.Idle ? Time.unscaledTime : elapsed);
                preview.Draw(new Rect(54, 96, 348, 372), 14);
                if (Button(54, 488, 108, T("왼쪽", "Left"), Well)) preview.Turn(-45);
                if (Button(174, 488, 108, T("정면", "Front"), Well)) preview.Front();
                if (Button(294, 488, 108, T("오른쪽", "Right"), Well)) preview.Turn(45);
                for (int i = 0; i < 3; ++i)
                {
                    var action = (RobotGesture)(i + 1);
                    if (Button(54 + i * 120, 550, 108, (English ? EnglishActions : Actions)[i],
                        gesture == action ? Mint : Well))
                    {
                        gesture = action;
                        start = Time.unscaledTime;
                    }
                }
            }
            else Text(Inset, 268, 384, T("미리 보기를 사용할 수 없어요.", "Preview unavailable"), 18, Ink);

            Text(Controls, Inset, 300, Title, 32, Ink, true);
            if (Button(780, Inset, 114, T("기본형", "Default"), Well)) Show(0);
            if (Button(906, Inset, 114, T("무작위", "Shuffle"), Well))
                Show((byte)((draft + random.Next(1, RoomOutfit.Count)) % RoomOutfit.Count));

            int head = Row(103, T("머리 장식", "Headgear"), English ? EnglishHeads : Heads, RoomOutfit.Head(draft), 4);
            int eyes = Row(282, T("눈 모양", "Expression"), English ? EnglishEyes : Eyes, RoomOutfit.Eyes(draft), 5);
            int suit = Row(401, T("작업복 무늬", "Uniform"), English ? EnglishSuits : Suits, RoomOutfit.Suit(draft), 6);
            byte next = RoomOutfit.Encode(head, eyes, suit);
            if (next != draft) Show(next);

            Text(Controls, 505, Content, T("대기실과 레이스에서 F6 인사    F7 환호    F8 꾸벅",
                "Lobby and race      F6 Wave    F7 Cheer    F8 Bow"), 16, Muted, true);
            bool cancel = Button(Controls, 568, 276, PauseText.Cancel, Well);
            bool save = Button(744, 568, 276, PauseText.Apply, Gold);
            if (save)
            {
                practice.ApplyOutfit(draft);
                GamePreferences.SaveOutfit(draft);
            }
            return save || cancel;
        }

        private int Row(int y, string name, string[] options, int selected, int columns)
        {
            Text(Controls, y, Content, name, 20, Ink, true, 32);
            // 나머지 픽셀을 열마다 나눠 마지막 항목도 오른쪽 기준선에 맞춘다.
            for (int i = 0; i < options.Length; ++i)
            {
                int column = i % columns;
                int x = column * (Content + Gap) / columns;
                int end = (column + 1) * (Content + Gap) / columns - Gap;
                if (Button(Controls + x, y + 39 + i / columns * 62, end - x,
                    options[i], i == selected ? Mint : Well))
                    selected = i;
            }
            return selected;
        }

        private bool Button(int x, int y, int width, string caption, Color color)
        {
            var rect = new Rect(x, y, width, 50);
            bool hover = rect.Contains(Event.current.mousePosition);
            bool selected = focus.Visit(rect, true);
            // 옷의 선택은 안쪽 테두리로도 구분한다. 키보드 포커스는 기존처럼 버튼 바깥에 있다.
            var fill = ControlFill(color, true, hover, GUIUtility.hotControl != 0);
            if (color == Mint)
            {
                Panel(x, y, width, 50, Teal, 11);
                Panel(x + 2, y + 2, width - 4, 46, fill, 9);
            }
            else Panel(x, y, width, 50, fill, 11);
            Text(x, y, width, caption, width < 100 ? 16 : 18, Ink);
            if (!GUI.Button(rect, GUIContent.none, GUIStyle.none) && !selected) return false;
            practice.GetComponent<RaceAudio>()?.Select();
            return true;
        }

        private void Text(int x, int y, int width, string text, int size, Color color, bool left = false, int height = 50)
        {
            if (Event.current.type != EventType.Repaint) return;
            label.fontSize = size;
            label.alignment = left ? TextAnchor.MiddleLeft : TextAnchor.MiddleCenter;
            label.normal.textColor = color;
            UiLabel.Draw(new Rect(x, y, width, height), text, label);
        }

        public void Dispose() => preview.Dispose();
    }
}
