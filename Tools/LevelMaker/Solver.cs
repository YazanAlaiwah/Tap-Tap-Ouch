using System;
using System.Collections.Generic;

namespace MyFault.Tools
{
    /// <summary>A robot player. It finds ways to win and estimates how hard a level is for a person.</summary>
    static class Solver
    {
        sealed class TapList
        {
            public int Step;
            public TapList Before;
        }

        sealed class Node
        {
            public Run Run;
            public int LastTap;
            public TapList Taps;
            public double Score;
        }

        // The robot decides 24 times a second whether to tap, and never taps twice within 1/6 second.
        const int StepsPerChoice = 5;
        const int MinStepsBetweenTaps = 20;

        /// <summary>The fewest taps that win with this much room for error, as step numbers. Null if none was found.</summary>
        public static int[] Solve(Level level, double roomMs, double maxSeconds, int width, int seed)
        {
            var random = new Random(seed);
            var beam = new List<Node> { new Node { Run = new Run(level, roomMs / 1000.0 * level.speed), LastTap = -MinStepsBetweenTaps } };
            TapList best = null;
            int bestCount = int.MaxValue;
            int maxSteps = (int)(maxSeconds * Run.StepsPerSecond);

            for (int step = 0; step < maxSteps && beam.Count > 0; step += StepsPerChoice)
            {
                var groups = new Dictionary<int, List<Node>>();
                foreach (Node node in beam)
                {
                    if (step - node.LastTap >= MinStepsBetweenTaps && node.Run.Taps + 1 < bestCount)
                    {
                        Run run = node.Run.Clone();
                        run.Tap();
                        Advance(new Node { Run = run, LastTap = step, Taps = new TapList { Step = step, Before = node.Taps } });
                    }
                    Advance(node);
                }

                beam.Clear();
                foreach (List<Node> group in groups.Values)
                {
                    group.Sort((x, y) => x.Score.CompareTo(y.Score));
                    for (int i = 0; i < group.Count && i < width; i++) beam.Add(group[i]);
                }

                void Advance(Node node)
                {
                    if (node.Run.Taps >= bestCount) return;
                    for (int i = 0; i < StepsPerChoice; i++)
                    {
                        StepResult result = node.Run.Step();
                        if (result == StepResult.Lost) return;
                        if (result != StepResult.Won) continue;
                        best = node.Taps;
                        bestCount = node.Run.Taps;
                        return;
                    }
                    node.Score = Crowding(node.Run) + random.NextDouble() * 0.6;
                    int key = ((node.Run.DotsCollected * 100 + node.Run.Taps) * 2 + (node.Run.Side > 0 ? 1 : 0)) * 20 + OldestDot(node.Run);
                    if (!groups.TryGetValue(key, out List<Node> list)) groups[key] = list = new List<Node>();
                    list.Add(node);
                }
            }

            if (bestCount == int.MaxValue) return null;
            var steps = new int[bestCount];
            int index = bestCount;
            for (TapList tap = best; tap != null; tap = tap.Before) steps[--index] = tap.Step;
            return steps;
        }

        // With two dots on the ring it matters which one is left.
        static int OldestDot(Run run)
        {
            int oldest = 19;
            for (int i = 0; i < run.DotSlots; i++)
                if (run.GetDot(i).there) oldest = Math.Min(oldest, run.GetDot(i).number);
            return oldest;
        }

        // Spikes that sit close together leave more of the ring free, so the robot likes them.
        static double Crowding(Run run)
        {
            double used = 0;
            for (int i = 0; i < run.SpikeCount; i++)
            {
                Spike a = run.GetSpike(i);
                if (a.gone) continue;
                double nearest = 0.6;
                for (int j = 0; j < i; j++)
                {
                    Spike b = run.GetSpike(j);
                    if (a.side == b.side && !b.gone) nearest = Math.Min(nearest, Run.Distance(a.angle, b.angle));
                }
                used += nearest;
            }
            return used;
        }

        /// <summary>Play these taps exactly. Returns the finished run, or null if it is not a win.</summary>
        public static Run Replay(Level level, int[] taps, out double secondsOnRoad)
        {
            var run = new Run(level);
            int next = 0, stepsOnRoad = 0;
            StepResult result = StepResult.None;
            while (run.Steps < 60 * Run.StepsPerSecond && result != StepResult.Won && result != StepResult.Lost)
            {
                while (next < taps.Length && taps[next] <= run.Steps) { run.Tap(); next++; }
                result = run.Step();
                if (run.OnRoad) stepsOnRoad++;
            }
            secondsOnRoad = stepsOnRoad * Run.StepTime;
            return result == StepResult.Won && next == taps.Length ? run : null;
        }

