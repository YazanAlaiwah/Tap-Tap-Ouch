using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace MyFault
{
    /// <summary>The short lines shown when the player loses or wins.</summary>
    [AutoStaticsCleanup]
    public static partial class Lines
    {
        static readonly string[] OwnSpike =
        {
            "You put that there.",
            "That spike was yours.",
            "Your tap. Your fault.",
            "Remember that one?",
            "You did this.",
            "Nobody else to blame.",
            "You built this.",
            "Past you says hi."
        };

        static readonly string[] Nice = { "NICE!", "YES!", "DONE!", "WOW!", "OKAY!" };

        static int last = -1;

        public static string Lost(Level level, bool ownSpike)
        {
            if (!ownSpike) return "Okay, that one was ours.";
            if (level.goal == 0 && !level.endless) return "You had one job: nothing.";
            int pick = Random.Range(0, OwnSpike.Length - 1);
            if (pick >= last && last >= 0) pick++;
            last = pick;
            return OwnSpike[pick];
        }

        public static string Won(Level level, int taps, bool shieldUsed, string newBall, bool lastLevel)
        {
            string next = lastLevel ? "That was the last one. For now." : "Tap for the next one.";
            if (shieldUsed) return "No star with a shield. " + next;
            if (taps > level.goal) return $"{Taps(taps)}. The star needs {level.goal}. {next}";
            return newBall == null ? "You got the star! " + next : $"New ball: {newBall}! Look in BALLS.";
        }

        /// <summary>The big word in the ring after winning without the star.</summary>
        public static string Cheer(Level level) => level.boss ? "WOW!" : Nice[level.number % Nice.Length];

        /// <summary>What is new in this stage of endless mode.</summary>
        public static string Stage(Level level)
        {
            var things = new List<string>();
            if (level.clouds) things.Add("clouds");
            if (level.roads != null) things.Add(level.roads.Length > 1 ? "two fast roads" : "fast road");
            if (level.move > 0) things.Add("running dots");
            if (level.pair) things.Add("two dots");
            if (level.pulse > 0) things.Add("slow and fast");
            if (level.turn) things.Add("turn around");
            if (level.spin != 0) things.Add("turning screen");
            if (level.fade) things.Add("fading spikes");
            if (things.Count == 0) return "";
            string text = string.Join(" + ", things);
            return char.ToUpperInvariant(text[0]) + text.Substring(1) + "!";
        }

        public static string Dots(int count) => count == 1 ? "1 dot" : count + " dots";

        static string Taps(int count) => count == 1 ? "1 tap" : count + " taps";
    }
}
