using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace MyFault.Tools
{
    /// <summary>
    /// Makes the first 100 levels: 5 worlds of 20. For each place it invents many levels,
    /// lets the robot play them, and keeps the one closest to the difficulty wanted there.
    /// Run from the project folder:  dotnet run -c Release --project Tools/LevelMaker
    /// With a folder and a number, for example ". 20", it only tries the first 20 levels and saves nothing.
    /// </summary>
    static class Program
    {
        const int WorldSize = 20;
        const int Worlds = 5;
        const int Ideas = 60;
        const int MaxPush = 4;
        const double MaxSpeed = 2.5;
        const double TapErrorMs = 45;
        const double MinSeconds = 4.5, MaxSeconds = 19;

        // Chance of winning wanted at each place in a world. 10 is tricky, 11 is a break, 20 is the boss.
        // The first three levels of the game are made by hand and easy. A level that shows something new is a little gentler.
        static readonly double[] WantedInWorld1 =
        {
            1.0, 1.0, 1.0, .88, .82, .86, .76, .82, .70, .54,
            1.0, .80, .66, .78, .60, .76, .56, .52, .48, .36
        };

        static readonly double[] WantedLater =
        {
            .94, .88, .84, .80, .76, .73, .70, .67, .64, .50,
            1.0, .72, .68, .64, .60, .56, .53, .50, .47, .35
        };

        sealed class Made
        {
            public Level Level;
            public int[] GoalTaps;
            public int[] SafeTaps;
            public double Chance;
            public double Seconds;
            public double GoalSeconds;
            public int Golds;
        }

        static int Main(string[] args)
        {
            CultureInfo.DefaultThreadCurrentCulture = CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            string root = args.Length > 0 ? args[0] : Directory.GetCurrentDirectory();
            string resources = Path.Combine(root, "Assets", "MyFault", "Resources");
            string tests = Path.Combine(root, "Assets", "MyFault", "Tests");
            if (!Directory.Exists(resources) || !Directory.Exists(tests))
            {
                Console.Error.WriteLine("Run this from the project folder.");
                return 1;
            }

            bool tryOut = args.Length > 1;
            var made = new Made[tryOut ? int.Parse(args[1]) : Worlds * WorldSize];
            var clock = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < made.Length; i++)
            {
                int number = i + 1;
                Level byHand = HandMade.Get(number);
                made[i] = byHand != null ? Check(byHand, 200) : Invent(number);
                if (made[i] == null)
                {
                    Console.Error.WriteLine($"Level {number}: no level that can be won was found.");
                    return 1;
                }
                made[i].Level.number = number;
                made[i].Level.goal = made[i].GoalTaps.Length;
                if (made[i].Level.tip == null) made[i].Level.tip = HandMade.Tip(number) ?? "";
                Made m = made[i];
                Console.WriteLine($"{number,3}  dots {m.Level.dots.Length,2}  start spikes {m.Level.spikes.Length}  speed {m.Level.speed:0.00}  goal {m.GoalTaps.Length,2}  {m.Seconds,4:0.0}s  win chance {m.Chance:P0}  {clock.Elapsed.TotalSeconds:0}s  {Extras(m.Level)}{(m.Golds > 0 ? $", star takes {m.Golds} gold" : "")}");
            }

            if (tryOut) return 0;
            File.WriteAllText(Path.Combine(resources, "levels.json"), LevelsJson(made));
            File.WriteAllText(Path.Combine(tests, "solutions.json"), SolutionsJson(made));
            File.WriteAllText(Path.Combine(root, "Tools", "LevelMaker", "LEVELS.md"), Report(made));
            return 0;
        }

        static Made Invent(int number)
        {
            int world = (number - 1) / WorldSize + 1, place = (number - 1) % WorldSize + 1;
            double wanted = (world == 1 ? WantedInWorld1 : WantedLater)[place - 1];
            Made best = null;
            double bestMiss = double.MaxValue;
            int push = 0;
            for (int round = 0; round < 6 && bestMiss > 0.04; round++)
            {
                // Still too easy? Then try faster and longer levels.
                if (best != null && best.Chance > wanted) push = Math.Min(push + 1, MaxPush);
                var ideas = new Made[Ideas];
                int start = number * 100000 + round * Ideas;
                Parallel.For(0, Ideas, k => ideas[k] = Check(Idea(world, place, push, new Random(start + k)), start + k));
                foreach (Made idea in ideas)
                {
                    // Skip levels that win themselves: those are kept for the jokes.
                    // Where there is gold, the star needs it.
                    if (idea == null || idea.Level.gold != null && idea.Golds == 0 || idea.GoalTaps.Length < 2 || idea.Seconds < MinSeconds || Math.Max(idea.Seconds, idea.GoalSeconds) > MaxSeconds) continue;
                    double miss = Math.Abs(idea.Chance - wanted);
                    if (miss >= bestMiss) continue;
                    best = idea;
                    bestMiss = miss;
                }
            }
            return best;
        }

        static Level Idea(int world, int place, int push, Random random)
        {
            bool late = place >= 13;
            int fewest = place <= 5 ? 3 : place <= 10 ? 4 : 5;
            int most = place <= 5 ? 5 : place <= 10 ? 7 : place <= 15 ? 8 : 10;
            double speed = 1.60 + 0.030 * place;

            // Every level starts with spikes on the ring. Each world adds something new, and later levels mix in what is known already.
            var level = new Level { spikes = StartSpikes(place == WorldSize ? 3 : 2, random) };
            switch (world)
            {
                case 1:
                    FirstWorld(level, place, random);
                    break;
                case 2:
                    level.pulse = Round(0.24 + 0.010 * place);
                    break;
                case 3:
                    level.fade = true;
                    if (late && random.Next(2) == 0) level.pulse = 0.3f;
                    break;
                case 4:
                    level.turn = true;
                    if (late) { if (random.Next(2) == 0) level.fade = true; else level.pulse = 0.3f; }
                    break;
                case 5:
                    int without = random.Next(place == WorldSize ? 4 : 3);
                    level.turn = without != 0;
                    level.fade = without != 1;
                    level.pulse = without != 2 ? 0.3f : 0;
                    break;
            }

            speed *= 1 + 0.07 * push;
            most = Math.Min(10, most + push / 2);
            level.speed = Round(Math.Min(MaxSpeed, speed + (random.NextDouble() - 0.5) * 0.12));
            level.dots = Dots(random.Next(fewest, most + 1), level, random);
            if (level.gold != null) level.gold = GoldTimes(level.dots.Length, random);
            return level;
        }

        // The first 20 levels bring something new every two to four levels, so they never feel the same for long.
        static void FirstWorld(Level level, int place, Random random)
        {
            if (place is 6 or 7 or 10 or 15 or 19 or 20) level.move = Round((place <= 7 ? 0.35 : 0.45) + random.NextDouble() * 0.25);
            if (place is 8 or 9 or 10 or 13 or 17 or 18 or 20) level.gold = Array.Empty<int>();
            if (place is 12 or 13 or 19 or 20) level.pulse = Round(0.30 + random.NextDouble() * 0.12);
            if (place is 14 or 15 or 18) level.fade = true;
            if (place is 16 or 17) level.turn = true;
        }

        // Gold comes once in a short level and twice in a longer one, when there are some spikes to take away.
        static int[] GoldTimes(int dots, Random random)
        {
            int first = random.Next(2, Math.Max(3, dots - 2));
            return dots >= 6 && first + 2 < dots ? new[] { first, random.Next(first + 2, dots) } : new[] { first };
        }

        static Spot[] StartSpikes(int count, Random random)
        {
            var spikes = new List<Spot>();
            while (spikes.Count < count)
            {
                // Never right at the start, and never so close to each other that they make a wall.
                var spot = new Spot(random.Next(60, 330), random.Next(2) == 0 ? 1 : -1);
                if (spikes.All(s => Apart(s.deg, spot.deg) > 45)) spikes.Add(spot);
            }
            return spikes.ToArray();
        }

        static Spot[] Dots(int count, Level level, Random random)
        {
            var dots = new Spot[count];
            double at = 0;
            int side = 1, direction = 1;
            for (int i = 0; i < count; i++)
            {
                Spot spot;
                double next;
                do
                {
                    next = at + direction * (80 + random.NextDouble() * 190);
                    spot = new Spot((int)Math.Round((next % 360 + 360) % 360) % 360, random.NextDouble() < 0.65 ? -side : side);
                }
                while (level.spikes.Any(s => Apart(s.deg, spot.deg) < (s.side == spot.side ? 45 : 25)));
                dots[i] = spot;
                at = next;
                side = spot.side;
                if (level.turn) direction = -direction;
            }
            return dots;
        }

        static int Apart(int a, int b)
        {
            int d = Math.Abs(a - b) % 360;
            return d > 180 ? 360 - d : d;
        }

        /// <summary>Let the robot play the level. Null if it finds no comfortable way to win.</summary>
        static Made Check(Level level, int seed)
        {
            if (level.gold != null && Solver.GoldShows(level, 80, seed) < 0.8) return null;
            int[] goal = Solver.Solve(level, 35, 30, 14, seed);
            if (goal == null) return null;
            Made made = null;
            foreach (double room in new double[] { 35, 60, 85, 110 })
            {
                int[] taps = room == 35 ? goal : Solver.Solve(level, room, 30, 14, seed);
                if (taps == null) break;
                if (!(Solver.WinChance(level, taps, TapErrorMs, 240, seed) is double chance)) continue;
                if (made != null && chance <= made.Chance) continue;
                if (!Solver.Replay(level, taps, out double seconds, out _)) continue;
                made = new Made { Level = level, GoalTaps = goal, SafeTaps = taps, Chance = chance, Seconds = seconds };
            }
            if (made == null || !Solver.Replay(level, goal, out made.GoalSeconds, out made.Golds)) return null;
            return made;
        }

        static float Round(double value) => (float)Math.Round(value, 2);

        static string LevelsJson(Made[] made)
        {
            var text = new StringBuilder("{\"levels\":[\n");
            for (int i = 0; i < made.Length; i++)
            {
                Level l = made[i].Level;
                text.Append($"{{\"number\":{l.number},\"speed\":{l.speed:0.##},\"turn\":{(l.turn ? "true" : "false")},\"pulse\":{l.pulse:0.##},\"fade\":{(l.fade ? "true" : "false")},{(l.move > 0 ? $"\"move\":{l.move:0.##}," : "")}{(l.gold != null ? $"\"gold\":[{string.Join(",", l.gold)}]," : "")}\"goal\":{l.goal},\"tip\":\"{l.tip}\",\"spikes\":{Spots(l.spikes)},\"dots\":{Spots(l.dots)}}}");
                text.Append(i < made.Length - 1 ? ",\n" : "\n");
            }
            return text.Append("]}\n").ToString();
        }

        static string Spots(Spot[] spots) => "[" + string.Join(",", spots.Select(s => $"{{\"deg\":{s.deg},\"side\":{s.side}}}")) + "]";

        static string SolutionsJson(Made[] made) =>
            "{\"solutions\":[\n" + string.Join(",\n", made.Select(m => $"{{\"number\":{m.Level.number},\"goal\":[{string.Join(",", m.GoalTaps)}],\"safe\":[{string.Join(",", m.SafeTaps)}]}}")) + "\n]}\n";

        static string Extras(Level l) => string.Join(", ", new[]
        {
            l.move > 0 ? "running dots" : null, l.gold != null ? "gold" : null, l.turn ? "turn" : null, l.pulse > 0 ? "slow-fast" : null, l.fade ? "fade" : null
        }.Where(x => x != null));

        static string Report(Made[] made)
        {
            var text = new StringBuilder("# The first 100 levels\n\nMade by the level maker. \"Win chance\" is the robot's guess for a player who knows the level and taps with a normal human error. It is a guide to difficulty, not to fun.\n");
            for (int i = 0; i < made.Length; i++)
            {
                if (i % WorldSize == 0) text.Append($"\n## World {i / WorldSize + 1}\n\n| Level | Dots | Start spikes | Speed | Extras | Tap goal | Seconds | Win chance |\n|---|---|---|---|---|---|---|---|\n");
                Made m = made[i];
                text.Append($"| {m.Level.number} | {m.Level.dots.Length} | {m.Level.spikes.Length} | {m.Level.speed:0.00} | {Extras(m.Level)} | {m.Level.goal} | {m.Seconds:0.0} | {m.Chance:P0} |\n");
            }
            return text.ToString();
        }
    }
}
