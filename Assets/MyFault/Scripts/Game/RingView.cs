using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace MyFault
{
    /// <summary>Draws the ring, the player, the dots, the spikes, the fast roads and the clouds.</summary>
    public sealed class RingView : MonoBehaviour
    {
        // Sizes compared to the ring's radius.
        const float Offset = 0.14f, DotSize = 0.17f, PlayerSize = 0.184f, CoreSize = 0.132f, SpikeWidth = 0.15f, SpikeLength = 0.26f;
        const float GoldRimSize = 0.25f, GoldSize = 0.2f, GoldStarSize = 0.13f;
        const float ArrowSize = 0.043f;
        const float GapSize = 0.8f, NoClouds = 2.6f;
        const float Radius = 3f;
        const int TrailLength = 9;

        // A fast road is exactly as thick as the line of the ring picture.
        const float RoadWidth = 0.045f;

        // The middle of the gap in the clouds is this far ahead of the player, in radians.
        const float GapLead = 0.38f;

        const float ArrowGap = 0.16f, ArrowSpeed = 1.1f;

        // What is drawn over what. The menus are at 100, over everything.
        const int SpikeOrder = 3, HitSpikeOrder = 5, TrailOrder = 8, BitOrder = 13;

        [SerializeField] Game game;
        [SerializeField] Camera view;
        [SerializeField] Transform shaker;
        [SerializeField] SpriteRenderer ring;
        [SerializeField] SpriteRenderer[] dots;
        [SerializeField] LineRenderer[] roads;
        [SerializeField] Clouds clouds;
        [SerializeField] SpriteRenderer goldRim;
        [SerializeField] SpriteRenderer gold;
        [SerializeField] SpriteRenderer goldStar;
        [SerializeField] SpriteRenderer playerRim;
        [SerializeField] SpriteRenderer playerCore;
        [SerializeField] TMP_Text number;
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
            public float life;
        }

        readonly List<SpriteRenderer> spikes = new List<SpriteRenderer>();
        readonly List<float> spikeAge = new List<float>();
        readonly SpriteRenderer[] trail = new SpriteRenderer[TrailLength];
        readonly Vector3[] trailPlace = new Vector3[TrailLength];
        readonly List<Bit> bits = new List<Bit>();
        readonly Stack<SpriteRenderer> freeBits = new Stack<SpriteRenderer>();
        readonly List<SpriteRenderer> arrows = new List<SpriteRenderer>();
        float[] dotAge;

        float shake, bump, flash, goldAge, clock, clearSky = 1, gapLead, side = 1;
        int closeSpike = -1;
        float trailWait;
        int trailCount;
        int shownNumber = -1;
        float aspect;
        Color background;

        void Awake()
        {
            dotAge = new float[dots.Length];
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
        }

        void OnDisable()
        {
            game.LevelLoaded -= OnLevelLoaded;
            game.StateChanged -= OnStateChanged;
            game.DotCollected -= OnDotCollected;
            game.GoldTaken -= OnGoldTaken;
            game.CloseCall -= OnCloseCall;
        }

        void OnLevelLoaded()
        {
            foreach (SpriteRenderer spike in spikes) spike.gameObject.SetActive(false);
            spikeAge.Clear();
            trailCount = 0;
            foreach (SpriteRenderer sprite in trail) sprite.gameObject.SetActive(false);
            side = game.Run.Side;
            System.Array.Clear(dotAge, 0, dotAge.Length);
            goldAge = 0;
            shake = bump = flash = 0;
            closeSpike = -1;
            clearSky = 1;
            gapLead = GapLead * game.Run.Direction;
            gold.color = Palette.Gold(Levels.WorldOf(game.Level.number));
            LayRoads();
        }

        void LayRoads()
        {
            for (int i = 0; i < roads.Length; i++)
            {
                bool there = i < RoadCount;
                roads[i].gameObject.SetActive(there);
                if (!there) continue;
                Road road = game.Level.roads[i];
                roads[i].widthMultiplier = RoadWidth * Radius;
                roads[i].startColor = roads[i].endColor = Palette.Road;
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
            }
            else if (state == GameState.Won) bump = 1;
        }

        void OnDotCollected(int index)
        {
            bump = 1;
            dotAge[game.Run.LastSlot] = 0;
            bool last = game.Run.DotsLeft == 0;
            Burst(game.Run.LastDot.angle, game.Run.LastDot.side, last ? Palette.WonInk : Palette.Dot, last ? 26 : 10);
        }

        // The spike bursts and is gone.
        void OnGoldTaken(int index)
        {
            Spike spike = game.Run.GetSpike(index);
            bump = 1;
            Burst(spike.angle, spike.side, gold.color, 16);
            Burst(spike.angle, spike.side, Palette.Ink, 8);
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
            Draw(game.Paused ? 0 : Time.deltaTime);
        }

        void Draw(float dt)
        {
            Run run = game.Run;
            GameState state = game.State;
            clock += dt;
            for (int i = 0; i < dotAge.Length; i++) dotAge[i] += dt;
            shake = Mathf.Max(0, shake - dt / shakeTime);
            bump = Mathf.Max(0, bump - dt * 4.5f);
            flash = Mathf.Max(0, flash - dt / flashTime);

            Color target = state == GameState.Lost ? Palette.Lost : state == GameState.Won ? Palette.Won : Palette.World(Levels.WorldOf(game.Level.number));
            background = background.a == 0 ? target : Color.Lerp(background, target, 1 - Mathf.Exp(-dt * 22));
            view.backgroundColor = Color.Lerp(background, Palette.Player, flash * flashStrength);
            Color ink = state == GameState.Won ? Palette.WonInk : Palette.Ink;

            shaker.localPosition = Random.insideUnitCircle * (shakeSize * shake);
            ring.color = ink;
            number.color = ink;
            if (shownNumber != run.DotsLeft)
            {
                shownNumber = run.DotsLeft;
                number.text = shownNumber.ToString();
            }
            number.transform.localScale = Vector3.one * (1 + bump * 0.18f);

            DrawArrows(run, state);
            DrawSpikes(run, state, ink, dt);
            for (int i = 0; i < dots.Length; i++) DrawDot(run, state, i);
            DrawGold(run, state, dt);
            DrawPlayer(run, state, ink, dt);
            DrawClouds(run, state, dt);
            DrawBits(dt);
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
                    float size = ArrowSize * Radius * Mathf.Clamp01(Mathf.Min(along, length - along) / 0.12f);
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
            Vector3 gap = Place(run.Angle + AheadOfStep(run, state) + gapLead, 1);
            clouds.Draw(gap, Mathf.Lerp(GapSize, NoClouds, clearSky * clearSky) * Radius, Radius, clock);
        }

        // Smooth movement between two fixed steps.
        double AheadOfStep(Run run, GameState state) => state == GameState.Playing ? run.Direction * run.Speed * game.Leftover : 0;

        void DrawSpikes(Run run, GameState state, Color ink, float dt)
        {
            for (int i = 0; i < run.SpikeCount; i++)
            {
                if (i == spikes.Count) spikes.Add(Instantiate(spikePrefab, shaker));
                Spike spike = run.GetSpike(i);
                if (i == spikeAge.Count) spikeAge.Add(spike.own ? 0 : 1);
                SpriteRenderer sprite = spikes[i];
                sprite.gameObject.SetActive(!spike.gone);
                if (spike.gone) continue;
                float grow = Ease.OutBack(spikeAge[i] / spikeGrowTime);
                if (i == closeSpike) grow += 0.35f * flash;

                // The spike that the gold dot would take away is already shaking.
                bool inDanger = i == run.GoldSpike && state == GameState.Playing;
                float wiggle = inDanger ? 9 * Mathf.Sin(clock * 38) : 0;
                sprite.transform.localPosition = Place(spike.angle, 1);
                sprite.transform.localRotation = Quaternion.Euler(0, 0, -(float)spike.angle * Mathf.Rad2Deg + (spike.side > 0 ? 0 : 180) + wiggle);
                sprite.transform.localScale = new Vector3(SpikeWidth * Radius, SpikeLength * Radius * Mathf.Max(0.05f, grow), 1);

                float alpha = 1;
                if (game.Level.fade && spike.own && !inDanger && state == GameState.Playing) alpha = Mathf.Max(0.07f, 1 - Mathf.Max(0, spikeAge[i] - 0.5f) * 1.1f);
                bool hit = state == GameState.Lost && i == run.HitSpike;
                sprite.color = Palette.Fade(hit ? Palette.Player : ink, alpha);
                sprite.sortingOrder = hit ? HitSpikeOrder : SpikeOrder;
                spikeAge[i] += dt;
            }
        }

        void DrawDot(Run run, GameState state, int slot)
        {
            Dot dot = slot < run.DotSlots ? run.GetDot(slot) : default;
            bool visible = state != GameState.Won && dot.there;
            dots[slot].gameObject.SetActive(visible);
            if (!visible) return;
            float size = DotSize * Radius * Ease.OutBack(dotAge[slot] / 0.2f) * (1 + 0.06f * Mathf.Sin(clock * 7 + slot * 2));
            double ahead = state == GameState.Playing ? dot.direction * game.Level.move * game.Leftover : 0;
            dots[slot].transform.localPosition = Place(dot.angle + ahead, 1 + dot.side * Offset);
            dots[slot].transform.localScale = new Vector3(size, size, 1);
            dots[slot].color = Palette.Dot;
        }

        // A coin that starts to blink when its time is nearly over.
        void DrawGold(Run run, GameState state, float dt)
        {
            bool there = run.GoldSpike >= 0 && state == GameState.Playing;
            goldAge = there ? goldAge + dt : 0;
            bool visible = there && (run.GoldLeft > 0.3 || Mathf.Sin(clock * 45) > -0.3f);
            goldRim.gameObject.SetActive(visible);
            gold.gameObject.SetActive(visible);
            goldStar.gameObject.SetActive(visible);
            if (!visible) return;
            Vector3 size = Vector3.one * (Radius * Ease.OutBack(goldAge / 0.2f) * (1 + 0.09f * Mathf.Sin(clock * 11)));
            goldRim.transform.localPosition = gold.transform.localPosition = goldStar.transform.localPosition = Place(run.Gold.angle, 1 + run.Gold.side * Offset);
            goldRim.transform.localScale = size * GoldRimSize;
            gold.transform.localScale = size * GoldSize;
            goldStar.transform.localScale = size * GoldStarSize;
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
            playerCore.color = state == GameState.Won ? Palette.Won : Palette.Player;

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
                trail[i].color = Palette.Fade(Palette.Player, 0.4f * strength);
                trail[i].sortingOrder = TrailOrder;
            }
        }

        void Burst(double angle, int spotSide, Color color, int count)
        {
            Vector3 place = Place(angle, 1 + spotSide * Offset);
            for (int i = 0; i < count; i++)
            {
                SpriteRenderer sprite = freeBits.Count > 0 ? freeBits.Pop() : Instantiate(bitPrefab, transform);
                sprite.gameObject.SetActive(true);
                sprite.transform.localPosition = place;
                sprite.transform.localScale = Vector3.one * Random.Range(0.09f, 0.28f);
                sprite.color = color;
                sprite.sortingOrder = BitOrder;
                float direction = Random.value * Mathf.PI * 2;
                bits.Add(new Bit { sprite = sprite, life = 1, speed = new Vector2(Mathf.Cos(direction), Mathf.Sin(direction)) * Random.Range(1.4f, 5.6f) });
            }
        }

        void DrawBits(float dt)
        {
            float drag = Mathf.Exp(-dt * 3.1f);
            for (int i = bits.Count - 1; i >= 0; i--)
            {
                Bit bit = bits[i];
                bit.life -= dt * 1.9f;
                bit.speed *= drag;
                bit.sprite.transform.localPosition += (Vector3)(bit.speed * dt);
                bit.sprite.color = Palette.Fade(bit.sprite.color, Mathf.Clamp01(bit.life));
                bits[i] = bit;
                if (bit.life > 0) continue;
                bit.sprite.gameObject.SetActive(false);
                freeBits.Push(bit.sprite);
                bits.RemoveAt(i);
            }
        }

        static Vector3 Place(double angle, float distance) =>
            new Vector3(Mathf.Sin((float)angle), Mathf.Cos((float)angle), 0) * (Radius * distance);

        // Fits the ring on tall phones and wide tablets, and leaves room for text above and below.
        void FitCamera()
        {
            if (Mathf.Approximately(aspect, view.aspect)) return;
            aspect = view.aspect;
            float reach = Radius * 1.3f;
            view.orthographicSize = Mathf.Max(reach / 0.92f / aspect, reach / 0.53f);
        }
    }
}
