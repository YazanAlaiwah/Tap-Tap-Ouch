using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace TapTapOuch.Tools
{
    /// <summary>
    /// Makes the 200 levels: 20 waves of 10, each from easy to really hard and then a short or funny one. For each place it invents many levels,
    /// lets the robot play them, and keeps the one closest to the difficulty wanted there.
    /// Run from the project folder:  dotnet run -c Release --project Tools/LevelMaker
    /// With a folder and two numbers, for example ". 21 40", it only tries levels 21 to 40 and saves nothing.
    /// With a folder, "remake" and some numbers, for example ". remake 21 40", it makes only levels 21 and 40 again and leaves the others as they are.
    /// With a folder and "players" twenty different players try every level, and PLAYERS.md tells how many of them win. Two numbers after it choose the levels.
    /// With a folder and "daily" it makes the daily levels. Numbers after it choose the days, and the other days stay as they are.
    /// With a folder and "endless" it lets the robot play endless mode and tells how far it gets.
    /// </summary>
    static class Program
    {
        const int WaveSize = 10;
        const int Waves = 20;
        const int Ideas = 40;

        // Goes up when the levels change so much that old stars mean nothing any more. The game then starts again at level 1.
        const int Version = 7;
        const int MinPush = -5, MaxPush = 10;
        const double MaxSpeed = 2.5;

        // From level 11 on nothing may crawl.
        const double MinSpeed = 1.68;
        const int TeachingLevels = 10;

        // The fast road and the fast part of slow and fast come on top of this,
        // and with clouds or a turning screen the player needs time to see what is coming.
        const double MaxSpeedWithRoads = 2.1, MaxSpeedSlowFast = 2.15, MaxSpeedWithClouds = 1.95, MaxSpeedTurningScreen = 2.0;
        const double TapErrorMs = 45;
        const double MinSeconds = 4.5, MaxSeconds = 19, MaxLongSeconds = 27, MaxBossSeconds = 26, SecondsToSpare = 0.8;

        // A long level has this many dots, and only the newest spikes of the player stay.
        const int FewestLong = 12, MostLong = 14, LongKeep = 5;

        // In a hurry the fuse burns this much longer than the robot needs, so there is time to miss about one dot.
        // A crawling spike has to get this far along the ring, in radians, or nobody sees that it crawls.
        const double LeastCrawl = 0.9;

        const double ShortFuse = 1.3, LongFuse = 1.5, GentleFuse = 1.7, NoHurry = 60;

        // More dots than this fit only in a long level, and more waiting spikes leave no room to play.
        const int MostDots = 12, BossDots = 9, MostSpikes = 4;

        // With two dots on the ring there is always a way out, so it takes more spikes to make that hard.
        const int MostSpikesWithTwoDots = 5;

        // First a few quick looks to find out how many dots and spikes it takes. Then, after so many rounds, the best idea so far has to do.
        const int QuickIdeas = 24, MaxQuickRounds = 7, MaxRounds = 15;

        // So many levels are made at the same time.
        const int AtOnce = 8;

        // There are not many good ideas for the boss, so it gets more tries.
        const int IdeasForBoss = 160;

        // The same goes for a level with three things at once, and even more for one with four or more.
        const int IdeasForThree = 60, IdeasForFour = 100;

        // A level that shows something new needs at most this many taps more than it has dots, or the ring gets too full.
        const int GentleTaps = 2;

        // How many of the 20 players in Players should win, with five tries each. 16 and more is easy, 6 to 15 is medium, and less is hard.
        static readonly double[] FirstWanted = { 20, 20, 20, 20, 20, 19.5, 19.5, 19, 18.5, 20 };

        const double WantedOfNew = 17.5, WantedOfShort = 19, FirstBoss = 3, LastBoss = 2;
        const int BossEvery = 100;

        // Every wave starts with three easy levels, then come four medium and two hard ones, and it ends with a short one to relax.
        // Every wave is a little harder than the one before. Whatever is new is easy the first time.
        static double Wanted(int number)
        {
            if (IsDaily(number)) return DailyWanted[(number - DailyFrom - 1) % DailyWanted.Length];
            if (number <= FirstWanted.Length) return FirstWanted[number - 1];
            if (number % BossEvery == 0) return number == BossEvery ? FirstBoss : LastBoss;
            if (IsNew(number)) return WantedOfNew;
            double later = (number - FirstWanted.Length - 1) / (double)(Waves * WaveSize - FirstWanted.Length - 1);
            int place = number % WaveSize;
            switch (place)
            {
                case 0: return WantedOfShort;
                case 1: return Between(19, 18.5);
                case 2: return Between(18.5, 17.5);
                case 3: return Between(17.5, 17);
                case 8: return Between(5, 3.5);
                case 9: return Between(4, 2.5);
                default: return Between(14, 12) - (place - 4) * 1.5;
            }

            double Between(double first, double last) => first + (last - first) * later;
        }

        static bool IsNew(int number) => Array.IndexOf(Intros, number) >= 0;

        // The players see through clouds a little too well and never get dizzy. People do, so those levels are made a little easier than that.
        const double EasierWithClouds = 1, EasierTurningScreen = 1;

        // Whoever knows a level and taps with a normal human error has to win at least this often, or it is not hard but unfair.
        const double FairEasy = 0.6, FairMedium = 0.4, FairHard = 0.25;

        // What comes together in each level, so that no stretch of the game feels the same for long.
        // R fast road, W two fast roads, L one very long fast road, P two blue dots at once, C clouds,
        // M running dots, G gold, T every dot turns the player around, O the ring turns on the screen,
        // S slow and fast, F fading spikes, V every dot moves the spikes to the other side, X bomb, H hurry, K one of the waiting spikes crawls, Y two of them crawl,
        // N a long level where old spikes go away, Z as many bombs as fit, 3 three spikes at the start, B boss. A dot is a plain level, a dash is made by hand.
        // P is never in the second half of a wave: with two dots there is nearly always a way out, so it can't be hard.
        static readonly string[] Plan = (
            "- - - . R . G 3 W - " +
            "V RV P RG X VG K KV WV - " +
            "M RM PG MV KX RV MG MVX KMG - " +
            "C CG PX CM RK CV KG CVG KMV - " +
            "S SG SP KV WX SM CX SMV SKX G " +
            "H HR HP SK CMG HV RKX HM HKG - " +
            "T TG TP RS HX TV CMV TK TMX - " +
            "RV GX HP TS CS KM WV TKX SVX P " +
            "XP WP SX RKG CV HT TM KSV HMV - " +
            "RT PVG HK CTG WM SXG TKV RKHG 3WMVX 3KMGSVXB " +
            "O OP KP OV CMX OG WSG OK OTX M " +
            "F PTX HRV FK FG FM CSV FV FWX V " +
            "L LP SKM LG CTG LV FX LHK LMV - " +
            "Y YG CPV YR OM YM HTM YS YMV - " +
            "N NG OPX NR FT NX CMV NK SMV R " +
            "Z ZP FPV ZR CTX ZK OS YM ZMV X " +
            "RPG KV OHM CSV YTM FLG NXV WKGH OMVX S " +
            "TX LP ZKG FSM CMS YHV OWT SMKV TSKV - " +
            "SG OVG HPX FYR CTMX LSK STV ZYM OWMH RG " +
            "WG KX HPS FTVG CMSX YLH NOK HTKV 3WMYV YMGSOVXB").Split(' ');

        // The daily levels, one line for each week. The first day is a Friday. The letters are the same as above.
        // Only add weeks at the end: on the same day everybody has to get the same level, also with an older version of the game.
        static readonly string[] DailyPlan = (
            "MG KV SKX RP CG TV OM " +
            "HV FM KVG PX RS CX TK " +
            "SG YM SVX PG RK FV OT " +
            "CM HX TKV MP LG KG FX " +
            "ZK SV KMG RV PS CG TM " +
            "OK YS HMV RG CP KX FG " +
            "WM CV SKG TP RX MV OG " +
            "NK TX FVX PV RM SG KS " +
            "HK ZM OVX CX PG WG TS " +
            "YV LK CSV RT KP MX OV").Split(' ');

        // So many of the 20 win on a Friday, a Saturday and so on. Monday is easy, and Sunday is for people with time.
        static readonly double[] DailyWanted = { 10, 7, 4, 15, 14, 12, 11 };

        // The level maker counts the daily levels from here, so that they don't get mixed up with the others.
        const int DailyFrom = 1000;

        static bool IsDaily(int number) => number > DailyFrom;

        static ref string PlanOf(int number)
        {
            if (IsDaily(number)) return ref DailyPlan[number - DailyFrom - 1];
            return ref Plan[number - 1];
        }

        // The levels that show something for the first time. Flip and hurry get a second one. Someone who doesn't know the level yet has a real chance there.
        static readonly int[] Intros = { 5, 7, 9, 11, 12, 13, 15, 17, 21, 31, 41, 51, 52, 61, 101, 111, 121, 131, 141, 151 };

        sealed class Made
        {
            public Level Level;
            public int[] GoalTaps;
            public int[] SafeTaps;
            public double Chance;
            public Players.Result Players;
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
            string resources = Path.Combine(root, "Assets", "TapTapOuch", "Resources");
            string tests = Path.Combine(root, "Assets", "TapTapOuch", "Tests");
            if (!Directory.Exists(resources) || !Directory.Exists(tests))
            {
                Console.Error.WriteLine("Run this from the project folder.");
                return 1;
            }

            if (args.Length > 1 && args[1] == "endless") return TryEndless();
            if (args.Length > 1 && args[1] == "players") return Players.Run(root, args.Length > 2 ? int.Parse(args[2]) : 1, args.Length > 2 ? int.Parse(args[args.Length - 1]) : Waves * WaveSize);

            if (args.Length > 1 && args[1] == "daily") return MakeDaily(resources, tests, args.Skip(2).Select(int.Parse).ToArray());

            if (args.Length > 1 && args[1] == "remake")
            {
                // Every level is saved as soon as it is ready, so a long run can stop and go on later.
                var failed = new List<int>();
                var saving = new object();
                Parallel.ForEach(Partitioner.Create(args.Skip(2).Select(int.Parse).ToArray(), EnumerablePartitionerOptions.NoBuffering), new ParallelOptions { MaxDegreeOfParallelism = AtOnce }, number =>
                {
                    Made made = Make(number);
                    lock (saving) Save(made, number);
                });
                return failed.Count;

                void Save(Made made, int number)
                {
                    if (made == null)
                    {
                        failed.Add(number);
                        return;
                    }
                    string start = $"{{\"number\":{number},";
                    ReplaceLine(Path.Combine(resources, "levels.json"), start, LevelLine(made));
                    ReplaceLine(Path.Combine(tests, "solutions.json"), start, SolutionLine(made));
                    ReplaceLine(Path.Combine(root, "Tools", "LevelMaker", "LEVELS.md"), $"| {number} |", ReportRow(made));
                }
            }

            bool tryOut = args.Length > 1;
            int first = tryOut ? int.Parse(args[1]) : 1, last = tryOut ? int.Parse(args[args.Length - 1]) : Waves * WaveSize;
            var all = new Made[last];
            Parallel.For(first, last + 1, new ParallelOptions { MaxDegreeOfParallelism = AtOnce }, number => all[number - 1] = Make(number));
            if (all.Skip(first - 1).Contains(null)) return 1;

            if (tryOut) return 0;
            File.WriteAllText(Path.Combine(resources, "levels.json"), LevelsJson(all));
            File.WriteAllText(Path.Combine(tests, "solutions.json"), SolutionsJson(all));
            File.WriteAllText(Path.Combine(root, "Tools", "LevelMaker", "LEVELS.md"), Report(all));
            return 0;
        }

        // Makes the levels of these days, or of all days, and keeps the others. Each one is saved as soon as it is ready. Tells how many were not found.
        static int MakeDaily(string resources, string tests, int[] days)
        {
            string levels = Path.Combine(resources, "daily.json"), solutions = Path.Combine(tests, "daily-solutions.json");
            SortedDictionary<int, string> levelLines = Before(levels), solutionLines = Before(solutions);
            if (days.Length == 0) days = Enumerable.Range(1, DailyPlan.Length).ToArray();
            int missing = 0;
            var saving = new object();
            Parallel.ForEach(Partitioner.Create(days, EnumerablePartitionerOptions.NoBuffering), new ParallelOptions { MaxDegreeOfParallelism = AtOnce }, day =>
            {
                Made made = Make(DailyFrom + day);
                if (made == null)
                {
                    Interlocked.Increment(ref missing);
                    return;
                }
                made.Level.number = day;
                // The game tells what is in it.
                made.Level.tip = "";
                lock (saving)
                {
                    levelLines[day] = LevelLine(made);
                    solutionLines[day] = SolutionLine(made);
                    File.WriteAllText(levels, "{\"version\":1,\"levels\":[\n" + string.Join(",\n", levelLines.Values) + "\n]}\n");
                    File.WriteAllText(solutions, "{\"solutions\":[\n" + string.Join(",\n", solutionLines.Values) + "\n]}\n");
                }
            });
            return missing;

            SortedDictionary<int, string> Before(string file)
            {
                const string start = "{\"number\":";
                var lines = new SortedDictionary<int, string>();
                if (!File.Exists(file)) return lines;
                foreach (string line in File.ReadAllLines(file).Where(l => l.StartsWith(start, StringComparison.Ordinal)))
                    lines[int.Parse(line.Substring(start.Length, line.IndexOf(',') - start.Length))] = line.TrimEnd(',');
                return lines;
            }
        }

        static readonly System.Diagnostics.Stopwatch Clock = System.Diagnostics.Stopwatch.StartNew();

        // Makes one level and tells about it. Null if there is no fair way to win.
        static Made Make(int number)
        {
            Level byHand = HandMade.Get(number);
            Made m = byHand != null ? Check(byHand, 200, false) : Invent(number);
            // Some mixes leave no fair way to win. Then the level gets one thing less, but a boss stays a boss.
            while (m == null && byHand == null && PlanOf(number).Length > 2)
            {
                string plan = PlanOf(number);
                PlanOf(number) = plan.Remove(plan.TrimEnd('B').Length - 1, 1);
                Console.WriteLine($"{number,3}  nothing fair was found, trying {PlanOf(number)}");
                m = Invent(number);
            }
            if (m == null)
            {
                Console.Error.WriteLine($"Level {number}: no level that can be won was found.");
                return null;
            }
            m.Level.number = number;
            m.Level.goal = m.GoalTaps.Length;
            // Other players than the ones that chose the level, so luck doesn't count.
            m.Players = Players.Test(m.Level);
            if (m.Level.tip == null) m.Level.tip = HandMade.Tip(number) ?? "";
            Console.WriteLine($"{number,3}  dots {m.Level.dots.Length,2}  start spikes {m.Level.spikes.Length}  speed {m.Level.speed:0.00}  goal {m.GoalTaps.Length,2}  {m.Seconds,4:0.0}s  win chance {m.Chance:P0}  {m.Players.Winners:0.0} of 20 win, {m.Players.FirstTry:0.0} at once  {Clock.Elapsed.TotalSeconds:0}s  {Extras(m.Level)}{(m.Golds > 0 ? $", star takes {m.Golds} gold" : "")}{(m.Bombs > 0 ? $", {m.Bombs} bombs on the way" : "")}");
            return m;
        }

        // In the files every level has a line of its own.
        static void ReplaceLine(string file, string start, string line)
        {
            string[] lines = File.ReadAllText(file).Split('\n');
            int at = Array.FindIndex(lines, l => l.StartsWith(start, StringComparison.Ordinal));
            if (at < 0) throw new InvalidOperationException($"No line for \"{start}\" in {file}. Make all levels first.");
            lines[at] = line + (lines[at].TrimEnd().EndsWith(',') ? "," : "");
            File.WriteAllText(file, string.Join("\n", lines));
        }

        static Made Invent(int number)
        {
            string plan = PlanOf(number);
            double wanted = Wanted(number);
            if (plan.Contains('C')) wanted += EasierWithClouds;
            if (plan.Contains('O')) wanted += EasierTurningScreen;
            wanted = Math.Min(wanted, Players.Count);
            bool gentle = number <= TeachingLevels || IsNew(number), easy = wanted >= 15.5, hard = wanted <= 6.5;
            // After every round a little less is good enough, or some levels would take forever.
            double near = hard ? 4 : 5, closest = hard ? 0.8 : easy ? 1.6 : 1.2, goodEnough = closest;
            double longest = plan.Contains('N') ? MaxLongSeconds : plan.Contains('B') ? MaxBossSeconds : MaxSeconds;
            int push = 0, seed = number * 100000;

            // Too easy? Then more dots and spikes. Too hard? Then fewer. A quarter of the ideas in the right range is enough to choose from,
            // and with more spikes than necessary there are hardly any fair ones.
            for (int round = 0; round < MaxQuickRounds; round++)
            {
                var winners = new double[QuickIdeas];
                int start = seed;
                Parallel.For(0, winners.Length, k => winners[k] = Players.Guess(NewIdea(start + k), wanted - near, wanted + near, start + k));
                seed += winners.Length;
                double off = winners.Average() - wanted;
                if (winners.Count(w => Math.Abs(w - wanted) <= near) >= QuickIdeas / 4 || off > 0 && push == MaxPush || off < 0 && push == MinPush) break;
                push = Math.Clamp(push + Math.Sign(off) * (Math.Abs(off) > 6 ? 2 : 1), MinPush, MaxPush);
            }

            Made best = null;
            double bestMiss = double.MaxValue;
            int ideas = plan.Contains('B') ? IdeasForBoss : plan.Length >= 4 ? IdeasForFour : plan.Length == 3 ? IdeasForThree : Ideas;
            for (int round = 0; round < (best == null ? MaxRounds * 3 : MaxRounds) && bestMiss > goodEnough; round++)
            {
                goodEnough = closest * (1 + 0.12 * round);
                if (bestMiss <= goodEnough) break;
                var winners = new double[ideas];
                int start = seed;
                // The fuse of a hurry level is not lit yet, and it only makes the level harder.
                bool hurry = plan.Contains('H');
                double least = wanted - near, most = hurry ? Players.Count : wanted + near;
                Parallel.For(0, ideas, k => winners[k] = Players.Guess(NewIdea(start + k), least, most, start + k));
                seed += ideas;

                // The best guesses first, a few at a time, until one is good enough.
                int[] order = Enumerable.Range(0, ideas).Where(k => winners[k] >= least && winners[k] <= most).OrderBy(k => Math.Abs(winners[k] - wanted)).ToArray();
                for (int from = 0; from < order.Length && bestMiss > goodEnough; from += Players.Count)
                {
                    int[] some = order.Skip(from).Take(Players.Count).ToArray();
                    var made = new Made[some.Length];
                    var misses = new double[some.Length];
                    Parallel.For(0, some.Length, i =>
                    {
                        Made idea = Check(NewIdea(start + some[i]), start + some[i], gentle, IsGood, longest);
                        if (idea == null) return;
                        misses[i] = Miss(idea);
                        if (misses[i] < double.MaxValue) made[i] = idea;
                    });
                    for (int i = 0; i < some.Length; i++)
                    {
                        if (made[i] == null || misses[i] >= bestMiss) continue;
                        best = made[i];
                        bestMiss = misses[i];
                    }
                }
                // Nothing that could be won by this many was fair, so a little less.
                if (best == null && round % 7 == 6) push = Math.Max(push - 1, MinPush);
            }
            return best;

            Level NewIdea(int of)
            {
                Level level = Idea(number, wanted, push, new Random(of));
                level.number = number;
                return level;
            }

            // Skip levels that win themselves: those are kept for the jokes.
            // Where there is gold, the star needs it. Where there is a fast road, the player has to use it.
            bool IsGood(Made idea)
            {
                Level level = idea.Level;
                if (level.gold != null && idea.Golds == 0) return false;
                if (idea.GoalTaps.Length < 2 || gentle && idea.GoalTaps.Length > level.dots.Length + GentleTaps) return false;
                return idea.GoalSeconds >= MinSeconds;
            }

            // How far this is from what is wanted, or as far as can be if it is not fair.
            double Miss(Made idea)
            {
                Level level = idea.Level;
                if (idea.Chance < (easy ? FairEasy : hard ? FairHard : FairMedium)) return double.MaxValue;
                if (level.bombs != null && idea.Bombs == 0) return double.MaxValue;
                if (level.roads != null && idea.SecondsOnRoad < 0.7 || level.crawl != 0 && idea.Crawled < LeastCrawl) return double.MaxValue;
                if (idea.Seconds < MinSeconds) return double.MaxValue;
                // In a hurry a good player still has a little time left.
                if (level.time > 0 && Math.Max(idea.Seconds, idea.GoalSeconds) > level.time - SecondsToSpare) return double.MaxValue;
                Players.Result result = Players.Test(level, 4, 1);
                if (level.gold != null && result.Gold < 0.8 || level.bombs != null && result.Bombs < 0.8 || result.Winners < 1) return double.MaxValue;
                double miss = Math.Abs(result.Winners - wanted);
                // Better to practise should mean better to play.
                if (result.Good < result.Normal - 0.1 || result.Normal < result.Beginners - 0.1) miss += 2;
                // Easy is fine, but not so easy that it is boring.
                if (easy && !gentle && result.FirstTry > 17) miss += 1;
                return miss;
            }
        }

        // More dots and more waiting spikes make a level harder. Speed alone hardly does.
        static Level Idea(int number, double wanted, int push, Random random)
        {
            string plan = PlanOf(number);
            double hard = Math.Clamp((19.5 - wanted) / 16, 0, 1);
            bool shortOne = number % WaveSize == 0 && !plan.Contains('B') && !IsDaily(number);
            int fewest = 3 + (int)Math.Round(3 * hard + (push < 0 ? push / 3.0 : push / 2.5)), most = shortOne ? 5 : 6 + (int)Math.Round(4 * hard + push / 2.0);
            if (shortOne) fewest = Math.Min(fewest, most);
            int spikes = plan.Contains('3') ? 3 : 2, mostSpikes = number <= TeachingLevels || plan.Contains('B') ? spikes : shortOne ? 3 : plan.Contains('P') ? MostSpikesWithTwoDots : MostSpikes;
            spikes = Math.Min(mostSpikes, spikes + (int)Math.Max(0, 1.6 * hard + push / 4.0 + random.NextDouble() - 0.2));

            var level = new Level { spikes = StartSpikes(spikes, random) };
            FollowPlan(level, plan, random);
            if (level.pair) { fewest++; most = Math.Max(most, fewest + 2); }
            if (level.boss) fewest = Math.Max(fewest, BossDots);
            fewest = Math.Clamp(fewest, 3, MostDots);
            most = Math.Clamp(most, fewest, MostDots);

            double speed = number <= TeachingLevels ? 1.60 + 0.015 * number : 1.72 + 0.20 * Math.Min(1, number / (double)(Waves * WaveSize)) + 0.22 * hard + 0.02 * push;
            double top = MaxSpeed;
            if (level.roads != null) top = Math.Min(top, MaxSpeedWithRoads);
            if (level.pulse > 0) top = Math.Min(top, MaxSpeedSlowFast);
            if (level.clouds) top = Math.Min(top, MaxSpeedWithClouds);
            if (level.spin != 0) top = Math.Min(top, MaxSpeedTurningScreen);
            level.speed = Round(Math.Clamp(speed + (random.NextDouble() - 0.5) * 0.12, number > TeachingLevels ? MinSpeed : 0, top));
            level.dots = Dots(level.keep > 0 ? random.Next(FewestLong, MostLong + 1) : random.Next(fewest, most + 1), level, random);
            if (level.dots == null) return Idea(number, wanted, push, random);
            if (level.gold != null) level.gold = GoldTimes(level.dots.Length, random);
            if (level.bombs != null) level.bombs = BombTimes(level, plan.Contains('Z'), random);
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
                    case 'X': case 'Z': level.bombs = Array.Empty<int>(); break;
                    case 'Y': level.crawl = Round((random.Next(2) == 0 ? 1 : -1) * (0.25 + random.NextDouble() * 0.15)); level.crawlers = 2; break;
                    case 'N': level.keep = LongKeep; break;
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

        // A bomb comes once in a short level and twice in a longer one, and not together with the gold. Or after every second dot.
        static int[] BombTimes(Level level, bool many, Random random)
        {
            if (many) return Enumerable.Range(1, level.dots.Length - 2).Where(n => n % 2 == 1 && !(level.gold ?? Array.Empty<int>()).Contains(n)).ToArray();
            var free = Enumerable.Range(1, level.dots.Length - 2).Where(n => !(level.gold ?? Array.Empty<int>()).Contains(n)).OrderBy(_ => random.Next()).ToArray();
            return free.Take(level.dots.Length >= 6 ? 2 : 1).OrderBy(n => n).ToArray();
        }

        static Spot[] StartSpikes(int count, Random random)
        {
            var spikes = new List<Spot>();
            for (int tries = 1; spikes.Count < count; tries++)
            {
                // Sometimes the first ones leave no place for the last one.
                if (tries % 100 == 0) spikes.Clear();
                // Never right at the start, and never so close to each other that they make a wall.
                var spot = new Spot(random.Next(60, 330), random.Next(2) == 0 ? 1 : -1);
                if (spikes.All(s => Apart(s.deg, spot.deg) > 45)) spikes.Add(spot);
            }
            return spikes.ToArray();
        }

        // Null if the spikes leave no place for one of them.
        static Spot[] Dots(int count, Level level, Random random)
        {
            var dots = new Spot[count];
            double at = 0;
            int side = 1, direction = 1;
            for (int i = 0; i < count; i++)
            {
                Spot spot;
                double next;
                int tries = 0;
                do
                {
                    if (tries++ > 200) return null;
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
        static Made Check(Level level, int seed, bool gentle, Func<Made, bool> isGood = null, double longest = 30)
        {
            int[] goal = Solver.Solve(level, 35, longest, 14, seed);
            if (goal == null) return null;
            Run star = Solver.Replay(level, goal, out double starOnRoad, out _);
            if (star == null) return null;
            var made = new Made { Level = level, GoalTaps = goal, GoalSeconds = star.Time, Golds = star.GoldTaken, Bombs = star.BombsTaken, Chance = -1 };
            int safeBombs = 0;
            // The rest takes longer, so it is only for levels that are worth it.
            if (isGood != null && !isGood(made)) return null;
            foreach (double room in new double[] { 35, 60, 85, 110 })
            {
                int[] taps = room == 35 ? goal : Solver.Solve(level, room, longest, 14, seed);
                if (taps == null) break;
                if (!(Solver.WinChance(level, taps, TapErrorMs, 240, seed) is double chance)) continue;
                if (chance <= made.Chance) continue;
                Run run = Solver.Replay(level, taps, out double onRoad, out double crawled);
                if (run == null) continue;
                (made.SafeTaps, made.Chance, made.Seconds, made.SecondsOnRoad, made.Crawled) = (taps, chance, run.Time, onRoad, crawled);
                safeBombs = run.BombsTaken;
            }
            if (made.SafeTaps == null) return null;
            // A bomb counts if it is on one of the two ways to win.
            made.Bombs = Math.Max(made.Bombs, safeBombs);
            made.SecondsOnRoad = Math.Min(made.SecondsOnRoad, starOnRoad);
            return level.time <= 0 || LightFuse(made, seed, gentle) ? made : null;
        }

        // Now that it is clear how long the level takes, the fuse gets its length. False if that makes the level too hard.
        static bool LightFuse(Made made, int seed, bool gentle)
        {
            double longer = gentle ? GentleFuse : ShortFuse + new Random(seed).NextDouble() * (LongFuse - ShortFuse);
            made.Level.time = Round(Math.Round(Math.Max(made.Seconds, made.GoalSeconds) * longer, 1));
            if (!(Solver.WinChance(made.Level, made.SafeTaps, TapErrorMs, 240, seed) is double chance)) return false;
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

        static string LevelsJson(Made[] made) => $"{{\"version\":{Version},\"levels\":[\n" + string.Join(",\n", made.Select(LevelLine)) + "\n]}\n";

        static string LevelLine(Made made)
        {
            Level l = made.Level;
            return $"{{\"number\":{l.number},\"speed\":{l.speed:0.##},\"turn\":{(l.turn ? "true" : "false")},\"pulse\":{l.pulse:0.##},\"fade\":{(l.fade ? "true" : "false")},{(l.move > 0 ? $"\"move\":{l.move:0.##}," : "")}{(l.crawl != 0 ? $"\"crawl\":{l.crawl:0.##}," : "")}{(l.crawlers > 1 ? $"\"crawlers\":{l.crawlers}," : "")}{(l.keep > 0 ? $"\"keep\":{l.keep}," : "")}{(l.gold != null ? $"\"gold\":[{string.Join(",", l.gold)}]," : "")}{(l.roads != null ? $"\"roads\":[{string.Join(",", l.roads.Select(r => $"{{\"from\":{r.from},\"length\":{r.length}}}"))}]," : "")}{(l.pair ? "\"pair\":true," : "")}{(l.clouds ? "\"clouds\":true," : "")}{(l.spin != 0 ? $"\"spin\":{l.spin:0.##}," : "")}{(l.flip ? "\"flip\":true," : "")}{(l.bombs != null ? $"\"bombs\":[{string.Join(",", l.bombs)}]," : "")}{(l.time > 0 ? $"\"time\":{l.time:0.#}," : "")}{(l.boss ? "\"boss\":true," : "")}\"goal\":{l.goal},\"tip\":\"{l.tip}\",\"spikes\":{Spots(l.spikes)},\"dots\":{Spots(l.dots)}}}";
        }

        static string Spots(Spot[] spots) => "[" + string.Join(",", spots.Select(s => $"{{\"deg\":{s.deg},\"side\":{s.side}}}")) + "]";

        static string SolutionsJson(Made[] made) =>
            "{\"solutions\":[\n" + string.Join(",\n", made.Select(SolutionLine)) + "\n]}\n";

        static string SolutionLine(Made m) => $"{{\"number\":{m.Level.number},\"goal\":[{string.Join(",", m.GoalTaps)}],\"safe\":[{string.Join(",", m.SafeTaps)}]}}";

        static string Extras(Level l) => string.Join(", ", new[]
        {
            l.boss ? "boss" : null, l.clouds ? "clouds" : null, l.spin != 0 ? "turning screen" : null, l.roads == null ? null : l.roads.Length > 1 ? "two fast roads" : l.roads[0].length > 150 ? "long fast road" : "fast road",
            l.pair ? "two dots" : null, l.move > 0 ? "running dots" : null, l.crawl == 0 ? null : l.crawlers > 1 ? "two crawling spikes" : "crawling spike", l.keep > 0 ? $"long, {l.keep} spikes stay" : null, l.flip ? "flip" : null, l.bombs == null ? null : l.bombs.Length > 1 ? l.bombs.Length + " bombs" : "bomb", l.time > 0 ? $"hurry {l.time:0.#} s" : null, l.gold != null ? "gold" : null, l.turn ? "turn" : null, l.pulse > 0 ? "slow-fast" : null, l.fade ? "fade" : null
        }.Where(x => x != null));

        static string Report(Made[] made)
        {
            var text = new StringBuilder("# The 200 levels\n\nMade by the level maker. \"Win chance\" is the robot's guess for a player who knows the level and taps with a normal human error. \"Of 20 win\" counts the 20 players in `PLAYERS.md`, with five tries each. Both are a guide to difficulty, not to fun.\n");
            for (int i = 0; i < made.Length; i++)
            {
                if (i % WaveSize == 0) text.Append($"\n## Wave {i / WaveSize + 1}\n\n| Level | Dots | Start spikes | Speed | Extras | Tap goal | Seconds | Win chance | Of 20 win |\n|---|---|---|---|---|---|---|---|---|\n");
                text.Append(ReportRow(made[i]) + "\n");
            }
            return text.ToString();
        }

        static string ReportRow(Made m) => $"| {m.Level.number} | {m.Level.dots.Length} | {m.Level.spikes.Length} | {m.Level.speed:0.00} | {Extras(m.Level)} | {m.Level.goal} | {m.Seconds:0.0} | {m.Chance:P0} | {m.Players.Winners:0} |";
    }
}
