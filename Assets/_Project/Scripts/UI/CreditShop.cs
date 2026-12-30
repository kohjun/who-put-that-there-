using UnityEngine;
using static WhoPutThatThere.MultiplayerHud;

namespace WhoPutThatThere
{
    internal sealed partial class BuildHud
    {
        private static readonly Color Disabled = new Color32(147, 164, 192, 255);
        private readonly string[] priceTags = new string[DeviceSpec.Count];
        private int credits = -1, allowance;
        private string balance, product, purchase;

        private string Balance()
        {
            if (credits != build.Local.Credits || allowance != build.Room.Options.Credits)
            {
                credits = build.Local.Credits;
                allowance = build.Room.Options.Credits;
                balance = UiLanguage.English ? $"Build coins   {credits} / {allowance}" : $"남은 설치 코인   {credits} / {allowance}";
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
                purchase = UiLanguage.English ? $"{name}   ·   {RoomSession.DeviceCost(build.Kind)} coins   |   {credits} / {allowance} left" :
                    $"{name}   ·   {RoomSession.DeviceCost(build.Kind)}코인   |   잔액 {credits} / {allowance}";
            }
            return purchase;
        }

        private void DrawWallet(float center)
        {
            Text(center - 240, 23, 480, 31, Balance(), 20, Gold);
            float pitch = Mathf.Min(44, 310f / allowance);
            for (int i = 0; i < allowance; ++i)
                Box(center + (i - allowance * .5f) * pitch + 2, 61, pitch - 4, 12,
                    i < credits ? Gold : MultiplayerHud.Well, 6);
        }

        private int DrawShop()
        {
            Box(0, 0, w, h, Shade, 0);
            var shelf = build.Shelf;
            float left = w / 2 - 442, top = h / 2 - 205;
            for (int i = 0; i < BuildText.Groups.Length; ++i)
                if (Chip(left + i * 166, top - 54, 156, 42, BuildText.Groups[i],
                    shelf.Group == (ShopGroup)i ? Mint : MultiplayerHud.Well))
                    build.FilterShop((ShopGroup)i, shelf.AffordableOnly);
            if (Chip(left + 664, top - 54, 220, 42, shelf.AffordableOnly ? UiLanguage.T("구매 가능만  ·  켬", "Affordable only   ·   On") : UiLanguage.T("구매 가능만  ·  끔", "Affordable only   ·   Off"),
                shelf.AffordableOnly ? Gold : MultiplayerHud.Well))
                build.FilterShop(shelf.Group, !shelf.AffordableOnly);

            if (shelf.Count == 0)
            {
                Box(left + 107, top + 130, 670, 160, Ink, 22);
                Text(left + 117, top + 146, 650, 53, BuildText.EmptyGroup, 20, Paper);
                if (Chip(w / 2 - 115, top + 212, 230, 50, UiLanguage.T("전체 장치 보기", "All devices"), Mint))
                    build.FilterShop(ShopGroup.All, false);
            }
            int choice = -1;
            for (int i = 0; i < BuildController.ShopSize; ++i)
            {
                int index = shelf.Index(build.ShopPage, i);
                if (index < 0) break;
                var kind = build.Local.Cards[index];
                if (DrawProduct(left + i % 3 * 299, top + i / 3 * 151, i, kind)) choice = index;
            }
            if (shelf.PageCount > 1)
            {
                if (Chip(w / 2 - 592, top + 187, 132, 65, UiLanguage.T("이전  [", "Prev  ["), MultiplayerHud.Well)) build.TurnPage(-1);
                if (Chip(w / 2 + 460, top + 187, 132, 65, UiLanguage.T("다음  ]", "Next  ]"), Mint)) build.TurnPage(1);
                for (int i = 0; i < shelf.PageCount; ++i)
                    Box(w / 2 + (i - shelf.PageCount * .5f) * 36 + 3, top + 455, 30, 8,
                        i == build.ShopPage ? Gold : MultiplayerHud.Well, 4);
            }
            bool warning = Time.unscaledTime < denialUntil;
            Box(w / 2 - 550, top + 479, 1100, 45, warning ? Red : Ink, 18);
            Text(w / 2 - 550, top + 479, 1100, 45, warning ? denial : BuildText.ShopTip, 17, warning ? Ink : Paper);
            return choice;
        }

        private bool DrawProduct(float x, float y, int slot, DeviceKind kind)
        {
            int price = RoomSession.DeviceCost(kind);
            bool enabled = price <= build.Local.Credits;
            var rect = new Rect(x, y, 286, 140);
            bool over = rect.Contains(Event.current.mousePosition);
            bool hover = enabled && over;
            var accent = !enabled ? Disabled : hover ? Gold : Mint;
            if (over && !enabled) accent = Red;
            if (over) Box(x - 2, y - 2, 290, 144, accent, 16);
            Box(x, y, 286, 140, ControlFill(Ink, true, hover, GUIUtility.hotControl != 0), 14);
            DeviceIcons.Draw(new Rect(x + 28, y + 5, 78, 78), kind, enabled);
            Text(x + 4, y + 8, 26, 26, BuildText.ShopKeys[slot], 16, Muted);
            Text(x + 108, y + 11, 171, 32, BuildText.Names[(int)kind], 19, enabled ? Paper : Disabled);
            priceTags[(int)kind] ??= english ? $"{price} coins" : $"{price} 코인";
            Text(x + 110, y + 49, 67, 27, priceTags[(int)kind], 16, accent);
            Text(x + 178, y + 49, 101, 27, DeviceShelf.NeedsGap(kind) ? BuildText.Gap : BuildText.Deck, 14, Muted);
            bool denied = over && !enabled;
            Text(x + 6, y + 78, 274, 44, denied ? BuildText.TooExpensive : BuildText.Descriptions[(int)kind],
                15, denied ? Red : enabled ? Paper : Disabled);
            if (hover)
            {
                float step = 204f / Mathf.Max(1, build.Room.Options.Credits);
                for (int i = 0; i < build.Local.Credits; ++i)
                    Box(x + 41 + i * step, y + 125, step - 2, 6, i < build.Local.Credits - price ? Mint : Gold, 3);
            }
            if (!GUI.Button(rect, GUIContent.none, GUIStyle.none)) return false;
            if (!enabled) ShowNotice(BuildText.TooExpensive);
            return enabled;
        }
    }
}
