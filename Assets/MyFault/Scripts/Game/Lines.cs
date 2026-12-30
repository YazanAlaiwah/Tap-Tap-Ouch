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

        static int last = -1;

        public static string Lost(Level level, bool ownSpike)
        {
            if (!ownSpike) return "Okay, that one was ours.";
            if (level.goal == 0) return "You had one job: nothing.";
            int pick = Random.Range(0, OwnSpike.Length - 1);
            if (pick >= last && last >= 0) pick++;
            last = pick;
            return OwnSpike[pick];
        }

        public static string Won(Level level, int taps, bool lastLevel)
        {
            string next = lastLevel ? "That was the last one. For now." : "Tap for the next one.";
            if (taps <= level.goal) return "You got the star! " + next;
            return $"{Taps(taps)}. The star needs {level.goal}. {next}";
        }

        static string Taps(int count) => count == 1 ? "1 tap" : count + " taps";
    }
}
