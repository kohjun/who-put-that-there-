using System;

namespace WhoPutThatThere
{
    internal enum ShopGroup { All, Travel, Floor, Attack }

    // 화면의 칸 번호를 호스트가 지급한 카드의 인덱스로 변환한다. 승인 시 잔액이 바뀌면 목록을 다시 계산한다.
    internal sealed class DeviceShelf
    {
        internal const int PageSize = 9;
        internal ShopGroup Group { get; private set; }
        internal bool AffordableOnly { get; private set; }
        internal int Count { get; private set; }
        internal int PageCount => Math.Max(1, (Count + PageSize - 1) / PageSize);
        private readonly int[] indices = new int[DeviceSpec.Count];
        private DeviceKind[] deal;
        private int balance;

        internal static ShopGroup GroupOf(DeviceKind kind) => kind switch
        {
            DeviceKind.MovingPlatform or DeviceKind.TeleportPortal or DeviceKind.JumpPad or DeviceKind.SpeedPad
                or DeviceKind.Conveyor or DeviceKind.Fan or DeviceKind.Turntable => ShopGroup.Travel,
            DeviceKind.FakeFloor or DeviceKind.IceFloor or DeviceKind.ElectricFloor or DeviceKind.Banana
                or DeviceKind.BlinkPlatform or DeviceKind.Lava or DeviceKind.StickyFloor or DeviceKind.Mine => ShopGroup.Floor,
            DeviceKind.RotatingHammer or DeviceKind.Cannon or DeviceKind.Pendulum or DeviceKind.Punch or DeviceKind.Crusher
                or DeviceKind.BlackHole or DeviceKind.Laser or DeviceKind.Saw or DeviceKind.Bumper or DeviceKind.MovingWall =>
                ShopGroup.Attack,
            _ => throw new ArgumentOutOfRangeException(nameof(kind))
        };

        internal static bool NeedsGap(DeviceKind kind) =>
            kind == DeviceKind.MovingPlatform || kind == DeviceKind.FakeFloor || kind == DeviceKind.BlinkPlatform;

        internal void Refresh(DeviceKind[] cards, int credits, ShopGroup group, bool affordableOnly)
        {
            if (deal == cards && balance == credits && group == Group && affordableOnly == AffordableOnly) return;
            deal = cards;
            balance = credits;
            Group = group;
            AffordableOnly = affordableOnly;
            Count = 0;
            for (int i = 0; i < cards.Length; ++i)
            {
                DeviceKind kind = cards[i];
                if (group != ShopGroup.All && group != GroupOf(kind)) continue;
                if (affordableOnly && RoomSession.DeviceCost(kind) > credits) continue;
                indices[Count++] = i;
            }
        }

        internal int Index(int page, int key)
        {
            if ((uint)key >= PageSize || (uint)page >= PageCount) return -1;
            int slot = page * PageSize + key;
            return slot < Count ? indices[slot] : -1;
        }
    }
}
