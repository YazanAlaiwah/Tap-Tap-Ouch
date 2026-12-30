using System;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace MyFault
{
    /// <summary>What the player has done so far. Saved on the phone, so it works without internet.</summary>
    [AutoStaticsCleanup]
    public static partial class Progress
    {
        const string Key = "progress";

        [Serializable]
        class Data
        {
            public int current = 1;
            public int unlocked = 1;

            /// <summary>Fewest taps for each level, plus one. 0 means not beaten yet.</summary>
            public int[] best = Array.Empty<int>();
        }

        static Data data;

        static Data Saved
        {
            get
            {
                if (data != null) return data;
                data = JsonUtility.FromJson<Data>(PlayerPrefs.GetString(Key, "{}")) ?? new Data();
                data.best ??= Array.Empty<int>();
                if (data.best.Length < Levels.Count) Array.Resize(ref data.best, Levels.Count);
                data.unlocked = Mathf.Clamp(data.unlocked, 1, Levels.Count);
                data.current = Mathf.Clamp(data.current, 1, Levels.Count);
                return data;
            }
        }

        public static int Current => Saved.current;
        public static int Unlocked => Saved.unlocked;

        /// <summary>For testing: every level can be chosen.</summary>
        public static bool AllOpen { get; set; }

        public static bool IsOpen(int level) => AllOpen || level <= Saved.unlocked;

        public static bool IsBeaten(int level) => Saved.best[level - 1] > 0;
        public static bool HasStar(int level) => IsBeaten(level) && Saved.best[level - 1] - 1 <= Levels.Get(level).goal;

        public static void SetCurrent(int level)
        {
            if (Saved.current == level) return;
            Saved.current = level;
            Save();
        }

        public static void Beat(int level, int taps)
        {
            int score = taps + 1;
            ref int best = ref Saved.best[level - 1];
            if (best == 0 || score < best) best = score;
            Unlock(level + 1);
        }

        /// <summary>Open a level without beating the one before it.</summary>
        public static void Unlock(int level)
        {
            Saved.unlocked = Mathf.Max(Saved.unlocked, Mathf.Min(level, Levels.Count));
            Save();
        }

        static void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(Saved));
            PlayerPrefs.Save();
        }
    }
}
