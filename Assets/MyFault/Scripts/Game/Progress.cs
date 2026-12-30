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
                return data;
            }
        }

        /// <summary>The furthest level the player has reached. The play button goes here.</summary>
        public static int Latest => Saved.unlocked;

        public static bool HasStar(int level) => Saved.best[level - 1] > 0 && Saved.best[level - 1] - 1 <= Levels.Get(level).goal;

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

        /// <summary>Only for testing: go to any level, also back. Stars are kept.</summary>
        public static void SetLatest(int level)
        {
            Saved.unlocked = Mathf.Clamp(level, 1, Levels.Count);
            Save();
        }

        static void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(Saved));
            PlayerPrefs.Save();
        }
    }
}
