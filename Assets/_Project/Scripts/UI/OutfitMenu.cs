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
        private static readonly string[] Sets = { "직접 조합", "조종사", "복어", "기관사" };
        private static readonly string[] EnglishSets = { "Custom", "Pilot", "Pufferfish", "Conductor" };
        private static readonly string[] Actions = { "F6  인사", "F7  환호", "F8  꾸벅" };
        private static readonly string[] EnglishActions = { "F6  Wave", "F7  Cheer", "F8  Bow" };

        private readonly SoloTrial practice;
        private readonly GUIStyle label;
        private readonly OutfitPreview preview;
        private readonly System.Random random = new System.Random();
        private byte draft, custom;
        private readonly ToyControls buttonArt = new ToyControls();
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
            if (style < RoomOutfit.CombinationCount) custom = style;
            id = English ? $"Style {style + 1} of {RoomOutfit.Count}" : $"{RoomOutfit.Count}개 중 {style + 1}번째";
            preview.Show(style);
        }

        internal bool Draw()
        {
            focus.Begin(0);
            ToyUi.Window(0, 0, Width, Height);
            ToyUi.Gauge(Inset, Inset, 384, Height - 2 * Inset, Paper, 20);
            Text(Controls + 174, Inset, 136, id, 16, Muted);
            if (preview.Texture)
            {
                if (Event.current.type == EventType.Repaint)
                {
                    var key = RobotAct.Key();
                    if (key != RobotGesture.Idle) Play(key);
                }
                float elapsed = Time.unscaledTime - start;
                float duration = gesture == RobotGesture.Victory ? RobotAct.VictoryDuration :
                    gesture == RobotGesture.Defeat ? RobotAct.DefeatDuration : RoomSession.GestureDuration;
                if (elapsed >= duration) gesture = RobotGesture.Idle;
                if (Event.current.type == EventType.Repaint)
                    preview.Animate(gesture, gesture == RobotGesture.Idle ? Time.unscaledTime : elapsed);
                var area = new Rect(54, 48, 348, 372);
                preview.Draw(area, 14);
                if (Button(54, 430, 108, T("왼쪽", "Left"), Well)) preview.Turn(-45);
                if (Button(174, 430, 108, T("정면", "Front"), Well)) preview.Front();
                if (Button(294, 430, 108, T("오른쪽", "Right"), Well)) preview.Turn(45);
                for (int i = 0; i < 3; ++i)
                {
                    var action = (RobotGesture)(i + 1);
                    if (Button(54 + i * 120, 490, 108, (English ? EnglishActions : Actions)[i],
                        gesture == action ? Mint : Well)) Play(action);
                }
                if (Button(54, 550, 168, T("승리 동작", "Victory"),
                    gesture == RobotGesture.Victory ? Mint : Well)) Play(RobotGesture.Victory);
                if (Button(234, 550, 168, T("실패 동작", "Defeat"),
                    gesture == RobotGesture.Defeat ? Mint : Well)) Play(RobotGesture.Defeat);
            }
            else Text(Inset, 268, 384, T("미리 보기를 사용할 수 없어요.", "Preview unavailable"), 18, Ink);

            Text(Controls, Inset, 170, Title, 32, Ink, true);
            if (Button(780, Inset, 114, T("기본형", "Default"), Well)) Show(0);
            if (Button(906, Inset, 114, T("무작위", "Shuffle"), Well))
                Show((byte)((draft + random.Next(1, RoomOutfit.Count)) % RoomOutfit.Count));

            int head = Row(94, T("머리 장식", "Headgear"), English ? EnglishHeads : Heads, RoomOutfit.Head(draft), 4);
            int eyes = Row(257, T("눈 모양", "Expression"), English ? EnglishEyes : Eyes, RoomOutfit.Eyes(draft), 5);
            int suit = Row(358, T("작업복 무늬", "Uniform"), English ? EnglishSuits : Suits, RoomOutfit.Suit(draft), 6);
            int set = Row(459, T("의상 세트", "Outfit sets"), English ? EnglishSets : Sets, RoomOutfit.SetIndex(draft) + 1, 4) - 1;
            byte next = Choose(draft, custom, head, eyes, suit, set);
            if (next != draft) Show(next);

            bool cancel = Button(Controls, 568, 276, PauseText.Cancel, Well);
            bool save = Button(744, 568, 276, PauseText.Apply, Gold);
            if (save)
            {
                practice.ApplyOutfit(draft);
                GamePreferences.SaveOutfit(draft);
            }
            return save || cancel;
        }

        private void Play(RobotGesture value)
        {
            gesture = value;
            start = Time.unscaledTime;
        }

        // 세트에서 눈만 바꿀 수 있다. 머리나 작업복을 따로 누르면 기존 조합에서 그 부분만 바꾼다.
        internal static byte Choose(byte shown, byte custom, int head, int eyes, int suit, int set)
        {
            if (set >= 0 && (set != RoomOutfit.SetIndex(shown) ||
                head == RoomOutfit.Head(shown) && suit == RoomOutfit.Suit(shown)))
                return RoomOutfit.Collection(set, eyes);
            if (head >= RoomOutfit.HeadCount) head = RoomOutfit.Head(custom);
            if (suit >= RoomOutfit.SuitCount) suit = RoomOutfit.Suit(custom);
            return RoomOutfit.Encode(head, eyes, suit);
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
            bool selected = focus.Visit(rect, true);
            buttonArt.Button(rect, color, true, focus.IsFocused(rect), selected);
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
