using System;

namespace MyFault
{
    public enum StepResult { None, Dot, Gold, Won, Lost }

    public struct Spike
    {
        public double angle;
        public int side;
        public bool own;

        /// <summary>A new spike is harmless until the player has moved away from it.</summary>
        public bool armed;

        /// <summary>Taken away by a gold dot. It can't hurt any more.</summary>
        public bool gone;
    }

    /// <summary>Where a blue or gold dot is on the ring.</summary>
    public struct Dot
    {
        public double angle;
        public int side;

        /// <summary>Which way a blue dot runs in levels with moving dots: 1 is clockwise.</summary>
        public int direction;

        /// <summary>Which dot of the level this is, counted from 0.</summary>
        public int number;

        /// <summary>False when no blue dots are left for this place.</summary>
        public bool there;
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

        // Two blue dots never appear closer together than this.
        public const double PairRoom = 40 * Math.PI / 180;

        // How much faster the player is on a fast road.
        public const double RoadBoost = 1.6;

        // A running dot turns back when it gets this close to a spike on its own side.
        public const double RunRoom = 30 * Math.PI / 180;

        // A gold dot sits this far in front of the spike it takes away. The player can just reach it before that spike hurts.
        public const double GoldGap = 24 * Math.PI / 180;

        // Other things on the same side stay this far away from a gold dot.
        const double GoldRoom = 26 * Math.PI / 180;

        // A gold dot waits as long as the player needs to get there without stopping, and this much longer.
        const double GoldExtraTime = 0.45;

        // Jumping away from a spike this late, or landing this close behind one, is a close call.
        public const double CloseArc = 0.29;

        const int DotStepDegrees = 5;
        const int MaxSpikes = 96;

        readonly Level level;
        readonly double slack;
        readonly Spike[] spikes = new Spike[MaxSpikes];
        readonly Dot[] dots;
        double grace, goldLife;
        int dotsPlaced;

        public Level Level => level;
        public double Angle { get; private set; }
        public int Side { get; private set; }
        public int Direction { get; private set; }
        public int Steps { get; private set; }
        public int Taps { get; private set; }
        public int DotsCollected { get; private set; }
        public int SpikeCount { get; private set; }

        /// <summary>How many blue dots can be on the ring at once: 1, or 2 in levels with pairs.</summary>
        public int DotSlots => dots.Length;

        /// <summary>The blue dot that the player gets to first.</summary>
        public Dot NextDot
        {
            get
            {
                Dot next = dots[0];
                for (int i = 1; i < dots.Length; i++)
                    if (dots[i].there && (!next.there || Ahead(Angle, dots[i].angle, Direction) < Ahead(Angle, next.angle, Direction))) next = dots[i];
                return next;
            }
        }

        /// <summary>The blue dot that was collected last.</summary>
        public Dot LastDot { get; private set; }

        /// <summary>The slot of the blue dot that was collected last. A new dot takes its slot.</summary>
        public int LastSlot { get; private set; }

        /// <summary>The gold dot. Only there while GoldSpike is not -1.</summary>
        public Dot Gold { get; private set; }

        /// <summary>The spike that disappears when the player takes the gold dot, or -1 if there is no gold dot now.</summary>
        public int GoldSpike { get; private set; }

        /// <summary>How much of its time the gold dot has left, from 1 to 0.</summary>
        public double GoldLeft { get; private set; }

        public int GoldTaken { get; private set; }

        /// <summary>The spike that the last tap only just got away from, or -1. It changes nothing in the rules.</summary>
        public int CloseSpike { get; private set; }

        /// <summary>The spike that ended the run, or -1.</summary>
        public int HitSpike { get; private set; }

        public double Time => Steps * StepTime;
        public int DotsLeft => level.dots.Length - DotsCollected;
        public double Speed => level.speed * (1 + level.pulse * Math.Sin(Time * PulseRate)) * (OnRoad ? RoadBoost : 1);

        public bool OnRoad
        {
            get
            {
                if (level.roads == null) return false;
                foreach (Road road in level.roads)
                    if (Ahead(ToRadians(road.from), Angle, 1) < ToRadians(road.length)) return true;
                return false;
            }
        }

