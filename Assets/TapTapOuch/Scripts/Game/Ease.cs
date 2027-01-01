using UnityEngine;

namespace TapTapOuch
{
    public static class Ease
    {
        public static float OutCubic(float t) => 1 - Mathf.Pow(1 - Mathf.Clamp01(t), 3);

        /// <summary>Goes a little too far, then settles.</summary>
        public static float OutBack(float t)
        {
            t = Mathf.Clamp01(t) - 1;
            return 1 + 2.70158f * t * t * t + 1.70158f * t * t;
        }
    }
}
