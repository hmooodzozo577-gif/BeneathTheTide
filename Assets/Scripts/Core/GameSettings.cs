using System;
using UnityEngine;

namespace BeneathTheTide
{
    /// <summary>Player-configurable volumes and screen mode, stored in PlayerPrefs.</summary>
    public static class GameSettings
    {
        const string MasterKey = "btt_volume_master";
        const string MusicKey = "btt_volume_music";
        const string SfxKey = "btt_volume_sfx";
        const string FullscreenKey = "btt_fullscreen";

        public static event Action Changed;

        public static float MasterVolume { get => Get(MasterKey, 0.8f); set => Set(MasterKey, value); }
        public static float MusicVolume { get => Get(MusicKey, 0.7f); set => Set(MusicKey, value); }
        public static float SfxVolume { get => Get(SfxKey, 0.9f); set => Set(SfxKey, value); }

        /// <summary>Borderless fullscreen at the desktop resolution (default) or a 1280x720 window.</summary>
        public static bool Fullscreen
        {
            get => PlayerPrefs.GetInt(FullscreenKey, 1) == 1;
            set
            {
                PlayerPrefs.SetInt(FullscreenKey, value ? 1 : 0);
                PlayerPrefs.Save();
                ApplyScreenMode();
                Changed?.Invoke();
            }
        }

        // Runs before the first scene so a window size saved by an earlier run never overrides the chosen mode.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void ApplyAtStartup() => ApplyScreenMode();

        static void ApplyScreenMode()
        {
#if !UNITY_EDITOR
            if (Fullscreen)
            {
                var desktop = Screen.currentResolution;
                Screen.SetResolution(desktop.width, desktop.height, FullScreenMode.FullScreenWindow);
            }
            else
            {
                Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
            }
#endif
        }

        static float Get(string key, float fallback) => PlayerPrefs.GetFloat(key, fallback);

        static void Set(string key, float value)
        {
            PlayerPrefs.SetFloat(key, Mathf.Clamp01(value));
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }
}
