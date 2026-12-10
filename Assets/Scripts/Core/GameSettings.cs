using System;
using UnityEngine;

namespace NoodleRush
{
    public static class GameSettings
    {
        private const string MasterKey = "settings_master";
        private const string MusicKey = "settings_music";
        private const string SfxKey = "settings_sfx";
        private const string HintKey = "settings_hint";

        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Init()
        {
            Changed = null;
            ApplyAudio();
        }

        public static float MasterVolume
        {
            get { return PlayerPrefs.GetFloat(MasterKey, 0.8f); }
            set { PlayerPrefs.SetFloat(MasterKey, Mathf.Clamp01(value)); ApplyAudio(); Changed?.Invoke(); }
        }

        public static float MusicVolume
        {
            get { return PlayerPrefs.GetFloat(MusicKey, 0.5f); }
            set { PlayerPrefs.SetFloat(MusicKey, Mathf.Clamp01(value)); Changed?.Invoke(); }
        }

        public static float SfxVolume
        {
            get { return PlayerPrefs.GetFloat(SfxKey, 0.8f); }
            set { PlayerPrefs.SetFloat(SfxKey, Mathf.Clamp01(value)); Changed?.Invoke(); }
        }

        public static bool ShowTargetHint
        {
            get { return PlayerPrefs.GetInt(HintKey, 0) == 1; }
            set { PlayerPrefs.SetInt(HintKey, value ? 1 : 0); Changed?.Invoke(); }
        }

        private static void ApplyAudio()
        {
            AudioListener.volume = MasterVolume;
            PlayerPrefs.Save();
        }
    }
}
