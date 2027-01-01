using UnityEngine;

namespace MyFault
{
    /// <summary>Plays the sound that belongs to everything that happens in the game.</summary>
    public sealed class Sounds : MonoBehaviour
    {
        // A major scale in semitones. Every dot in a level sounds one note higher than the one before.
        static readonly int[] Scale = { 0, 2, 4, 5, 7, 9, 11 };

        // A bomb ticks, and a fuse when its time is nearly over. The ticks get faster: seconds between two of them.
        const float SlowTick = 0.42f, FastTick = 0.13f, FuseTicksFrom = 0.4f;

        [SerializeField] Game game;

        [Tooltip("More than one, so a new sound doesn't cut off the last one.")]
        [SerializeField] AudioSource[] sources;

        [Header("Clips")]
        [SerializeField] AudioClip tap;
        [SerializeField] AudioClip dot;
        [SerializeField] AudioClip gold;
        [SerializeField] AudioClip close;
        [SerializeField] AudioClip hit;
        [SerializeField] AudioClip lose;
        [SerializeField] AudioClip win;
        [SerializeField] AudioClip star;
        [SerializeField] AudioClip button;

        [Header("Loudness")]
        [SerializeField, Range(0, 1)] float tapVolume = 0.45f;
        [SerializeField, Range(0, 1)] float dotVolume = 0.7f;
        [SerializeField, Range(0, 1)] float goldVolume = 0.8f;
        [SerializeField, Range(0, 1)] float closeVolume = 0.7f;
        [SerializeField, Range(0, 1)] float hitVolume = 0.7f;
        [SerializeField, Range(0, 1)] float jingleVolume = 0.85f;
        [SerializeField, Range(0, 1)] float buttonVolume = 0.5f;
        [SerializeField, Range(0, 1)] float tickVolume = 0.3f;
        [SerializeField, Range(0, 1)] float boomVolume = 1;

        int next;
        float tickWait;

        void Awake() => Settings.Apply();

        void OnEnable()
        {
            game.StateChanged += OnStateChanged;
            game.Tapped += OnTapped;
            game.DotCollected += OnDotCollected;
            game.GoldTaken += OnGoldTaken;
            game.CloseCall += OnCloseCall;
            game.ShieldTaken += OnShieldTaken;
            game.ShieldUsed += OnShieldUsed;
            game.StageChanged += OnStageChanged;
            game.BombTaken += OnBombTaken;
            game.BombExploded += OnBombExploded;
        }

        void OnDisable()
        {
            game.StateChanged -= OnStateChanged;
            game.Tapped -= OnTapped;
            game.DotCollected -= OnDotCollected;
            game.GoldTaken -= OnGoldTaken;
            game.CloseCall -= OnCloseCall;
            game.ShieldTaken -= OnShieldTaken;
            game.ShieldUsed -= OnShieldUsed;
            game.StageChanged -= OnStageChanged;
            game.BombTaken -= OnBombTaken;
            game.BombExploded -= OnBombExploded;
        }

        void Update()
        {
            if (game.State != GameState.Playing || game.Paused) return;
            float fuse = (float)game.Run.TimeLeft / FuseTicksFrom, bomb = (float)game.Run.BombLeft;
            float left = bomb > 0 ? Mathf.Min(bomb, fuse) : fuse;
            tickWait -= Time.deltaTime;
            if (left >= 1 || tickWait > 0) return;
            tickWait = Mathf.Lerp(FastTick, SlowTick, left);
            Play(tap, tickVolume, 1.9f);
        }

        public void Button() => Play(button, buttonVolume, 1);

        // Jumping out sounds a little higher than jumping in.
        void OnTapped() => Play(tap, tapVolume, (game.Run.Side > 0 ? 0.84f : 0.7f) * Random.Range(0.97f, 1.03f));

        void OnGoldTaken(int spike) => Play(gold, goldVolume, 1);
        void OnCloseCall(int spike) => Play(close, closeVolume, 1);
        void OnShieldTaken(bool isNew) => Play(gold, goldVolume, 1.26f);

        // The spike breaks: a low knock, and the gold sound an octave lower.
        void OnShieldUsed(int spike)
        {
            Play(hit, hitVolume, 1.3f);
            Play(gold, goldVolume, 0.5f);
        }

        void OnBombTaken() => Play(gold, goldVolume, 0.84f);
        void OnBombExploded() => Play(hit, boomVolume, 0.5f);

        void OnStageChanged() => Play(star, 0.5f * jingleVolume, 1);

        void OnDotCollected(int index)
        {
            // The last dot has the winning sound instead.
            if (game.Run.DotsLeft == 0) return;
            // Endless mode climbs two octaves again and again.
            index %= 2 * Scale.Length;
            int semitones = Scale[index % Scale.Length] + 12 * (index / Scale.Length);
            Play(dot, dotVolume, 0.63f * Mathf.Pow(2, semitones / 12f));
        }

        void OnStateChanged(GameState state)
        {
            switch (state)
            {
                case GameState.Playing:
                    OnTapped();
                    break;
                case GameState.Lost:
                    if (game.Run.TimeIsUp) OnBombExploded();
                    else Play(hit, hitVolume, 0.8f);
                    Play(lose, jingleVolume, 1);
                    break;
                case GameState.Won:
                    Play(game.StarPossible ? star : win, jingleVolume, 1);
                    break;
            }
        }

        void Play(AudioClip clip, float volume, float pitch)
        {
            AudioSource source = sources[next];
            next = (next + 1) % sources.Length;
            source.clip = clip;
            source.volume = volume;
            source.pitch = pitch;
            source.Play();
        }
    }
}
