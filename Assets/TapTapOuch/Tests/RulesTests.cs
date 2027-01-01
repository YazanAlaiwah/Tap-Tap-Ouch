using NUnit.Framework;

namespace TapTapOuch.Tests
{
    public class RulesTests
    {
        static Level Simple(params Spot[] dots) => new Level { number = 1, speed = 2, spikes = new Spot[0], dots = dots };

        static StepResult RunFor(Run run, double seconds)
        {
            for (int i = 0; i < seconds * Run.StepsPerSecond; i++)
            {
                StepResult result = run.Step();
                if (result != StepResult.None) return result;
            }
            return StepResult.None;
        }

        [Test]
        public void TapLeavesASpikeAndChangesSide()
        {
            var run = new Run(Simple(new Spot(180, 1)));
            RunFor(run, 0.3);
            double angle = run.Angle;
            run.Tap();
            Assert.AreEqual(-1, run.Side);
            Assert.AreEqual(1, run.SpikeCount);
            Assert.AreEqual(1, run.GetSpike(0).side);
            Assert.AreEqual(angle, run.GetSpike(0).angle);
            Assert.IsTrue(run.GetSpike(0).own);
        }

        [Test]
        public void OwnSpikeEndsTheRunOneLapLater()
        {
            // Both dots are inside, the player ends up outside again and meets the first spike.
            var run = new Run(Simple(new Spot(300, -1)));
            RunFor(run, 0.5);
            run.Tap();
            RunFor(run, 0.5);
            run.Tap();
            Assert.AreEqual(StepResult.Lost, RunFor(run, 5));
            Assert.AreEqual(0, run.HitSpike);
        }

        [Test]
        public void SpikeIsHarmlessOnTheOtherSide()
        {
            // The way from the first dot to the second leads past the spike, but on the inside.
            var run = new Run(Simple(new Spot(300, -1), new Spot(150, -1)));
            RunFor(run, 0.5);
            run.Tap();
            Assert.AreEqual(StepResult.Dot, RunFor(run, 5));
            Assert.AreEqual(StepResult.Won, RunFor(run, 5));
        }

        [Test]
        public void DotIsOnlyCollectedOnItsOwnSide()
        {
            var run = new Run(Simple(new Spot(90, -1)));
            Assert.AreEqual(StepResult.None, RunFor(run, 3));
            Assert.AreEqual(1, run.DotsLeft);
        }

        [Test]
        public void NewDotMovesAwayFromASpike()
        {
            var run = new Run(Simple(new Spot(120, -1), new Spot(40, 1)));
            RunFor(run, 0.35);
            run.Tap();
            Assert.Less(Run.Distance(run.GetSpike(0).angle, Run.ToRadians(40)), 0.05, "the spike is where the second dot is planned");
            Assert.AreEqual(StepResult.Dot, RunFor(run, 3));
            Assert.GreaterOrEqual(run.Room(run.NextDot.angle, run.NextDot.side), Run.DotRoom);
        }

        [Test]
        public void NewDotKeepsItsPlaceWhenThereIsRoom()
        {
            var run = new Run(Simple(new Spot(120, -1), new Spot(300, 1)));
            RunFor(run, 0.35);
            run.Tap();
            Assert.AreEqual(StepResult.Dot, RunFor(run, 3));
            Assert.AreEqual(Run.ToRadians(300), run.NextDot.angle);
            Assert.AreEqual(1, run.NextDot.side);
        }

        [Test]
        public void LastDotWins()
        {
            var run = new Run(Simple(new Spot(90, 1), new Spot(200, 1)));
            Assert.AreEqual(StepResult.Dot, RunFor(run, 5));
            Assert.AreEqual(StepResult.Won, RunFor(run, 5));
        }

        [Test]
        public void DotTurnsThePlayerAround()
        {
            Level level = Simple(new Spot(90, 1), new Spot(10, 1));
            level.turn = true;
            var run = new Run(level);
            RunFor(run, 5);
            Assert.AreEqual(-1, run.Direction);
            Assert.AreEqual(StepResult.Won, RunFor(run, 1.5));
        }

