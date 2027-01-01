using System;

namespace TapTapOuch
{
    /// <summary>A place on the ring. Degrees go clockwise from the top. Side is 1 outside, -1 inside.</summary>
    [Serializable]
    public struct Spot
    {
        public int deg;
        public int side;

        public Spot(int deg, int side)
        {
            this.deg = deg;
            this.side = side;
        }
    }

    /// <summary>A part of the ring where the player goes faster. Degrees go clockwise from the top.</summary>
    [Serializable]
    public struct Road
    {
        public int from;
        public int length;

        public Road(int from, int length)
        {
            this.from = from;
            this.length = length;
        }
    }

    /// <summary>One level. The same taps always give the same run, so a level can be learned.</summary>
    [Serializable]
    public class Level
    {
        public int number;

        /// <summary>Radians per second.</summary>
        public float speed;

        /// <summary>Each blue dot turns the player around.</summary>
        public bool turn;

        /// <summary>How strongly the speed goes up and down. 0 is a steady speed.</summary>
        public float pulse;

        /// <summary>The player's own spikes fade from view. They still hurt.</summary>
        public bool fade;

        /// <summary>How fast the blue dots run along the ring, in radians per second. 0 means they stay where they are.</summary>
        public float move;

        /// <summary>How fast a waiting spike crawls along the ring, in radians per second: more than 0 starts clockwise. 0 means it stays where it is.</summary>
        public float crawl;

        /// <summary>How many of the waiting spikes crawl, if any do. The second one starts the other way. 0 means one.</summary>
        public int crawlers;

        /// <summary>The fast roads on the ring. Null or empty for none.</summary>
        public Road[] roads;

        /// <summary>Two blue dots are on the ring at once, and the player chooses which one to take first.</summary>
        public bool pair;

        /// <summary>Clouds hide the ring, except around the player. This changes how the level looks, not its rules.</summary>
        public bool clouds;

        /// <summary>The whole ring turns on the screen, in radians per second: more than 0 is clockwise. This changes how the level looks, not its rules.</summary>
        public float spin;

        /// <summary>A gold dot shows up after these blue dots: 2 means after the second one. Null or empty for none.</summary>
        public int[] gold;

        /// <summary>Each blue dot moves every spike to the other side of the line.</summary>
        public bool flip;

        /// <summary>A bomb shows up after these blue dots. If the player doesn't take it in time, it leaves two spikes. Null or empty for none.</summary>
        public int[] bombs;

        /// <summary>The player has to win in this many seconds. In endless mode the time is for one stage. 0 means as long as it takes.</summary>
        public float time;

        /// <summary>A long and hard level that the game makes a bit of a show of.</summary>
        public bool boss;

        /// <summary>Win with this many taps or fewer to get the star.</summary>
        public int goal;

        /// <summary>A short line shown before the level. Empty for most levels.</summary>
        public string tip;

        /// <summary>Spikes that are already there when the level starts.</summary>
        public Spot[] spikes;

        /// <summary>The planned places of the blue dots, in the order they appear. A dot moves away from its place if a spike is too close.</summary>
        public Spot[] dots;

        /// <summary>The blue dots never end, and only the player's newest spikes stay. Made by Endless, never by the level maker.</summary>
        [NonSerialized] public bool endless;

        /// <summary>How many of their own spikes the player keeps. One more, and the oldest goes away. 0 means they all stay. Endless mode and long levels use this.</summary>
        public int keep;

        /// <summary>In endless mode: another seed gives other dots.</summary>
        [NonSerialized] public int seed;
    }

    [Serializable]
    public class LevelList
    {
        /// <summary>Goes up when the levels are not the same levels any more, so that old stars don't count for them.</summary>
        public int version;

        public Level[] levels;
    }
}
