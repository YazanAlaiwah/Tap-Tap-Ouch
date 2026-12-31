using System;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace MyFault
{
    /// <summary>What the player has done so far. Saved on the phone, so it works without internet.</summary>
    [AutoStaticsCleanup]
    public static partial class Progress
    {
        public const int MostShields = 3;

        const string Key = "progress";

        [Serializable]
        class Data
        {
            /// <summary>Which set of levels this belongs to. With other levels the player starts again.</summary>
            public int version;

            public int unlocked = 1;

            /// <summary>Fewest taps for each level, plus one. 0 means not beaten yet.</summary>
            public int[] best = Array.Empty<int>();

            public int shields = MostShields;

            /// <summary>Most dots in endless mode.</summary>
            public int endless;

            /// <summary>The ball the player chose, and how many balls they had when they last looked at them.</summary>
            public int ball;
            public int ballsSeen = 1;
        }

        static Data data;
        static int stars = -1;

        static Data Saved
        {
            get
            {
                if (data != null) return data;
                data = JsonUtility.FromJson<Data>(PlayerPrefs.GetString(Key, "{}"));
                if (data == null || data.version != Levels.Version) data = new Data { version = Levels.Version };
                data.best ??= Array.Empty<int>();
                if (data.best.Length != Levels.Count) Array.Resize(ref data.best, Levels.Count);
                data.unlocked = Mathf.Clamp(data.unlocked, 1, Levels.Count);
                data.shields = Mathf.Clamp(data.shields, 0, MostShields);
                return data;
            }
        }

        /// <summary>The furthest level the player has reached. The play button goes here.</summary>
        public static int Latest => Saved.unlocked;

        public static int Shields => Saved.shields;
        public static int BestEndless => Saved.endless;
        public static int Ball => Saved.ball;
        public static int BallsSeen => Saved.ballsSeen;

        /// <summary>How many levels have their star.</summary>
        public static int Stars
        {
            get
            {
                if (stars >= 0) return stars;
                stars = 0;
                for (int level = 1; level <= Levels.Count; level++)
                    if (HasStar(level)) stars++;
                return stars;
            }
        }

        public static bool HasStar(int level) => Saved.best[level - 1] > 0 && Saved.best[level - 1] - 1 <= Levels.Get(level).goal;

        /// <param name="shieldUsed">Then the level is won, but without the star.</param>
        public static void Beat(int level, int taps, bool shieldUsed)
        {
            if (shieldUsed) taps = Mathf.Max(taps, Levels.Get(level).goal + 1);
            int score = taps + 1;
            ref int best = ref Saved.best[level - 1];
            if (best == 0 || score < best) best = score;
            stars = -1;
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

        /// <summary>One shield more. False if the player already has all of them. Later an ad can call this too.</summary>
        public static bool AddShield()
        {
            if (Saved.shields == MostShields) return false;
            Saved.shields++;
            Save();
            return true;
        }

        /// <summary>One shield less. False if there is none.</summary>
        public static bool TakeShield()
        {
            if (Saved.shields == 0) return false;
            Saved.shields--;
            Save();
            return true;
        }

        /// <summary>True if this is more than ever before.</summary>
        public static bool FinishEndless(int dots)
        {
            if (dots <= Saved.endless) return false;
            Saved.endless = dots;
            Save();
            return true;
        }

        public static void ChooseBall(int ball)
        {
            Saved.ball = ball;
            Save();
        }

        public static void SeeBalls(int count)
        {
            if (count <= Saved.ballsSeen) return;
            Saved.ballsSeen = count;
            Save();
        }

        static void Save()
        {
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(Saved));
            PlayerPrefs.Save();
        }
    }
}
