using UnityEngine;

namespace MyFault
{
    /// <summary>Every colour in the game. Each world has its own background; the blue dots stay blue everywhere.</summary>
    public static class Palette
    {
        public static readonly Color Ink = Hex(0x1B1712);
        public static readonly Color Player = Hex(0xFFFFFF);
        public static readonly Color Dot = Hex(0x2B4BFF);
        public static readonly Color Gold = Hex(0xFF8A00);
        public static readonly Color Lost = Hex(0xF4553A);
        public static readonly Color Won = Hex(0x2B4BFF);
        public static readonly Color WonInk = Hex(0xFFFFFF);
        public static readonly Color Off = Hex(0x94866A);

        static readonly Color[] Worlds =
        {
            Hex(0xFFCB2E), // 1 yellow
            Hex(0x7CE3B1), // 2 mint
            Hex(0xFF9A3D), // 3 orange
            Hex(0xF3EBDD), // 4 cream
            Hex(0xFF9EC4)  // 5 pink
        };

        public static Color World(int world) => Worlds[(world - 1) % Worlds.Length];

        public static Color Fade(Color color, float alpha)
        {
            color.a = alpha;
            return color;
        }

        static Color Hex(int rgb) => new Color32((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);
    }
}
