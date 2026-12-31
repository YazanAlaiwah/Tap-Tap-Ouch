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
            game.StageChanged += OnStageChanged;
        }

        void OnDisable()
        {
            game.StateChanged -= OnStateChanged;
            game.Tapped -= ShowTaps;
            game.GoldTaken -= OnGoldTaken;
            game.CloseCall -= OnCloseCall;
            game.ShieldTaken -= OnShieldTaken;
            game.StageChanged -= OnStageChanged;
        }

        void Update()
        {
            messageAge += Time.unscaledDeltaTime;
            big.transform.localScale = Vector3.one * Mathf.LerpUnclamped(0.8f, 1, Ease.OutBack(messageAge / 0.22f));
            if (wordLeft <= 0) return;
            wordLeft -= Time.deltaTime;
            if (wordLeft <= 0) Say("", Tip);
        }

        string Tip => game.Endless ? $"Only your last {game.Level.keep} spikes stay." : game.Level.tip;

        void OnGoldTaken(int spike) => SayWord("One spike less!");
        void OnCloseCall(int spike) => SayWord("Close!");

        void OnShieldTaken(bool isNew)
        {
            SayWord(isNew ? "One more shield!" : "Shields are full!");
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
                    if (run.Steps == 0) Say(level.boss ? "BOSS! Tap to start" : "Tap to start", game.Endless ? "How far can you go?" : level.tip);
                    else Say("Tap to go on", game.ShieldsUsed > 0 ? ShieldsLeft : "");
                    starsBefore = Progress.Stars;
                    break;
                case GameState.Playing:
                    Say("", Tip);
                    break;
                case GameState.Lost:
                    ShowLoss(level, run);
                    break;
                case GameState.Won:
                    string cheer = level.boss ? "BOSS DOWN!" : $"Level {level.number} clear!";
                    Say(cheer, Lines.Won(level, run.Taps, game.ShieldsUsed > 0, NewBall(), level.number == Levels.Count));
                    break;
            }
            Paint();
        }

        static string ShieldsLeft => Progress.Shields == 1 ? "1 shield left." : Progress.Shields + " shields left.";

        void ShowLoss(Level level, Run run)
        {
            string line = Lines.Lost(level, run.GetSpike(run.HitSpike).own);
            if (game.Endless)
            {
                int missing = Progress.BestEndless - run.DotsCollected;
                if (game.NewBest) line = "New best!";
                else if (missing <= CloseToBest && run.DotsCollected >= GoodRun) line = "So close!";
                string best = game.NewBest ? "" : $" Your best is {Progress.BestEndless}.";
                Say(line, $"{Lines.Dots(run.DotsCollected)}.{best} Tap to try again.");
            }
            else if (run.DotsLeft == 1) Say("So close!", "Only 1 dot was left. Tap to try again.");
            else Say(line, "Tap to try again.");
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
            Color onInk = won ? Palette.Won : state == GameState.Lost ? Palette.Lost : Palette.World(game.World);
            levelName.text = game.Endless ? "ENDLESS" : game.Level.boss ? "BOSS" : "LEVEL " + game.Level.number;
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
                taps.text = "BEST " + Progress.BestEndless;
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