        /// <param name="slack">Used only by the level maker: makes spikes bigger and dots smaller by
        /// this many radians, to find ways to win that leave room for imperfect taps.</param>
        public Run(Level level, double slack = 0)
        {
            this.level = level;
            this.slack = slack;
            dots = new Dot[level.pair ? 2 : 1];
            Reset();
        }

        Run(Run other)
        {
            level = other.level;
            slack = other.slack;
            dots = new Dot[other.dots.Length];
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
            CloseSpike = other.CloseSpike;
            dotsPlaced = other.dotsPlaced;
            LastDot = other.LastDot;
            LastSlot = other.LastSlot;
            Gold = other.Gold;
            GoldSpike = other.GoldSpike;
            GoldLeft = other.GoldLeft;
            GoldTaken = other.GoldTaken;
            goldLife = other.goldLife;
            Array.Copy(other.dots, dots, dots.Length);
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
            HitSpike = CloseSpike = GoldSpike = -1;
            GoldTaken = 0;
            GoldLeft = goldLife = 0;
            Gold = default;
            SpikeCount = 0;
            if (level.spikes != null)
            {
                foreach (Spot spot in level.spikes)
                    spikes[SpikeCount++] = new Spike { angle = ToRadians(spot.deg), side = spot.side, armed = true };
            }

            LastDot = default;
            LastSlot = 0;
            dotsPlaced = 0;
            Array.Clear(dots, 0, dots.Length);
            for (int i = 0; i < dots.Length; i++) PlaceDot(i);
        }

        public Spike GetSpike(int index) => spikes[index];
        public Dot GetDot(int slot) => dots[slot];

        /// <summary>Leave a spike here and jump to the other side of the line.</summary>
        public void Tap()
        {
            CloseSpike = NearSpike(Side, Direction);
            if (CloseSpike < 0) CloseSpike = NearSpike(-Side, -Direction);
            if (SpikeCount < MaxSpikes)
                spikes[SpikeCount++] = new Spike { angle = Angle, side = Side, own = true };
            Side = -Side;
            Taps++;
        }

        // A spike that hurts, on this side of the line and very near in this direction, or -1.
        int NearSpike(int side, int direction)
        {
            for (int i = 0; i < SpikeCount; i++)
            {
                Spike spike = spikes[i];
                if (spike.side == side && spike.armed && !spike.gone && Ahead(Angle, spike.angle, direction) < CloseArc) return i;
            }
            return -1;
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
                if (spikes[i].gone) continue;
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
            int slot = -1;
            for (int i = 0; i < dots.Length; i++)
            {
                if (!dots[i].there) continue;
                if (level.move > 0) MoveDot(i);
                if (slot < 0 && dots[i].side == Side && Distance(dots[i].angle, Angle) < collect) slot = i;
            }
            if (slot < 0) return GoldSpike < 0 ? StepResult.None : StepGold(collect);

            DotsCollected++;
            LastDot = dots[slot];
            LastSlot = slot;
            if (DotsLeft == 0) return StepResult.Won;
            if (level.turn)
            {
                Direction = -Direction;
                grace = TurnGrace;
            }
            PlaceDot(slot);
            if (level.gold != null && Array.IndexOf(level.gold, DotsCollected) >= 0) PlaceGold();
            return StepResult.Dot;
        }

        StepResult StepGold(double collect)
        {
            if (Gold.side == Side && Distance(Gold.angle, Angle) < collect)
            {
                spikes[GoldSpike].gone = true;
                GoldSpike = -1;
                GoldTaken++;
                return StepResult.Gold;
            }

            GoldLeft -= StepTime / goldLife;
            if (GoldLeft <= 0) GoldSpike = -1;
            return StepResult.None;
        }

        // The blue dot runs along the ring and turns back before a spike. Between two close spikes it has to wait.
        void MoveDot(int slot)
        {
            for (int turns = 0; turns < 2; turns++)
            {
                double next = dots[slot].angle + dots[slot].direction * level.move * StepTime;
                if (CanRun(slot, next))
                {
                    dots[slot].angle = next;
                    return;
                }
                dots[slot].direction = -dots[slot].direction;
            }
        }

