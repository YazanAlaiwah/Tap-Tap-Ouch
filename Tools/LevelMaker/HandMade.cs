using System;

namespace TapTapOuch.Tools
{
    /// <summary>The levels made by hand: the first three, which teach the game, and the jokes at the end of many waves.</summary>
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

                // The jokes at the end of a wave.
                case 10: return DoNothing(new Level { speed = 1.75f, tip = "Looks scary. Do nothing." }, Out(125), Out(285), Out(165), Out(45));
                case 20: return Make(1.75f, "One tap. Just one.", Out(120), Out(260), In(80), In(200));
                case 30: return Make(2.3f, "Remember level 1?", Out(100), In(250));
                case 40: return DoNothing(new Level { speed = 1.75f, clouds = true, tip = "Do nothing. Again." }, Out(140), Out(300), Out(90), Out(230));
                case 60:
                {
                    Level level = Make(1.7f, "Hold on tight.", Out(100), In(220), Out(330), In(90), Out(200));
                    level.roads = new[] { new Road(20, 320) };
                    return level;
                }
                case 70:
                {
                    Level level = Make(1.75f, "One tap. Again.", Out(120), In(200), Out(260), Out(40), In(300));
                    level.pair = true;
                    return level;
                }
                case 90: return DoNothing(new Level { speed = 1.8f, move = 0.5f, pulse = 0.3f, tip = "Do nothing. Last time. Promise." }, Out(150), Out(330), Out(160), Out(20));
                case 130:
                {
                    Level level = Make(1.9f, "Ten dots. One tap.", Out(90), Out(180), Out(270), Out(0), Out(90), Out(180), Out(270), Out(0), Out(90), In(220));
                    level.roads = new[] { new Road(110, 200) };
                    return level;
                }
                case 140: return DoNothing(new Level { speed = 1.8f, turn = true, tip = "Do nothing. We lied." }, Out(125), Out(320), Out(100), Out(300));
                case 180: return DoNothing(new Level { speed = 1.8f, clouds = true, spin = -0.5f, tip = "Really the last time." }, Out(150), Out(290), Out(80), Out(220), Out(10));
            }
            return null;
        }

        public static string Tip(int number)
        {
            switch (number)
            {
                case 4: return "Two spikes are already here. Not your fault. Yet.";
                case 5: return "Fast road. Hold on.";
                case 6: return "Fewer taps, fewer spikes.";
                case 7: return "Gold takes a spike away. Be quick.";
                case 8: return "Three spikes now.";
                case 9: return "Two fast roads.";
                case 11: return "Every dot flips all spikes.";
                case 13: return "Two dots. Which one first?";
                case 15: return "Bomb! Take it before it blows up.";
                case 17: return "One spike crawls. Watch it.";
                case 19: return "After this one it gets weird.";
                case 21: return "This dot runs away.";
                case 31: return "Clouds! Remember your spikes.";
                case 34: return "It runs into the clouds.";
                case 41: return "Now slow. Now fast.";
                case 50: return "A short one. You earned it.";
                case 51: return "Hurry! The fuse is burning.";
                case 61: return "Every dot turns you around.";
                case 71: return "Now everything together.";
                case 80: return "Take a breath.";
                case 81: return "It's getting dark.";
                case 100: return "Everything at once. This one is on you.";
                case 101: return "It's not you. The screen is turning.";
                case 110: return "A short one. You earned it.";
                case 111: return "Your spikes fade. They still hurt.";
                case 120: return "Take a breath.";
                case 121: return "A very long one.";
                case 131: return "Now two of them crawl.";
                case 150: return "A short one. You earned it.";
                case 151: return "Bombs everywhere.";
                case 160: return "Take a breath.";
                case 161: return "Good morning!";
                case 170: return "A short one. You earned it.";
                case 190: return "Last break before the boss.";
                case 200: return "The last one. No excuses.";
            }
            return null;
        }

        // Spikes all round on the inside, and every dot outside.
        static Level DoNothing(Level level, params Spot[] dots)
        {
            level.dots = dots;
            level.spikes = AllRoundInside();
            return level;
        }

        static Spot[] AllRoundInside() => new[] { In(25), In(65), In(105), In(145), In(185), In(225), In(265), In(305), In(345) };

        static Level Make(float speed, string tip, params Spot[] dots) =>
            new Level { speed = speed, tip = tip, dots = dots, spikes = Array.Empty<Spot>() };
    }
}
