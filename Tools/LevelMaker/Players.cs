using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace TapTapOuch.Tools
{
    /// <summary>
    /// Twenty different players try every level, five times each. How many of them win tells how hard the level is for people.
    /// The robot in Solver knows the whole level before it starts. These players only see what is on the screen: they look a little ahead,
    /// react late to new things, tap a bit too early or too late, sometimes miss a spike, and remember a part of the level for the next try.
    /// </summary>
    static class Players
    {
        public const int Count = 20, Tries = 5;

        // The same twenty play many times, so that luck doesn't decide. The result is still told as "so many of 20".
        public const int Rounds = 10;

        // So many of the 20 win: this or more is easy, this or more is medium, and less is hard.
        const int EasyFrom = 16, MediumFrom = 6;

        // Steps between two looks at the ring, and between two places where a tap could be.
        const int LookEvery = 10, TapGrid = 5, MinStepsBetweenTaps = 8, MaxSeconds = 40;

        /// <summary>One kind of player, from a beginner to a really good one.</summary>
        sealed class Player
        {
            // How far a tap is off, in milliseconds, and how late new things are seen, in seconds.
            public double TapError, React;

            // How far ahead this player thinks, in seconds.
            public double Horizon;

            // How often a spike is not noticed, and how often the place of a dot is remembered after seeing it once.
            public double Blind, Memory;

            // How much this player cares at the first try about not leaving a spike across from another one. Together they are a wall, one round later.
            public double Care;

            // Some tap as soon as they can, and some as late as they can: 0 to 1.
            public double Habit;

            /// <param name="skill">From 0 for a beginner to 1 for a really good player.</param>
            /// <param name="habit">From 0 for an early tapper to 1 for a late one.</param>
            public Player(double skill, double habit)
            {
                TapError = Between(70, 24);
                React = Between(0.36, 0.20);
                Horizon = Between(0.8, 2.0);
                Blind = Between(0.07, 0.01);
                Memory = Between(0.15, 0.55);
                Care = Between(0.3, 0.9);
                Habit = 0.3 + 0.5 * habit;

                double Between(double beginner, double good) => beginner + (good - beginner) * skill;
            }
        }

        public sealed class Result
        {
            public Level Level;

            /// <summary>How many of 20 win within five tries, and how many at the first try.</summary>
            public double Winners, FirstTry;

            /// <summary>How many of 20 win so cleanly that they get the star too.</summary>
            public double Stars;

            /// <summary>How often a gold dot or a bomb really shows up when it should, from 0 to 1.</summary>
            public double Gold, Bombs;

            /// <summary>The share of winners among the weakest, the middle and the best players, from 0 to 1.</summary>
            public double Beginners, Normal, Good;

            public string Name => Math.Round(Winners) >= EasyFrom ? "easy" : Math.Round(Winners) >= MediumFrom ? "medium" : Winners >= 0.5 ? "hard" : "too hard";
        }

        public static int Run(string root, int first, int last)
        {
            string text = File.ReadAllText(Path.Combine(root, "Assets", "TapTapOuch", "Resources", "levels.json"));
            Level[] levels = JsonSerializer.Deserialize<LevelFile>(text, new JsonSerializerOptions { IncludeFields = true }).levels;
            bool all = first <= 1 && last >= levels.Length;
            var results = new List<Result>();
            foreach (Level level in levels.Where(l => l.number >= first && l.number <= last))
            {
                Result r = Test(level);
                results.Add(r);
                Console.WriteLine($"{level.number,3}  {r.Winners,4:0.0} of 20 win  {r.Name,-8}  first try {r.FirstTry,4:0.0}  star {r.Stars,4:0.0}   beginners {r.Beginners:P0}, normal {r.Normal:P0}, good {r.Good:P0}");
            }
            foreach (var group in results.GroupBy(r => r.Name)) Console.WriteLine($"{group.Key}: {group.Count()}");
            Console.WriteLine($"A player gets about {results.Sum(r => r.Stars) / Count:0} stars in these {results.Count} levels.");
            if (all) File.WriteAllText(Path.Combine(root, "Tools", "LevelMaker", "PLAYERS.md"), Report(results));
            return 0;
        }

        sealed class LevelFile
        {
            public int version;
            public Level[] levels;
        }

        /// <param name="rounds">How often the 20 play. Few rounds are quick, many are exact.</param>
        /// <param name="seed">Another number gives other 20 players of the same kind, with another day of luck.</param>
        public static Result Test(Level level, int rounds = Rounds, int seed = 0)
        {
            var wonAt = new int[rounds * Count];
            var luck = new Luck[wonAt.Length];
            Parallel.For(0, wonAt.Length, i => wonAt[i] = PlayLevel(level, new Player(i % Count / (Count - 1.0), i % Count * 7 % Count / (Count - 1.0)), new Random(level.number * 7919 + seed * 104729 + i), ref luck[i]));
            return new Result
            {
                Level = level,
                Winners = wonAt.Count(at => at > 0) / (double)rounds,
                FirstTry = wonAt.Count(at => at == 1) / (double)rounds,
                Stars = luck.Count(l => l.Star) / (double)rounds,
                Gold = luck.Sum(l => l.GoldShown) / Math.Max(1.0, luck.Sum(l => l.GoldDue)),
                Bombs = luck.Sum(l => l.BombShown) / Math.Max(1.0, luck.Sum(l => l.BombDue)),
                Beginners = Share(0, 6),
                Normal = Share(6, 14),
                Good = Share(14, 20)
            };

            double Share(int from, int to)
            {
                int[] some = wonAt.Where((_, i) => i % Count >= from && i % Count < to).ToArray();
                return some.Count(at => at > 0) / (double)some.Length;
            }
        }

        /// <summary>
        /// A quick look at one idea for a level: about how many of 20 win. It stops as soon as it is sure that this is less than the least or more than the most.
        /// </summary>
        public static double Guess(Level level, double least, double most, int seed)
        {
            int won = 0, played = 0;
            Luck luck = default;
            while (played < Count && won <= most && won + Count - played >= least)
            {
                // Weak and good players take turns, so a half finished look is worth something too.
                int i = played++ * 7 % Count;
                if (PlayLevel(level, new Player(i / (Count - 1.0), i * 7 % Count / (Count - 1.0)), new Random(level.number * 7919 + seed * 104729 + i), ref luck) > 0) won++;
            }
            return won * (double)Count / played;
        }

        // What one player met on the way.
        struct Luck
        {
            public int GoldDue, GoldShown, BombDue, BombShown;
            public bool Star;
        }

        // Tells at which try the player wins, or 0.
        static int PlayLevel(Level level, Player player, Random random, ref Luck luck)
        {
            var known = new bool[level.dots.Length + 1];
            for (int attempt = 1; attempt <= Tries; attempt++)
            {
                // The hand learns the speed of a level too.
                double error = player.TapError * (1 - 0.06 * (attempt - 1));
                var run = new Run(level);
                // Whoever hit such a wall once looks out for it.
                double care = Math.Min(1, player.Care + 0.2 * (attempt - 1));
                if (PlayOnce(run, player, error, care, known, random, ref luck) == StepResult.Won)
                {
                    luck.Star = run.Taps <= level.goal;
                    return attempt;
                }
                for (int dot = 0; dot <= run.DotsCollected && dot < known.Length; dot++)
                    if (random.NextDouble() < player.Memory) known[dot] = true;
            }
            return 0;
        }

        [ThreadStatic] static Run ahead, walk;
        [ThreadStatic] static double[] scores, smooth;

        static StepResult PlayOnce(Run run, Player player, double error, double care, bool[] known, Random random, ref Luck luck)
        {
            Level level = run.Level;
            // Everything that confuses the eye makes the taps worse.
            if (level.pulse > 0) error *= 1.15;
            if (level.spin != 0) error *= 1.2;
            double blind = player.Blind * (level.clouds ? 2.5 : 1) * (level.fade ? 2.5 : 1) * (level.spin != 0 ? 1.5 : 1);

            // The spikes that this player doesn't notice right now.
            var unseen = new bool[128];
            int react = (int)(player.React * TapTapOuch.Run.StepsPerSecond), seesNewFrom = 0, tapAt = -1, lastTap = -MinStepsBetweenTaps, nextLook = random.Next(LookEvery);
            StepResult result = StepResult.None;
            while (run.Steps < MaxSeconds * TapTapOuch.Run.StepsPerSecond && result != StepResult.Won && result != StepResult.Lost)
            {
                if (run.Steps >= nextLook && (tapAt < 0 || tapAt - run.Steps > react / 2))
                {
                    nextLook = run.Steps + LookEvery;
                    int wait = BestTap(run, player, error, care, unseen, known, run.Steps >= seesNewFrom, lastTap);
                    tapAt = wait < 0 ? -1 : run.Steps + Math.Max(0, wait + (int)Math.Round(Bell(random) * error / 1000 * TapTapOuch.Run.StepsPerSecond * (run.OnRoad ? 1.15 : 1)));
                }
                if (tapAt >= 0 && run.Steps >= tapAt && run.Steps - lastTap >= MinStepsBetweenTaps)
                {
                    run.Tap();
                    lastTap = run.Steps;
                    tapAt = -1;
                    nextLook = run.Steps + LookEvery / 2;
                }
                result = run.Step();
                if (result != StepResult.Dot) continue;
                seesNewFrom = run.Steps + react;
                if (level.gold != null && Array.IndexOf(level.gold, run.DotsCollected) >= 0)
                {
                    luck.GoldDue++;
                    if (run.GoldSpike >= 0) luck.GoldShown++;
                }
                if (level.bombs != null && Array.IndexOf(level.bombs, run.DotsCollected) >= 0)
                {
                    luck.BombDue++;
                    if (run.BombLeft > 0) luck.BombShown++;
                }
                if (tapAt >= 0 && tapAt - run.Steps > react) tapAt = -1;
                for (int i = 0; i < run.SpikeCount; i++) unseen[i] = random.NextDouble() < blind;
            }
            return result;
        }

        static double Bell(Random random) => Math.Sqrt(-2 * Math.Log(1 - random.NextDouble())) * Math.Cos(TapTapOuch.Run.Tau * random.NextDouble());

        // Imagines a tap at every moment of the near future, and no tap at all. Tells in how many steps the best one is, or -1 for none.
        static int BestTap(Run run, Player player, double error, double care, bool[] unseen, bool[] known, bool seesNew, int lastTap)
        {
            int horizon = (int)(player.Horizon * TapTapOuch.Run.StepsPerSecond), count = horizon / TapGrid;
            scores ??= new double[200];
            int first = Math.Max(0, lastTap + MinStepsBetweenTaps - run.Steps);
            // Until the tap every picture is the same, so it is only drawn once.
            if (walk == null || walk.DotSlots != run.DotSlots)
            {
                walk = new Run(run.Level);
                ahead = new Run(run.Level);
            }
            walk.CopyFrom(run);
            var before = new Picture { Run = walk };
            for (int i = 0; i < count; i++)
            {
                while (!before.Done && before.Step < i * TapGrid) Draw(ref before, run, -1, horizon, care, unseen, known, seesNew);
                if (i * TapGrid < first) scores[i] = double.MinValue;
                else if (before.Done) scores[i] = before.Score;
                else
                {
                    ahead.CopyFrom(walk);
                    scores[i] = Finish(new Picture { Run = ahead, Step = before.Step, LastTap = before.LastTap, Score = before.Score }, run, i * TapGrid, horizon, care, unseen, known, seesNew);
                }
            }
            double best = Finish(before, run, -1, horizon, care, unseen, known, seesNew);
            int reach = Math.Max(1, (int)Math.Round(error * 1.5 / 1000 * TapTapOuch.Run.StepsPerSecond / TapGrid)), tap = -1, last = -1;
            smooth ??= new double[200];
            for (int i = 0; i < count; i++)
            {
                if (scores[i] == double.MinValue) continue;
                // Nobody trusts their own hand completely, so a tap with room before and after it is better.
                double sum = 0, weights = 0;
                for (int other = Math.Max(0, i - reach); other <= Math.Min(count - 1, i + reach); other++)
                {
                    if (scores[other] == double.MinValue) continue;
                    double weight = reach + 1 - Math.Abs(other - i);
                    sum += scores[other] * weight;
                    weights += weight;
                }
                smooth[i] = sum / weights;
                if (smooth[i] <= best + 0.01) continue;
                best = smooth[i];
                tap = i;
            }
            if (tap < 0) return -1;
            // Everything from here on that is nearly as good: the habit chooses.
            for (last = tap; last + 1 < count && smooth[last + 1] > best - 0.25; last++) { }
            return (tap + (int)((last - tap) * player.Habit)) * TapGrid;
        }

        // The near future as a player imagines it.
        struct Picture
        {
            public Run Run;
            public int Step, LastTap;
            public double Score;
            public bool Done;
        }

        // How good the near future looks with a tap after so many steps, or with none (-1). Later taps in this picture follow a simple rule.
        static double Finish(Picture picture, Run now, int tapAfter, int horizon, double care, bool[] unseen, bool[] known, bool seesNew)
        {
            while (!picture.Done) Draw(ref picture, now, tapAfter, horizon, care, unseen, known, seesNew);
            return picture.Score;
        }

        // One step further into the future.
        static void Draw(ref Picture picture, Run now, int tapAfter, int horizon, double care, bool[] unseen, bool[] known, bool seesNew)
        {
            Run run = picture.Run;
            int step = picture.Step++;
            if (step == tapAfter || step > tapAfter && tapAfter >= 0 && step - Math.Max(picture.LastTap, tapAfter) >= 24 && Wants(run, unseen))
            {
                run.Tap();
                picture.LastTap = step;
                picture.Score -= care * Wall(run);
            }
            StepResult result = run.Step();
            if (result == StepResult.Lost)
            {
                picture.Done = true;
                // A spike that was not noticed is a surprise later, not a worry now.
                if (run.HitSpike >= 0 && run.HitSpike < unseen.Length && unseen[run.HitSpike]) picture.Score += End(run, now, unseen, seesNew);
                // Losing is worse than any bad place for a spike. But after more taps than this one there may still be a better way.
                else picture.Score -= (run.Taps - now.Taps > 1 ? 8 : 30) * (1 - step / (3.0 * horizon));
                return;
            }
            if (result == StepResult.Won)
            {
                picture.Done = true;
                picture.Score += 12 - 2.0 * step / horizon;
                return;
            }
            picture.Done = step + 1 >= horizon;
            if (result == StepResult.Dot && seesNew)
            {
                picture.Score += 3 - 1.5 * step / horizon;
                // What comes after this dot is only known from an earlier try.
                if (run.DotSlots == 1 && !known[Math.Min(run.DotsCollected, known.Length - 1)]) picture.Done = true;
            }
            if (picture.Done) picture.Score += End(run, now, unseen, seesNew);
        }

        // How the end of the picture looks: what was collected, how many taps it took, and how much room is left.
        static double End(Run run, Run now, bool[] unseen, bool seesNew)
        {
            double score = seesNew ? (run.GoldTaken - now.GoldTaken) * 1.5 + (run.BombsTaken - now.BombsTaken) * 2 : 0;
            score -= (run.Taps - now.Taps) * 0.25;
            // A spike close in front at the end of the picture is bad news.
            double room = 1.2;
            for (int i = 0; i < run.SpikeCount; i++)
            {
                Spike spike = run.GetSpike(i);
                if (spike.side == run.Side && !spike.gone && !unseen[i]) room = Math.Min(room, TapTapOuch.Run.Ahead(run.Angle, spike.angle, run.Direction));
            }
            return score - (1.2 - room) * 1.2;
        }

        // How bad the place of the newest spike is. With a spike across the line this close there is hardly room to jump between them.
        static double Wall(Run run)
        {
            const double noRoom = 22 * Math.PI / 180, enoughRoom = 42 * Math.PI / 180;
            if (run.NewSpike < 0) return 0;
            Spike spike = run.GetSpike(run.NewSpike);
            double nearest = enoughRoom;
            for (int i = 0; i < run.SpikeCount; i++)
            {
                Spike other = run.GetSpike(i);
                if (i != run.NewSpike && !other.gone && other.side != spike.side) nearest = Math.Min(nearest, TapTapOuch.Run.Distance(other.angle, spike.angle));
            }
            return 7 * Math.Min(1, (enoughRoom - nearest) / (enoughRoom - noRoom));
        }

        static bool Wants(Run run, bool[] unseen)
        {
            Dot next = run.NextDot;
            if (next.side != run.Side && TapTapOuch.Run.Ahead(run.Angle, next.angle, run.Direction) < 0.6) return true;
            for (int i = 0; i < run.SpikeCount; i++)
            {
                Spike spike = run.GetSpike(i);
                if (spike.side == run.Side && spike.armed && !spike.gone && !unseen[i] && TapTapOuch.Run.Ahead(run.Angle, spike.angle, run.Direction) < 0.35) return true;
            }
            return false;
        }

        static string Report(List<Result> results)
        {
            var text = new StringBuilder($"# How hard are the levels for people?\n\nTwenty different players, from beginners to really good ones, get {Tries} tries at every level. Made by the level maker: `dotnet run -c Release --project Tools/LevelMaker . players`\n\n");
            text.Append($"- **Easy:** {EasyFrom} to {Count} of them win\n- **Medium:** {MediumFrom} to {EasyFrom - 1} win\n- **Hard:** 1 to {MediumFrom - 1} win\n- **Too hard:** nobody wins\n\nThe players are programs. They are made like people as well as we could, but only real people can prove it.\n");
            for (int i = 0; i < results.Count; i++)
            {
                if (i % 10 == 0) text.Append($"\n## Wave {i / 10 + 1}\n\n| Level | Of 20 win | That is | At the first try | With the star | Beginners | Normal | Good |\n|---|---|---|---|---|---|---|---|\n");
                Result r = results[i];
                text.Append($"| {r.Level.number} | {r.Winners:0} | {r.Name} | {r.FirstTry:0} | {r.Stars:0} | {r.Beginners:P0} | {r.Normal:P0} | {r.Good:P0} |\n");
            }
            return text.ToString();
        }
    }
}
