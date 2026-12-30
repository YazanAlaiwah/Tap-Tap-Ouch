using NUnit.Framework;

namespace MyFault.Tests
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
            Assert.GreaterOrEqual(run.Room(run.Dot.angle, run.Dot.side), Run.DotRoom);
        }

        [Test]
        public void NewDotKeepsItsPlaceWhenThereIsRoom()
        {
            var run = new Run(Simple(new Spot(120, -1), new Spot(300, 1)));
            RunFor(run, 0.35);
            run.Tap();
            Assert.AreEqual(StepResult.Dot, RunFor(run, 3));
            Assert.AreEqual(Run.ToRadians(300), run.Dot.angle);
            Assert.AreEqual(1, run.Dot.side);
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
                nearest = System.Math.Min(nearest, Run.Distance(run.Dot.angle, Run.ToRadians(200)));
                ranAway |= run.Dot.direction > 0;
                cameBack |= run.Dot.direction < 0;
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
        public void ResetGivesACleanRun()
        {
            Level level = Simple(new Spot(90, 1), new Spot(200, 1));
            level.spikes = new[] { new Spot(120, -1) };
            var run = new Run(level);
            RunFor(run, 5);
            run.Tap();
            run.Reset();
            Assert.AreEqual(0, run.Angle);
            Assert.AreEqual(1, run.Side);
            Assert.AreEqual(0, run.Taps);
            Assert.AreEqual(2, run.DotsLeft);
            Assert.AreEqual(1, run.SpikeCount);
            Assert.IsFalse(run.GetSpike(0).own);
        }
    }
}
