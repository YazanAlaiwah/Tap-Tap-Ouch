using System;

namespace MyFault.Tools
{
    /// <summary>The levels made by hand: the first three, which teach the game, and one joke in each world.</summary>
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

                case 11: return Make(1.70f, "Do nothing.", Out(150), Out(330), Out(200));
                case 31:
                {
                    Level level = Make(1.75f, "Do nothing. Again.", Out(170), Out(20), Out(200), Out(60));
                    level.turn = true;
                    return level;
                }
                case 51:
                {
                    Level level = Make(1.75f, "One tap. Just one.", Out(120), Out(260), In(80), In(200));
                    level.pulse = 0.3f;
                    return level;
                }
                case 71:
                {
                    Level level = Make(1.45f, "Remember level 1?", Out(100), In(250));
                    level.fade = true;
                    return level;
                }
                case 91:
                {
                    Level level = Make(1.75f, "Looks scary. Do nothing.", Out(140), Out(300), Out(170), Out(20));
                    level.spikes = new[] { In(25), In(65), In(105), In(145), In(185), In(225), In(265), In(305), In(345) };
                    return level;
                }
            }
            return null;
        }

        public static string Tip(int number)
        {
            switch (number)
            {
                case 4: return "Fewer taps, fewer spikes.";
                case 10: return "A tricky one.";
                case 20: return "Boss level.";
                case 21: return "Blue dots turn you around.";
                case 40: return "Boss level. Back and forth.";
                case 41: return "Slow. Fast. Slow. Fast.";
                case 60: return "Boss level. Mind the speed.";
                case 61: return "Your spikes fade. They're still there.";
                case 80: return "Boss level. Good memory?";
                case 81: return "A spike is already here. Not your fault. Yet.";
                case 100: return "Level 100. This one is on you.";
            }
            return null;
        }

        static Level Make(float speed, string tip, params Spot[] dots) =>
            new Level { speed = speed, tip = tip, dots = dots, spikes = Array.Empty<Spot>() };
    }
}