        [Test]
        public void RunningDotTurnsBackBeforeASpike()
        {
            Level level = Simple(new Spot(100, -1));
            level.move = 0.5f;
            level.spikes = new[] { new Spot(200, -1) };
            var run = new Run(level);
            double nearest = Run.Tau;
            bool ranAway = false, cameBack = false;
            for (int i = 0; i < 20 * Run.StepsPerSecond; i++)
            {
                Assert.AreEqual(StepResult.None, run.Step());
                nearest = System.Math.Min(nearest, Run.Distance(run.NextDot.angle, Run.ToRadians(200)));
                ranAway |= run.NextDot.direction > 0;
                cameBack |= run.NextDot.direction < 0;
            }
            Assert.IsTrue(ranAway && cameBack);
            Assert.That(nearest, Is.EqualTo(Run.RunRoom).Within(0.02));
        }

        // The first tap leaves a spike outside at about 40 degrees. The gold dot after the first blue dot sits just in front of it.
        static Run RunToTheGold(bool gold)
        {
            Level level = Simple(new Spot(120, -1), new Spot(200, 1));
            if (gold) level.gold = new[] { 1 };
            var run = new Run(level);
            RunFor(run, 0.35);
            run.Tap();
            Assert.AreEqual(StepResult.Dot, RunFor(run, 3));
            return run;
        }

        [Test]
        public void GoldTakesTheSpikeAway()
        {
            Run run = RunToTheGold(true);
            Assert.AreEqual(0, run.GoldSpike);
            Assert.That(Run.Ahead(run.Gold.angle, run.GetSpike(0).angle, 1), Is.EqualTo(Run.GoldGap).Within(0.001));
            RunFor(run, 1.2);
            run.Tap();
            Assert.AreEqual(StepResult.Gold, RunFor(run, 3));
            Assert.IsTrue(run.GetSpike(0).gone);
            Assert.AreEqual(-1, run.GoldSpike);
            Assert.AreEqual(StepResult.Won, RunFor(run, 3), "the way past the old spike is free");
        }

        [Test]
        public void TheSpikeStaysWithoutTheGold()
        {
            Run run = RunToTheGold(false);
            Assert.AreEqual(-1, run.GoldSpike);
            RunFor(run, 1.2);
            run.Tap();
            Assert.AreEqual(StepResult.Lost, RunFor(run, 3));
            Assert.AreEqual(0, run.HitSpike);
        }

        [Test]
        public void GoldDoesNotWaitForever()
        {
            Run run = RunToTheGold(true);
            Assert.AreEqual(StepResult.None, RunFor(run, 3.5));
            Assert.AreEqual(-1, run.GoldSpike);
            Assert.IsFalse(run.GetSpike(0).gone);
        }

        [Test]
        public void LateJumpIsACloseCall([Values(1, -1)] int spikeSide)
        {
            // Outside, the player jumps just before the spike. Inside, the player lands just behind it.
            Level level = Simple(new Spot(300, 1));
            level.spikes = new[] { new Spot(90, spikeSide) };
            foreach ((double away, int close) in new[] { (0.6, -1), (0.2, 0) })
            {
                var run = new Run(level);
                while (run.Angle < Run.ToRadians(90) - spikeSide * away) Assert.AreEqual(StepResult.None, run.Step());
                run.Tap();
                Assert.AreEqual(close, run.CloseSpike, away + " away");
            }
        }

        [Test]
        public void PlayerIsFasterOnTheRoadOnly()
        {
            Level level = Simple(new Spot(300, -1));
            level.roads = new[] { new Road(60, 90) };
            var run = new Run(level);
            for (int i = 0; i < 4 * Run.StepsPerSecond; i++)
            {
                double degrees = run.Angle % Run.Tau * 180 / System.Math.PI;
                Assert.That(run.Speed, Is.EqualTo(degrees >= 60 && degrees < 150 ? 2 * Run.RoadBoost : 2).Within(0.0001), degrees + " degrees");
                run.Step();
            }
            Assert.Greater(run.Angle, Run.Tau, "more than one lap");
        }

        [Test]
        public void TwoDotsCanBeTakenInAnyOrder([Values(true, false)] bool secondFirst)
        {
            // Both are ahead: the first one outside, the second one a bit further inside.
            Level level = Simple(new Spot(90, 1), new Spot(150, -1), new Spot(270, 1));
            level.pair = true;
            var run = new Run(level);
            Assert.AreEqual(2, run.DotSlots);
            Assert.IsTrue(run.GetDot(0).there && run.GetDot(1).there);
            Assert.AreEqual(0, run.NextDot.number);
            if (secondFirst)
            {
                RunFor(run, 0.2);
                run.Tap();
            }

            Assert.AreEqual(StepResult.Dot, RunFor(run, 3));
            int slot = secondFirst ? 1 : 0;
            Assert.AreEqual(slot, run.LastSlot);
            Assert.AreEqual(slot, run.LastDot.number);
            Assert.AreEqual(2, run.GetDot(slot).number, "the third dot takes the free place");
            Assert.AreEqual(1 - slot, run.GetDot(1 - slot).number, "the other one waits");
            Assert.AreEqual(2, run.DotsLeft);
        }

