using System;

namespace MyFault
{
    public enum StepResult { None, Dot, Won, Lost }

    public struct Spike
    {
        public double angle;
        public int side;
        public bool own;

        /// <summary>A new spike is harmless until the player has moved away from it.</summary>
        public bool armed;
    }

    /// <summary>
    /// One try at a level: all the rules of the game and nothing about how it looks.
    /// The game, the level maker and the tests all use this class.
    /// It moves in small fixed steps, so the same taps always give the same result.
    /// </summary>
    public sealed class Run
    {
        public const int StepsPerSecond = 120;
        public const double StepTime = 1.0 / StepsPerSecond;
        public const double Tau = Math.PI * 2;

        // How close things have to be, in radians along the ring.
        public const double HitArc = 0.13;
        public const double CollectArc = 0.19;
        public const double ArmArc = 0.40;

        // After turning around, spikes can't hurt for a moment.
        public const double TurnGrace = 0.35;
        public const double PulseRate = 2.2;

        const int MaxSpikes = 96;

        readonly Level level;
        readonly double[] dotAngle;
        readonly double slack;
        readonly Spike[] spikes = new Spike[MaxSpikes];
        double grace;

        public Level Level => level;
        public double Angle { get; private set; }
        public int Side { get; private set; }
        public int Direction { get; private set; }
        public int Steps { get; private set; }
        public int Taps { get; private set; }
        public int DotsCollected { get; private set; }
        public int SpikeCount { get; private set; }

        /// <summary>The spike that ended the run, or -1.</summary>
        public int HitSpike { get; private set; }

        public double Time => Steps * StepTime;
        public int DotsLeft => level.dots.Length - DotsCollected;
        public double Speed => level.speed * (1 + level.pulse * Math.Sin(Time * PulseRate));

        /// <param name="slack">Used only by the level maker: makes spikes bigger and dots smaller by
        /// this many radians, to find ways to win that leave room for imperfect taps.</param>
        public Run(Level level, double slack = 0)
        {
            this.level = level;
            this.slack = slack;
            dotAngle = new double[level.dots.Length];
            for (int i = 0; i < dotAngle.Length; i++) dotAngle[i] = ToRadians(level.dots[i].deg);
            Reset();
        }

        Run(Run other)
        {
            level = other.level;
            slack = other.slack;
            dotAngle = other.dotAngle;
            CopyFrom(other);
        }

        public Run Clone() => new Run(this);

        public void CopyFrom(Run other)
        {
            grace = other.grace;
            Angle = other.Angle;
            Side = other.Side;
            Direction = other.Direction;
            Steps = other.Steps;
            Taps = other.Taps;
            DotsCollected = other.DotsCollected;
            SpikeCount = other.SpikeCount;
            HitSpike = other.HitSpike;
            Array.Copy(other.spikes, spikes, other.SpikeCount);
        }

        public void Reset()
        {
            grace = 0;
            Angle = 0;
            Side = 1;
            Direction = 1;
            Steps = 0;
            Taps = 0;
            DotsCollected = 0;
            HitSpike = -1;
            SpikeCount = 0;
            if (level.spikes == null) return;
            foreach (Spot spot in level.spikes)
                spikes[SpikeCount++] = new Spike { angle = ToRadians(spot.deg), side = spot.side, armed = true };
        }

        public Spike GetSpike(int index) => spikes[index];
        public double DotAngle(int index) => dotAngle[index];

        /// <summary>Leave a spike here and jump to the other side of the line.</summary>
        public void Tap()
        {
            if (SpikeCount < MaxSpikes)
                spikes[SpikeCount++] = new Spike { angle = Angle, side = Side, own = true };
            Side = -Side;
            Taps++;
        }

        /// <summary>Move forward by one fixed step.</summary>
        public StepResult Step()
        {
            Steps++;
            grace = Math.Max(0, grace - StepTime);
            Angle += Direction * Speed * StepTime;

            double hit = HitArc + slack;
            for (int i = 0; i < SpikeCount; i++)
            {
                double distance = Distance(spikes[i].angle, Angle);
                if (!spikes[i].armed)
                {
                    if (distance > ArmArc) spikes[i].armed = true;
                }
                else if (spikes[i].side == Side && grace <= 0 && distance < hit)
                {
                    HitSpike = i;
                    return StepResult.Lost;
                }
            }

            int next = DotsCollected;
            double collect = Math.Max(0.04, CollectArc - slack);
            if (level.dots[next].side != Side || Distance(dotAngle[next], Angle) >= collect) return StepResult.None;

            DotsCollected++;
            if (DotsLeft == 0) return StepResult.Won;
            if (level.turn)
            {
                Direction = -Direction;
                grace = TurnGrace;
            }
            return StepResult.Dot;
        }

        /// <summary>Shortest way around the ring between two angles.</summary>
        public static double Distance(double a, double b)
        {
            double d = Math.Abs(a - b);
            d -= Tau * Math.Floor(d / Tau);
            return d > Math.PI ? Tau - d : d;
        }

        public static double ToRadians(int degrees) => degrees * Math.PI / 180.0;
    }
}
