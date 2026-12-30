using UnityEngine;

namespace MyFault
{
    /// <summary>What the player chose on the settings screen. Saved on the phone.</summary>
    public static class Settings
    {
        const string SoundKey = "sound";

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

        /// <summary>Makes the whole game loud or silent.</summary>
        public static void Apply() => AudioListener.volume = Sound ? 1 : 0;
    }
}
