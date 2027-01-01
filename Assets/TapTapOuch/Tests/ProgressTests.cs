using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEngine;

namespace TapTapOuch.Tests
{
    /// <summary>Old levels, missing stars and the score of the day.</summary>
    public sealed class ProgressTests
    {
        const string Key = "progress";

        string saved;

        [SetUp]
        public void StartEmpty()
        {
            saved = PlayerPrefs.GetString(Key, "");
            PlayerPrefs.DeleteKey(Key);
            Forget();
        }

        [TearDown]
        public void PutBack()
        {
            if (saved == "") PlayerPrefs.DeleteKey(Key);
            else PlayerPrefs.SetString(Key, saved);
            PlayerPrefs.Save();
            Forget();
        }

        // As if the game started again.
        static void Forget()
        {
            const BindingFlags hidden = BindingFlags.Static | BindingFlags.NonPublic;
            typeof(Progress).GetField("data", hidden).SetValue(null, null);
            typeof(Progress).GetField("stars", hidden).SetValue(null, -1);
        }

        static void Win(int level, bool star) => Progress.Beat(level, Levels.Get(level).goal + (star ? 0 : 1));

        [Test]
        public void ANormalPlayerGoesFromLevelToLevel()
        {
            for (int level = 1; level < Levels.Count; level++)
            {
                Win(level, level % 3 > 0);
                Assert.AreEqual(level + 1, Progress.After(level));
            }
            Win(Levels.Count, true);
            Assert.AreEqual(Levels.Count, Progress.After(Levels.Count));
        }

        [Test]
        public void AnOldLevelLeadsToTheNextMissingStar()
        {
            for (int level = 1; level <= 20; level++) Win(level, level != 4 && level != 9);
            Assert.AreEqual(21, Progress.Latest);
            Assert.AreEqual(18, Progress.Stars);
            Win(4, true);
            Assert.AreEqual(19, Progress.Stars);
            Assert.AreEqual(9, Progress.After(4));
            Assert.AreEqual(21, Progress.After(9), "then back to the newest level");
            Assert.AreEqual(21, Progress.Latest);
        }

        [Test]
        public void AStarIsNeverLost()
        {
            Win(5, true);
            Win(5, false);
            Assert.IsTrue(Progress.HasStar(5));
            Forget();
            Assert.IsTrue(Progress.HasStar(5), "after starting the game again");
        }

        [Test]
        public void EveryBallIsPossible()
        {
            var balls = UnityEditor.AssetDatabase.LoadAssetAtPath<BallList>("Assets/TapTapOuch/Art/Balls.asset");
            for (int level = 1; level <= Levels.Count; level++) Win(level, false);
            Assert.AreEqual(Enumerable.Range(1, Levels.Count).Count(Progress.HasStar), Progress.Stars);
            for (int level = 1; level <= Levels.Count; level++) Win(level, true);
            Assert.AreEqual(Levels.Count, Progress.Stars);
            for (int i = 0; i < balls.Count; i++) Assert.IsTrue(balls.IsOpen(i));
        }

        [Test]
        public void OnlyTheTriesBeforeTheFirstWinCount()
        {
            Progress.FinishDaily(7, false);
            Progress.FinishDaily(7, false);
            Assert.AreEqual(2, Progress.Ouches(7));
            Assert.IsFalse(Progress.HasWonDaily(7));
            Progress.FinishDaily(7, true);
            Progress.FinishDaily(7, false);
            Assert.AreEqual(2, Progress.Ouches(7));
            Assert.IsTrue(Progress.HasWonDaily(7));
            Forget();
            Assert.AreEqual(2, Progress.Ouches(7));
            Assert.IsTrue(Progress.HasWonDaily(7));
        }

        [Test]
        public void ANewDayStartsAtZero()
        {
            Progress.FinishDaily(7, false);
            Progress.FinishDaily(7, true);
            Assert.AreEqual(0, Progress.Ouches(8));
            Assert.IsFalse(Progress.HasWonDaily(8));
            Progress.FinishDaily(8, true);
            Assert.AreEqual(0, Progress.Ouches(8));
            Assert.IsTrue(Progress.HasWonDaily(8));
        }
    }
}
