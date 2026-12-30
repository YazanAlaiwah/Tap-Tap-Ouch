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

    /// <summary>Where a blue dot is on the ring.</summary>
    public struct Dot
    {
        public double angle;
        public int side;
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

        // A new dot wants this much free ring around it. A spike on the other side of the line may be half as far away.
        public const double DotRoom = 60 * Math.PI / 180;

        // With less than this it looks on the other side of the line too.
        const double EnoughRoom = 45 * Math.PI / 180;

        // A new dot never appears right in front of the player.
        public const double PlayerRoom = 45 * Math.PI / 180;

        const int DotStepDegrees = 5;
        const int MaxSpikes = 96;

        readonly Level level;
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

        /// <summary>The blue dot to collect now.</summary>
        public Dot Dot { get; private set; }

        /// <summary>The blue dot that was collected last.</summary>
        public Dot LastDot { get; private set; }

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
            Reset();
        }

        Run(Run other)
        {
            level = other.level;
            slack = other.slack;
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
            Dot = other.Dot;
            LastDot = other.LastDot;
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
            if (level.spikes != null)
            {
                foreach (Spot spot in level.spikes)
                    spikes[SpikeCount++] = new Spike { angle = ToRadians(spot.deg), side = spot.side, armed = true };
            }

            LastDot = default;
            PlaceDot();
        }

        public Spike GetSpike(int index) => spikes[index];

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

            double collect = Math.Max(0.04, CollectArc - slack);
            if (Dot.side != Side || Distance(Dot.angle, Angle) >= collect) return StepResult.None;

            DotsCollected++;
            LastDot = Dot;
            if (DotsLeft == 0) return StepResult.Won;
            PlaceDot();
            if (level.turn)
            {
                Direction = -Direction;
                grace = TurnGrace;
            }
            return StepResult.Dot;
        }

        /// <summary>
        /// Puts the next dot at its planned place, or, if a spike is too close to that, at the nearest place with enough room.
        /// It only changes to the other side of the line if its own side is too crowded.
        /// On a ring that is crowded everywhere it takes the place with the most room.
        /// </summary>
        void PlaceDot()
        {
            Spot plan = level.dots[DotsCollected];
            double mostRoom = -1;
            for (int flip = 1; flip >= -1; flip -= 2)
            {
                int side = plan.side * flip;
                for (int away = 0; away <= 180; away += DotStepDegrees)
                {
                    for (int way = 1; way >= -1; way -= 2)
                    {
                        double angle = ToRadians(((plan.deg + way * away) % 360 + 360) % 360);
                        if (Distance(angle, Angle) < PlayerRoom) continue;
                        double room = Math.Min(Room(angle, side), DotRoom);
                        if (room <= mostRoom) continue;
                        mostRoom = room;
                        Dot = new Dot { angle = angle, side = side };
                        if (room >= DotRoom) return;
                    }
                }

                if (mostRoom >= EnoughRoom) return;
            }
        }

        /// <summary>How far the nearest spike is from this place. A spike on the other side of the line counts as twice as far.</summary>
        public double Room(double angle, int side)
        {
            double room = Tau;
            for (int i = 0; i < SpikeCount; i++)
            {
                double distance = Distance(spikes[i].angle, angle);
                room = Math.Min(room, spikes[i].side == side ? distance : distance * 2);
            }
            return room;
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
