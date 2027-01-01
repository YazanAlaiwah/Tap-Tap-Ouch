using System;

namespace MyFault.Tools
{
    /// <summary>The levels made by hand: the first three, which teach the game, and two jokes.</summary>
    static class HandMade
    {
        static Spot Out(int deg) => new Spot(deg, 1);
        static Spot In(int deg) => new Spot(deg, -1);

        public static Level Get(int number)
        {
            switch (number)
            {
                case 1: return Make(1.45f, "Tap to change sides.", Out(100), In(250));
                case 2: return Make(1.50f, "Every tap leaves a spike.", In(100), Out(220), In(330));
                case 3: return Make(1.55f, "Your spikes stay. Don't touch them.", In(90), Out(200), In(100));

                case 8:
                {
                    Level level = Make(1.75f, "Looks scary. Do nothing.", Out(125), Out(285), Out(165), Out(45));
                    level.spikes = AllRoundInside();
                    return level;
                }
                case 27:
                {
                    Level level = Make(1.75f, "One tap. Just one.", Out(120), Out(260), In(80), In(200));
                    level.pulse = 0.3f;
                    return level;
                }
            }
            return null;
        }

        public static string Tip(int number)
        {
            switch (number)
            {
                case 4: return "Two spikes are already here. Not your fault. Yet.";
                case 5: return "Fewer taps, fewer spikes.";
                case 7: return "Three spikes this time.";
                case 10: return "After this one it gets weird.";
                case 11: return "Fast road. Hold on.";
                case 12: return "Two fast roads.";
                case 13: return "Gold takes a spike away. Be quick.";
                case 15: return "Every dot flips all spikes.";
                case 16: return "Green gives you a shield.";
                case 17: return "Two dots. Which one first?";
                case 19: return "Bomb! Take it before it blows up.";
                case 21: return "This dot runs away.";
                case 23: return "Clouds! Remember your spikes.";
                case 26: return "Now slow. Now fast.";
                case 28: return "Hurry! The fuse is burning.";
                case 30: return "Every dot turns you around.";
                case 32: return "It's not you. The screen is turning.";
                case 35: return "Your spikes fade. They still hurt.";
                case 38: return "A very long one.";
                case 40: return "It runs into the clouds.";
                case 41: return "Now everything together.";
                case 49: return "Take the shield. You will need it.";
                case 50: return "Everything at once. This one is on you.";
            }
            return null;
        }

        static Spot[] AllRoundInside() => new[] { In(25), In(65), In(105), In(145), In(185), In(225), In(265), In(305), In(345) };

        static Level Make(float speed, string tip, params Spot[] dots) =>
            new Level { speed = speed, tip = tip, dots = dots, spikes = Array.Empty<Spot>() };
    }
}
