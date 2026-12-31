using UnityEngine;

namespace MyFault
{
    /// <summary>Every colour in the game. Each world has its own background; the blue dots stay blue everywhere.</summary>
    public static class Palette
    {
        public static readonly Color Ink = Hex(0x1B1712);
        public static readonly Color Player = Hex(0xFFFFFF);
        public static readonly Color Dot = Hex(0x2B4BFF);
        public static readonly Color Cloud = Hex(0xFFFFFF);
        public static readonly Color CloudShade = Hex(0xC3CFDB);
        public static readonly Color Shield = Hex(0x12A35A);
        public static readonly Color Road = Hex(0xE0006C);
        public static readonly Color Lost = Hex(0xF4553A);
        public static readonly Color Won = Hex(0x2B4BFF);
        public static readonly Color WonInk = Hex(0xFFFFFF);
        public static readonly Color Off = Hex(0x94866A);

        static readonly Color[] Worlds =
        {
            Hex(0xFFCB2E), // 1 yellow
            Hex(0x7CE3B1), // 2 mint
            Hex(0x84D2FF), // 3 sky blue, where the white clouds come for the first time
            Hex(0xFF9A3D), // 4 orange
            Hex(0xFF9EC4)  // 5 pink
        };

        // The boss has a colour of its own.
        static readonly Color Boss = Hex(0xB48CFF);

        static readonly Color YellowGold = Hex(0xFFD91A);
        static readonly Color OrangeGold = Hex(0xFF8A00);

        /// <summary>The paper bits that fly around after winning.</summary>
        public static Color Confetti(int number) => number % (Worlds.Length + 1) == 0 ? Player : Worlds[number % (Worlds.Length + 1) - 1];

        public static Color World(int world) => world == Levels.BossWorld ? Boss : Worlds[(world - 1) % Worlds.Length];

        /// <summary>The gold dot is yellow. On the yellow background it is orange, so it still stands out.</summary>
        public static Color Gold(int world) => (world - 1) % Worlds.Length == 0 ? OrangeGold : YellowGold;

        public static Color Fade(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
    }
}