        bool CanRun(int slot, double next)
        {
            for (int i = 0; i < SpikeCount; i++)
                if (!spikes[i].gone && spikes[i].side == dots[slot].side && ComesTooClose(spikes[i].angle)) return false;
            for (int i = 0; i < dots.Length; i++)
                if (i != slot && dots[i].there && dots[i].side == dots[slot].side && ComesTooClose(dots[i].angle)) return false;
            return true;

            bool ComesTooClose(double other)
            {
                double distance = Distance(other, next);
                return distance < RunRoom && distance < Distance(other, dots[slot].angle);
            }
        }

        /// <summary>
        /// Puts a gold dot right in front of the player's oldest spike, on the side where the player is now if there is one.
        /// If there is no free place in front of any of them, there is no gold dot this time.
        /// </summary>
        void PlaceGold()
        {
            GoldSpike = -1;
            for (int flip = 1; flip >= -1; flip -= 2)
            {
                int side = Side * flip;
                for (int i = 0; i < SpikeCount; i++)
                {
                    if (!spikes[i].own || spikes[i].gone || spikes[i].side != side) continue;
                    double angle = spikes[i].angle - Direction * GoldGap;
                    double way = Ahead(Angle, angle, Direction);
                    if (way < PlayerRoom || way > Tau - PlayerRoom || !IsFreeForGold(angle, side, i)) continue;
                    Gold = new Dot { angle = angle, side = side };
                    GoldSpike = i;
                    GoldLeft = 1;
                    goldLife = way / (level.speed * (1 - level.pulse)) + GoldExtraTime;
                    return;
                }
            }
        }

        bool IsFreeForGold(double angle, int side, int ownSpike)
        {
            foreach (Dot dot in dots)
                if (dot.there && dot.side == side && Distance(dot.angle, angle) < GoldRoom) return false;
            for (int i = 0; i < SpikeCount; i++)
                if (i != ownSpike && !spikes[i].gone && spikes[i].side == side && Distance(spikes[i].angle, angle) < GoldRoom) return false;
            return true;
        }

        /// <summary>
        /// Puts the next dot at its planned place, or, if a spike is too close to that, at the nearest place with enough room.
        /// It only changes to the other side of the line if its own side is too crowded.
        /// On a ring that is crowded everywhere it takes the place with the most room.
        /// </summary>
        void PlaceDot(int slot)
        {
            dots[slot].there = false;
            if (dotsPlaced == level.dots.Length) return;
            int number = dotsPlaced++;
            Spot plan = level.dots[number];
            double mostRoom = -1;
            for (int flip = 1; flip >= -1; flip -= 2)
            {
                int side = plan.side * flip;
                for (int away = 0; away <= 180; away += DotStepDegrees)
                {
                    for (int way = 1; way >= -1; way -= 2)
                    {
                        double angle = ToRadians(((plan.deg + way * away) % 360 + 360) % 360);
                        if (Distance(angle, Angle) < PlayerRoom || IsNearADot(angle)) continue;
                        double room = Math.Min(Room(angle, side), DotRoom);
                        if (room <= mostRoom) continue;
                        mostRoom = room;
                        dots[slot] = new Dot { angle = angle, side = side, direction = Direction, number = number };
                        if (room < DotRoom) continue;
                        dots[slot].there = true;
                        return;
                    }
                }

                if (mostRoom >= EnoughRoom) break;
            }
            dots[slot].there = true;
        }

        bool IsNearADot(double angle)
        {
            foreach (Dot dot in dots)
                if (dot.there && Distance(dot.angle, angle) < PairRoom) return true;
            return false;
        }

        /// <summary>How far the nearest spike is from this place. A spike on the other side of the line counts as twice as far.</summary>
        public double Room(double angle, int side)
        {
            double room = Tau;
            for (int i = 0; i < SpikeCount; i++)
            {
                if (spikes[i].gone) continue;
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

        /// <summary>How far it is from one angle to another when going only this way.</summary>
        public static double Ahead(double from, double to, int direction)
        {
            double d = (to - from) * direction;
            return d - Tau * Math.Floor(d / Tau);
        }

        public static double ToRadians(int degrees) => degrees * Math.PI / 180.0;
    }
}
