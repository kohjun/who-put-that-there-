using UnityEngine;

namespace WhoPutThatThere
{
    internal sealed partial class BuildHud
    {
        private static readonly Color Disabled = new Color32(147, 164, 192, 255);
        private readonly string[] priceTags = new string[DeviceSpec.Count];
        private int credits = -1;
        private string balance, product, purchase;

        private string Balance()
        {
            if (credits != build.Local.Credits)
            {
                credits = build.Local.Credits;
                balance = $"남은 크레딧   {credits} / {build.Room.Options.Credits}";
                product = null;
            }
            return balance;
        }

        private string PurchaseLabel(string name)
        {
            Balance();
            if (product != name)
            {
                product = name;
                purchase = $"{name}   ·   {RoomSession.DeviceCost(build.Kind)} 사용   |   {balance}";
            }
            return purchase;
        }

        // 열두 장치를 한 화면에 모두 보여 준다. 잔액은 서버 승인 결과만 읽는다.
        private int DrawShop()
        {
            Box(0, 0, w, h, Shade, 0);
            int choice = -1;
            var cards = build.Local.Cards;
            float top = h / 2 - 248;
            for (int i = 0; i < cards.Length; ++i)
            {
                var kind = cards[i];
                int price = RoomSession.DeviceCost(kind);
                bool enabled = price <= build.Local.Credits;
                float x = w / 2 - 590 + i % 4 * 298;
                float y = top + i / 4 * 169;
                var rect = new Rect(x, y, 286, 157);
                bool hover = enabled && rect.Contains(Event.current.mousePosition);
                var accent = !enabled ? Disabled : hover ? Gold : Mint;
                if (hover) y -= 4;
                Box(x, y + 4, 286, 157, Shade, 20);
                Box(x, y, 286, 157, accent, 20);
                Box(x + 3, y + 3, 280, 151, Ink, 17);
                Box(x + 12, y + 12, 30, 30, accent, 10);
                Text(x + 12, y + 12, 30, 30, BuildText.ShopKeys[i], 16, Ink);
                if (Event.current.type == EventType.Repaint) DrawIcon(x + 88, y + 47, kind);
                Text(x + 132, y + 13, 148, 32, BuildText.Names[(int)kind], 18, enabled ? Paper : Disabled);
                priceTags[i] ??= $"{price} 크레딧";
                Box(x + 148, y + 49, 116, 29, accent, 13);
                Text(x + 148, y + 49, 116, 29, priceTags[i], 16, Ink);
                Text(x + 5, y + 89, 276, 57, BuildText.Descriptions[(int)kind], 15, enabled ? Paper : Disabled);
                if (GUI.Button(rect, GUIContent.none, GUIStyle.none)) choice = i;
            }
            bool warning = Time.unscaledTime < denialUntil;
            Box(w / 2 - 550, top + 523, 1100, 45, warning ? Red : Ink, 18);
            Text(w / 2 - 550, top + 523, 1100, 45, warning ? denial : BuildText.ShopTip, 17, warning ? Ink : Paper);
            return choice;
        }
    }
}
