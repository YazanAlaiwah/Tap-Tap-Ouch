using System;

namespace MyFault
{
    public enum StepResult
    {
        None, Dot, Gold, Shield,

        /// <summary>The player took a bomb in time.</summary>
        Bomb,

        /// <summary>A bomb blew up and left its spikes.</summary>
        Boom,
        Won, Lost
    }

    public struct Spike
    {
        public double angle;
        public int side;
        public bool own;

        /// <summary>Left by a bomb that the player didn't take in time. It counts as an own spike too.</summary>
        public bool bomb;

        /// <summary>A new spike is harmless until the player has moved away from it.</summary>
        public bool armed;

        /// <summary>Taken away by a gold dot or a shield, or too old in endless mode. It can't hurt any more.</summary>
        public bool gone;

        /// <summary>Which tap left it, counted from 1. 0 for spikes that were already there.</summary>
        public int tap;
    }

    /// <summary>Where a blue, gold or shield dot or a bomb is on the ring.</summary>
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

        // A gold or shield dot waits as long as the player needs to get there without stopping, and this much longer.
        const double ExtraTime = 0.45;

        // A shield dot wants this much free ring around it, and shows up this far ahead of the player, in degrees.
        const double ShieldRoom = 35 * Math.PI / 180;
        const int NearestShield = 70, FarthestShield = 250;

        // After using a shield, spikes can't hurt for this long.
        public const double SafeTime = 0.7;

        // After all spikes have changed sides, they can't hurt for this long.
        public const double FlipSafe = 0.5;

        // A bomb wants this much ring without spikes around it on both sides of the line, and shows up this far ahead of the player, in degrees.
        const double BombRoom = 35 * Math.PI / 180;
        // Blue dots on both sides are so far away that there is time to jump from one to the other.
        const double BombDotRoom = 42 * Math.PI / 180;
        const int NearestBomb = 90, FarthestBomb = 260;

        // How much longer a bomb waits than the player needs to get there.
        const double ExtraBombTime = 0.8;

        // The spikes of a bomb land at least this far to its left and right, in degrees,
        // never this close to the player, and never where a spike on the other side of the line makes it a wall.
        const int NearestBombSpike = 15, FarthestBombSpike = 90;
        const double BombSafeRoom = 60 * Math.PI / 180, WallRoom = 35 * Math.PI / 180;
        public const int SpikesInABomb = 2;

        // A shield brings back this much of the time when it was over.
        public const double TimeFromShield = 0.4;

        // Jumping away from a spike this late, or landing this close behind one, is a close call.
        public const double CloseArc = 0.29;

        const int DotStepDegrees = 5;
        const int MaxSpikes = 96;

        readonly Level start;
        readonly double slack;
        readonly Spike[] spikes = new Spike[MaxSpikes];
        readonly Dot[] dots;
        Level level;
        double grace, safe, flipped, goldLife, shieldLife, bombLife;
        int dotsPlaced, timeFrom;
        readonly int[] bombSpikes = new int[SpikesInABomb];

        /// <summary>The level as it is now. In endless mode it changes at every new stage.</summary>
        public Level Level => level;
        public double Angle { get; private set; }
        public int Side { get; private set; }
        public int Direction { get; private set; }
        public int Steps { get; private set; }
        public int Taps { get; private set; }
        public int DotsCollected { get; private set; }
        public int SpikeCount { get; private set; }

        /// <summary>How many blue dots can be on the ring at once: 1, or 2 in levels with pairs and in endless mode.</summary>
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

        /// <summary>The shield dot. Only there while ShieldLeft is more than 0.</summary>
        public Dot Shield { get; private set; }

        /// <summary>How much of its time the shield dot has left, from 1 to 0.</summary>
        public double ShieldLeft { get; private set; }

        public int ShieldsTaken { get; private set; }

        /// <summary>The bomb. Only there while BombLeft is more than 0.</summary>
        public Dot Bomb { get; private set; }

        /// <summary>How much of its time the bomb has left, from 1 to 0.</summary>
        public double BombLeft { get; private set; }

        public int BombsTaken { get; private set; }

        /// <summary>How many spikes the last explosion left. Nearly always two, and fewer on a very full ring.</summary>
        public int BombSpikeCount { get; private set; }

