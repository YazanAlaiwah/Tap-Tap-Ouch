using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace MyFault.Tests
{
    /// <summary>Proves that every level can be won, by playing the robot's taps with the real rules.</summary>
    public class LevelTests
    {
        [Serializable]
        class Solution
        {
            public int number;
            public int[] goal;
            public int[] safe;
        }

        [Serializable]
        class SolutionList
        {
            public Solution[] solutions;
        }

        Solution[] solutions;

        Solution Get(int number)
        {
            solutions ??= JsonUtility.FromJson<SolutionList>(File.ReadAllText("Assets/MyFault/Tests/solutions.json")).solutions;
            return solutions[number - 1];
        }

        static Run Play(Level level, int[] taps, out StepResult result)
        {
            var run = new Run(level);
            int next = 0;
            result = StepResult.None;
            while (run.Time < 60 && result != StepResult.Won && result != StepResult.Lost)
            {
                while (next < taps.Length && taps[next] <= run.Steps) { run.Tap(); next++; }
                result = run.Step();
            }
            return run;
        }

        [Test]
        public void ThereAreOneHundredLevelsInOrder()
        {
            Assert.AreEqual(100, Levels.Count);
            Assert.AreEqual(5, Levels.WorldCount);
            for (int i = 1; i <= Levels.Count; i++) Assert.AreEqual(i, Levels.Get(i).number);
        }

        [Test]
        public void LevelCanBeWonAndTheStarIsPossible([NUnit.Framework.Range(1, 100)] int number)
        {
            Level level = Levels.Get(number);
            Run star = Play(level, Get(number).goal, out StepResult result);
            Assert.AreEqual(StepResult.Won, result, "with the fewest taps");
            Assert.AreEqual(level.goal, star.Taps);
            if (level.gold != null && level.gold.Length > 0) Assert.Greater(star.GoldTaken, 0, "the star needs the gold");
            Assert.Less(star.Time, 20, "seconds");

            Play(level, Get(number).safe, out result);
            Assert.AreEqual(StepResult.Won, result, "with the safest taps");
        }

        // A careless player leaves spikes all over the ring. Still no dot may appear close to a spike or to the player.
        [Test]
        public void DotsNeverAppearCloseToASpike([NUnit.Framework.Range(1, 100)] int number)
        {
            Level level = Levels.Get(number);
            Assert.That(level.dots.Length, Is.InRange(2, 10));
            for (int seed = 0; seed < 40; seed++)
            {
                var random = new System.Random(number * 1000 + seed);
                var run = new Run(level);
                double early = random.NextDouble();
                StepResult result = StepResult.Dot;
                while (run.Time < 40 && result != StepResult.Won && result != StepResult.Lost)
                {
                    if (result == StepResult.Dot)
                    {
                        early = 0.1 + random.NextDouble() * 0.9;
                        CheckDot(run);
                    }

                    bool dotIsNext = run.Dot.side != run.Side && Ahead(run, run.Dot.angle) < early;
                    if (run.Steps % 12 == 0 && (dotIsNext || SpikeIsNext(run) && random.NextDouble() < 0.8 || random.NextDouble() < 0.01)) run.Tap();
                    result = run.Step();
                }
            }
        }

        // Even on the fullest rings (13 spikes and more). The other side counts as twice as far, as in Run.Room.
        static void CheckDot(Run run)
        {
            for (int i = 0; i < run.SpikeCount; i++)
            {
                Spike spike = run.GetSpike(i);
                if (spike.gone) continue;
                double degrees = Run.Distance(spike.angle, run.Dot.angle) * Mathf.Rad2Deg;
                Assert.Greater(degrees, spike.side == run.Dot.side ? 25 : 12.5, $"dot {run.DotsCollected + 1} after {run.Taps} taps");
            }
            Assert.Greater(Run.Distance(run.Angle, run.Dot.angle) * Mathf.Rad2Deg, 44);
        }

        static double Ahead(Run run, double angle) => Run.Ahead(run.Angle, angle, run.Direction);

        static bool SpikeIsNext(Run run)
        {
            for (int i = 0; i < run.SpikeCount; i++)
            {
                Spike spike = run.GetSpike(i);
                if (spike.side == run.Side && spike.armed && !spike.gone && Ahead(run, spike.angle) < 0.3) return true;
            }
            return false;
        }

        [Test]
        public void JokeLevelsAreWonByDoingNothing([Values(11, 71, 91)] int number)
        {
            Assert.AreEqual(0, Levels.Get(number).goal);
            Play(Levels.Get(number), new int[0], out StepResult result);
            Assert.AreEqual(StepResult.Won, result);
        }

        // The first three levels teach the game on an empty ring. After that spikes are waiting, except in three jokes.
        [Test]
        public void SpikesAreWaitingFromLevelFour([NUnit.Framework.Range(1, 100)] int number)
        {
            bool empty = number <= 3 || number == 31 || number == 51 || number == 71;
            Assert.That(Levels.Get(number).spikes.Length, empty ? Is.Zero : Is.GreaterThanOrEqualTo(2));
        }
    }
}
