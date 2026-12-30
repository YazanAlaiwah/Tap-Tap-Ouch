using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace MyFault
{
    /// <summary>Draws the ring, the player, the dots and the spikes.</summary>
    public sealed class RingView : MonoBehaviour
    {
        // Sizes compared to the ring's radius.
        const float Offset = 0.14f, DotSize = 0.17f, PlayerSize = 0.184f, CoreSize = 0.132f, SpikeWidth = 0.15f, SpikeLength = 0.26f;
        const float GoldRimSize = 0.25f, GoldSize = 0.2f, GoldStarSize = 0.13f;
        const float Radius = 3f;
        const int TrailLength = 9;

        [SerializeField] Game game;
        [SerializeField] Camera view;
        [SerializeField] Transform shaker;
        [SerializeField] SpriteRenderer ring;
        [SerializeField] SpriteRenderer dot;
        [SerializeField] SpriteRenderer goldRim;
        [SerializeField] SpriteRenderer gold;
        [SerializeField] SpriteRenderer goldStar;
        [SerializeField] SpriteRenderer playerRim;
        [SerializeField] SpriteRenderer playerCore;
        [SerializeField] TMP_Text number;
        [SerializeField] SpriteRenderer spikePrefab;
        [SerializeField] SpriteRenderer bitPrefab;

        [Header("Feel")]
        [SerializeField] float shakeSize = 0.24f;
        [SerializeField] float shakeTime = 0.32f;
        [SerializeField] float jumpTime = 0.06f;
        [SerializeField] float spikeGrowTime = 0.14f;
        [SerializeField] float flashTime = 0.28f;
        [SerializeField, Range(0, 1)] float flashStrength = 0.6f;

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

        float shake, bump, flash, dotAge, goldAge, clock, side = 1;
        int closeSpike = -1;
        float trailWait;
        int trailCount;
        int shownNumber = -1;
        float aspect;
        Color background;

        void Awake()
        {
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
            dotAge = goldAge = 0;
            shake = bump = flash = 0;
            closeSpike = -1;
        }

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
            dotAge = 0;
            bool last = game.Run.DotsLeft == 0;
            Burst(game.Run.LastDot.angle, game.Run.LastDot.side, last ? Palette.WonInk : Palette.Dot, last ? 26 : 10);
        }

        // The spike bursts and is gone.
        void OnGoldTaken(int index)
        {
            Spike spike = game.Run.GetSpike(index);
            bump = 1;
            Burst(spike.angle, spike.side, Palette.Gold, 16);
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
            dotAge += dt;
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

            DrawSpikes(run, state, ink, dt);
            DrawDot(run, state);
            DrawGold(run, state, dt);
            DrawPlayer(run, state, ink, dt);
            DrawBits(dt);
        }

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
                sprite.sortingOrder = hit ? 3 : 1;
                spikeAge[i] += dt;
            }
        }

        void DrawDot(Run run, GameState state)
        {
            bool visible = state != GameState.Won && run.DotsLeft > 0;
            dot.gameObject.SetActive(visible);
            if (!visible) return;
            float size = DotSize * Radius * Ease.OutBack(dotAge / 0.2f) * (1 + 0.06f * Mathf.Sin(clock * 7));
            double ahead = state == GameState.Playing ? run.Dot.direction * game.Level.move * game.Leftover : 0;
            dot.transform.localPosition = Place(run.Dot.angle + ahead, 1 + run.Dot.side * Offset);
            dot.transform.localScale = new Vector3(size, size, 1);
            dot.color = Palette.Dot;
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
            double ahead = state == GameState.Playing ? run.Direction * run.Speed * game.Leftover : 0;
            Vector3 place = Place(run.Angle + ahead, 1 + side * Offset);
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
                trail[i].sortingOrder = 2;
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
                sprite.sortingOrder = 6;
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
            view.orthographicSize = Mathf.Max(reach / 0.92f / aspect, reach / 0.56f);
        }
    }
}
