using System;
using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace TapTapOuch.Tests
{
    /// <summary>Proves that every level can be won, by playing the robot's taps with the real rules.</summary>
    public class LevelTests
    {
        const int Last = 200, BossEvery = 100;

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
            solutions ??= JsonUtility.FromJson<SolutionList>(File.ReadAllText("Assets/TapTapOuch/Tests/solutions.json")).solutions;
            return solutions[number - 1];
        }

        internal static Run Play(Level level, int[] taps, out StepResult result)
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
        public void ThereAreTwoHundredLevelsInOrder()
        {
            Assert.AreEqual(Last, Levels.Count);
            Assert.AreEqual(20, Levels.WorldCount);
            for (int i = 1; i <= Levels.Count; i++) Assert.AreEqual(i, Levels.Get(i).number);
        }

        [Test]
        public void LevelCanBeWonAndTheStarIsPossible([NUnit.Framework.Range(1, Last)] int number)
        {
            Level level = Levels.Get(number);
            Run star = Play(level, Get(number).goal, out StepResult result);
            Assert.AreEqual(StepResult.Won, result, "with the fewest taps");
            Assert.AreEqual(level.goal, star.Taps);
            if (level.gold != null && level.gold.Length > 0) Assert.Greater(star.GoldTaken, 0, "the star needs the gold");
            Assert.Less(star.Time, level.boss ? 27 : level.keep > 0 ? 28 : 20, "seconds");

            Run safe = Play(level, Get(number).safe, out result);
            Assert.AreEqual(StepResult.Won, result, "with the safest taps");
            if (Has(level.bombs)) Assert.Greater(Math.Max(star.BombsTaken, safe.BombsTaken), 0, "nobody needs the bomb");
        }

        // A careless player leaves spikes all over the ring. Still no dot may appear close to a spike or to the player.
        [Test]
        public void DotsNeverAppearCloseToASpike([NUnit.Framework.Range(1, Last)] int number)
        {
            Level level = Levels.Get(number);
            Assert.That(level.dots.Length, level.keep > 0 ? Is.InRange(12, 14) : Is.InRange(2, 12));
            CheckDots(level);
        }

        internal static void CheckDots(Level level)
        {
            for (int seed = 0; seed < 40; seed++)
            {
                var random = new System.Random(level.number * 1000 + seed);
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

        // Even on the fullest rings (17 spikes and more). The other side counts as twice as far, as in Run.Room.
        static void CheckNewDot(Run run, int slot)
        {
            Dot dot = run.GetDot(slot);
            if (!dot.there) return;
            for (int i = 0; i < run.SpikeCount; i++)
            {
                Spike spike = run.GetSpike(i);
                if (spike.gone) continue;
                double degrees = Run.Distance(spike.angle, dot.angle) * Mathf.Rad2Deg;
                Assert.Greater(degrees, spike.side == dot.side ? 24 : 12, $"dot {run.DotsCollected + 1} after {run.Taps} taps");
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

        // Everything that can make a level special, and the first level where it may come.
        static readonly (string Name, int First, System.Func<Level, bool> In)[] Things =
        {
            ("fast road", 5, l => Has(l.roads)), ("gold", 7, l => Has(l.gold)), ("flip", 11, l => l.flip), ("two dots", 13, l => l.pair), ("bomb", 15, l => Has(l.bombs)), ("crawling spike", 17, l => l.crawl != 0),
            ("running dots", 21, l => l.move > 0), ("clouds", 31, l => l.clouds), ("slow and fast", 41, l => l.pulse > 0), ("hurry", 51, l => l.time > 0), ("turn", 61, l => l.turn), ("turning screen", 101, l => l.spin != 0), ("fade", 111, l => l.fade),
            ("two crawling spikes", 131, l => l.crawlers > 1), ("long level", 141, l => l.keep > 0)
        };

        static string Extras(Level level) => string.Join(" ", System.Linq.Enumerable.Select(Things, thing => thing.In(level))) + (Has(level.roads) ? level.roads.Length + (level.roads[0].length > 150 ? 2 : 0) : 0);

        [Test]
        public void NoMoreThanThreeLevelsInARowFeelTheSame()
        {
            int same = 1;
            for (int number = 5; number <= Levels.Count; number++)
            {
                same = Extras(Levels.Get(number)) == Extras(Levels.Get(number - 1)) ? same + 1 : 1;
                Assert.LessOrEqual(same, 3, "level " + number);
            }
        }

        [Test]
        public void NewThingsComeOneAfterTheOther()
        {
            foreach ((string name, int first, System.Func<Level, bool> isIn) in Things)
            {
                for (int number = 1; number < first; number++) Assert.IsFalse(isIn(Levels.Get(number)), $"no {name} in level {number}");
                Assert.IsTrue(isIn(Levels.Get(first)), $"{name} starts in level {first}");
            }
        }

        [Test]
        public void EveryHundredthLevelIsABoss([NUnit.Framework.Range(1, Last)] int number)
        {
            Assert.AreEqual(number % BossEvery == 0, Levels.Get(number).boss);
        }

        [Test]
        public void TheBossHasEverything([Values(100, 200)] int number)
        {
            Level boss = Levels.Get(number);
            Assert.AreEqual(number == Last ? 2 : 3, boss.spikes.Length, "two crawling ones are enough");
            Assert.GreaterOrEqual(boss.dots.Length, 8);
            Assert.IsTrue(boss.move > 0 && boss.pulse > 0 && Has(boss.gold) && boss.flip && Has(boss.bombs) && boss.crawl != 0);
            if (number == Last) Assert.IsTrue(boss.spin != 0 && boss.crawlers == 2);
        }

        // With clouds the player needs time to see a spike, and spikes that fade or a fast road would be too much.
        [Test]
        public void CloudsAreFair([NUnit.Framework.Range(1, Last)] int number) => CheckClouds(Levels.Get(number));

        internal static void CheckClouds(Level level)
        {
            if (!level.clouds) return;
            Assert.IsFalse(level.fade);
            Assert.IsFalse(Has(level.roads));
            Assert.LessOrEqual(level.speed, 1.951f);
        }

        [Test]
        public void EndlessStagesAreFair([NUnit.Framework.Range(0, 60)] int stage)
        {
            foreach (int direction in new[] { 1, -1 })
            {
                Level level = Endless.Stage(stage, 5, 300, direction);
                CheckClouds(level);
                Assert.LessOrEqual(level.speed, 2.31f);
                Assert.That(level.keep, Is.InRange(3, 8));
                if (level.roads == null) continue;
                foreach (Road road in level.roads)
                {
                    double way = Run.Ahead(Run.ToRadians(300), Run.ToRadians(direction > 0 ? road.from : road.from + road.length), direction) * Mathf.Rad2Deg;
                    Assert.That(way, Is.InRange(60, 220), "a road starts well ahead of the player");
                }
            }
        }

        // There is time to miss a dot, but not for a walk.
        [Test]
        public void HurryIsFair([NUnit.Framework.Range(1, Last)] int number)
        {
            Level level = Levels.Get(number);
            if (level.time <= 0) return;
            double slowest = System.Math.Max(Play(level, Get(number).goal, out _).Time, Play(level, Get(number).safe, out _).Time);
            Assert.That(level.time / slowest, Is.InRange(1.28, 1.75));
            Assert.IsFalse(level.clouds || level.fade, "enough to look at");
        }

        // Every new mod comes back later, so nobody forgets it.
        [Test]
        public void NewModsComeBack()
        {
            int flips = 0, bombs = 0, hurries = 0, crawls = 0;
            for (int number = 1; number <= Levels.Count; number++)
            {
                Level level = Levels.Get(number);
                if (level.flip) flips++;
                if (Has(level.bombs)) bombs++;
                if (level.time > 0) hurries++;
                if (level.crawl != 0) crawls++;
            }
            Assert.GreaterOrEqual(flips, 15);
            Assert.GreaterOrEqual(bombs, 15);
            Assert.GreaterOrEqual(hurries, 10);
            Assert.GreaterOrEqual(crawls, 15);
        }

        [Test]
        public void TurningScreenIsSlow([NUnit.Framework.Range(1, Last)] int number)
        {
            Level level = Levels.Get(number);
            if (level.spin == 0) return;
            Assert.That(Mathf.Abs(level.spin), Is.InRange(0.44f, 0.66f));
            Assert.LessOrEqual(level.speed, 2.001f);
        }

        // Slow enough to see it coming, and never in the clouds, where nobody could see it.
        [Test]
        public void CrawlingSpikeIsFair([NUnit.Framework.Range(1, Last)] int number)
        {
            Level level = Levels.Get(number);
            if (level.crawl == 0) return;
            Assert.That(Mathf.Abs(level.crawl), Is.InRange(0.24f, 0.41f));
            Assert.IsFalse(level.clouds);
        }

        [Test]
        public void JokeLevelsAreWonByDoingNothing([Values(10, 40, 90, 140, 180)] int number)
        {
            Assert.AreEqual(0, Levels.Get(number).goal);
            Play(Levels.Get(number), new int[0], out StepResult result);
            Assert.AreEqual(StepResult.Won, result);
        }

        [Test]
        public void OneTapIsReallyEnough([Values(20, 30, 70, 130)] int number) => Assert.AreEqual(1, Levels.Get(number).goal);

        // The last level of a wave is there to relax: short, or a joke.
        [Test]
        public void EveryWaveEndsWithAShortOne([NUnit.Framework.Range(10, Last, 10)] int number)
        {
            if (number % BossEvery == 0) return;
            Level level = Levels.Get(number);
            Assert.IsTrue(level.goal <= 1 || level.dots.Length <= 7, level.dots.Length + " dots, " + level.goal + " taps");
        }

        [Test]
        public void EveryBallHasAPictureAndCanBeUnlocked()
        {
            var balls = UnityEditor.AssetDatabase.LoadAssetAtPath<BallList>("Assets/TapTapOuch/Art/Balls.asset");
            const int withStars = 10;
            Assert.AreEqual(withStars + Last / BossEvery, balls.Count);
            Assert.AreEqual(0, balls.Get(0).stars, "the first ball is free");
            for (int i = 0; i < balls.Count; i++)
            {
                Assert.IsNotNull(balls.Get(i).sprite);
                Assert.IsNotEmpty(balls.Get(i).name);
                if (i >= withStars)
                {
                    Assert.IsTrue(Levels.Get(balls.Get(i).boss).boss);
                    Assert.AreEqual(i, balls.OfBoss(balls.Get(i).boss));
                    continue;
                }
                if (i > 0)
                {
                    Assert.Greater(balls.Get(i).stars, balls.Get(i - 1).stars);
                    Assert.AreEqual(1, balls.StarsToNext(balls.Get(i).stars - 1));
                }
                Assert.AreEqual(i + 1, balls.OpenWith(balls.Get(i).stars));
            }
            Assert.AreEqual(-1, balls.OfBoss(50));
            int most = balls.Get(withStars - 1).stars;
            Assert.LessOrEqual(most, Last * 0.7, "nobody gets every star");
            Assert.AreEqual(0, balls.StarsToNext(most), "stars unlock nothing any more");
        }

        // The first three levels teach the game on an empty ring. After that spikes are waiting, except in some jokes.
        [Test]
        public void SpikesAreWaitingFromLevelFour([NUnit.Framework.Range(1, Last)] int number)
        {
            bool empty = number <= 3 || Array.IndexOf(new[] { 20, 30, 60, 70, 130 }, number) >= 0;
            Assert.That(Levels.Get(number).spikes.Length, empty ? Is.Zero : Is.GreaterThanOrEqualTo(2));
        }
    }
}