        [Test]
        public void LastOfTwoDotsWins()
        {
            Level level = Simple(new Spot(90, 1), new Spot(180, 1), new Spot(270, 1));
            level.pair = true;
            var run = new Run(level);
            Assert.AreEqual(StepResult.Dot, RunFor(run, 3));
            Assert.AreEqual(StepResult.Dot, RunFor(run, 3));
            Assert.IsFalse(run.GetDot(1).there, "no dots are left for this place");
            Assert.AreEqual(2, run.NextDot.number);
            Assert.AreEqual(StepResult.Won, RunFor(run, 3));
        }

        [Test]
        public void TwoDotsKeepApart()
        {
            // The second dot is planned right on the first one.
            Level level = Simple(new Spot(150, 1), new Spot(152, -1));
            level.pair = true;
            var run = new Run(level);
            Assert.GreaterOrEqual(Run.Distance(run.GetDot(0).angle, run.GetDot(1).angle), Run.PairRoom);
        }

        [Test]
        public void CloudsChangeNoRules()
        {
            Level level = Simple(new Spot(90, 1), new Spot(200, -1), new Spot(300, 1));
            var clear = new Run(level);
            var cloudy = new Run(new Level { number = 1, speed = level.speed, spikes = level.spikes, dots = level.dots, clouds = true });
            for (int i = 0; i < 5 * Run.StepsPerSecond; i++)
            {
                if (i % 70 == 69) { clear.Tap(); cloudy.Tap(); }
                StepResult result = clear.Step();
                Assert.AreEqual(result, cloudy.Step());
                Assert.AreEqual(clear.Angle, cloudy.Angle);
                if (result == StepResult.Won || result == StepResult.Lost) break;
            }
        }

        [Test]
        public void TurningScreenChangesNoRules()
        {
            Level level = Simple(new Spot(90, 1), new Spot(200, -1), new Spot(300, 1));
            var still = new Run(level);
            var turning = new Run(new Level { number = 1, speed = level.speed, spikes = level.spikes, dots = level.dots, spin = 0.5f });
            for (int i = 0; i < 5 * Run.StepsPerSecond; i++)
            {
                if (i % 70 == 69) { still.Tap(); turning.Tap(); }
                StepResult result = still.Step();
                Assert.AreEqual(result, turning.Step());
                Assert.AreEqual(still.Angle, turning.Angle);
                if (result == StepResult.Won || result == StepResult.Lost) break;
            }
        }

        // The player starts outside. The spike at 200 is outside too, and the one at 250 inside.
        static Level WithFlip()
        {
            Level level = Simple(new Spot(90, 1), new Spot(330, 1));
            level.spikes = new[] { new Spot(200, 1), new Spot(250, -1) };
            level.flip = true;
            return level;
        }

        [Test]
        public void EveryDotMovesAllSpikesToTheOtherSide()
        {
            var run = new Run(WithFlip());
            RunFor(run, 0.2);
            Assert.AreEqual(1, run.GetSpike(0).side);
            Assert.AreEqual(0, run.FlipLeft);
            Assert.AreEqual(StepResult.Dot, RunFor(run, 3));
            Assert.AreEqual(-1, run.GetSpike(0).side);
            Assert.AreEqual(1, run.GetSpike(1).side);
            Assert.AreEqual(1, run.Side, "the player stays");
            Assert.AreEqual(1, run.FlipLeft);
            Assert.AreEqual(StepResult.Lost, RunFor(run, 3));
            Assert.AreEqual(1, run.HitSpike, "the one that came from the inside");
        }

