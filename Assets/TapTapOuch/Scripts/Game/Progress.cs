using System;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace TapTapOuch
{
    /// <summary>What the player has done so far. Saved on the phone, so it works without internet.</summary>
    [AutoStaticsCleanup]
    public static partial class Progress
    {
        const string Key = "progress";

        [Serializable]
        class Data
        {
            /// <summary>Which set of levels this belongs to. With other levels the player starts again.</summary>
            public int version;

            public int unlocked = 1;

            /// <summary>Fewest taps for each level, plus one. 0 means not beaten yet.</summary>
            public int[] best = Array.Empty<int>();

            /// <summary>Most dots in endless mode.</summary>
            public int endless;

            /// <summary>The ball the player chose, and how many balls they had when they last looked at them.</summary>
            public int ball;
            public int ballsSeen = 1;

            /// <summary>The present of the day: on which day it came, which ball it is, and if the player has seen it and plays with it.</summary>
            public int giftDay;
            public int gift;
            public bool giftSeen;
            public bool giftOn;

            /// <summary>The daily level that the player tried last: its day, how often it hurt before winning, and if it is won.</summary>
            public int dailyDay;
            public int dailyOuches;
            public bool dailyWon;
        }

        static Data data;
        static int stars = -1;

        static Data Saved
        {
            get
            {
                if (data != null) return data;
                data = JsonUtility.FromJson<Data>(PlayerPrefs.GetString(Key, "{}")) ?? new Data();
                if (data.version != Levels.Version) data = new Data { version = Levels.Version };
                data.best ??= Array.Empty<int>();
                if (data.best.Length != Levels.Count) Array.Resize(ref data.best, Levels.Count);
                data.unlocked = Mathf.Clamp(data.unlocked, 1, Levels.Count);
                return data;
            }
        }

        /// <summary>The furthest level the player has reached. The play button goes here.</summary>
        public static int Latest => Saved.unlocked;

        public static int BestEndless => Saved.endless;
        public static int Ball => Saved.ball;
        public static int BallsSeen => Saved.ballsSeen;
        public static int GiftDay => Saved.giftDay;
        public static int Gift => Saved.gift;
        public static bool GiftSeen => Saved.giftSeen;
        public static bool GiftOn => Saved.giftOn;

        /// <summary>The losses before the first win of this day. Playing it again changes nothing.</summary>
        public static int Ouches(int day) => Saved.dailyDay == day ? Saved.dailyOuches : 0;

        public static bool HasWonDaily(int day) => Saved.dailyDay == day && Saved.dailyWon;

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

        public static bool HasBeaten(int level) => level <= Levels.Count && Saved.best[level - 1] > 0;

        public static bool HasStar(int level) => Saved.best[level - 1] > 0 && Saved.best[level - 1] - 1 <= Levels.Get(level).goal;

        public static void Beat(int level, int taps)
        {
            int score = taps + 1;
            ref int best = ref Saved.best[level - 1];
            if (best == 0 || score < best) best = score;
            stars = -1;
            Unlock(level + 1);
        }

        /// <summary>The level after this one. For an old level that is the next one where the star is missing, up to the newest level.</summary>
        public static int After(int level)
        {
            for (int next = level + 1; next < Latest; next++)
                if (!HasStar(next)) return next;
            return Latest;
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

        /// <summary>True if this is more than ever before.</summary>
        public static bool FinishEndless(int dots)
        {
            if (dots <= Saved.endless) return false;
            Saved.endless = dots;
            Save();
            return true;
        }

        /// <summary>The player lost or won the daily level of this day.</summary>
        public static void FinishDaily(int day, bool won)
        {
            if (HasWonDaily(day)) return;
            if (Saved.dailyDay != day) (Saved.dailyDay, Saved.dailyOuches) = (day, 0);
            if (!won) Saved.dailyOuches++;
            Saved.dailyWon = won;
            Save();
        }

        public static void ChooseBall(int ball)
        {
            Saved.ball = ball;
            Saved.giftOn = false;
            Save();
        }

        /// <summary>A new day, a new present.</summary>
        public static void GetGift(int day, int ball)
        {
            Saved.giftDay = day;
            Saved.gift = ball;
            Saved.giftSeen = Saved.giftOn = false;
            Save();
        }

        public static void SeeGift()
        {
            if (Saved.giftSeen) return;
            Saved.giftSeen = true;
            Save();
        }

        /// <summary>Play with the present. The own ball comes back when the day is over.</summary>
        public static void UseGift()
        {
            Saved.giftOn = true;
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
