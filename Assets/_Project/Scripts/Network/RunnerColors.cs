using UnityEngine;

namespace WhoPutThatThere
{
    public static class RunnerColors
    {
        // 방에서는 인덱스만 교환한다. 로봇의 안전모, 대기실과 관전 표시가 같은 색을 쓴다.
        private static readonly Color32[] Palette =
        {
            new Color32(255, 103, 61, 255),
            new Color32(255, 188, 44, 255),
            new Color32(223, 239, 62, 255),
            new Color32(140, 235, 87, 255),
            new Color32(45, 186, 100, 255),
            new Color32(67, 248, 190, 255),
            new Color32(9, 168, 175, 255),
            new Color32(85, 219, 255, 255),
            new Color32(57, 145, 252, 255),
            new Color32(98, 93, 245, 255),
            new Color32(177, 97, 251, 255),
            new Color32(218, 165, 254, 255),
            new Color32(252, 86, 191, 255),
            new Color32(255, 153, 157, 255),
            new Color32(235, 48, 81, 255),
            new Color32(255, 253, 239, 255)
        };

        public static Color Get(int index) => Palette[(uint)index < Palette.Length ? index : 0];
    }
}