        [Test]
        public void SpikesCannotHurtRightAfterTheyChangedSides()
        {
            // This spike lands right in front of the player.
            Level level = WithFlip();
            level.spikes = new[] { new Spot(110, -1), new Spot(250, -1) };
            var run = new Run(level);
            Assert.AreEqual(StepResult.Dot, RunFor(run, 3));
            Assert.AreEqual(StepResult.Lost, RunFor(run, 3));
            Assert.AreEqual(1, run.HitSpike, "not the near one");
            Assert.AreEqual(0, run.FlipLeft);
        }

        // Somewhere in here the safe time is over. A spike right there has to wait until the player has passed it.
        [Test]
        public void BeingSafeNeverEndsInsideASpike([NUnit.Framework.Range(110, 160, 2)] int degrees)
        {
            Level level = WithFlip();
            level.spikes = new[] { new Spot(degrees, -1), new Spot(250, -1) };
            var run = new Run(level);
            Assert.AreEqual(StepResult.Dot, RunFor(run, 3));
            Assert.AreEqual(StepResult.Lost, RunFor(run, 3));
            Assert.Greater(Run.Distance(run.GetSpike(run.HitSpike).angle, run.Angle), Run.HitArc - 0.03, "hit from the front");
        }

        [Test]
        public void NewDotLooksForItsPlaceAfterTheFlip()
        {
            Level level = WithFlip();
            level.dots[1] = new Spot(250, 1);
            var run = new Run(level);
            Assert.AreEqual(StepResult.Dot, RunFor(run, 3));
            Assert.GreaterOrEqual(run.Room(run.NextDot.angle, run.NextDot.side), Run.DotRoom);
        }

        static Level WithBomb()
        {
            Level level = Simple(new Spot(90, 1), new Spot(330, -1));
            level.bombs = new[] { 1 };
            return level;
        }

        [Test]
        public void BombLeavesNothingIfItIsTakenInTime()
        {
            var run = new Run(WithBomb());
            Assert.AreEqual(0, run.BombLeft);
            Assert.AreEqual(StepResult.Dot, RunFor(run, 3));
            Assert.Greater(run.BombLeft, 0.99);
            Assert.AreEqual(-run.Side, run.Bomb.side);
            Assert.Greater(Run.Distance(run.Bomb.angle, run.NextDot.angle), 41 * System.Math.PI / 180, "there is time to jump from one to the other");
            RunFor(run, 0.15);
            run.Tap();
            Assert.AreEqual(StepResult.Bomb, RunFor(run, 5));
            Assert.AreEqual(1, run.BombsTaken);
            Assert.AreEqual(0, run.BombLeft);
            Assert.AreEqual(1, run.SpikeCount, "only the one from the tap");
        }

        [Test]
        public void BombLeavesTwoSpikesIfItIsNotTaken()
        {
            var run = new Run(WithBomb());
            Assert.AreEqual(StepResult.Dot, RunFor(run, 3));
            Dot bomb = run.Bomb;
            Assert.AreEqual(StepResult.Boom, RunFor(run, 6));
            Assert.AreEqual(0, run.BombsTaken);
            Assert.AreEqual(Run.SpikesInABomb, run.BombSpikeCount);
            for (int i = 0; i < run.BombSpikeCount; i++)
            {
                Spike spike = run.GetSpike(run.GetBombSpike(i));
                Assert.IsTrue(spike.bomb && spike.own && spike.armed);
                Assert.AreEqual(bomb.side, spike.side);
                Assert.LessOrEqual(Run.Distance(bomb.angle, spike.angle), 91 * System.Math.PI / 180);
                Assert.GreaterOrEqual(Run.Distance(run.Angle, spike.angle), 59 * System.Math.PI / 180, "never right in front of the player");
            }
        }

        [Test]
        public void ThereIsTimeToReachABomb([Values(0, 0.4f)] float pulse)
        {
            Level level = WithBomb();
            level.pulse = pulse;
            var run = new Run(level);
            RunFor(run, 3);
            double way = Run.Ahead(run.Angle, run.Bomb.angle, run.Direction), gone = 0, last = run.Angle;
            while (run.Step() != StepResult.Boom)
            {
                gone += Run.Distance(last, run.Angle);
                last = run.Angle;
            }
            Assert.Greater(gone, way + 0.5);
        }

        // The spike at 180 crawls, the one at 300 stays.
        static Level WithCrawler(float crawl, int side = -1)
        {
            Level level = Simple(new Spot(90, 1), new Spot(40, 1), new Spot(90, 1), new Spot(40, 1));
            level.spikes = new[] { new Spot(180, side), new Spot(300, -1) };
            level.crawl = crawl;
            return level;
        }

