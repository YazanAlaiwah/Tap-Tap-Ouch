using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace TapTapOuch
{
    /// <summary>Draws the ring in the look of its world, the player, the dots, the spikes, the fast roads, the bombs and the clouds, and the show after winning.</summary>
    public sealed class RingView : MonoBehaviour
    {
        // Sizes compared to the ring's radius.
        const float Offset = 0.14f, DotSize = 0.17f, PlayerSize = 0.184f, CoreSize = 0.146f, SpikeWidth = 0.15f, SpikeLength = 0.26f;
        const float CoinRimSize = 0.25f, CoinSize = 0.2f, CoinPictureSize = 0.13f;

        // Compared to the line, which is not equally thick in every look.
        const float ArrowSize = 0.95f;
        const float GapSize = 0.8f, NoClouds = 2.6f;
        const float Radius = 3f;

        // The ring with its spikes reaches this far.
        const float Reach = 1.3f;
        const int TrailLength = 9;

        // The dark side of the number is this far under it.
        const float NumberDepth = 0.11f;

        // The middle of the gap in the clouds is this far ahead of the player, in radians.
        const float GapLead = 0.38f;

        const float ArrowGap = 0.16f, ArrowSpeed = 1.1f;

        // After winning: one spike after the other bursts, the ring turns once, and paper bits fly.
        const float BurstWait = 0.035f, WinTurnTime = 0.9f, WinPopTime = 0.45f, WinStarSize = 0.78f, BitFall = 7;
        const int Confetti = 44, BossConfetti = 90;

        // Spikes swing to the other side of the line, and are pale for as long as they can't hurt. The spikes of a bomb fly along the line.
        const float SwingTime = 0.3f, PaleSpike = 0.3f, FlyTime = 0.22f, SideTime = 0.16f;

        // The crawling spike stretches and sways like a worm, and its eyes look where it goes.
        const float CrawlPace = 9, CrawlStretch = 0.1f, CrawlSway = 7, EyesSize = 0.15f, EyesHeight = 0.3f;

        // In a hurry the number of dots stands on the bomb. From 100 on, in endless mode, it is smaller.
        const float NumberOnBomb = 0.68f, LongNumberOnBomb = 0.5f;

        // What is drawn over what. The menus are at 100, over everything.
        const int SpikeOrder = 3, HitSpikeOrder = 5, EyesOrder = 6, TrailOrder = 8, BitOrder = 13;

        [SerializeField] Game game;
        [SerializeField] Camera view;
        [SerializeField] LookList looks;
        [SerializeField] Backdrop backdrop;
        [SerializeField] Transform shaker;
        [SerializeField] SpriteRenderer ring;
        [SerializeField] SpriteRenderer[] dots;
        [SerializeField] LineRenderer[] roads;
        [SerializeField] Clouds clouds;
        [Tooltip("One pair for every spike that can crawl at the same time.")]
        [SerializeField] SpriteRenderer[] eyes;
        [SerializeField] SpriteRenderer goldRim;
        [SerializeField] SpriteRenderer gold;
        [SerializeField] SpriteRenderer goldStar;
        [SerializeField] Bomb bomb;
        [SerializeField] Bomb bigBomb;
        [SerializeField] SpriteRenderer playerRim;
        [SerializeField] SpriteRenderer playerCore;
        [SerializeField] BallList balls;
        [SerializeField] TMP_Text number;
        [SerializeField] TMP_Text numberSide;
        [SerializeField] Translator translator;
        [SerializeField] SpriteRenderer winStar;
        [SerializeField] SpriteRenderer spikePrefab;
        [SerializeField] SpriteRenderer arrowPrefab;
        [SerializeField] SpriteRenderer bitPrefab;

        [Header("Feel")]
        [SerializeField] float shakeSize = 0.24f;
        [SerializeField] float shakeTime = 0.32f;
        [SerializeField] float jumpTime = 0.06f;
        [SerializeField] float spikeGrowTime = 0.14f;
        [SerializeField] float flashTime = 0.28f;
        [SerializeField, Range(0, 1)] float flashStrength = 0.6f;
        [SerializeField] float cloudsComeTime = 0.55f;
        [SerializeField] float cloudsGoTime = 0.25f;

        struct Bit
        {
            public SpriteRenderer sprite;
            public Vector2 speed;
            public float life, fall;
        }

        readonly List<SpriteRenderer> spikes = new List<SpriteRenderer>();
        readonly List<float> spikeAge = new List<float>();
        readonly SpriteRenderer[] trail = new SpriteRenderer[TrailLength];
        readonly Vector3[] trailPlace = new Vector3[TrailLength];
        readonly List<Bit> bits = new List<Bit>();
        readonly Stack<SpriteRenderer> freeBits = new Stack<SpriteRenderer>();
        readonly List<SpriteRenderer> arrows = new List<SpriteRenderer>();
        float[] dotAge, dotSide;
        int[] dotNumber;

        float shake, bump, flash, goldAge, clock, clearSky = 1, gapLead, side = 1, fade, roadAge;
        float turned, winAge, rolled, flipAge, goldSide, bombSide, sparkWait;
        double turnedAt;
        int closeSpike = -1, burst;
        Color trailColor;
        float trailWait;
        int trailCount;
        int shownNumber = -1;
        float aspect;
        LookList.Look look;

        void Awake()
        {
            dotAge = new float[dots.Length];
            dotNumber = new int[dots.Length];
            dotSide = new float[dots.Length];
            for (int i = 0; i < TrailLength; i++) trail[i] = Instantiate(bitPrefab, shaker);
            foreach (SpriteRenderer sprite in trail) sprite.gameObject.SetActive(false);
        }

        void OnEnable()
        {
            game.LevelLoaded += OnLevelLoaded;
            game.StateChanged += OnStateChanged;
            game.DotCollected += OnDotCollected;
            game.GoldTaken += OnGoldTaken;
            game.CloseCall += OnCloseCall;
            game.Tapped += OnTapped;
            game.StageChanged += OnStageChanged;
            game.BombTaken += OnBombTaken;
            game.BombExploded += OnBombExploded;
        }

        void OnDisable()
        {
            game.LevelLoaded -= OnLevelLoaded;
            game.StateChanged -= OnStateChanged;
            game.DotCollected -= OnDotCollected;
            game.GoldTaken -= OnGoldTaken;
            game.CloseCall -= OnCloseCall;
            game.Tapped -= OnTapped;
            game.StageChanged -= OnStageChanged;
            game.BombTaken -= OnBombTaken;
            game.BombExploded -= OnBombExploded;
        }

        void OnLevelLoaded()
        {
            foreach (SpriteRenderer spike in spikes) spike.gameObject.SetActive(false);
            spikeAge.Clear();
            trailCount = 0;
            foreach (SpriteRenderer sprite in trail) sprite.gameObject.SetActive(false);
            side = game.Run.Side;
            for (int i = 0; i < dotNumber.Length; i++) dotNumber[i] = -1;
            goldAge = fade = 0;
            shake = bump = flash = 0;
            turned = winAge = 0;
            flipAge = SwingTime;
            bomb.Hide();
            bigBomb.Hide();
            turnedAt = 0;
            burst = 0;
            closeSpike = -1;
            clearSky = 1;
            gapLead = GapLead * game.Run.Direction;
            BallList.Ball ball = balls.Chosen;
            playerCore.sprite = ball.sprite;
            trailColor = ball.trail;
            // The ball starts upright, so a ball with a face looks at the player.
            rolled = -(float)game.Run.Angle * Mathf.Rad2Deg;
            LayRoads();
        }

        void Dress()
        {
            LookList.Look wanted = looks.Of(game.World);
            if (look == wanted) return;
            look = wanted;
            backdrop.Show(look);
            ring.sprite = look.ring;
            foreach (SpriteRenderer dot in dots) dot.sprite = look.dot;
        }

        void OnStageChanged()
        {
            LayRoads();
            // A new crawling spike grows, also where an old spike was before.
            for (int i = 0; i < spikeAge.Count; i++)
                if (i < game.Run.SpikeCount && game.Run.GetSpike(i).crawl != 0) spikeAge[i] = 0;
        }

        void LayRoads()
        {
            roadAge = 0;
            for (int i = 0; i < roads.Length; i++)
            {
                bool there = i < RoadCount;
                roads[i].gameObject.SetActive(there);
                if (!there) continue;
                Road road = game.Level.roads[i];
                roads[i].positionCount = road.length / 2 + 1;
                for (int p = 0; p < roads[i].positionCount; p++) roads[i].SetPosition(p, Place(Run.ToRadians(road.from + p * 2), 1));
            }
        }

        int RoadCount => game.Level.roads == null ? 0 : game.Level.roads.Length;

        void OnStateChanged(GameState state)
        {
            if (state == GameState.Lost)
            {
                shake = 1;
                Burst(game.Run.Angle, game.Run.Side, Palette.Player, 18);
                if (!game.Run.TimeIsUp) return;
                BurstAt(Vector2.zero, Palette.Ink, 34, 2);
                BurstAt(Vector2.zero, Palette.Player, 22, 2);
                flash = 1;
                closeSpike = -1;
            }
            else if (state == GameState.Won)
            {
                bump = 1;
                winAge = 0;
                burst = 0;
                ThrowConfetti(game.Level.boss ? BossConfetti : Confetti);
            }
        }

        void OnTapped()
        {
            Run run = game.Run;
            if (run.NewSpike >= 0 && run.NewSpike < spikeAge.Count) spikeAge[run.NewSpike] = 0;
            if (run.NewSpike == closeSpike) closeSpike = -1;
            if (run.DroppedSpike < 0) return;
            Spike old = run.GetSpike(run.DroppedSpike);
            Burst(old.angle, old.side, look.ink, 6);
        }

        void OnBombTaken()
        {
            bump = 1;
            Burst(game.Run.Bomb.angle, game.Run.Bomb.side, look.ink, 8);
            Burst(game.Run.Bomb.angle, game.Run.Bomb.side, Palette.Player, 12);
        }

        void OnBombExploded()
        {
            Run run = game.Run;
            shake = 0.7f;
            flash = 0.7f;
            closeSpike = -1;
            for (int i = 0; i < run.BombSpikeCount; i++)
            {
                int spike = run.GetBombSpike(i);
                if (spike < spikeAge.Count) spikeAge[spike] = 0;
            }
            Burst(run.Bomb.angle, run.Bomb.side, look.ink, 22);
            Burst(run.Bomb.angle, run.Bomb.side, Palette.Player, 14);
        }

        void OnDotCollected(int index)
        {
            bump = 1;
            bool last = game.Run.DotsLeft == 0;
            if (game.Level.flip && !last) flipAge = 0;
            Burst(game.Run.LastDot.angle, game.Run.LastDot.side, last ? Palette.WonInk : Palette.Dot, last ? 26 : 10);
        }

        // The spike bursts and is gone.
        void OnGoldTaken(int index)
        {
            Spike spike = game.Run.GetSpike(index);
            bump = 1;
            Burst(spike.angle, spike.side, gold.color, 16);
            Burst(spike.angle, spike.side, look.ink, 8);
        }

        void OnCloseCall(int index)
        {
            closeSpike = index;
            flash = 1;
        }

        void LateUpdate()
        {
            if (game.Run == null) return;
            FitCamera();
            Dress();
            // The main screen has the same background, but a ring of its own.
            shaker.gameObject.SetActive(!game.Paused);
            if (game.Paused) RemoveBits();
            Draw(game.Paused ? 0 : Time.deltaTime);
        }

        void Draw(float dt)
        {
            Run run = game.Run;
            GameState state = game.State;
            clock += dt;
            for (int i = 0; i < dotAge.Length; i++) dotAge[i] += dt;
            if (state == GameState.Won) winAge += dt;
            roadAge += dt;
            flipAge += dt;
            fade = Mathf.MoveTowards(fade, game.Level.fade && state == GameState.Playing ? 1 : 0, dt * 2.5f);
            shake = Mathf.Max(0, shake - dt / shakeTime);
            bump = Mathf.Max(0, bump - dt * 4.5f);
            flash = Mathf.Max(0, flash - dt / flashTime);

            Color? result = state == GameState.Lost ? Palette.Lost : state == GameState.Won ? Palette.Won : null;
            backdrop.Draw(look.back, result, flash * flashStrength, Radius * Reach, Time.deltaTime);
            Color ink = state == GameState.Won ? Palette.WonInk : state == GameState.Lost ? Palette.Ink : look.ink;

            // The turning screen turns with the time of the run, so it is the same every time.
            double now = run.Time + (state == GameState.Playing ? game.Leftover : 0);
            turned += game.Level.spin * (float)(now - turnedAt);
            turnedAt = now;
            float winTurn = state == GameState.Won ? 360 * Ease.OutCubic(winAge / WinTurnTime) : 0;
            shaker.localRotation = Quaternion.Euler(0, 0, -turned * Mathf.Rad2Deg - winTurn);
            shaker.localScale = Vector3.one * (state == GameState.Won ? 1 + 0.08f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(winAge / WinPopTime)) : 1);
            shaker.localPosition = Random.insideUnitCircle * (shakeSize * shake);
            ring.color = look.plain ? ink : Color.white;
            if (!look.ringTurns) ring.transform.rotation = Quaternion.identity;
            else ring.transform.localRotation = Quaternion.identity;
            gold.color = look.gold;

            DrawBigBomb(run, state, ink, dt);
            DrawMiddle(run, state, ink);
            DrawRoads();
            DrawArrows(run, state);
            if (state == GameState.Won) BurstSpikes(run);
            DrawSpikes(run, state, ink, dt);
            for (int i = 0; i < dots.Length; i++) DrawDot(run, state, i, dt);
            DrawGold(run, state, dt);
            DrawBomb(run, state, ink, dt);
            DrawPlayer(run, state, ink, dt);
            DrawClouds(run, state, dt);
            DrawBits(dt);
        }

        // How many dots are left, or how many are done in endless mode. After winning a star or a happy word.
        void DrawMiddle(Run run, GameState state, Color ink)
        {
            bool won = state == GameState.Won, starWon = won && (game.Daily || game.StarPossible);
            int count = won ? -1 : game.Endless ? run.DotsCollected : run.DotsLeft;
            if (shownNumber != count)
            {
                shownNumber = count;
                // Numbers look the same in every language.
                translator.Style(number, won ? Words.Language : Words.Languages[0]);
                number.text = won ? Lines.Cheer(game.Level) : count.ToString();
            }
            float pop = won ? Ease.OutBack(winAge / WinPopTime) : 1;
            number.gameObject.SetActive(!starWon);
            bool onBomb = bigBomb.gameObject.activeSelf;
            number.color = onBomb ? Palette.Player : state == GameState.Playing || state == GameState.Ready ? look.number : ink;
            number.transform.localScale = Vector3.one * (won ? pop * 0.42f : (1 + bump * 0.18f) * (!onBomb ? 1 : count < 100 ? NumberOnBomb : LongNumberOnBomb));
            number.transform.rotation = Quaternion.identity;
            DrawNumberSide(number.color == look.number && look.numberSide.a > 0);
            winStar.gameObject.SetActive(starWon);
            if (!starWon) return;
            winStar.color = Palette.Star;
            winStar.transform.localScale = Vector3.one * (WinStarSize * Radius * pop * (1 + 0.04f * Mathf.Sin(clock * 5)));
            winStar.transform.rotation = Quaternion.Euler(0, 0, 8 * Mathf.Sin(clock * 3));
        }

        // The same number again, a little lower and darker. It looks like a thick piece of plastic.
        void DrawNumberSide(bool visible)
        {
            numberSide.gameObject.SetActive(visible);
            if (!visible) return;
            numberSide.text = number.text;
            numberSide.color = look.numberSide;
            numberSide.transform.localScale = number.transform.localScale;
            numberSide.transform.rotation = Quaternion.identity;
            numberSide.transform.position = number.transform.position + NumberDepth * Vector3.down;
        }

        // The fuse burns as long as the player has time, and the sparks fly.
        void DrawBigBomb(Run run, GameState state, Color ink, float dt)
        {
            if (game.Level.time <= 0 || state == GameState.Won || run.TimeIsUp)
            {
                bigBomb.Hide();
                return;
            }

            bool burning = state == GameState.Playing;
            bigBomb.Draw((float)run.TimeLeft, burning, BombColor(state), ink, clock, dt);
            sparkWait -= dt;
            if (!burning || sparkWait > 0) return;
            sparkWait = 0.05f;
            BurstAt(bigBomb.transform.position + bigBomb.transform.rotation * bigBomb.Spark, Random.value < 0.5f ? Palette.Player : Palette.Lost, 1, 0.45f);
        }

        void DrawBomb(Run run, GameState state, Color ink, float dt)
        {
            if (run.BombLeft <= 0 || state != GameState.Playing)
            {
                bomb.Hide();
                return;
            }

            bombSide = bomb.gameObject.activeSelf ? ToSide(bombSide, run.Bomb.side, dt) : run.Bomb.side;
            bomb.transform.localPosition = Place(run.Bomb.angle, 1 + bombSide * Offset);
            bomb.Draw((float)run.BombLeft, true, BombColor(state), ink, clock, dt);
        }

        Color BombColor(GameState state) => look.night && state != GameState.Lost ? Palette.NightBomb : Palette.Ink;

        // Dots move over when everything changes sides.
        static float ToSide(float shown, int side, float dt) => Mathf.MoveTowards(shown, side, dt * 2 / SideTime);

        void DrawRoads()
        {
            for (int i = 0; i < RoadCount; i++)
            {
                roads[i].startColor = roads[i].endColor = look.road;
                roads[i].widthMultiplier = look.ringWidth * Radius * Ease.OutCubic(roadAge / 0.25f);
            }
        }

        void BurstSpikes(Run run)
        {
            for (; burst < run.SpikeCount && burst * BurstWait <= winAge; burst++)
            {
                Spike spike = run.GetSpike(burst);
                if (!spike.gone) Burst(spike.angle, spike.side, Palette.WonInk, 5);
            }
        }

        // Arrows run along the fast roads, the same way as the player.
        void DrawArrows(Run run, GameState state)
        {
            int count = 0;
            for (int i = 0; i < RoadCount; i++)
            {
                Road road = game.Level.roads[i];
                float length = (float)Run.ToRadians(road.length);
                int here = Mathf.FloorToInt(length / ArrowGap);
                for (int a = 0; a < here; a++)
                {
                    if (count == arrows.Count) arrows.Add(Instantiate(arrowPrefab, shaker));
                    SpriteRenderer arrow = arrows[count++];
                    float along = Mathf.Repeat(a / (float)here + run.Direction * clock * ArrowSpeed / length, 1) * length;
                    double angle = Run.ToRadians(road.from) + along;
                    float size = ArrowSize * look.ringWidth * Radius * Mathf.Clamp01(Mathf.Min(along, length - along) / 0.12f);
                    arrow.gameObject.SetActive(true);
                    arrow.transform.localPosition = Place(angle, 1);
                    arrow.transform.localRotation = Quaternion.Euler(0, 0, -(float)angle * Mathf.Rad2Deg + (run.Direction > 0 ? 0 : 180));
                    arrow.transform.localScale = new Vector3(size, size, 1);
                    arrow.color = Palette.Player;
                }
            }
            for (int i = count; i < arrows.Count; i++) arrows[i].gameObject.SetActive(false);
        }

        // The clouds come when the player starts, and go away at the end so everyone sees what happened.
        void DrawClouds(Run run, GameState state, float dt)
        {
            bool come = game.Level.clouds && state == GameState.Playing;
            clearSky = Mathf.MoveTowards(clearSky, come ? 0 : 1, dt / (come ? cloudsComeTime : cloudsGoTime));
            gapLead = Mathf.MoveTowards(gapLead, GapLead * run.Direction, dt * 5);
            clouds.gameObject.SetActive(clearSky < 1);
            if (clearSky >= 1) return;
            Vector3 gap = shaker.localRotation * Place(run.Angle + AheadOfStep(run, state) + gapLead, 1);
            clouds.Draw(gap, Mathf.Lerp(GapSize, NoClouds, clearSky * clearSky) * Radius, Radius, clock);
        }

        // Smooth movement between two fixed steps.
        double AheadOfStep(Run run, GameState state) => state == GameState.Playing ? run.Direction * run.Speed * game.Leftover : 0;

        void DrawSpikes(Run run, GameState state, Color ink, float dt)
        {
            foreach (SpriteRenderer pair in eyes) pair.gameObject.SetActive(false);
            int crawlers = 0;
            for (int i = 0; i < run.SpikeCount; i++)
            {
                if (i == spikes.Count) spikes.Add(Instantiate(spikePrefab, shaker));
                Spike spike = run.GetSpike(i);
                if (i == spikeAge.Count) spikeAge.Add(spike.own || game.Endless ? 0 : 1);
                SpriteRenderer sprite = spikes[i];
                bool visible = !spike.gone && (state != GameState.Won || i >= burst);
                sprite.gameObject.SetActive(visible);
                if (!visible) continue;
                float grow = Ease.OutBack(spikeAge[i] / spikeGrowTime);
                if (i == closeSpike) grow += 0.35f * flash;

                // After a flip the spike comes over from the other side.
                float swing = spikeAge[i] >= flipAge ? 180 * run.Direction * (1 - Ease.OutBack(flipAge / SwingTime)) : 0;

                // After an explosion it comes from where the bomb was.
                double angle = spike.angle;
                if (spike.bomb && spikeAge[i] < FlyTime)
                {
                    double way = System.Math.IEEERemainder(run.Bomb.angle - angle, Run.Tau);
                    angle += way * (1 - Ease.OutCubic(spikeAge[i] / FlyTime));
                }

                // The spike that the gold dot would take away is already shaking.
                bool inDanger = i == run.GoldSpike && state == GameState.Playing;
                float wiggle = inDanger ? 9 * Mathf.Sin(clock * 38) : 0;
                bool crawls = spike.crawl != 0 && state != GameState.Won;
                if (crawls && state == GameState.Playing)
                {
                    angle += spike.crawl * Mathf.Abs(game.Level.crawl) * game.Leftover;
                    grow *= 1 + CrawlStretch * Mathf.Sin(clock * CrawlPace);
                    wiggle = CrawlSway * Mathf.Sin(clock * CrawlPace * 0.5f);
                }

                sprite.transform.localPosition = Place(angle, 1);
                sprite.transform.localRotation = Quaternion.Euler(0, 0, -(float)angle * Mathf.Rad2Deg + (spike.side > 0 ? 0 : 180) + wiggle + swing);
                sprite.transform.localScale = new Vector3(SpikeWidth * Radius, SpikeLength * Radius * Mathf.Max(0.05f, grow), 1);

                float alpha = 1;
                if (spike.own && !inDanger) alpha = Mathf.Lerp(1, Mathf.Max(0.07f, 1 - Mathf.Max(0, spikeAge[i] - 0.5f) * 1.1f), fade);
                if (state == GameState.Playing) alpha *= Mathf.Lerp(1, PaleSpike, (float)run.FlipLeft * 5);
                bool hit = state == GameState.Lost && i == run.HitSpike;
                // The spike that was hit, and all of them after winning, are plain and white. The light spikes of the night would look like the one that was hit.
                bool plain = look.plain || hit || state == GameState.Won || look.night && state == GameState.Lost;
                sprite.sprite = plain ? spikePrefab.sprite : look.spike;
                sprite.color = Palette.Fade(hit || !plain ? Palette.Player : ink, alpha);
                sprite.sortingOrder = hit ? HitSpikeOrder : SpikeOrder;
                if (crawls && crawlers < eyes.Length) DrawEyes(eyes[crawlers++], sprite.transform, spike, alpha, grow);
                spikeAge[i] += dt;
            }
        }

        void DrawEyes(SpriteRenderer pair, Transform spike, Spike crawler, float alpha, float grow)
        {
            pair.gameObject.SetActive(true);
            pair.transform.localRotation = spike.localRotation;
            pair.transform.localPosition = spike.localPosition + spike.localRotation * Vector3.up * (EyesHeight * SpikeLength * Radius * grow);
            pair.transform.localScale = Vector3.one * (EyesSize * Radius * Mathf.Clamp01(grow));
            pair.flipX = crawler.crawl * crawler.side < 0;
            pair.color = Palette.Fade(Color.white, alpha);
        }

        void DrawDot(Run run, GameState state, int slot, float dt)
        {
            Dot dot = slot < run.DotSlots ? run.GetDot(slot) : default;
            bool visible = state != GameState.Won && dot.there;
            dots[slot].gameObject.SetActive(visible);
            if (dotNumber[slot] != dot.number)
            {
                dotNumber[slot] = dot.number;
                dotAge[slot] = 0;
                dotSide[slot] = dot.side;
            }
            if (!visible) return;
            float size = DotSize * Radius * Ease.OutBack(dotAge[slot] / 0.2f) * (1 + 0.06f * Mathf.Sin(clock * 7 + slot * 2));
            double ahead = state == GameState.Playing ? dot.direction * game.Level.move * game.Leftover : 0;
            dotSide[slot] = ToSide(dotSide[slot], dot.side, dt);
            dots[slot].transform.localPosition = Place(dot.angle + ahead, 1 + dotSide[slot] * Offset);
            dots[slot].transform.localScale = new Vector3(size, size, 1);
            dots[slot].color = look.dotColor;
        }

        void DrawGold(Run run, GameState state, float dt)
        {
            bool there = run.GoldSpike >= 0 && state == GameState.Playing;
            goldSide = goldAge > 0 ? ToSide(goldSide, run.Gold.side, dt) : run.Gold.side;
            goldAge = there ? goldAge + dt : 0;
            DrawCoin(goldRim, gold, goldStar, Place(run.Gold.angle, 1 + goldSide * Offset), there, run.GoldLeft, goldAge);
        }

        // A coin that starts to blink when its time is nearly over. Its picture always stands upright.
        void DrawCoin(SpriteRenderer rim, SpriteRenderer coin, SpriteRenderer picture, Vector3 place, bool there, double left, float age)
        {
            bool visible = there && (left > 0.3 || Mathf.Sin(clock * 45) > -0.3f);
            rim.gameObject.SetActive(visible);
            coin.gameObject.SetActive(visible);
            picture.gameObject.SetActive(visible);
            if (!visible) return;
            Vector3 size = Vector3.one * (Radius * Ease.OutBack(age / 0.2f) * (1 + 0.09f * Mathf.Sin(clock * 11)));
            rim.transform.localPosition = coin.transform.localPosition = picture.transform.localPosition = place;
            rim.transform.localScale = size * CoinRimSize;
            coin.transform.localScale = size * CoinSize;
            picture.transform.localScale = size * CoinPictureSize;
            picture.transform.rotation = Quaternion.identity;
        }

        void DrawPlayer(Run run, GameState state, Color ink, float dt)
        {
            side = Mathf.MoveTowards(side, run.Side, dt * 2 / jumpTime);
            Vector3 place = Place(run.Angle + AheadOfStep(run, state), 1 + side * Offset);
            bool visible = state != GameState.Lost;
            playerRim.gameObject.SetActive(visible);
            playerCore.gameObject.SetActive(visible);

            float beat = state == GameState.Ready ? 1 + 0.1f * Mathf.Sin(clock * 5) : 1;
            playerRim.transform.localPosition = playerCore.transform.localPosition = place;
            playerRim.transform.localScale = Vector3.one * (PlayerSize * Radius * beat);
            playerCore.transform.localScale = Vector3.one * (CoreSize * Radius * beat);
            playerRim.color = ink;

            // The ball rolls along the line, inside the other way round than outside.
            if (state == GameState.Playing) rolled += run.Direction * run.Side * (float)run.Speed * dt * 180;
            playerCore.transform.localRotation = Quaternion.Euler(0, 0, -(float)run.Angle * Mathf.Rad2Deg - rolled);

            trailWait -= dt;
            if (state == GameState.Playing && trailWait <= 0)
            {
                trailWait = 1 / 60f;
                for (int i = TrailLength - 1; i > 0; i--) trailPlace[i] = trailPlace[i - 1];
                trailPlace[0] = place;
                trailCount = Mathf.Min(trailCount + 1, TrailLength);
            }

            for (int i = 0; i < TrailLength; i++)
            {
                bool shown = i < trailCount && visible;
                trail[i].gameObject.SetActive(shown);
                if (!shown) continue;
                float strength = 1 - i / (float)TrailLength;
                trail[i].transform.localPosition = trailPlace[i];
                trail[i].transform.localScale = Vector3.one * (0.15f * Radius * strength);
                trail[i].color = Palette.Fade(trailColor, trailColor.a * strength);
                trail[i].sortingOrder = TrailOrder;
            }
        }

        void Burst(double angle, int spotSide, Color color, int count)
        {
            BurstAt(shaker.localRotation * Place(angle, 1 + spotSide * Offset), color, count, 1);
        }

        void BurstAt(Vector2 place, Color color, int count, float speed)
        {
            for (int i = 0; i < count; i++)
            {
                float direction = Random.value * Mathf.PI * 2;
                Throw(place, color, new Vector2(Mathf.Cos(direction), Mathf.Sin(direction)) * (speed * Random.Range(1.4f, 5.6f)), Random.Range(0.09f, 0.28f), 1, 0);
            }
        }

        // Paper bits in all colours fly up from the ring and fall down.
        void ThrowConfetti(int count)
        {
            for (int i = 0; i < count; i++)
            {
                float angle = (i + Random.value) * Mathf.PI * 2 / count;
                var outward = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle));
                Throw(outward * Radius, Palette.Confetti(i), outward * Random.Range(2f, 6.5f) + Vector2.up * Random.Range(2f, 6f), Random.Range(0.14f, 0.32f), Random.Range(1.6f, 2.8f), BitFall);
            }
        }

        void Throw(Vector2 place, Color color, Vector2 speed, float size, float life, float fall)
        {
            SpriteRenderer sprite = freeBits.Count > 0 ? freeBits.Pop() : Instantiate(bitPrefab, transform);
            sprite.gameObject.SetActive(true);
            sprite.transform.localPosition = place;
            sprite.transform.localScale = Vector3.one * size;
            sprite.color = color;
            sprite.sortingOrder = BitOrder;
            bits.Add(new Bit { sprite = sprite, life = life, speed = speed, fall = fall });
        }

        void DrawBits(float dt)
        {
            float drag = Mathf.Exp(-dt * 3.1f);
            for (int i = bits.Count - 1; i >= 0; i--)
            {
                Bit bit = bits[i];
                bit.life -= dt * 1.9f;
                bit.speed *= drag;
                bit.speed.y -= bit.fall * dt;
                bit.sprite.transform.localPosition += (Vector3)(bit.speed * dt);
                bit.sprite.color = Palette.Fade(bit.sprite.color, Mathf.Clamp01(bit.life));
                bits[i] = bit;
                if (bit.life > 0) continue;
                bit.sprite.gameObject.SetActive(false);
                freeBits.Push(bit.sprite);
                bits.RemoveAt(i);
            }
        }

        void RemoveBits()
        {
            foreach (Bit bit in bits)
            {
                bit.sprite.gameObject.SetActive(false);
                freeBits.Push(bit.sprite);
            }
            bits.Clear();
        }

        static Vector3 Place(double angle, float distance) =>
            new Vector3(Mathf.Sin((float)angle), Mathf.Cos((float)angle), 0) * (Radius * distance);

        // Fits the ring on every screen, and leaves room for the texts.
        void FitCamera()
        {
            if (Mathf.Approximately(aspect, view.aspect)) return;
            aspect = view.aspect;
            view.orthographicSize = ScreenFit.HalfHeight(aspect, Radius * Reach);
            Vector3 place = view.transform.position;
            place.y = -ScreenFit.Lift(aspect) * view.orthographicSize;
            view.transform.position = place;
        }
    }
}
