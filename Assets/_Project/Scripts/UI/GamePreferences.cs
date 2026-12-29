using System.Collections.Generic;
using UnityEngine;

namespace WhoPutThatThere
{
    // 저장된 화면 모드가 새 모니터에서 사라지면 현재 창의 크기를 그대로 사용한다.
    internal sealed class GamePreferences
    {
        private const string Prefix = "WhoPutThatThere.";
        internal static byte LoadOutfit()
        {
            int style = PlayerPrefs.GetInt(Prefix + "Outfit", 0);
            return RoomOutfit.IsValid(style) ? (byte)style : (byte)0;
        }

        internal static void SaveOutfit(byte style)
        {
            if (!RoomOutfit.IsValid(style)) return;
            PlayerPrefs.SetInt(Prefix + "Outfit", style);
            PlayerPrefs.Save();
        }

        internal float Sensitivity, Volume;
        internal bool InvertY, Fullscreen;
        internal readonly List<Vector2Int> Sizes = new List<Vector2Int>();
        internal int Size;

        internal void ReadCurrent(RaceCamera camera)
        {
            Sensitivity = camera.Sensitivity;
            InvertY = camera.InvertY;
            Volume = AudioListener.volume;
            Fullscreen = Screen.fullScreen;
            Sizes.Clear();
            var current = new Vector2Int(Screen.width, Screen.height);
            Sizes.Add(current);
            if (!Application.isEditor)
            {
                foreach (var mode in Screen.resolutions)
                {
                    var size = new Vector2Int(mode.width, mode.height);
                    if (mode.width >= 800 && mode.height >= 600 && !Sizes.Contains(size)) Sizes.Add(size);
                }
                // 창 모드와 테두리 없는 전체 화면은 모니터가 보고하지 않은 렌더링 크기도 지원한다.
                var desktop = Screen.currentResolution;
                foreach (int width in new[] { 960, 1280, 1600, 1920, 2560, 3840 })
                {
                    var size = new Vector2Int(width, width * 9 / 16);
                    if (size.x <= desktop.width && size.y <= desktop.height && !Sizes.Contains(size)) Sizes.Add(size);
                }
                Sizes.Sort((a, b) => a.x == b.x ? a.y.CompareTo(b.y) : a.x.CompareTo(b.x));
            }
            Size = Sizes.IndexOf(current);
        }

        internal void Load(RaceCamera camera, bool restoreScreen = true)
        {
            if (!PlayerPrefs.HasKey(Prefix + "Sensitivity")) return;
            ReadCurrent(camera);
            Sensitivity = Mathf.Clamp(PlayerPrefs.GetFloat(Prefix + "Sensitivity"), .1f, 8f);
            InvertY = PlayerPrefs.GetInt(Prefix + "InvertY") == 1;
            Volume = Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix + "Volume", Volume));
            var saved = new Vector2Int(PlayerPrefs.GetInt(Prefix + "Width"), PlayerPrefs.GetInt(Prefix + "Height"));
            int index = Sizes.IndexOf(saved);
            if (restoreScreen && index >= 0)
            {
                Size = index;
                Fullscreen = PlayerPrefs.GetInt(Prefix + "Fullscreen") == 1;
            }
            Apply(camera, restoreScreen);
        }

        internal void Save(RaceCamera camera)
        {
            Apply(camera);
            PlayerPrefs.SetFloat(Prefix + "Sensitivity", Sensitivity);
            PlayerPrefs.SetFloat(Prefix + "Volume", Volume);
            PlayerPrefs.SetInt(Prefix + "InvertY", InvertY ? 1 : 0);
            if (!Application.isEditor)
            {
                PlayerPrefs.SetInt(Prefix + "Width", Sizes[Size].x);
                PlayerPrefs.SetInt(Prefix + "Height", Sizes[Size].y);
                PlayerPrefs.SetInt(Prefix + "Fullscreen", Fullscreen ? 1 : 0);
            }
            PlayerPrefs.Save();
        }

        private void Apply(RaceCamera camera, bool restoreScreen = true)
        {
            camera.Sensitivity = Sensitivity;
            camera.InvertY = InvertY;
            AudioListener.volume = Volume;
            var selected = Sizes[Size];
            if (restoreScreen && !Application.isEditor &&
                (selected.x != Screen.width || selected.y != Screen.height || Screen.fullScreen != Fullscreen))
                Screen.SetResolution(selected.x, selected.y, Fullscreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
        }
    }
}