        [Test]
        public void OnlyTheFirstSpikeCrawls([Values(0.3f, -0.3f)] float crawl)
        {
            var run = new Run(WithCrawler(crawl));
            RunFor(run, 0.5);
            Assert.AreEqual(Run.ToRadians(180) + crawl * 0.5, run.GetSpike(0).angle, 0.01);
            Assert.AreEqual(Run.ToRadians(300), run.GetSpike(1).angle);
            run.Tap();
            Assert.AreEqual(0, run.GetSpike(2).crawl);
        }

        [Test]
        public void CrawlingSpikeNeverMakesAWallOrCoversADot([Values(0.3f, -0.3f)] float crawl, [Values(1, -1)] int side, [Values(1, 2, 3, 4, 5, 6)] int seed)
        {
            Level level = WithCrawler(crawl, side);
            level.flip = seed % 2 == 0;
            level.gold = new[] { 1 };
            level.bombs = new[] { 2 };
            var random = new System.Random(seed);
            var run = new Run(level);
            int turns = 0, way = run.GetSpike(0).crawl;
            for (int i = 0; i < 40 * Run.StepsPerSecond; i++)
            {
                Spike before = run.GetSpike(0);
                if (i % 60 == 59 && random.NextDouble() < 0.3 && run.Taps < 5) run.Tap();
                StepResult result = run.Step();
                if (result == StepResult.Won) break;
                Spike now = run.GetSpike(0);
                Assert.AreNotEqual(0, now.crawl);
                if (now.crawl != way) { turns++; way = now.crawl; }
                Assert.LessOrEqual(Run.Distance(before.angle, now.angle), 0.3 * Run.StepTime + 1e-6);
                for (int s = 1; s < run.SpikeCount; s++) OnlyAway(run.GetSpike(s).angle, Run.CrawlRoom, !run.GetSpike(s).gone);
                OnlyAway(run.NextDot.angle, Run.RunRoom, run.NextDot.there && run.NextDot.side == now.side);
                OnlyAway(run.Gold.angle, Run.RunRoom, run.GoldSpike >= 0 && run.Gold.side == now.side);
                OnlyAway(run.Bomb.angle, Run.RunRoom, run.BombLeft > 0 && run.Bomb.side == now.side);

                // Things can appear or move close to it. Then it waits or goes away, but it never comes closer.
                void OnlyAway(double other, double room, bool there)
                {
                    if (there && result == StepResult.None && Run.Distance(now.angle, other) < room)
                        Assert.GreaterOrEqual(Run.Distance(now.angle, other), Run.Distance(before.angle, other) - 1e-9);
                }
            }
        }

        [Test]
        public void TwoSpikesCanCrawl()
        {
            Level level = WithCrawler(0.3f);
            level.crawlers = 2;
            var run = new Run(level);
            RunFor(run, 0.5);
            Assert.AreEqual(Run.ToRadians(180) + 0.15, run.GetSpike(0).angle, 0.01);
            Assert.AreEqual(Run.ToRadians(300) - 0.15, run.GetSpike(1).angle, 0.01);
        }

        // In a long level only the newest spikes stay, and those that waited there from the start.
        [Test]
        public void OldSpikesGoAwayInALongLevel()
        {
            Level level = Simple(new Spot(350, 1), new Spot(40, 1));
            level.spikes = new[] { new Spot(345, -1) };
            level.keep = 3;
            var run = new Run(level);
            for (int tap = 1; tap <= 6; tap++)
            {
                RunFor(run, 0.2);
                run.Tap();
                Assert.AreEqual(tap > 3, run.DroppedSpike >= 0);
                int own = 0;
                for (int i = 0; i < run.SpikeCount; i++)
                    if (run.GetSpike(i).own && !run.GetSpike(i).gone) own++;
                Assert.AreEqual(System.Math.Min(tap, 3), own);
            }
            Assert.IsFalse(run.GetSpike(0).gone);
        }

