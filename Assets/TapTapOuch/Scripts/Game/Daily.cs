using System;
using System.Text;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace TapTapOuch
{
    /// <summary>
    /// One level for every day, the same for everybody. The score is how many times the player says ouch before winning.
    /// The levels are made by the level maker (Resources/daily.json), so this works without internet.
    /// </summary>
    [AutoStaticsCleanup]
    public static partial class Daily
    {
        // More bombs than this make the message too long.
        const int MostBombs = 10;

        /// <summary>The day of the first daily level. Never change this, or players compare different levels.</summary>
        [NoAutoStaticsCleanup]
        static readonly DateTime first = new DateTime(2027, 1, 1);

        static LevelList list;

        static LevelList List => list ??= JsonUtility.FromJson<LevelList>(Resources.Load<TextAsset>("daily").text);

        /// <summary>After so many days the levels start again. Whole weeks, because every weekday has its own difficulty.</summary>
        public static int Count => List.levels.Length;

        public static int Today => Day(DateTime.Now);

        /// <summary>Days are counted from 1, in the time of the phone.</summary>
        public static int Day(DateTime time) => Math.Max(1, (int)(time.Date - first).TotalDays + 1);

        public static Level Get(int day) => List.levels[(day - 1) % Count];

        /// <summary>The look changes every day.</summary>
        public static int WorldOf(int day) => (day - 1) % Levels.WorldCount + 1;

        /// <summary>What the player sends to friends. Every bomb is one ouch.</summary>
        public static string Message(int day, int ouches, string link)
        {
            var text = new StringBuilder("Tap Tap Ouch, " + Words.Get("DAILY {0}", day) + "\n");
            for (int i = 0; i < Math.Min(ouches, MostBombs); i++) text.Append("💥");
            text.Append("🏆 " + Score(ouches));
            if (!string.IsNullOrEmpty(link)) text.Append("\n" + link);
            return text.ToString();
        }

        public static string Score(int ouches) => ouches == 0 ? Words.Get("NO OUCH!") : Words.Get("OUCH x{0}", ouches);
    }
}
