using UnityEngine;

namespace WhoPutThatThere
{
    // 번역은 표시 직전에 선택한다. 사용자 이름, 맵 코드, 저장된 코스 이름은 그대로 둔다.
    internal static class UiLanguage
    {
        private const string Key = "WhoPutThatThere.English";
        internal static bool English { get; set; }
        internal static string T(string korean, string english) => English ? english : korean;
        internal static void Load() => English = PlayerPrefs.GetInt(Key, 0) == 1;
        internal static void Save() => PlayerPrefs.SetInt(Key, English ? 1 : 0);
    }
}
