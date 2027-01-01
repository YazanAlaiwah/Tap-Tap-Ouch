using UnityEngine;

namespace TapTapOuch
{
    /// <summary>The colours that are the same in every world. What changes from world to world is in the list of looks.</summary>
    public static class Palette
    {
        public static readonly Color Ink = Hex(0x1B1712);
        public static readonly Color Player = Hex(0xFFFFFF);
        public static readonly Color Dot = Hex(0x2B4BFF);
        public static readonly Color Cloud = Hex(0xFFFFFF);
        public static readonly Color CloudShade = Hex(0xC3CFDB);
        public static readonly Color Road = Hex(0xE0006C);
        public static readonly Color Lost = Hex(0xF4553A);
        public static readonly Color Won = Hex(0x2B4BFF);
        public static readonly Color WonInk = Hex(0xFFFFFF);
        public static readonly Color Off = Hex(0x94866A);
        public static readonly Color Star = Hex(0xFFD91A);

        /// <summary>A black bomb would be lost in a dark world.</summary>
        public static readonly Color NightBomb = Hex(0x7A7FB8);

        static readonly Color[] Paper = { Player, Hex(0xFFCB2E), Hex(0x7CE3B1), Hex(0x84D2FF), Hex(0xFF9A3D), Hex(0xFF9EC4) };

        /// <summary>The paper bits that fly around after winning.</summary>
        public static Color Confetti(int number) => Paper[number % Paper.Length];

        public static Color Fade(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
    }
}
