using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace TapTapOuch
{
    /// <summary>The short lines shown when the player loses or wins, in the language of the player.</summary>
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

        // The next ball is only worth a word when it is close.
        const int CloseToBall = 5;

        static int last = -1;

        public static string Lost(Level level, Run run)
        {
            if (run.TimeIsUp) return Words.Get("Boom! Too slow.");
            Spike spike = run.GetSpike(run.HitSpike);
            if (spike.bomb) return Words.Get("You didn't take that bomb.");
            if (spike.crawl != 0) return Words.Get("You saw it coming.");
            if (!spike.own) return Words.Get("Okay, that one was ours.");
            if (level.goal == 0 && !level.endless) return Words.Get("You had one job: nothing.");
            int pick = Random.Range(0, OwnSpike.Length - 1);
            if (pick >= last && last >= 0) pick++;
            last = pick;
            return Words.Get(OwnSpike[pick]);
        }

        /// <param name="starsToBall">How many more stars the next ball needs, or 0 if there is none.</param>
        public static string Won(Level level, int taps, string newBall, int starsToBall, bool lastLevel)
        {
            string next = Words.Get(lastLevel ? "That was the last one. For now." : "Tap for the next one.");
            if (taps > level.goal && newBall == null) return Taps(taps) + " " + Words.Get("The star needs {0}.", level.goal) + " " + next;
            if (newBall != null) return Words.Get("New ball: {0}! Look in BALLS.", Words.Get(newBall));
            if (!lastLevel && starsToBall > 0 && starsToBall <= CloseToBall) next = starsToBall == 1 ? Words.Get("1 more star for the next ball.") : Words.Get("{0} more stars for the next ball.", starsToBall);
            return Words.Get("You got the star!") + " " + next;
        }

        /// <summary>The big word in the ring after winning without the star.</summary>
        public static string Cheer(Level level) => Words.Get(level.boss ? "WOW!" : Nice[level.number % Nice.Length]);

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
            if (level.flip) things.Add("flipping spikes");
            if (level.crawl != 0) things.Add("crawling spike");
            if (level.bombs != null) things.Add("bombs");
            if (level.time > 0) things.Add("hurry");
            if (things.Count == 0) return "";
            string text = string.Join(" + ", things.ConvertAll(Words.Get));
            return Words.Get("{0}!", Words.Upper(text.Substring(0, 1)) + text.Substring(1));
        }

        /// <summary>Under the daily level, before and after the player has won it.</summary>
        public static string Daily(bool won) => Words.Get(won ? "A new one comes tomorrow." : "The same level for everyone today.");

        public static string Dots(int count) => count == 1 ? Words.Get("1 dot.") : Words.Get("{0} dots.", count);

        static string Taps(int count) => count == 1 ? Words.Get("1 tap.") : Words.Get("{0} taps.", count);
    }
}