        /// <summary>How much of the time for this level is left, from 1 to 0. Always 1 if there is no hurry.</summary>
        public double TimeLeft => level.time > 0 ? Math.Max(0, 1 - (Steps - timeFrom) * StepTime / level.time) : 1;

        /// <summary>The run ended because the time was over, and not because of a spike.</summary>
        public bool TimeIsUp { get; private set; }

        /// <summary>How long spikes still can't hurt after they changed sides, from 1 to 0.</summary>
        public double FlipLeft => flipped / FlipSafe;

        /// <summary>How long spikes still can't hurt after using a shield, from 1 to 0.</summary>
        public double SafeLeft => safe / SafeTime;

        /// <summary>The spike that the last tap left, or -1.</summary>
        public int NewSpike { get; private set; }

        /// <summary>In endless mode: the old spike that went away because of the last tap, or -1.</summary>
        public int DroppedSpike { get; private set; }

        /// <summary>The spike that the last tap only just got away from, or -1. It changes nothing in the rules.</summary>
        public int CloseSpike { get; private set; }

        /// <summary>The spike that ended the run, or -1. It stays -1 when the time was over.</summary>
        public int HitSpike { get; private set; }

        public double Time => Steps * StepTime;
        public int DotsLeft => level.endless ? int.MaxValue : level.dots.Length - DotsCollected;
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
            start = level;
            this.slack = slack;
            dots = new Dot[level.pair || level.endless ? 2 : 1];
            Reset();
        }

        Run(Run other)
        {
            start = other.start;
            slack = other.slack;
            dots = new Dot[other.dots.Length];
            CopyFrom(other);
        }

        public Run Clone() => new Run(this);

        public void CopyFrom(Run other)
        {
            level = other.level;
            grace = other.grace;
            safe = other.safe;
            flipped = other.flipped;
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
            Shield = other.Shield;
            ShieldLeft = other.ShieldLeft;
            ShieldsTaken = other.ShieldsTaken;
            shieldLife = other.shieldLife;
            Bomb = other.Bomb;
            BombLeft = other.BombLeft;
            BombsTaken = other.BombsTaken;
            BombSpikeCount = other.BombSpikeCount;
            bombLife = other.bombLife;
            timeFrom = other.timeFrom;
            TimeIsUp = other.TimeIsUp;
            Array.Copy(other.bombSpikes, bombSpikes, SpikesInABomb);
            NewSpike = other.NewSpike;
            DroppedSpike = other.DroppedSpike;
            Array.Copy(other.dots, dots, dots.Length);
            Array.Copy(other.spikes, spikes, other.SpikeCount);
        }

        public void Reset()
        {
            level = start;
            grace = safe = flipped = 0;
            Angle = 0;
            Side = 1;
            Direction = 1;
            Steps = 0;
            Taps = 0;
            DotsCollected = 0;
            HitSpike = CloseSpike = GoldSpike = NewSpike = DroppedSpike = -1;
            GoldTaken = ShieldsTaken = BombsTaken = BombSpikeCount = timeFrom = 0;
            GoldLeft = goldLife = ShieldLeft = shieldLife = BombLeft = bombLife = 0;
            Gold = Shield = Bomb = default;
            TimeIsUp = false;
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
            FillDots(0);
        }

        public Spike GetSpike(int index) => spikes[index];
        public Dot GetDot(int slot) => dots[slot];

        /// <summary>A spike that the last explosion left, counted from 0 to BombSpikeCount.</summary>
        public int GetBombSpike(int index) => bombSpikes[index];

        /// <summary>Leave a spike here and jump to the other side of the line.</summary>
        public void Tap()
        {
            CloseSpike = NearSpike(Side, Direction);
            if (CloseSpike < 0) CloseSpike = NearSpike(-Side, -Direction);
            Taps++;
            NewSpike = AddSpike(new Spike { angle = Angle, side = Side, own = true, tap = Taps });
            Side = -Side;
            DroppedSpike = level.endless ? DropOldest() : -1;
        }

        // Tells which place the spike got, or -1 if there are already too many.
        int AddSpike(Spike spike)
        {
            int place = level.endless ? FreePlace() : SpikeCount;
            if (place == MaxSpikes) return -1;
            spikes[place] = spike;
            SpikeCount = Math.Max(SpikeCount, place + 1);
            return place;
        }

        // Endless mode has no last tap, so a new spike takes the place of one that is gone.
        int FreePlace()
        {
            for (int i = 0; i < SpikeCount; i++)
                if (spikes[i].gone) return i;
            return SpikeCount;
        }

        int DropOldest()
        {
            int count = 0, oldest = -1;
            for (int i = 0; i < SpikeCount; i++)
            {
                if (!spikes[i].own || spikes[i].gone) continue;
                count++;
                if (oldest < 0 || spikes[i].tap < spikes[oldest].tap) oldest = i;
            }
            if (count <= level.keep) return -1;
            Remove(oldest);
            return oldest;
        }

        // The gold dot of a spike that is gone goes with it.
        void Remove(int spike)
        {
            spikes[spike].gone = true;
            if (GoldSpike == spike) GoldSpike = -1;
        }

        /// <summary>After a loss: the spike breaks, and the run goes on from here.</summary>
        public void UseShield()
        {
            if (TimeIsUp)
            {
                TimeIsUp = false;
                timeFrom = Steps - (int)((1 - TimeFromShield) * level.time * StepsPerSecond);
                return;
            }

            if (HitSpike < 0) return;
            Remove(HitSpike);
            HitSpike = -1;
            safe = SafeTime;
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
            if (level.time > 0 && TimeLeft <= 0)
            {
                TimeIsUp = true;
                return StepResult.Lost;
            }

            grace = Math.Max(0, grace - StepTime);
            Angle += Direction * Speed * StepTime;

            double hit = HitArc + slack;
            bool touching = false;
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
                    touching = true;
                    if (safe > 0 || flipped > 0) continue;
                    HitSpike = i;
                    return StepResult.Lost;
                }
            }

            // Being safe never ends in the middle of a spike.
            if (!touching)
            {
                safe = Math.Max(0, safe - StepTime);
                flipped = Math.Max(0, flipped - StepTime);
            }

            double collect = Math.Max(0.04, CollectArc - slack);
            int slot = -1;
            for (int i = 0; i < dots.Length; i++)
            {
                if (!dots[i].there) continue;
                if (level.move > 0) MoveDot(i);
                if (slot < 0 && dots[i].side == Side && Distance(dots[i].angle, Angle) < collect) slot = i;
            }
            if (slot < 0)
            {
                StepResult extra = GoldSpike < 0 ? StepResult.None : StepGold(collect);
                if (extra == StepResult.None && ShieldLeft > 0) extra = StepShield(collect);
                if (extra == StepResult.None && BombLeft > 0) extra = StepBomb(collect);
                return extra;
            }

            DotsCollected++;
            LastDot = dots[slot];
            LastSlot = slot;
            dots[slot].there = false;
            if (DotsLeft == 0) return StepResult.Won;
            if (level.turn)
            {
                Direction = -Direction;
                grace = TurnGrace;
            }
            if (level.flip) Flip();
            if (level.endless && DotsCollected % Endless.StageDots == 0)
            {
                level = Endless.Stage(DotsCollected / Endless.StageDots, level.seed, ToDegrees(Angle), Direction);
                timeFrom = Steps;
            }
            FillDots(slot);
            if (level.gold != null && Array.IndexOf(level.gold, DotsCollected) >= 0) PlaceGold();
            if (level.shield != null && Array.IndexOf(level.shield, DotsCollected) >= 0) PlaceShield();
            if (level.bombs != null && Array.IndexOf(level.bombs, DotsCollected) >= 0) PlaceBomb();
            return StepResult.Dot;
        }

        StepResult StepGold(double collect)
        {
            if (Gold.side == Side && Distance(Gold.angle, Angle) < collect)
            {
                Remove(GoldSpike);
                GoldTaken++;
                return StepResult.Gold;
            }

            GoldLeft -= StepTime / goldLife;
            if (GoldLeft <= 0) GoldSpike = -1;
            return StepResult.None;
        }

        StepResult StepShield(double collect)
        {
            if (Shield.side == Side && Distance(Shield.angle, Angle) < collect)
            {
                ShieldLeft = 0;
                ShieldsTaken++;
                return StepResult.Shield;
            }

            ShieldLeft -= StepTime / shieldLife;
            return StepResult.None;
        }

        StepResult StepBomb(double collect)
        {
            if (Bomb.side == Side && Distance(Bomb.angle, Angle) < collect)
            {
                BombLeft = 0;
                BombsTaken++;
                return StepResult.Bomb;
            }

            BombLeft -= StepTime / bombLife;
            if (BombLeft > 0) return StepResult.None;
            Explode();
            return StepResult.Boom;
        }

        // The spikes of the bomb fly to its left and right, to the nearest places where they are fair.
        void Explode()
        {
            BombLeft = 0;
            BombSpikeCount = 0;
            DroppedSpike = -1;
            for (int away = NearestBombSpike; away <= FarthestBombSpike; away += DotStepDegrees)
            {
                for (int way = -1; way <= 1 && BombSpikeCount < SpikesInABomb; way += 2)
                {
                    double angle = Bomb.angle + ToRadians(way * away);
                    if (Distance(angle, Angle) < BombSafeRoom || !IsFree(angle, Bomb.side, GoldRoom, -1) || !HasNoSpike(angle, -Bomb.side, WallRoom) || IsNearAnExtra(angle)) continue;
                    int place = AddSpike(new Spike { angle = angle, side = Bomb.side, own = true, bomb = true, armed = true, tap = Taps });
                    if (place >= 0) bombSpikes[BombSpikeCount++] = place;
                }
            }

            if (!level.endless) return;
            while (DropOldest() >= 0) { }
        }

        // Everything on the ring changes sides, except the player. Blue dots that come later look for their place after this.
        void Flip()
        {
            for (int i = 0; i < SpikeCount; i++) spikes[i].side = -spikes[i].side;
            for (int i = 0; i < dots.Length; i++) dots[i].side = -dots[i].side;
            Gold = OtherSide(Gold);
            Shield = OtherSide(Shield);
            Bomb = OtherSide(Bomb);
            flipped = FlipSafe;
        }

        static Dot OtherSide(Dot dot)
        {
            dot.side = -dot.side;
            return dot;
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
                    if (way < PlayerRoom || way > Tau - PlayerRoom || !IsFree(angle, side, GoldRoom, i)) continue;
                    if (IsNearShield(angle) || IsNearBomb(angle)) continue;
                    Gold = new Dot { angle = angle, side = side };
                    GoldSpike = i;
                    GoldLeft = 1;
                    goldLife = TimeFor(way);
                    return;
                }
            }
        }

        /// <summary>
        /// Puts a shield dot ahead of the player, on the other side of the line if there is a free place. So a shield often costs a tap.
        /// If the ring is full on both sides, there is no shield dot this time.
        /// </summary>
        void PlaceShield()
        {
            ShieldLeft = 0;
            for (int side = -Side, tries = 0; tries < 2; side = -side, tries++)
            {
                double mostRoom = ShieldRoom;
                for (int away = NearestShield; away <= FarthestShield; away += DotStepDegrees)
                {
                    double way = ToRadians(away), angle = Angle + Direction * way;
                    double room = Math.Min(Room(angle, side), DotRoom);
                    if (room <= mostRoom || !IsFree(angle, side, ShieldRoom, -1)) continue;
                    if (IsNearGold(angle) || IsNearBomb(angle)) continue;
                    mostRoom = room;
                    Shield = new Dot { angle = angle, side = side };
                    ShieldLeft = 1;
                    shieldLife = TimeFor(way);
                }
                if (ShieldLeft > 0) return;
            }
        }

        /// <summary>
        /// Puts a bomb ahead of the player, on the other side of the line if there is a free place.
        /// Around it there is no spike on either side, so its own spikes find room. On a very full ring there is no bomb this time.
        /// </summary>
        void PlaceBomb()
        {
            BombLeft = 0;
            for (int side = -Side, tries = 0; tries < 2; side = -side, tries++)
            {
                double mostRoom = BombRoom;
                for (int away = NearestBomb; away <= FarthestBomb; away += DotStepDegrees)
                {
                    double way = ToRadians(away), angle = Angle + Direction * way;
                    double room = Math.Min(Room(angle, side), DotRoom);
                    if (room <= mostRoom || !IsFree(angle, side, BombRoom, -1) || !HasNoSpike(angle, -side, BombRoom) || IsNearABlueDot(angle, BombDotRoom) || IsNearGold(angle) || IsNearShield(angle)) continue;
                    mostRoom = room;
                    Bomb = new Dot { angle = angle, side = side };
                    BombLeft = 1;
                    bombLife = TimeFor(way) - ExtraTime + ExtraBombTime;
                }
                if (BombLeft > 0) return;
            }
        }

        // The slowest way to get this far, and a little longer.
        double TimeFor(double way) => way / (level.speed * (1 - level.pulse)) + ExtraTime;

        bool HasNoSpike(double angle, int side, double room)
        {
            for (int i = 0; i < SpikeCount; i++)
                if (!spikes[i].gone && spikes[i].side == side && Distance(spikes[i].angle, angle) < room) return false;
            return true;
        }

        // Close to a gold dot, a shield dot or a bomb that waits now.
        bool IsNearAnExtra(double angle) => IsNearGold(angle) || IsNearShield(angle) || IsNearBomb(angle);
        bool IsNearGold(double angle) => GoldSpike >= 0 && Distance(Gold.angle, angle) < GoldRoom;
        bool IsNearShield(double angle) => ShieldLeft > 0 && Distance(Shield.angle, angle) < GoldRoom;
        bool IsNearBomb(double angle) => BombLeft > 0 && Distance(Bomb.angle, angle) < GoldRoom;

        bool IsNearABlueDot(double angle, double room)
        {
            foreach (Dot dot in dots)
                if (dot.there && Distance(dot.angle, angle) < room) return true;
            return false;
        }

        // No blue dot and no other spike on this side is closer than this.
        bool IsFree(double angle, int side, double room, int exceptSpike)
        {
            foreach (Dot dot in dots)
                if (dot.there && dot.side == side && Distance(dot.angle, angle) < room) return false;
            for (int i = 0; i < SpikeCount; i++)
                if (i != exceptSpike && !spikes[i].gone && spikes[i].side == side && Distance(spikes[i].angle, angle) < room) return false;
            return true;
        }

        // Gives every free place a new dot, as long as there are dots left. This place comes first.
        void FillDots(int first)
        {
            int missing = level.pair ? 2 : 1;
            foreach (Dot dot in dots)
                if (dot.there) missing--;
            for (int i = 0; i < dots.Length && missing > 0; i++)
            {
                int slot = (first + i) % dots.Length;
                if (dots[slot].there) continue;
                PlaceDot(slot);
                missing--;
            }
        }

        /// <summary>
        /// Puts the next dot at its planned place, or, if a spike is too close to that, at the nearest place with enough room.
        /// It only changes to the other side of the line if its own side is too crowded.
        /// On a ring that is crowded everywhere it takes the place with the most room.
        /// </summary>
        void PlaceDot(int slot)
        {
            if (!level.endless && dotsPlaced == level.dots.Length) return;
            int number = dotsPlaced++;
            Spot plan = level.endless ? Endless.Dot(level.seed, number, ToDegrees(Angle), Side, Direction) : level.dots[number];
            double mostRoom = -1;
            for (int flip = 1; flip >= -1; flip -= 2)
            {
                int side = plan.side * flip;
                for (int away = 0; away <= 180; away += DotStepDegrees)
                {
                    for (int way = 1; way >= -1; way -= 2)
                    {
                        double angle = ToRadians(((plan.deg + way * away) % 360 + 360) % 360);
                        if (Distance(angle, Angle) < PlayerRoom || IsNearADot(slot, angle)) continue;
                        double room = Math.Min(Room(angle, side), DotRoom);
                        if (room <= mostRoom) continue;
                        mostRoom = room;
                        dots[slot] = new Dot { angle = angle, side = side, direction = Direction, number = number, there = true };
                        if (room >= DotRoom) return;
                    }
                }

                if (mostRoom >= EnoughRoom) break;
            }
        }

        // No two things to collect lie on top of each other.
        bool IsNearADot(int slot, double angle)
        {
            for (int i = 0; i < dots.Length; i++)
                if (i != slot && dots[i].there && Distance(dots[i].angle, angle) < PairRoom) return true;
            return IsNearAnExtra(angle);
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

        /// <summary>The nearest whole degree, from 0 to 359.</summary>
        public static int ToDegrees(double angle) => ((int)Math.Round(angle * 180 / Math.PI) % 360 + 360) % 360;
    }
}