        [Test]
        public void EveryDayBringsAnotherBall()
        {
            int today = Gift.Day(new System.DateTime(2027, 1, 1, 0, 5, 0));
            Assert.AreEqual(today, Gift.Day(new System.DateTime(2027, 1, 1, 23, 55, 0)));
            Assert.AreEqual(today + 1, Gift.Day(new System.DateTime(2027, 1, 2, 0, 5, 0)));
            var closed = new[] { 4, 7, 9 };
            CollectionAssert.AreEquivalent(closed, new[] { Gift.Pick(today, closed), Gift.Pick(today + 1, closed), Gift.Pick(today + 2, closed) });
            CollectionAssert.Contains(closed, Gift.Pick(-5, closed), "a phone with a wrong clock");
            Assert.AreEqual(-1, Gift.Pick(today, new int[0]));
        }

        [Test]
        public void CrawlingSpikeHurts()
        {
            Level level = WithCrawler(-0.3f, 1);
            level.dots = new[] { new Spot(90, -1) };
            var run = new Run(level);
            Assert.AreEqual(StepResult.Lost, RunFor(run, 3));
            Assert.AreEqual(0, run.HitSpike);
            Assert.Less(run.Angle, Run.ToRadians(180) - 0.3, "it came closer");
        }

        [Test]
        public void CrawlingSpikeComesAndGoesWithItsStage([Values(1, 2)] int seed)
        {
            int seen = 0;
            PlayEndless(new Run(Endless.Stage(0, seed)), seed, (r, result) =>
            {
                int crawlers = 0;
                for (int i = 0; i < r.SpikeCount; i++)
                    if (!r.GetSpike(i).gone && r.GetSpike(i).crawl != 0) crawlers++;
                Assert.AreEqual(r.Level.crawl != 0 ? 1 : 0, crawlers);
                seen += crawlers;
            });
            Assert.Greater(seen, 0);
        }

        static Level WithHurry()
        {
            Level level = Simple(new Spot(90, -1), new Spot(330, -1));
            level.time = 2;
            return level;
        }

        [Test]
        public void TheRunEndsWhenTheTimeIsOver()
        {
            var run = new Run(WithHurry());
            Assert.AreEqual(1, run.TimeLeft);
            Assert.AreEqual(StepResult.None, RunFor(run, 1));
            Assert.AreEqual(0.5, run.TimeLeft, 0.01);
            Assert.AreEqual(StepResult.Lost, RunFor(run, 2));
            Assert.AreEqual(2, run.Time, 0.02);
            Assert.IsTrue(run.TimeIsUp);
            Assert.AreEqual(-1, run.HitSpike);
        }

        [Test]
        public void ThereIsNoHurryWithoutATime()
        {
            var run = new Run(Simple(new Spot(90, -1)));
            Assert.AreEqual(StepResult.None, RunFor(run, 50));
            Assert.AreEqual(1, run.TimeLeft);
        }

        [Test]
        public void CopyGoesOnLikeTheOriginal()
        {
            Level level = Simple(new Spot(90, 1), new Spot(330, 1), new Spot(200, -1), new Spot(60, 1));
            level.spikes = new[] { new Spot(150, -1), new Spot(250, 1) };
            level.flip = true;
            level.bombs = new[] { 1, 2 };
            level.time = 6;
            level.crawl = 0.3f;
            var run = new Run(level);
            RunFor(run, 3);
            RunFor(run, 0.2);
            Run copy = run.Clone();
            for (int i = 0; i < 700; i++)
            {
                if (i % 90 == 50) { run.Tap(); copy.Tap(); }
                Assert.AreEqual(run.Step(), copy.Step());
                Assert.AreEqual(run.Angle, copy.Angle);
                Assert.AreEqual(run.BombLeft, copy.BombLeft);
                Assert.AreEqual(run.TimeLeft, copy.TimeLeft);
                Assert.AreEqual(run.FlipLeft, copy.FlipLeft);
                Assert.AreEqual(run.SpikeCount, copy.SpikeCount);
            }
        }

        // A careful player for endless mode: jumps for the next dot and away from spikes.
        static void PlayEndless(Run run, int seed, System.Action<Run, StepResult> look)
        {
            var random = new System.Random(seed);
            int wait = 0;
            for (int i = 0; i < 400 * Run.StepsPerSecond; i++)
            {
                bool danger = false;
                for (int s = 0; s < run.SpikeCount; s++)
                {
                    Spike spike = run.GetSpike(s);
                    danger |= spike.side == run.Side && spike.armed && !spike.gone && Run.Ahead(run.Angle, spike.angle, run.Direction) < 0.3;
                }
                bool dotIsNext = run.NextDot.side != run.Side && Run.Ahead(run.Angle, run.NextDot.angle, run.Direction) < 0.5;
                if (--wait < 0 && (danger || dotIsNext || random.NextDouble() < 0.002))
                {
                    run.Tap();
                    wait = 20;
                    look(run, StepResult.None);
                }
                StepResult result = run.Step();
                look(run, result);
                // Nothing stops this player: they go on through a spike, and a hurry has no end.
                if (run.TimeIsUp) run.Level.time = 0;
                if (run.DotsCollected >= 200) return;
            }
            Assert.Fail("endless mode got stuck after " + run.DotsCollected + " dots");
        }

