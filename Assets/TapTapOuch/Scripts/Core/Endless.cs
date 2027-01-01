using System;

namespace TapTapOuch
{
    /// <summary>
    /// The mode that never ends. Every ten dots a new stage starts: something new happens on the ring,
    /// it gets a little faster, and the player keeps more of their own spikes.
    /// </summary>
    public static class Endless
    {
        public const int StageDots = 10;

        const double FirstSpeed = 1.6, MoreSpeed = 0.05;
        const double TopSpeed = 2.3, TopSpeedOnRoads = 2.05, TopSpeedSlowFast = 2.1, TopSpeedInClouds = 1.9;

        // In a hurry there is time to go this far for every dot, in radians. Dots are about half a round apart.
        const double HurryWay = 5.6;

        const int FirstKeep = 3, MostKeep = 8;

        // What each stage brings: R fast road, W two fast roads, M running dots, P two blue dots at once, C clouds,
        // S slow and fast, O the ring turns on the screen, T every dot turns the player around, F fading spikes,
        // V every dot moves the spikes to the other side, X bombs, H hurry, K a crawling spike.
        static readonly string[] Plan = { "", "R", "M", "X", "P", "K", "V", "C", "H", "S", "O", "T", "F", "RP", "VX", "CM", "OS", "KR", "HR", "W", "PM", "CO", "MX", "KP", "RT", "PF" };

        // After the last one it goes on from here.
        const int Again = 13;

        /// <param name="stage">Counted from 0.</param>
        /// <param name="player">Where the player is, in degrees. A fast road never starts right under the player.</param>
        public static Level Stage(int stage, int seed, int player = 0, int direction = 1)
        {
            string plan = Plan[stage < Plan.Length ? stage : Again + (stage - Again) % (Plan.Length - Again)];
            double speed = Math.Min(TopSpeed, FirstSpeed + MoreSpeed * stage);
            var level = new Level { endless = true, seed = seed, keep = Math.Min(FirstKeep + stage, MostKeep), dots = Array.Empty<Spot>(), spikes = Array.Empty<Spot>(), tip = "" };
            bool hurry = false;
            foreach (char thing in plan)
            {
                switch (thing)
                {
                    case 'R': level.roads = new[] { RoadAhead(75, 110) }; Limit(TopSpeedOnRoads); break;
                    case 'W': level.roads = new[] { RoadAhead(70, 75), RoadAhead(210, 75) }; Limit(TopSpeedOnRoads); break;
                    case 'M': level.move = 0.45f; break;
                    case 'P': level.pair = true; break;
                    case 'C': level.clouds = true; Limit(TopSpeedInClouds); break;
                    case 'S': level.pulse = 0.33f; Limit(TopSpeedSlowFast); break;
                    case 'O': level.spin = stage % 2 == 0 ? 0.5f : -0.5f; break;
                    case 'T': level.turn = true; break;
                    case 'F': level.fade = true; break;
                    case 'V': level.flip = true; break;
                    case 'X': level.bombs = new[] { stage * StageDots + 2, stage * StageDots + 6 }; break;
                    case 'H': hurry = true; break;
                    case 'K': level.crawl = stage % 2 == 0 ? 0.3f : -0.3f; break;
                }
            }
            level.speed = (float)speed;
            if (hurry) level.time = (float)(StageDots * HurryWay / speed);

            int first = stage * StageDots;
            level.gold = stage == 0 ? new[] { 6 } : new[] { first + 3, first + 7 };
            return level;

            void Limit(double top) => speed = Math.Min(speed, top);

            Road RoadAhead(int away, int length) => new Road((player + (direction > 0 ? away : -away - length) + 720) % 360, length);
        }

        /// <summary>Where the next dot wants to be: well ahead of the player, and more often on the other side of the line.</summary>
        public static Spot Dot(int seed, int number, int player, int side, int direction)
        {
            int away = 80 + (int)(Chance(seed, number * 2) * 190);
            return new Spot((player + direction * away + 720) % 360, Chance(seed, number * 2 + 1) < 0.65 ? -side : side);
        }

        // A number from 0 to 1 that is always the same for the same seed and place, on every phone.
        static double Chance(int seed, int place)
        {
            unchecked
            {
                uint x = (uint)seed * 0x9E3779B1u + (uint)place * 0x85EBCA77u;
                x = (x ^ (x >> 15)) * 0x2C1B3C6Du;
                x = (x ^ (x >> 12)) * 0x297A2D39u;
                return (x ^ (x >> 15)) / 4294967296.0;
            }
        }
    }
}
