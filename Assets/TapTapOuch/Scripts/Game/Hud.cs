using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TapTapOuch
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
        [SerializeField] TMP_Text big;
        [SerializeField] TMP_Text small;
        [SerializeField] Button homeButton;
        [SerializeField] TMP_Text homeLabel;

        [Tooltip("Skips a level, tries again for the star, or shares the score of the day.")]
        [SerializeField] Button extraButton;
        [SerializeField] TMP_Text extraLabel;

        // How long a short word like "Close!" stays while the player goes on.
        const float WordTime = 0.7f, StageWordTime = 1.3f;

        // In endless mode, this close to a good best run is "So close!" too.
        const int CloseToBest = 2, GoodRun = 5;

        float messageAge, wordLeft, tapsLeft;
        int starsBefore;
        bool bossBefore, copied;

        void Awake()
        {
            homeButton.onClick.AddListener(home.Open);
            extraButton.onClick.AddListener(DoExtra);
            tapsLeft = taps.rectTransform.anchoredPosition.x;
        }

        void OnEnable()
        {
            game.StateChanged += OnStateChanged;
            game.Tapped += ShowTaps;
            game.GoldTaken += OnGoldTaken;
            game.CloseCall += OnCloseCall;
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

        // Without a tip of its own, a long level tells that old spikes go away.
        string Tip => game.Endless || LevelTip == "" && game.Level.keep > 0 ? Words.Get("Only your last {0} spikes stay.", game.Level.keep) : LevelTip;

        // A daily level tells what is in it, because the player may not know all of it yet.
        string LevelTip => game.Daily ? Lines.Stage(game.Level) : string.IsNullOrEmpty(game.Level.tip) ? "" : Words.Get(game.Level.tip);

        void OnGoldTaken(int spike) => SayWord(Words.Get("One spike less!"));
        void OnCloseCall(int spike) => SayWord(Words.Get("Close!"));
        void OnBombTaken() => SayWord(Words.Get("Phew!"));
        void OnBombExploded() => SayWord(Words.Get("Boom! More spikes."));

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
            copied = false;
            switch (state)
            {
                case GameState.Ready:
                    if (run.Steps == 0) Say(Words.Get(level.boss ? "BOSS! Tap to start" : "Tap to start"), game.Endless ? Words.Get("How far can you go?") : game.Daily ? Lines.Daily(DailyWon) : Tip);
                    else Say(Words.Get("Tap to go on"), "");
                    starsBefore = Progress.Stars;
                    bossBefore = level.boss && Progress.HasBeaten(level.number);
                    break;
                case GameState.Playing:
                    Say("", Tip);
                    break;
                case GameState.Lost:
                    ShowLoss(level, run);
                    break;
                case GameState.Won when game.Daily:
                    Say(Daily.Score(Progress.Ouches(game.Day)), Lines.Daily(true));
                    break;
                case GameState.Won:
                    string cheer = level.boss ? Words.Get("BOSS DOWN!") : Words.Get("Level {0} clear!", level.number);
                    Say(cheer, Lines.Won(level, run.Taps, NewBall(), balls.StarsToNext(Progress.Stars), level.number == Levels.Count));
                    break;
            }
            Paint();
        }

        bool DailyWon => game.Daily && Progress.HasWonDaily(game.Day);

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

        // The name of the ball that the last star or the boss just unlocked, or null.
        string NewBall()
        {
            int ofBoss = game.Level.boss && !bossBefore ? balls.OfBoss(game.Level.number) : -1;
            if (ofBoss >= 0) return balls.Get(ofBoss).name;
            int before = balls.OpenWith(starsBefore), now = balls.OpenWith(Progress.Stars);
            return now > before ? balls.Get(now - 1).name : null;
        }

        void Paint()
        {
            GameState state = game.State;
            bool won = state == GameState.Won;
            LookList.Look look = looks.Of(game.World);
            Color ink = won ? Palette.WonInk : state == GameState.Lost ? Palette.Ink : look.ink;
            Color onInk = won ? Palette.Won : state == GameState.Lost ? Palette.Lost : look.back;
            levelName.text = game.Endless ? Words.Get("ENDLESS") : game.Daily ? Words.Get("DAILY {0}", game.Day) : game.Level.boss ? Words.Get("BOSS") : Words.Get("LEVEL {0}", game.Level.number);
            levelName.color = big.color = small.color = taps.color = ink;
            homeButton.image.color = extraButton.image.color = ink;
            homeLabel.color = extraLabel.color = onInk;
            string extra = Extra;
            extraButton.gameObject.SetActive(extra != null);
            if (extra != null) extraLabel.text = extra;
            bool hasStar = !game.Endless && !game.Daily;
            star.enabled = hasStar;
            taps.rectTransform.anchoredPosition = new Vector2(!hasStar ? levelName.rectTransform.anchoredPosition.x : tapsLeft, taps.rectTransform.anchoredPosition.y);
            ShowTaps();
        }

        bool CanShare => DailyWon && (game.State == GameState.Won || game.State == GameState.Ready && game.Run.Steps == 0);

        // What the extra button does now, or null if there is none.
        string Extra => game.CanSkip ? Words.Get("SKIP LEVEL") : game.MissedStar ? Words.Get("TRY AGAIN") : !CanShare ? null : copied ? Words.Get("COPIED!") : Words.Get("SHARE");

        void DoExtra()
        {
            sounds.Button();
            if (game.CanSkip) game.Skip();
            else if (game.MissedStar) game.Again();
            else if (CanShare) Site.Now.Share(Daily.Message(game.Day, Progress.Ouches(game.Day), Site.Now.Link), ShowCopied);
        }

        void ShowCopied()
        {
            copied = true;
            Paint();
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

            if (game.Daily)
            {
                taps.text = Words.Get("OUCH x{0}", Progress.Ouches(game.Day));
                taps.alpha = 1;
                return;
            }

            bool possible = game.StarPossible;
            taps.text = $"{game.Run.Taps} / {game.Level.goal}";
            star.color = Palette.Fade(levelName.color, possible ? 1 : 0.25f);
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
