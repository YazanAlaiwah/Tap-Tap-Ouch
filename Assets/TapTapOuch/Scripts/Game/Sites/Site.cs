using System;
using Unity.Scripting.LifecycleManagement;

namespace TapTapOuch
{
    /// <summary>
    /// What is different between the phone app and the game on a web site. Everything else is the same everywhere.
    /// The next web site gets a file of its own here (a WebSite), and a define in its build profile that chooses it below.
    /// How to add one, step by step: Publish/README.md
    /// </summary>
    public abstract class Site
    {
        [NoAutoStaticsCleanup]
        public static readonly Site Now =
#if UNITY_WEBGL
            new ItchSite();
#else
            new PhoneSite();
#endif

        /// <summary>The player can look at another tab or click next to the game, and the browser decides how often to draw.</summary>
        public abstract bool InBrowser { get; }

        public abstract bool Vibrates { get; }

        /// <summary>Going back on the main screen closes the game.</summary>
        public abstract bool CanClose { get; }

        /// <summary>Shows the level chooser in the settings.</summary>
        public abstract bool HasTestLevels { get; }

        /// <summary>Where friends find the game. It goes at the end of a shared score. Empty until the game has a page.</summary>
        public virtual string Link => "";

        /// <summary>Lets the player send a text to friends.</summary>
        /// <param name="copied">Called if the text was only copied, so that the game can say so.</param>
        public abstract void Share(string text, Action copied);
    }
}