        [Test]
        public void EndlessModeGoesOnAndKeepsOnlyTheNewestSpikes([Values(1, 2, 3)] int seed)
        {
            var run = new Run(Endless.Stage(0, seed));
            int dots = 0;
            PlayEndless(run, seed, (r, result) =>
            {
                Assert.AreNotEqual(StepResult.Won, result);
                int own = 0, oldest = int.MaxValue;
                for (int i = 0; i < r.SpikeCount; i++)
                {
                    if (r.GetSpike(i).gone || r.GetSpike(i).crawl != 0) continue;
                    own++;
                    oldest = System.Math.Min(oldest, r.GetSpike(i).tap);
                }
                Assert.LessOrEqual(own, r.Level.keep);
                // The two spikes of a bomb are equally old.
                if (r.DroppedSpike >= 0) Assert.GreaterOrEqual(oldest, r.GetSpike(r.DroppedSpike).tap, "the oldest one went away");
                if (result != StepResult.Dot) return;
                Assert.AreEqual(++dots, r.DotsCollected);
                Assert.AreEqual(Endless.Stage(dots / Endless.StageDots, seed).tip, r.Level.tip);
                Assert.AreEqual(Endless.Stage(dots / Endless.StageDots, seed).speed, r.Level.speed, "stage");

                int there = 0;
                for (int slot = 0; slot < r.DotSlots; slot++)
                {
                    Dot dot = r.GetDot(slot);
                    if (!dot.there) continue;
                    there++;
                    if (dot.number < r.DotsCollected - 1 || slot != r.LastSlot) continue;
                    Assert.Greater(r.Room(dot.angle, dot.side), 25 * System.Math.PI / 180, "a new dot is not close to a spike");
                    Assert.Greater(Run.Distance(r.Angle, dot.angle), 44 * System.Math.PI / 180);
                }
                Assert.GreaterOrEqual(there, r.Level.pair ? 2 : 1);
            });
            Assert.AreEqual(200, run.DotsCollected);
            Assert.Greater(run.Taps, 96, "more taps than there is room for spikes");
        }

        [Test]
        public void EndlessModeIsTheSameWithTheSameSeed()
        {
            var angles = new System.Collections.Generic.List<double>();
            PlayEndless(new Run(Endless.Stage(0, 9)), 4, (r, result) => angles.Add(r.Angle));
            int i = 0;
            PlayEndless(new Run(Endless.Stage(0, 9)), 4, (r, result) => Assert.AreEqual(angles[i++], r.Angle));
            Assert.AreNotEqual(new Run(Endless.Stage(0, 9)).NextDot.angle, new Run(Endless.Stage(0, 10)).NextDot.angle);
        }

        [Test]
        public void ResetGivesACleanRun()
        {
            Level level = Simple(new Spot(90, 1), new Spot(200, 1));
            level.spikes = new[] { new Spot(120, -1) };
            level.flip = true;
            level.bombs = new[] { 1 };
            level.time = 1.2f;
            var run = new Run(level);
            RunFor(run, 5);
            Assert.Greater(run.BombLeft, 0);
            Assert.Greater(run.FlipLeft, 0);
            run.Tap();
            RunFor(run, 5);
            run.Reset();
            Assert.AreEqual(0, run.BombLeft);
            Assert.AreEqual(0, run.FlipLeft);
            Assert.AreEqual(1, run.TimeLeft);
            Assert.IsFalse(run.TimeIsUp);
            Assert.AreEqual(-1, run.GetSpike(0).side);
            Assert.AreEqual(0, run.Angle);
            Assert.AreEqual(1, run.Side);
            Assert.AreEqual(0, run.Taps);
            Assert.AreEqual(2, run.DotsLeft);
            Assert.AreEqual(1, run.SpikeCount);
            Assert.IsFalse(run.GetSpike(0).own);
        }
    }
}
