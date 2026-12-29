using System;

namespace WhoPutThatThere
{
    // 기존 저장 슬롯 0~35는 고정한다. 새 모자, 눈, 작업복 순으로 한 바이트의 나머지를 채운다.
    public static class RoomOutfit
    {
        public const int HeadCount = 8, EyeCount = 5, SuitCount = 6;
        public const int Count = HeadCount * EyeCount * SuitCount;

        public static bool IsValid(int style) => (uint)style < Count;
        public static int Head(byte style) => style < 72 ? style % 4 + (style < 36 ? 0 : 4) : style % 8;
        public static int Eyes(byte style) => style < 72 ? style / 4 % 3
            : style < 120 ? 3 + (style - 72) / 8 % 2 : style / 8 % 5;
        public static int Suit(byte style) => style < 72 ? style / 12 % 3
            : style < 120 ? (style - 72) / 16 : style / 40;

        public static byte Encode(int head, int eyes, int suit)
        {
            if ((uint)head >= HeadCount || (uint)eyes >= EyeCount || (uint)suit >= SuitCount)
                throw new ArgumentOutOfRangeException();
            if (suit >= 3) return (byte)(head + 8 * (eyes + 5 * suit));
            if (eyes >= 3) return (byte)(72 + head + 8 * (eyes - 3 + 2 * suit));
            return (byte)(36 * (head / 4) + head % 4 + 4 * (eyes + 3 * suit));
        }
    }
}
