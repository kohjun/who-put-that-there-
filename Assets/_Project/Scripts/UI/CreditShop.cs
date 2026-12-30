using UnityEngine;
using static WhoPutThatThere.MultiplayerHud;

namespace WhoPutThatThere
{
    internal sealed partial class BuildHud
    {
        // 카드 인덱스와 클릭 위치는 필터, 가격, 언어와 관계없이 고정한다.
        internal readonly struct ShopLayout
        {
            internal readonly float X, Y;
            internal ShopLayout(float width, float height)
            {
                X = (width - RoomLayout.Width) * .5f;
                Y = (height - RoomLayout.Height) * .5f;
            }

            internal Rect Category(int index) => new Rect(X + 36 + index * 182, Y + 90, 172, 42);
            internal Rect Filter => new Rect(X + 776, Y + 90, 244, 42);
            internal Rect Card(int slot) => new Rect(X + 36 + slot % 3 * 332, Y + 148 + slot / 3 * 148, 320, 136);
            internal Rect Previous => new Rect(X + 36, Y + 603, 128, 48);
            internal Rect Next => new Rect(X + 290, Y + 603, 128, 48);
            internal Rect Done => new Rect(X + 844, Y + 21, 176, 52);
        }

        private DeviceDisplay display;
        private int hotModel = -1;

        internal void PrepareDisplay()
        {
            display ??= new DeviceDisplay();
            display.Prepare(build, hotModel, Time.unscaledTime);
        }

        internal void ReleaseDisplay()
        {
            display?.Dispose();
            display = null;
            hotModel = -1;
        }

        // 카메라 준비 전과 페이지 전환 프레임에는 원래 장치 그림을 사용한다.
        private void Model(Rect rect, int slot, DeviceKind kind, bool enabled, bool hover)
        {
            if (hover) hotModel = slot;
            ToyUi.Paint(rect, enabled ? ShelfColor(kind) : Cloud, 15);
            if (display == null || !display.Draw(rect, slot, kind)) DeviceIcons.Draw(rect, kind, enabled);
        }

        private readonly string[] priceTags = new string[DeviceSpec.Count];
        private int credits = -1, allowance, previewPrice, lastPreview = -1;
        private int pageNumber = -1, pages;
        private string balance, product, purchase, previewBalance, pageCaption;

        private string Balance()
        {
            if (credits != build.Local.Credits || allowance != build.Room.Options.Credits)
            {
                credits = build.Local.Credits;
                allowance = build.Room.Options.Credits;
                balance = english ? $"Build coins   {credits} of {allowance}" : $"설치 코인   {allowance}개 중 {credits}개";
                product = null;
                lastPreview = -1;
            }
            return balance;
        }

        private string PurchaseLabel(string name)
        {
            Balance();
            if (product != name)
            {
                product = name;
                purchase = english ? $"{name}    {RoomSession.DeviceCost(build.Kind)} coins    {credits} left" :
                    $"{name}    가격 {RoomSession.DeviceCost(build.Kind)}코인    잔액 {credits}코인";
            }
            return purchase;
        }

        private void DrawWallet(float x, float y)
        {
            ToyMarks.Coin(x - 21, y + 15, 13);
            Text(x, y, 190, 30, Balance(), 18, Ink, TextAnchor.MiddleLeft);
            if (lastPreview != previewPrice)
            {
                lastPreview = previewPrice;
                int after = credits - previewPrice;
                previewBalance = previewPrice == 0 ? null : after >= 0 ?
                    (english ? $"{after} after placing" : $"설치 후 {after}개") :
                    (english ? $"Need {-after} more" : $"{-after}개 부족");
            }
            Text(x + 192, y, 152, 30, previewBalance, 18, previewPrice > credits ? Danger : Teal, TextAnchor.MiddleRight);
            // 장치별 작은 잔액 막대 대신 지갑에서 현재 수량과 설치할 때 쓰는 수량을 함께 보여 준다.
            float pitch = 350f / allowance;
            for (int i = 0; i < allowance; ++i)
                ToyUi.Gauge(x + i * pitch, y + 38, pitch - 6, 11,
                    i >= credits ? Well : i < credits - previewPrice ? Mint : Gold, 5, buttonArt);
        }

        private bool DrawShopHeader(int seconds)
        {
            var layout = new ShopLayout(w, h);
            float x = layout.X, y = layout.Y;
            Text(x + 36, y + 10, 250, 42, BuildText.Shop, 32, Ink, TextAnchor.MiddleLeft);
            Text(x + 36, y + 52, 250, 26, progress, 16, Muted, TextAnchor.MiddleLeft);
            DrawWallet(x + 315, y + 20);
            ToyMarks.Timer(new Rect(x + 689, y + 27, 39, 39));
            Text(x + 730, y + 21, 94, 52, timer, 24, seconds <= 5 ? Danger : Ink, TextAnchor.MiddleRight);
            var done = layout.Done;
            return Chip(done.x, done.y, done.width, done.height, BuildText.Done, Gold, true, 20);
        }

