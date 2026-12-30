using System;
using System.IO;
using System.Linq;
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
            Assert.Less(star.Time, 20, "seconds");

            Play(level, Get(number).safe, out result);
            Assert.AreEqual(StepResult.Won, result, "with the safest taps");
        }

        [Test]
        public void LevelIsFair([NUnit.Framework.Range(1, 100)] int number)
        {
            Level level = Levels.Get(number);
            Assert.That(level.dots.Length, Is.InRange(2, 10));
            foreach (Spot dot in level.dots)
                Assert.IsFalse(level.spikes.Any(s => s.side == dot.side && Math.Abs(Mathf.DeltaAngle(s.deg, dot.deg)) < 25), "a dot sits on a spike");
        }

        [Test]
        public void JokeLevelsAreWonByDoingNothing([Values(11, 31, 91)] int number)
        {
            Assert.AreEqual(0, Levels.Get(number).goal);
            Play(Levels.Get(number), new int[0], out StepResult result);
            Assert.AreEqual(StepResult.Won, result);
        }
    }
}
