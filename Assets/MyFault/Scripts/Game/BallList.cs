using System;
using UnityEngine;

namespace MyFault
{
    /// <summary>Every ball the player can choose. They only look different. Stars unlock them.</summary>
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
        }

        [Tooltip("From the fewest stars to the most.")]
        [SerializeField] Ball[] balls;

        public int Count => balls.Length;
        public Ball Get(int index) => balls[index];

        /// <summary>The ball the player chose, or the first one if that is not there any more.</summary>
        public Ball Chosen => balls[ChosenIndex];
        public int ChosenIndex => Progress.Ball < balls.Length && IsOpen(Progress.Ball) ? Progress.Ball : 0;

        public bool IsOpen(int index) => Progress.Stars >= balls[index].stars;

        /// <summary>How many balls these stars unlock.</summary>
        public int OpenWith(int stars)
        {
            int count = 0;
            while (count < balls.Length && balls[count].stars <= stars) count++;
            return count;
        }
    }
}
