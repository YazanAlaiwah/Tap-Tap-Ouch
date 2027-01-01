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
    /// Makes the 50 levels: 5 worlds of 10. For each place it invents many levels,
    /// lets the robot play them, and keeps the one closest to the difficulty wanted there.
    /// Run from the project folder:  dotnet run -c Release --project Tools/LevelMaker
    /// With a folder and two numbers, for example ". 21 40", it only tries levels 21 to 40 and saves nothing.
    /// With a folder and "endless" it lets the robot play endless mode and tells how far it gets.
    /// </summary>
    static class Program
    {
        const int WorldSize = 10;
        const int Worlds = 5;
        const int Ideas = 60;

        // Goes up when the levels change so much that old stars mean nothing any more. The game then starts again at level 1.
        const int Version = 5;
        const int MaxPush = 4;
        const double MaxSpeed = 2.5;

        // From level 11 on nothing may crawl.
        const double MinSpeed = 1.68;
        const int EasyLevels = 5, MediumLevels = 10;

        // The fast road and the fast part of slow and fast come on top of this,
        // and with clouds or a turning screen the player needs time to see what is coming.
        const double MaxSpeedWithRoads = 2.1, MaxSpeedSlowFast = 2.15, MaxSpeedWithClouds = 1.95, MaxSpeedTurningScreen = 2.0;
        const double TapErrorMs = 45;
        const double MinSeconds = 4.5, MaxSeconds = 19, SecondsToSpare = 0.8;

        // In a hurry the fuse burns this much longer than the robot needs, so there is time to miss about one dot.
        // A crawling spike has to get this far along the ring, in radians, or nobody sees that it crawls.
        const double LeastCrawl = 0.9;

        const double ShortFuse = 1.3, LongFuse = 1.5, GentleFuse = 1.7, NoHurry = 60;

        // There are not many good ideas for the boss, so it gets more tries.
        const int IdeasForBoss = 300;

        // A level that shows something new needs at most this many taps more than it has dots, or the ring gets too full.
        const int GentleTaps = 2;

        // Chance of winning wanted at each level. 1 to 5 are easy, 6 to 10 are medium.
        // From 5 on something new comes every two or three levels, and the first level that shows it is gentler.
        static readonly double[] Wanted =
        {
            1.0, 1.0, 1.0, .95, .91, .87, .86, 1.0, .80, .72,
            .88, .80, .86, .74, .80, .86, .76, .86, .76, .72,
            .84, .66, .88, .74, .68, .80, 1.0, .86, .76, .80,
            .62, .84, .72, .62, .78, .66, .60, .70, .64, .60,
            .64, .62, .60, .58, .56, .56, .54, .52, .50, .40
        };

        // The robot sees through clouds and never gets dizzy. People do, so those levels are made a little easier than that.
        const double EasierWithClouds = 0.08, EasierTurningScreen = 0.05;

        // What comes together in each level, so that no stretch of the game feels the same for long.
        // R fast road, W two fast roads, L one very long fast road, P two blue dots at once, C clouds,
        // M running dots, G gold, T every dot turns the player around, O the ring turns on the screen,
        // S slow and fast, F fading spikes, V every dot moves the spikes to the other side, X bomb, H hurry, K one of the waiting spikes crawls, 3 three spikes at the start, B boss. A dot is a plain level, a dash is made by hand.
        static readonly string[] Plan = (
            "- - - . R . G - W 3 " +
            "V RV P RG VG X PV K VX RX " +
            "M PM C CG MV S - H H T " +
            "KG O OV OP F KF HM L OR CM " +
            "RMX CP VSG KP HWP COX KT VMH WPG 3KMGSOVXB").Split(' ');

        // The levels that show something for the first time. Flip and hurry get a second one. Someone who doesn't know the level yet has a real chance there.
        static readonly int[] Intros = { 5, 7, 9, 11, 12, 13, 16, 18, 21, 23, 26, 28, 29, 30, 32, 35 };

        sealed class Made
        {
            public Level Level;
            public int[] GoalTaps;
            public int[] SafeTaps;
            public double Chance;
            public double ChanceWithoutPlan;
            public double Seconds;
            public double GoalSeconds;
            public int Golds;
            public int Bombs;
            public double SecondsOnRoad;
            public double Crawled;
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

            if (args.Length > 1 && args[1] == "endless") return TryEndless();

            bool tryOut = args.Length > 1;
            int first = tryOut ? int.Parse(args[1]) : 1, last = tryOut ? int.Parse(args[args.Length - 1]) : Worlds * WorldSize;
            var made = new Made[last];
            var clock = System.Diagnostics.Stopwatch.StartNew();
            for (int i = first - 1; i < last; i++)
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
                Console.WriteLine($"{number,3}  dots {m.Level.dots.Length,2}  start spikes {m.Level.spikes.Length}  speed {m.Level.speed:0.00}  goal {m.GoalTaps.Length,2}  {m.Seconds,4:0.0}s  win chance {m.Chance:P0}  without plan {m.ChanceWithoutPlan:P0}  {clock.Elapsed.TotalSeconds:0}s  {Extras(m.Level)}{(m.Golds > 0 ? $", star takes {m.Golds} gold" : "")}{(m.Bombs > 0 ? $", star takes {m.Bombs} bombs" : "")}");
            }

            if (tryOut) return 0;
            File.WriteAllText(Path.Combine(resources, "levels.json"), LevelsJson(made));
            File.WriteAllText(Path.Combine(tests, "solutions.json"), SolutionsJson(made));
            File.WriteAllText(Path.Combine(root, "Tools", "LevelMaker", "LEVELS.md"), Report(made));
            return 0;
        }

        static Made Invent(int number)
        {
            double wanted = Wanted[number - 1];
            string plan = Plan[number - 1];
            if (plan.Contains('C')) wanted += EasierWithClouds;
            if (plan.Contains('O')) wanted += EasierTurningScreen;
            wanted = Math.Min(.95, wanted);
            // Without a plan a level may not be won more often than this, or it is too easy, and not much less often either.
            bool gentle = number <= MediumLevels || Array.IndexOf(Intros, number) >= 0;
            double most = number <= EasyLevels ? 1 : Math.Min(wanted + 0.05, gentle ? 0.75 : 0.6), least = number <= EasyLevels ? 0.5 : gentle ? 0.3 : wanted * 0.15;
            Made best = null;
            double bestMiss = double.MaxValue;
            int push = 0;
            for (int round = 0; round < 6 && bestMiss > 0.04; round++)
            {
                // Still too easy? Then try faster and longer levels. Too hard? Then slower and shorter ones.
                if (best != null && best.Chance > wanted) push = Math.Min(push + 1, MaxPush);
                else if (round > 0) push = Math.Max(push - 1, -MaxPush);
                var ideas = new Made[plan.Contains('B') ? IdeasForBoss : Ideas];
                int start = number * 100000 + round * ideas.Length;
                Parallel.For(0, ideas.Length, k => ideas[k] = Check(Idea(number, push, new Random(start + k)), start + k, least, most, gentle));
                foreach (Made idea in ideas)
                {
                    // Skip levels that win themselves: those are kept for the jokes.
                    // Where there is gold or a bomb, the star needs it. In a hurry a good player still has a little time left. Where there is a fast road, the player has to use it.
                    if (idea == null || idea.Level.gold != null && idea.Golds == 0 || idea.Level.bombs != null && idea.Bombs == 0 || idea.Level.roads != null && idea.SecondsOnRoad < 0.7 || idea.Level.crawl != 0 && idea.Crawled < LeastCrawl || idea.GoalTaps.Length < 2 || gentle && idea.GoalTaps.Length > idea.Level.dots.Length + GentleTaps || idea.Seconds < MinSeconds || Math.Max(idea.Seconds, idea.GoalSeconds) > MaxSeconds
                        || idea.Level.time > 0 && Math.Max(idea.Seconds, idea.GoalSeconds) > idea.Level.time - SecondsToSpare) continue;
                    double miss = Math.Abs(idea.Chance - wanted);
                    if (miss >= bestMiss) continue;
                    best = idea;
                    bestMiss = miss;
                }
            }
            return best;
        }

        static Level Idea(int number, int push, Random random)
        {
            // The harder the level has to be, the longer and faster are the first ideas for it.
            int place = Math.Max(1, (int)Math.Round((0.95 - Wanted[number - 1]) * 34));
            int fewest = place <= 3 ? 3 : place <= 7 ? 4 : 5;
            int most = place <= 3 ? 5 : place <= 7 ? 7 : place <= 11 ? 8 : 10;
            double speed = 1.60 + 0.030 * place;

            string plan = Plan[number - 1];
            var level = new Level { spikes = StartSpikes(plan.Contains('3') ? 3 : 2, random) };
            FollowPlan(level, plan, random);
            if (level.pair) { fewest++; most = Math.Max(most, fewest + 2); }
            if (level.boss) fewest = 8;

            speed *= 1 + 0.07 * push;
            most = Math.Max(fewest, Math.Min(10, most + push / 2));
            double top = MaxSpeed;
            if (level.roads != null) top = Math.Min(top, MaxSpeedWithRoads);
            if (level.pulse > 0) top = Math.Min(top, MaxSpeedSlowFast);
            if (level.clouds) top = Math.Min(top, MaxSpeedWithClouds);
            if (level.spin != 0) top = Math.Min(top, MaxSpeedTurningScreen);
            level.speed = Round(Math.Clamp(speed + (random.NextDouble() - 0.5) * 0.12, number > MediumLevels ? MinSpeed : 0, top));
            level.dots = Dots(random.Next(fewest, most + 1), level, random);
            if (level.gold != null) level.gold = GoldTimes(level.dots.Length, random);
            if (level.bombs != null) level.bombs = BombTimes(level, random);
            return level;
        }

        static void FollowPlan(Level level, string plan, Random random)
        {
            foreach (char thing in plan)
            {
                switch (thing)
                {
                    case 'R': level.roads = OneRoad(75, 120, random); break;
                    case 'L': level.roads = OneRoad(170, 230, random); break;
                    case 'W': level.roads = TwoRoads(random); break;
                    case 'P': level.pair = true; break;
                    case 'C': level.clouds = true; break;
                    case 'M': level.move = Round((level.clouds ? 0.35 : 0.45) + random.NextDouble() * 0.25); break;
                    case 'G': level.gold = Array.Empty<int>(); break;
                    case 'T': level.turn = true; break;
                    case 'S': level.pulse = Round((level.clouds ? 0.20 : 0.30) + random.NextDouble() * 0.12); break;
                    case 'F': level.fade = true; break;
                    case 'K': level.crawl = Round((random.Next(2) == 0 ? 1 : -1) * (0.25 + random.NextDouble() * 0.15)); break;
                    case 'O': level.spin = Round((random.Next(2) == 0 ? 1 : -1) * (0.45 + random.NextDouble() * 0.2)); break;
                    case 'B': level.boss = true; break;
                    case 'V': level.flip = true; break;
                    case 'X': level.bombs = Array.Empty<int>(); break;
                    case 'H': level.time = (float)NoHurry; break;
                    case '3': case '.': break;
                    default: throw new ArgumentException("What is " + thing + "?");
                }
            }
        }

        // Fast roads keep away from the place where the player starts, and two of them leave some normal ring in between.
        const int FirstRoadDegree = 30, LastRoadDegree = 340, BetweenRoads = 45;

        static Road[] OneRoad(int shortest, int longest, Random random)
        {
            int length = random.Next(shortest, longest + 1);
            return new[] { new Road(random.Next(FirstRoadDegree, LastRoadDegree - length + 1), length) };
        }

        static Road[] TwoRoads(Random random)
        {
            int a = random.Next(55, 86), b = random.Next(55, 86);
            int from = random.Next(FirstRoadDegree, LastRoadDegree - a - b - BetweenRoads + 1);
            return new[] { new Road(from, a), new Road(random.Next(from + a + BetweenRoads, LastRoadDegree - b + 1), b) };
        }

        // Gold comes once in a short level and twice in a longer one, when there are some spikes to take away.
        static int[] GoldTimes(int dots, Random random)
        {
            int first = random.Next(2, Math.Max(3, dots - 2));
            return dots >= 6 && first + 2 < dots ? new[] { first, random.Next(first + 2, dots) } : new[] { first };
        }

        // A bomb comes once in a short level and twice in a longer one, and not together with the gold.
        static int[] BombTimes(Level level, Random random)
        {
            var free = Enumerable.Range(1, level.dots.Length - 2).Where(n => !(level.gold ?? Array.Empty<int>()).Contains(n)).OrderBy(_ => random.Next()).ToArray();
            return free.Take(level.dots.Length >= 6 ? 2 : 1).OrderBy(n => n).ToArray();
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
        static Made Check(Level level, int seed, double leastWithoutPlan = 0, double mostWithoutPlan = 1, bool gentle = false)
        {
            (double wins, double gold, double bomb) = Solver.PlayWithoutPlan(level, 80, seed);
            if (wins < leastWithoutPlan || wins > mostWithoutPlan || level.gold != null && gold < 0.8 || level.bombs != null && bomb < 0.8) return null;
            int[] goal = Solver.Solve(level, 35, 30, 14, seed);
            if (goal == null) return null;
            Made made = null;
            foreach (double room in new double[] { 35, 60, 85, 110 })
            {
                int[] taps = room == 35 ? goal : Solver.Solve(level, room, 30, 14, seed);
                if (taps == null) break;
                if (!(Solver.WinChance(level, taps, TapErrorMs, 240, seed) is double chance)) continue;
                if (made != null && chance <= made.Chance) continue;
                Run run = Solver.Replay(level, taps, out double onRoad, out double crawled);
                if (run == null) continue;
                made = new Made { Level = level, GoalTaps = goal, SafeTaps = taps, Chance = chance, ChanceWithoutPlan = wins, Seconds = run.Time, SecondsOnRoad = onRoad, Crawled = crawled };
            }
            Run star = Solver.Replay(level, goal, out double starOnRoad, out _);
            if (made == null || star == null) return null;
            made.GoalSeconds = star.Time;
            made.Golds = star.GoldTaken;
            made.Bombs = star.BombsTaken;
            made.SecondsOnRoad = Math.Min(made.SecondsOnRoad, starOnRoad);
            return level.time <= 0 || LightFuse(made, seed, leastWithoutPlan, gentle) ? made : null;
        }

        // Now that it is clear how long the level takes, the fuse gets its length. False if that makes the level too hard.
        static bool LightFuse(Made made, int seed, double leastWithoutPlan, bool gentle)
        {
            double longer = gentle ? GentleFuse : ShortFuse + new Random(seed).NextDouble() * (LongFuse - ShortFuse);
            made.Level.time = Round(Math.Round(Math.Max(made.Seconds, made.GoalSeconds) * longer, 1));
            made.ChanceWithoutPlan = Solver.PlayWithoutPlan(made.Level, 80, seed).Wins;
            if (made.ChanceWithoutPlan < leastWithoutPlan || !(Solver.WinChance(made.Level, made.SafeTaps, TapErrorMs, 240, seed) is double chance)) return false;
            made.Chance = chance;
            return true;
        }

        // Lets the robot without a plan play endless mode many times, and tells how far it gets.
        static int TryEndless()
        {
            var scores = new int[400];
            var seconds = new double[scores.Length];
            Parallel.For(0, scores.Length, i => (scores[i], seconds[i]) = Solver.PlayEndless(i + 1));
            Array.Sort(scores);
            Array.Sort(seconds);
            foreach (double part in new[] { 0.1, 0.25, 0.5, 0.75, 0.9, 0.99 })
                Console.WriteLine($"{part:P0} get at most {scores[(int)(part * scores.Length)]} dots, {seconds[(int)(part * scores.Length)]:0} seconds");
            var ends = new int[20];
            foreach (int score in scores) ends[Math.Min(score / Endless.StageDots, ends.Length - 1)]++;
            Console.WriteLine("ended in stage: " + string.Join(" ", ends));
            return 0;
        }

        static float Round(double value) => (float)Math.Round(value, 2);

        static string LevelsJson(Made[] made)
        {
            var text = new StringBuilder($"{{\"version\":{Version},\"levels\":[\n");
            for (int i = 0; i < made.Length; i++)
            {
                Level l = made[i].Level;
                text.Append($"{{\"number\":{l.number},\"speed\":{l.speed:0.##},\"turn\":{(l.turn ? "true" : "false")},\"pulse\":{l.pulse:0.##},\"fade\":{(l.fade ? "true" : "false")},{(l.move > 0 ? $"\"move\":{l.move:0.##}," : "")}{(l.crawl != 0 ? $"\"crawl\":{l.crawl:0.##}," : "")}{(l.gold != null ? $"\"gold\":[{string.Join(",", l.gold)}]," : "")}{(l.roads != null ? $"\"roads\":[{string.Join(",", l.roads.Select(r => $"{{\"from\":{r.from},\"length\":{r.length}}}"))}]," : "")}{(l.pair ? "\"pair\":true," : "")}{(l.clouds ? "\"clouds\":true," : "")}{(l.spin != 0 ? $"\"spin\":{l.spin:0.##}," : "")}{(l.flip ? "\"flip\":true," : "")}{(l.bombs != null ? $"\"bombs\":[{string.Join(",", l.bombs)}]," : "")}{(l.time > 0 ? $"\"time\":{l.time:0.#}," : "")}{(l.boss ? "\"boss\":true," : "")}\"goal\":{l.goal},\"tip\":\"{l.tip}\",\"spikes\":{Spots(l.spikes)},\"dots\":{Spots(l.dots)}}}");
                text.Append(i < made.Length - 1 ? ",\n" : "\n");
            }
            return text.Append("]}\n").ToString();
        }

        static string Spots(Spot[] spots) => "[" + string.Join(",", spots.Select(s => $"{{\"deg\":{s.deg},\"side\":{s.side}}}")) + "]";

        static string SolutionsJson(Made[] made) =>
            "{\"solutions\":[\n" + string.Join(",\n", made.Select(m => $"{{\"number\":{m.Level.number},\"goal\":[{string.Join(",", m.GoalTaps)}],\"safe\":[{string.Join(",", m.SafeTaps)}]}}")) + "\n]}\n";

        static string Extras(Level l) => string.Join(", ", new[]
        {
            l.boss ? "boss" : null, l.clouds ? "clouds" : null, l.spin != 0 ? "turning screen" : null, l.roads == null ? null : l.roads.Length > 1 ? "two fast roads" : l.roads[0].length > 150 ? "long fast road" : "fast road",
            l.pair ? "two dots" : null, l.move > 0 ? "running dots" : null, l.crawl != 0 ? "crawling spike" : null, l.flip ? "flip" : null, l.bombs != null ? "bomb" : null, l.time > 0 ? $"hurry {l.time:0.#} s" : null, l.gold != null ? "gold" : null, l.turn ? "turn" : null, l.pulse > 0 ? "slow-fast" : null, l.fade ? "fade" : null
        }.Where(x => x != null));

        static string Report(Made[] made)
        {
            var text = new StringBuilder("# The 50 levels\n\nMade by the level maker. \"Win chance\" is the robot's guess for a player who knows the level and taps with a normal human error. \"Without plan\" is for a player who only reacts to what comes. Both are a guide to difficulty, not to fun.\n");
            for (int i = 0; i < made.Length; i++)
            {
                if (i % WorldSize == 0) text.Append($"\n## World {i / WorldSize + 1}\n\n| Level | Dots | Start spikes | Speed | Extras | Tap goal | Seconds | Win chance | Without plan |\n|---|---|---|---|---|---|---|---|---|\n");
                Made m = made[i];
                text.Append($"| {m.Level.number} | {m.Level.dots.Length} | {m.Level.spikes.Length} | {m.Level.speed:0.00} | {Extras(m.Level)} | {m.Level.goal} | {m.Seconds:0.0} | {m.Chance:P0} | {m.ChanceWithoutPlan:P0} |\n");
            }
            return text.ToString();
        }
    }
}