        private int DrawShop()
        {
            var layout = new ShopLayout(w, h);
            Box(0, 0, w, h, Shade, 0);
            ToyUi.Window(layout.X, layout.Y, RoomLayout.Width, RoomLayout.Height, buttonArt);
            var shelf = build.Shelf;
            // 카테고리 변경과 페이지 이동의 소리는 단축키와 같은 BuildController에서 한 번만 낸다.
            bool Action(Rect r, string name, bool selected = false, bool active = true) =>
                Chip(r.x, r.y, r.width, r.height, name, selected ? Mint : Well, active, 18, false);
            for (int i = 0; i < BuildText.Groups.Length; ++i)
                if (Action(layout.Category(i), BuildText.Groups[i], shelf.Group == (ShopGroup)i))
                    build.FilterShop((ShopGroup)i, shelf.AffordableOnly);
            if (Action(layout.Filter, BuildText.Affordable(shelf.AffordableOnly), shelf.AffordableOnly))
                build.FilterShop(shelf.Group, !shelf.AffordableOnly);

            previewPrice = 0;
            if (shelf.Count == 0)
            {
                Text(layout.X + 36, layout.Y + 286, RoomLayout.Width - 72, 54, BuildText.EmptyGroup, 20, Ink);
                if (Action(new Rect(w / 2 - 115, layout.Y + 358, 230, 50), BuildText.ShowAll))
                    build.FilterShop(ShopGroup.All, false);
            }
            int choice = -1;
            for (int i = 0; i < BuildController.ShopSize; ++i)
            {
                int index = shelf.Index(build.ShopPage, i);
                if (index < 0) break;
                if (DrawProduct(layout.Card(i), i, build.Local.Cards[index])) choice = index;
            }

            if (Action(layout.Previous, BuildText.Previous, active: shelf.PageCount > 1)) build.TurnPage(-1);
            if (Action(layout.Next, BuildText.Next, active: shelf.PageCount > 1)) build.TurnPage(1);
            if (pageNumber != build.ShopPage || pages != shelf.PageCount)
            {
                pageNumber = build.ShopPage;
                pages = shelf.PageCount;
                pageCaption = BuildText.Page(pageNumber + 1, pages);
            }
            Text(layout.X + 164, layout.Y + 603, 126, 48, pageCaption, 16, Muted);
            bool warning = Time.unscaledTime < denialUntil;
            Text(layout.X + 440, layout.Y + 598, 580, 28, warning ? denial : BuildText.ShopTip,
                16, warning ? Danger : Ink, TextAnchor.MiddleRight);
            Text(layout.X + 440, layout.Y + 628, 580, 26, build.Room.IsHost ? BuildText.Host : BuildText.Guest,
                16, Muted, TextAnchor.MiddleRight);
            return choice;
        }

        // 이동, 바닥, 공격 장치를 아이콘 배경색으로도 구분한다.
        private static Color ShelfColor(DeviceKind kind) => DeviceShelf.GroupOf(kind) switch
        {
            ShopGroup.Travel => new Color32(201, 255, 240, 255),
            ShopGroup.Floor => new Color32(229, 224, 255, 255),
            _ => new Color32(255, 225, 211, 255)
        };

        private bool DrawProduct(Rect rect, int slot, DeviceKind kind)
        {
            int price = RoomSession.DeviceCost(kind);
            bool enabled = price <= build.Local.Credits;
            bool hover = rect.Contains(Event.current.mousePosition);
            if (hover) previewPrice = price;
            float x = rect.x, y = rect.y;
            buttonArt.Button(rect, Paper, enabled);
            Model(new Rect(x + 10, y + 12, 108, 108), slot, kind, enabled, hover);
            Text(x + 128, y + 9, 150, 32, BuildText.Names[(int)kind], 20, enabled ? Ink : Muted, TextAnchor.MiddleLeft);
            ToyUi.Paint(new Rect(x + 282, y + 11, 27, 27), hover && enabled ? Gold : Cloud, 7);
            Text(x + 282, y + 11, 27, 27, BuildText.ShopKeys[slot], 16, Ink);
            Text(x + 128, y + 42, 180, 44, BuildText.CardHints[(int)kind], 16,
                enabled ? Ink : Muted, TextAnchor.MiddleLeft);
            priceTags[(int)kind] ??= english ? $"{price} coins" : $"{price}코인";
            ToyMarks.Coin(x + 139, y + 107, 11);
            Text(x + 155, y + 92, 63, 29, priceTags[(int)kind], 18, enabled ? Teal : Danger, TextAnchor.MiddleLeft);
            Text(x + 219, y + 92, 87, 29, DeviceShelf.NeedsGap(kind) ? BuildText.Gap : BuildText.Deck,
                16, Muted, TextAnchor.MiddleRight);
            if (!GUI.Button(rect, GUIContent.none, GUIStyle.none)) return false;
            if (!enabled) ShowNotice(BuildText.TooExpensive);
            return enabled;
        }
    }
}
