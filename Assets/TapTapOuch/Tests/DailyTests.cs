using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace TapTapOuch.Tests
{
    /// <summary>The daily level has to be the same for everybody, and it has to be possible.</summary>
    public sealed class DailyTests
    {
        const int Last = 70;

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

        static Solution[] solutions;

        static Solution Get(int day)
        {
            solutions ??= JsonUtility.FromJson<SolutionList>(File.ReadAllText("Assets/TapTapOuch/Tests/daily-solutions.json")).solutions;
            return solutions[day - 1];
        }

        [Test]
        public void TheFirstDayNeverChanges()
        {
            Assert.AreEqual(1, Daily.Day(new DateTime(2027, 1, 1)));
            Assert.AreEqual(1, Daily.Day(new DateTime(2027, 1, 1, 23, 59, 59)));
            Assert.AreEqual(2, Daily.Day(new DateTime(2027, 1, 2)));
            Assert.AreEqual(366, Daily.Day(new DateTime(2028, 1, 1)));
            Assert.AreEqual(1, Daily.Day(new DateTime(2020, 5, 5)), "a phone with a wrong clock");
        }

        [Test]
        public void EveryWeekdayKeepsItsDifficulty()
        {
            Assert.AreEqual(Last, Daily.Count);
            Assert.AreEqual(0, Daily.Count % 7);
            Assert.AreSame(Daily.Get(3), Daily.Get(3 + Daily.Count), "after the last one it starts again");
        }

        [Test]
        public void EveryDailyLevelIsFair([NUnit.Framework.Range(1, Last)] int day)
        {
            Level level = Daily.Get(day);
            Assert.AreEqual(day, level.number);
            Run star = LevelTests.Play(level, Get(day).goal, out StepResult result);
            Assert.AreEqual(StepResult.Won, result);
            Assert.AreEqual(level.goal, star.Taps);
            LevelTests.Play(level, Get(day).safe, out result);
            Assert.AreEqual(StepResult.Won, result);
            Assert.GreaterOrEqual(level.spikes.Length, 2);
            LevelTests.CheckClouds(level);
            LevelTests.CheckDots(level);
        }

        [Test]
        public void TheGameTellsWhatIsInIt([NUnit.Framework.Range(1, Last)] int day)
        {
            Assert.IsEmpty(Daily.Get(day).tip);
            Level level = Daily.Get(day);
            bool something = level.gold == null || level.gold.Length == 0 || Lines.Stage(level) != "";
            Assert.IsTrue(something || level.keep > 0);
        }

        [Test]
        public void TheLookChangesEveryDay()
        {
            for (int day = 1; day < 50; day++)
            {
                Assert.That(Daily.WorldOf(day), Is.InRange(1, Levels.WorldCount));
                Assert.AreNotEqual(Daily.WorldOf(day), Daily.WorldOf(day + 1));
            }
        }

        [TestCase(0, 0)]
        [TestCase(3, 3)]
        [TestCase(250, 10)]
        public void TheMessageShowsTheScore(int ouches, int bombs)
        {
            string message = Daily.Message(12, ouches, "");
            Assert.AreEqual(bombs, message.Split(new[] { "💥" }, StringSplitOptions.None).Length - 1);
            Assert.AreEqual(2, message.Split('\n').Length);
            StringAssert.StartsWith("Tap Tap Ouch", message);
            StringAssert.Contains("12", message);
            if (ouches > 0) StringAssert.Contains(ouches.ToString(), message);
            StringAssert.EndsWith("\nhttps://example.com", Daily.Message(12, ouches, "https://example.com"));
        }
    }
}
