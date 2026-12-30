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
                    int key = node.Run.DotsCollected * 1000 + node.Run.Taps * 2 + (node.Run.Side > 0 ? 1 : 0);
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

        // Spikes that sit close together leave more of the ring free, so the robot likes them.
        static double Crowding(Run run)
        {
            double used = 0;
            for (int i = 0; i < run.SpikeCount; i++)
            {
                Spike a = run.GetSpike(i);
                double nearest = 0.6;
                for (int j = 0; j < i; j++)
                {
                    Spike b = run.GetSpike(j);
                    if (a.side == b.side) nearest = Math.Min(nearest, Run.Distance(a.angle, b.angle));
                }
                used += nearest;
            }
            return used;
        }

        /// <summary>Play these taps exactly. Returns true for a win.</summary>
        public static bool Replay(Level level, int[] taps, out double seconds)
        {
            var run = new Run(level);
            int next = 0;
            StepResult result = StepResult.None;
            while (run.Steps < 60 * Run.StepsPerSecond && result != StepResult.Won && result != StepResult.Lost)
            {
                while (next < taps.Length && taps[next] <= run.Steps) { run.Tap(); next++; }
                result = run.Step();
            }
            seconds = run.Time;
            return result == StepResult.Won && next == taps.Length;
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
            var planned = new Dot[dots];
            Follow(level, taps, (index, dot) => { if (index < dots) planned[index] = dot; return true; });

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
                Follow(level, shaky, (index, dot) =>
                {
                    if (index > 0) done[index - 1]++;
                    if (index == dots) return false;
                    if (dot.side != planned[index].side || Run.Distance(dot.angle, planned[index].angle) > samePlace) return false;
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

        // Plays the taps and reports every new dot, and one more after the last dot. Stops when the answer is false.
        static void Follow(Level level, int[] taps, Func<int, Dot, bool> onDot)
        {
            var run = new Run(level);
            if (!onDot(0, run.Dot)) return;
            int next = 0;
            while (run.Steps < 40 * Run.StepsPerSecond)
            {
                while (next < taps.Length && taps[next] <= run.Steps) { run.Tap(); next++; }
                StepResult result = run.Step();
                if (result == StepResult.Lost) return;
                if (result == StepResult.Won) { onDot(run.DotsCollected, default); return; }
                if (result == StepResult.Dot && !onDot(run.DotsCollected, run.Dot)) return;
            }
        }
    }
}
