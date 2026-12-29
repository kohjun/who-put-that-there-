using UnityEngine;
using static WhoPutThatThere.MultiplayerHud;

namespace WhoPutThatThere
{
    // 타이틀·싱글 일시정지·방 입장 화면에서 같은 편집기를 쓴다. 취소하면 원본은 바뀌지 않는다.
    internal sealed class OutfitMenu : System.IDisposable
    {
        internal const int Width = 980, Height = 562;
        internal const string Title = "로봇 꾸미기";
        private static readonly string[] Heads = { "기본", "날개", "별", "귀" };
        private static readonly string[] Eyes = { "기본", "웃음", "집중" };
        private static readonly string[] Suits = { "기본", "줄무늬", "번개" };

        private readonly SoloTrial practice;
        private readonly GUIStyle label;
        private readonly OutfitPreview preview;
        private byte draft;

        internal OutfitMenu(SoloTrial solo, Font font, int color = 0)
        {
            practice = solo;
            label = new GUIStyle { font = font, richText = false };
            draft = solo.Outfit;
            preview = new OutfitPreview(solo.Runner, color, draft);
        }

        internal bool Draw()
        {
            Panel(0, 0, Width, Height, Ink, 32);
            Panel(24, 24, 402, 514, Well, 24);
            if (preview.Texture)
            {
                GUI.DrawTexture(new Rect(33, 33, 384, 410), preview.Texture, ScaleMode.ScaleToFit);
                if (Button(44, 461, 109, "왼쪽", Ink)) preview.Turn(-45);
                if (Button(164, 461, 122, "정면", Ink)) preview.Front();
                if (Button(297, 461, 109, "오른쪽", Ink)) preview.Turn(45);
            }
            else Text(44, 244, 362, "미리 보기를 사용할 수 없어요.", 19, Paper);

            Text(464, 38, 460, Title, 32, Gold, true);
            int head = Row(110, "머리 장식", Heads, RoomOutfit.Head(draft));
            int eyes = Row(220, "눈 모양", Eyes, RoomOutfit.Eyes(draft));
            int suit = Row(330, "작업복 무늬", Suits, RoomOutfit.Suit(draft));
            byte next = RoomOutfit.Encode(head, eyes, suit);
            if (next != draft)
            {
                draft = next;
                preview.Show(draft);
            }

            bool cancel = Button(464, 461, 210, "취소", Well);
            bool save = Button(688, 461, 246, "저장하고 적용", Gold);
            if (save)
            {
                practice.ApplyOutfit(draft);
                GamePreferences.SaveOutfit(draft);
            }
            return save || cancel;
        }

        private int Row(int y, string name, string[] options, int selected)
        {
            Text(464, y - 7, 470, name, 19, Paper, true);
            int width = 480 / options.Length - 10;
            for (int i = 0; i < options.Length; ++i)
                if (Button(464 + i * (width + 10), y + 34, width, options[i], i == selected ? Mint : Well))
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
            Text(x, top, width, caption, 19, color == Well || color == Ink ? Paper : Ink);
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
