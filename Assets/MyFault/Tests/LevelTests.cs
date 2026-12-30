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
        public void ThereAreFiftyLevelsInOrder()
        {
            Assert.AreEqual(50, Levels.Count);
            Assert.AreEqual(5, Levels.WorldCount);
            for (int i = 1; i <= Levels.Count; i++) Assert.AreEqual(i, Levels.Get(i).number);
        }

        [Test]
        public void LevelCanBeWonAndTheStarIsPossible([NUnit.Framework.Range(1, 50)] int number)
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
        public void DotsNeverAppearCloseToASpike([NUnit.Framework.Range(1, 50)] int number)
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
                        for (int slot = 0; slot < run.DotSlots; slot++)
                            if (run.DotsCollected == 0 || slot == run.LastSlot) CheckNewDot(run, slot);
                    }

                    bool dotIsNext = run.NextDot.side != run.Side && Ahead(run, run.NextDot.angle) < early;
                    if (run.Steps % 12 == 0 && (dotIsNext || SpikeIsNext(run) && random.NextDouble() < 0.8 || random.NextDouble() < 0.01)) run.Tap();
                    result = run.Step();
                }
            }
        }

        // Even on the fullest rings (13 spikes and more). The other side counts as twice as far, as in Run.Room.
        static void CheckNewDot(Run run, int slot)
        {
            Dot dot = run.GetDot(slot);
            if (!dot.there) return;
            for (int i = 0; i < run.SpikeCount; i++)
            {
                Spike spike = run.GetSpike(i);
                if (spike.gone) continue;
                double degrees = Run.Distance(spike.angle, dot.angle) * Mathf.Rad2Deg;
                Assert.Greater(degrees, spike.side == dot.side ? 25 : 12.5, $"dot {run.DotsCollected + 1} after {run.Taps} taps");
            }
            Assert.Greater(Run.Distance(run.Angle, dot.angle) * Mathf.Rad2Deg, 44);
            if (run.DotSlots == 1 || !run.GetDot(1 - slot).there) return;
            Assert.Greater(Run.Distance(run.GetDot(1 - slot).angle, dot.angle) * Mathf.Rad2Deg, 39, "from the other dot");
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

        static bool Has(System.Array list) => list != null && list.Length > 0;

        static string Extras(Level level) =>
            $"{level.turn} {level.pulse > 0} {level.fade} {level.move > 0} {Has(level.gold)} {level.pair} {level.clouds} {(Has(level.roads) ? level.roads.Length + (level.roads[0].length > 150 ? 2 : 0) : 0)}";

        [Test]
        public void NoMoreThanThreeLevelsInARowFeelTheSame()
        {
            int same = 1;
            for (int number = 7; number <= Levels.Count; number++)
            {
                same = Extras(Levels.Get(number)) == Extras(Levels.Get(number - 1)) ? same + 1 : 1;
                Assert.LessOrEqual(same, 3, "level " + number);
            }
        }

        [Test]
        public void NewThingsComeInOrder()
        {
            for (int number = 1; number <= Levels.Count; number++)
            {
                Level level = Levels.Get(number);
                if (number <= 20) Assert.IsFalse(Has(level.roads), "no fast road in level " + number);
                if (number <= 26) Assert.IsFalse(level.pair, "one dot in level " + number);
                if (number <= 34) Assert.IsFalse(level.clouds, "no clouds in level " + number);
            }
            Assert.IsTrue(Has(Levels.Get(21).roads));
            Assert.IsTrue(Levels.Get(27).pair);
            Assert.IsTrue(Levels.Get(35).clouds);
        }

        [Test]
        public void OnlyEveryHundredthLevelIsABoss([NUnit.Framework.Range(1, 50)] int number)
        {
            Assert.AreEqual(number % 100 == 0, Levels.Get(number).tip.Contains("Boss"));
        }

        // With clouds the player needs time to see a spike, and spikes that fade or a fast road would be too much.
        [Test]
        public void CloudsAreFair([NUnit.Framework.Range(1, 50)] int number)
        {
            Level level = Levels.Get(number);
            if (!level.clouds) return;
            Assert.IsFalse(level.fade);
            Assert.IsFalse(Has(level.roads));
            Assert.LessOrEqual(level.speed, 1.95f);
        }

        [Test]
        public void JokeLevelIsWonByDoingNothing()
        {
            Assert.AreEqual(0, Levels.Get(11).goal);
            Play(Levels.Get(11), new int[0], out StepResult result);
            Assert.AreEqual(StepResult.Won, result);
        }

        // The first three levels teach the game on an empty ring. After that spikes are waiting, except in one joke.
        [Test]
        public void SpikesAreWaitingFromLevelFour([NUnit.Framework.Range(1, 50)] int number)
        {
            bool empty = number <= 3 || number == 31;
            Assert.That(Levels.Get(number).spikes.Length, empty ? Is.Zero : Is.GreaterThanOrEqualTo(2));
        }
    }
}
