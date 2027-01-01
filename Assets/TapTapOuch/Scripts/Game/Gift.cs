using System;
using System.Collections.Generic;

namespace TapTapOuch
{
    /// <summary>A small present for every day: a ball that the player doesn't have yet, to play with until midnight.</summary>
    public static class Gift
    {
        // New players have enough to discover.
        public const int FirstLevel = 6;

        /// <summary>The ball of today, or -1 if there is none. The balls of the bosses are never a present.</summary>
        public static int Today(BallList balls)
        {
            int today = Day(DateTime.Now);
            if (Progress.GiftDay != today)
            {
                if (Progress.Latest < FirstLevel) return -1;
                int ball = Pick(today, Closed(balls));
                if (ball < 0) return -1;
                Progress.GetGift(today, ball);
            }
            return balls.IsOpen(Progress.Gift) ? -1 : Progress.Gift;
        }

        /// <summary>Days are counted in the time of the phone.</summary>
        public static int Day(DateTime time) => (int)(time.Date - new DateTime(2000, 1, 1)).TotalDays;

        /// <summary>Another ball every day, as long as there is more than one.</summary>
        public static int Pick(int day, IReadOnlyList<int> closed) => closed.Count == 0 ? -1 : closed[(day % closed.Count + closed.Count) % closed.Count];

        static List<int> Closed(BallList balls)
        {
            var closed = new List<int>();
            for (int i = 0; i < balls.Count; i++)
                if (balls.Get(i).boss == 0 && !balls.IsOpen(i)) closed.Add(i);
            return closed;
        }
    }
}