        /// <summary>
        /// How often a person who knows the plan would win, if their taps are off by about this much.
        /// Other taps can make a dot appear somewhere else. A person would follow it, but the plan can't, so that try
        /// stops counting there. The chance is worked out dot by dot. Null if too few tries reach a dot to say anything.
        /// </summary>
        public static double? WinChance(Level level, int[] taps, double tapErrorMs, int tries, int seed)
        {
            const double samePlace = 6 * Math.PI / 180;
            int dots = level.dots.Length;
            var planned = new Dot[dots, 2];
            Follow(level, taps, (index, run) =>
            {
                for (int i = 0; i < run.DotSlots && index < dots; i++) planned[index, i] = run.GetDot(i);
                return true;
            });

            var random = new Random(seed);
            var shaky = new int[taps.Length];
            var tried = new int[dots];
            var done = new int[dots];
            for (int t = 0; t < tries; t++)
            {
                for (int i = 0; i < taps.Length; i++)
                {
                    double bell = Math.Sqrt(-2 * Math.Log(1 - random.NextDouble())) * Math.Cos(Run.Tau * random.NextDouble());
                    shaky[i] = Math.Max(i == 0 ? 0 : shaky[i - 1] + 1, taps[i] + (int)Math.Round(bell * tapErrorMs / 1000 * Run.StepsPerSecond));
                }
                Follow(level, shaky, (index, run) =>
                {
                    if (index > 0) done[index - 1]++;
                    if (index == dots) return false;
                    for (int i = 0; i < run.DotSlots; i++)
                    {
                        Dot dot = run.GetDot(i), plan = planned[index, i];
                        if (dot.there != plan.there || dot.there && (dot.side != plan.side || Run.Distance(dot.angle, plan.angle) > samePlace)) return false;
                    }
                    tried[index]++;
                    return true;
                });
            }

            double chance = 1;
            for (int i = 0; i < dots; i++)
            {
                if (tried[i] < tries / 8) return null;
                chance *= done[i] / (double)tried[i];
            }
            return chance;
        }

        /// <summary>
        /// Plays like someone without a plan: jumps for the next dot and away from spikes, sometimes early and sometimes late.
        /// Tells how often this player wins, and how often a gold dot, a shield dot or a bomb really shows up when it should.
        /// Those are 0 if this player never gets that far.
        /// </summary>
        public static (double Wins, double Gold, double Shield, double Bomb) PlayWithoutPlan(Level level, int tries, int seed)
        {
            int goldDue = 0, goldShown = 0, shieldDue = 0, shieldShown = 0, bombDue = 0, bombShown = 0, won = 0;
            for (int t = 0; t < tries; t++)
            {
                StepResult end = Improvise(new Run(level), 40, seed + t, run =>
                {
                    if (level.gold != null && Array.IndexOf(level.gold, run.DotsCollected) >= 0)
                    {
                        goldDue++;
                        if (run.GoldSpike >= 0) goldShown++;
                    }
                    if (level.shield != null && Array.IndexOf(level.shield, run.DotsCollected) >= 0)
                    {
                        shieldDue++;
                        if (run.ShieldLeft > 0) shieldShown++;
                    }
                    if (level.bombs != null && Array.IndexOf(level.bombs, run.DotsCollected) >= 0)
                    {
                        bombDue++;
                        if (run.BombLeft > 0) bombShown++;
                    }
                });
                if (end == StepResult.Won) won++;
            }
            return (won / (double)tries, Share(goldShown, goldDue), Share(shieldShown, shieldDue), Share(bombShown, bombDue));

            double Share(int shown, int due) => due < tries / 4 ? 0 : shown / (double)due;
        }

        /// <summary>One game of endless mode by the same player: how many dots, and how many seconds.</summary>
        public static (int Dots, double Seconds) PlayEndless(int seed)
        {
            var run = new Run(Endless.Stage(0, seed));
            Improvise(run, 600, seed, null);
            return (run.DotsCollected, run.Time);
        }

        static StepResult Improvise(Run run, double seconds, int seed, Action<Run> onDot)
        {
            var random = new Random(seed);
            double early = 0.6, dodge = 0.35;
            int lastTap = -MinStepsBetweenTaps;
            StepResult result = StepResult.None;
            while (run.Steps < seconds * Run.StepsPerSecond && result != StepResult.Won && result != StepResult.Lost)
            {
                // A bomb that waits nearer than the blue dot comes first.
                Dot next = run.NextDot;
                if (run.BombLeft > 0 && Run.Ahead(run.Angle, run.Bomb.angle, run.Direction) < Run.Ahead(run.Angle, next.angle, run.Direction)) next = run.Bomb;
                bool wants = next.side != run.Side && Run.Ahead(run.Angle, next.angle, run.Direction) < early || SpikeAhead(run, dodge);
                if (wants && run.Steps - lastTap >= MinStepsBetweenTaps)
                {
                    run.Tap();
                    lastTap = run.Steps;
                    dodge = 0.16 + random.NextDouble() * 0.6;
                }
                result = run.Step();
                if (result != StepResult.Dot) continue;
                early = 0.2 + random.NextDouble() * 1.2;
                onDot?.Invoke(run);
            }
            return result;
        }

        static bool SpikeAhead(Run run, double within)
        {
            for (int i = 0; i < run.SpikeCount; i++)
            {
                Spike spike = run.GetSpike(i);
                if (spike.side == run.Side && spike.armed && !spike.gone && Run.Ahead(run.Angle, spike.angle, run.Direction) < within) return true;
            }
            return false;
        }

        // Plays the taps and reports the start and every collected dot. Stops when the answer is false.
        static void Follow(Level level, int[] taps, Func<int, Run, bool> onDot)
        {
            var run = new Run(level);
            if (!onDot(0, run)) return;
            int next = 0;
            while (run.Steps < 40 * Run.StepsPerSecond)
            {
                while (next < taps.Length && taps[next] <= run.Steps) { run.Tap(); next++; }
                StepResult result = run.Step();
                if (result == StepResult.Lost) return;
                if (result == StepResult.Won) { onDot(run.DotsCollected, run); return; }
                if (result == StepResult.Dot && !onDot(run.DotsCollected, run)) return;
            }
        }
    }
}
