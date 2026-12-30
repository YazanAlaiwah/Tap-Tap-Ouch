using System;

namespace MyFault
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

        /// <summary>Win with this many taps or fewer to get the star.</summary>
        public int goal;

        /// <summary>A short line shown before the level. Empty for most levels.</summary>
        public string tip;

        /// <summary>Spikes that are already there when the level starts.</summary>
        public Spot[] spikes;

        /// <summary>The planned places of the blue dots, in the order they appear. A dot moves away from its place if a spike is too close.</summary>
        public Spot[] dots;
    }

    [Serializable]
    public class LevelList
    {
        public Level[] levels;
    }
}
