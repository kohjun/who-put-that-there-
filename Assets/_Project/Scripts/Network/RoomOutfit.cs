using System;

namespace WhoPutThatThere
{
    // 저장된 0~239번은 그대로 둔다. 240~254는 머리와 작업복이 한 쌍인 세트이며 255는 잘못된 값이다.
    public static class RoomOutfit
    {
        public const int HeadCount = 8, EyeCount = 5, SuitCount = 6;
        public const int CombinationCount = HeadCount * EyeCount * SuitCount;
        public const int SetCount = 3;
        public const int Count = CombinationCount + SetCount * EyeCount;

        public static bool IsValid(int style) => (uint)style < Count;
        public static int SetIndex(byte style) => style >= CombinationCount && IsValid(style)
            ? (style - CombinationCount) / EyeCount : -1;
        public static int Head(byte style) => style >= CombinationCount ? HeadCount + SetIndex(style)
            : style < 72 ? style % 4 + (style < 36 ? 0 : 4) : style % 8;
        public static int Eyes(byte style) => style >= CombinationCount ? (style - CombinationCount) % EyeCount
            : style < 72 ? style / 4 % 3 : style < 120 ? 3 + (style - 72) / 8 % 2 : style / 8 % 5;
        public static int Suit(byte style) => style >= CombinationCount ? SuitCount + SetIndex(style)
            : style < 72 ? style / 12 % 3 : style < 120 ? (style - 72) / 16 : style / 40;

        public static byte Collection(int set, int eyes)
        {
            if ((uint)set >= SetCount || (uint)eyes >= EyeCount) throw new ArgumentOutOfRangeException();
            return (byte)(CombinationCount + set * EyeCount + eyes);
        }

        public static byte Encode(int head, int eyes, int suit)
        {
            if (head >= HeadCount && suit >= SuitCount && head - HeadCount == suit - SuitCount)
                return Collection(head - HeadCount, eyes);
            if ((uint)head >= HeadCount || (uint)eyes >= EyeCount || (uint)suit >= SuitCount)
                throw new ArgumentOutOfRangeException();
            if (suit >= 3) return (byte)(head + 8 * (eyes + 5 * suit));
            if (eyes >= 3) return (byte)(72 + head + 8 * (eyes - 3 + 2 * suit));
            return (byte)(36 * (head / 4) + head % 4 + 4 * (eyes + 3 * suit));
        }
    }
}
