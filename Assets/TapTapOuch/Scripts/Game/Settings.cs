using UnityEngine;

namespace TapTapOuch
{
    /// <summary>What the player chose on the settings screen. Saved on the phone.</summary>
    public static class Settings
    {
        const string SoundKey = "sound", MusicKey = "music", VibrationKey = "vibration";

        public static bool Sound
        {
            get => PlayerPrefs.GetInt(SoundKey, 1) != 0;
            set
            {
                PlayerPrefs.SetInt(SoundKey, value ? 1 : 0);
                PlayerPrefs.Save();
                Apply();
            }
        }

        public static bool Music
        {
            get => PlayerPrefs.GetInt(MusicKey, 1) != 0;
            set
            {
                PlayerPrefs.SetInt(MusicKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public static bool Vibration
        {
            get => PlayerPrefs.GetInt(VibrationKey, 1) != 0;
            set
            {
                PlayerPrefs.SetInt(VibrationKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        /// <summary>Makes the whole game loud or silent.</summary>
        public static void Apply() => AudioListener.volume = Sound ? 1 : 0;
    }
}
