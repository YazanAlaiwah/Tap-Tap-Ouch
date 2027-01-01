using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MyFault
{
    /// <summary>The texts and buttons around the ring.</summary>
    public sealed class Hud : MonoBehaviour
    {
        [SerializeField] Game game;
        [SerializeField] Home home;
        [SerializeField] Sounds sounds;
        [SerializeField] BallList balls;
        [SerializeField] LookList looks;
        [SerializeField] CanvasGroup group;
        [SerializeField] TMP_Text levelName;
        [SerializeField] TMP_Text taps;
        [SerializeField] Image star;

        [Tooltip("The shields the player has, from left to right.")]
        [SerializeField] Image[] shields;
        [SerializeField] TMP_Text big;
        [SerializeField] TMP_Text small;
        [SerializeField] Button homeButton;
        [SerializeField] TMP_Text homeLabel;
        [SerializeField] Button skipButton;
        [SerializeField] TMP_Text skipLabel;

        [Tooltip("Far away from the place where the thumb taps to try again.")]
        [SerializeField] Button shieldButton;
        [SerializeField] TMP_Text shieldLabel;
        [SerializeField] Image shieldIcon;

        // How long a short word like "Close!" stays while the player goes on.
        const float WordTime = 0.7f, StageWordTime = 1.3f;

        // In endless mode, this close to a good best run is "So close!" too.
        const int CloseToBest = 2, GoodRun = 5;

        float messageAge, wordLeft, tapsLeft;
        int starsBefore;

        void Awake()
        {
            homeButton.onClick.AddListener(home.Open);
            skipButton.onClick.AddListener(Skip);
            shieldButton.onClick.AddListener(game.UseShield);
            tapsLeft = taps.rectTransform.anchoredPosition.x;
        }

        void OnEnable()
        {
            game.StateChanged += OnStateChanged;
            game.Tapped += ShowTaps;
            game.GoldTaken += OnGoldTaken;
            game.CloseCall += OnCloseCall;
            game.ShieldTaken += OnShieldTaken;
            game.BombTaken += OnBombTaken;
            game.BombExploded += OnBombExploded;
            game.StageChanged += OnStageChanged;
        }

        void OnDisable()
        {
            game.StateChanged -= OnStateChanged;
            game.Tapped -= ShowTaps;
            game.GoldTaken -= OnGoldTaken;
            game.CloseCall -= OnCloseCall;
            game.ShieldTaken -= OnShieldTaken;
            game.BombTaken -= OnBombTaken;
            game.BombExploded -= OnBombExploded;
            game.StageChanged -= OnStageChanged;
        }

        void Update()
        {
            // The main screen has the same background, so these texts must not shine through.
            group.alpha = game.Paused ? 0 : 1;
            messageAge += Time.unscaledDeltaTime;
            big.transform.localScale = Vector3.one * Mathf.LerpUnclamped(0.8f, 1, Ease.OutBack(messageAge / 0.22f));
            if (wordLeft <= 0) return;
            wordLeft -= Time.deltaTime;
            if (wordLeft <= 0) Say("", Tip);
        }

        string Tip => game.Endless ? Words.Get("Only your last {0} spikes stay.", game.Level.keep) : LevelTip;

        string LevelTip => string.IsNullOrEmpty(game.Level.tip) ? "" : Words.Get(game.Level.tip);

        void OnGoldTaken(int spike) => SayWord(Words.Get("One spike less!"));
        void OnCloseCall(int spike) => SayWord(Words.Get("Close!"));
        void OnBombTaken() => SayWord(Words.Get("Phew!"));
        void OnBombExploded() => SayWord(Words.Get("Boom! More spikes."));

        void OnShieldTaken(bool isNew)
        {
            SayWord(Words.Get(isNew ? "One more shield!" : "Shields are full!"));
            Paint();
        }

        void OnStageChanged()
        {
            SayWord(Lines.Stage(game.Level), StageWordTime);
            Paint();
        }

        void SayWord(string word, float time = WordTime)
        {
            Say(word, Tip);
            wordLeft = time;
        }

        void OnStateChanged(GameState state)
        {
            Level level = game.Level;
            Run run = game.Run;
            switch (state)
            {
                case GameState.Ready:
                    if (run.Steps == 0) Say(Words.Get(level.boss ? "BOSS! Tap to start" : "Tap to start"), game.Endless ? Words.Get("How far can you go?") : LevelTip);
                    else Say(Words.Get("Tap to go on"), game.ShieldsUsed > 0 ? ShieldsLeft : "");
                    starsBefore = Progress.Stars;
                    break;
                case GameState.Playing:
                    Say("", Tip);
                    break;
                case GameState.Lost:
                    ShowLoss(level, run);
                    break;
                case GameState.Won:
                    string cheer = level.boss ? Words.Get("BOSS DOWN!") : Words.Get("Level {0} clear!", level.number);
                    Say(cheer, Lines.Won(level, run.Taps, game.ShieldsUsed > 0, NewBall(), level.number == Levels.Count));
                    break;
            }
            Paint();
        }

        static string ShieldsLeft => Progress.Shields == 1 ? Words.Get("1 shield left.") : Words.Get("{0} shields left.", Progress.Shields);

        void ShowLoss(Level level, Run run)
        {
            string line = Lines.Lost(level, run), again = Words.Get("Tap to try again.");
            if (game.Endless)
            {
                int missing = Progress.BestEndless - run.DotsCollected;
                if (game.NewBest) line = Words.Get("New best!");
                else if (missing <= CloseToBest && run.DotsCollected >= GoodRun) line = Words.Get("So close!");
                string best = game.NewBest ? "" : Words.Get("Your best is {0}.", Progress.BestEndless) + " ";
                Say(line, $"{Lines.Dots(run.DotsCollected)} {best}{again}");
            }
            else if (run.DotsLeft == 1) Say(Words.Get("So close!"), Words.Get("Only 1 dot was left.") + " " + again);
            else Say(line, again);
        }

        // The name of the ball that the last star unlocked, or null.
        string NewBall()
        {
            int before = balls.OpenWith(starsBefore), now = balls.OpenWith(Progress.Stars);
            return now > before ? balls.Get(now - 1).name : null;
        }

        void Paint()
        {
            GameState state = game.State;
            bool won = state == GameState.Won;
            Color ink = won ? Palette.WonInk : Palette.Ink;
            Color onInk = won ? Palette.Won : state == GameState.Lost ? Palette.Lost : looks.Of(game.World).back;
            levelName.text = game.Endless ? Words.Get("ENDLESS") : game.Level.boss ? Words.Get("BOSS") : Words.Get("LEVEL {0}", game.Level.number);
            levelName.color = big.color = small.color = taps.color = ink;
            homeButton.image.color = skipButton.image.color = shieldButton.image.color = ink;
            homeLabel.color = skipLabel.color = shieldLabel.color = shieldIcon.color = onInk;
            skipButton.gameObject.SetActive(game.CanSkip);
            shieldButton.gameObject.SetActive(game.CanUseShield);
            for (int i = 0; i < shields.Length; i++) shields[i].color = Palette.Fade(ink, i < Progress.Shields ? 1 : 0.2f);

            star.enabled = !game.Endless;
            taps.rectTransform.anchoredPosition = new Vector2(game.Endless ? levelName.rectTransform.anchoredPosition.x : tapsLeft, taps.rectTransform.anchoredPosition.y);
            ShowTaps();
        }

        void Skip()
        {
            sounds.Button();
            game.Skip();
        }

        // The star stays bright for as long as the player can still get it.
        void ShowTaps()
        {
            if (game.Endless)
            {
                taps.text = Words.Get("BEST {0}", Progress.BestEndless);
                taps.alpha = 1;
                return;
            }

            bool possible = game.StarPossible;
            taps.text = $"{game.Run.Taps} / {game.Level.goal}";
            star.color = Palette.Fade(game.State == GameState.Won ? Palette.WonInk : Palette.Ink, possible ? 1 : 0.25f);
            taps.alpha = possible ? 1 : 0.5f;
        }

        void Say(string bigText, string smallText)
        {
            big.text = bigText;
            small.text = smallText;
            messageAge = 0;
            wordLeft = 0;
        }
    }
}
