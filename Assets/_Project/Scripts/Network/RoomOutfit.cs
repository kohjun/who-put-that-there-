using System;

namespace WhoPutThatThere
{
    // 선택한 세 부위를 명단에만 한 바이트로 실어 보낸다. 경기 중에는 바뀌지 않는다.
    public static class RoomOutfit
    {
        public const int HeadCount = 4, EyeCount = 3, SuitCount = 3;
        public const int Count = HeadCount * EyeCount * SuitCount;

        public static bool IsValid(int style) => (uint)style < Count;
        public static int Head(byte style) => style % HeadCount;
        public static int Eyes(byte style) => style / HeadCount % EyeCount;
        public static int Suit(byte style) => style / (HeadCount * EyeCount);

        public static byte Encode(int head, int eyes, int suit)
        {
            if ((uint)head >= HeadCount || (uint)eyes >= EyeCount || (uint)suit >= SuitCount)
                throw new ArgumentOutOfRangeException();
            return (byte)(head + HeadCount * (eyes + EyeCount * suit));
        }
    }
}
