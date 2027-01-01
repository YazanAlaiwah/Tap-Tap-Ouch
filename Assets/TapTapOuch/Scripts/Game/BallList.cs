using System;
using UnityEngine;

namespace TapTapOuch
{
    /// <summary>Every ball the player can choose. They only look different. Stars unlock them, and each boss has one of its own.</summary>
    public sealed class BallList : ScriptableObject
    {
        [Serializable]
        public struct Ball
        {
            public string name;
            public Sprite sprite;
            public Color trail;

            [Tooltip("The player needs this many stars.")]
            public int stars;

            [Tooltip("The player only gets it for beating the boss of this level. 0 for all the other balls.")]
            public int boss;
        }

        [Tooltip("From the fewest stars to the most, and then the balls of the bosses.")]
        [SerializeField] Ball[] balls;

        public int Count => balls.Length;
        public Ball Get(int index) => balls[index];

        /// <summary>The ball the player chose, or the first one if that is not there any more.</summary>
        public Ball Chosen => balls[ChosenIndex];
        public int ChosenIndex
        {
            get
            {
                // At midnight the present is over, and the own ball comes back.
                if (Progress.GiftOn && Progress.GiftDay == Gift.Day(DateTime.Now)) return Progress.Gift;
                return Progress.Ball < balls.Length && IsOpen(Progress.Ball) ? Progress.Ball : 0;
            }
        }

        public bool IsOpen(int index) => balls[index].boss > 0 ? Progress.HasBeaten(balls[index].boss) : Progress.Stars >= balls[index].stars;

        /// <summary>How many balls the player has.</summary>
        public int OpenCount
        {
            get
            {
                int count = 0;
                for (int i = 0; i < balls.Length; i++)
                    if (IsOpen(i)) count++;
                return count;
            }
        }

        /// <summary>How many balls these stars unlock.</summary>
        public int OpenWith(int stars)
        {
            int count = 0;
            while (count < balls.Length && balls[count].boss == 0 && balls[count].stars <= stars) count++;
            return count;
        }

        /// <summary>How many more stars the next ball needs, or 0 if stars unlock nothing any more.</summary>
        public int StarsToNext(int stars)
        {
            int next = OpenWith(stars);
            return next < balls.Length && balls[next].boss == 0 ? balls[next].stars - stars : 0;
        }

        /// <summary>The ball for beating this boss, or -1.</summary>
        public int OfBoss(int level) => Array.FindIndex(balls, ball => ball.boss == level);
    }
}
