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
        [SerializeField] TMP_Text levelName;
        [SerializeField] TMP_Text taps;
        [SerializeField] Image star;
        [SerializeField] TMP_Text big;
        [SerializeField] TMP_Text small;
        [SerializeField] Button homeButton;
        [SerializeField] TMP_Text homeLabel;
        [SerializeField] Button skipButton;
        [SerializeField] TMP_Text skipLabel;

        // How long a short word like "Close!" stays while the player goes on.
        const float WordTime = 0.7f;

        float messageAge, wordLeft;

        void Awake()
        {
            homeButton.onClick.AddListener(home.Open);
            skipButton.onClick.AddListener(Skip);
        }

        void OnEnable()
        {
            game.StateChanged += OnStateChanged;
            game.Tapped += ShowTaps;
            game.GoldTaken += OnGoldTaken;
            game.CloseCall += OnCloseCall;
        }

        void OnDisable()
        {
            game.StateChanged -= OnStateChanged;
            game.Tapped -= ShowTaps;
            game.GoldTaken -= OnGoldTaken;
            game.CloseCall -= OnCloseCall;
        }

        void Update()
        {
            messageAge += Time.unscaledDeltaTime;
            big.transform.localScale = Vector3.one * Mathf.LerpUnclamped(0.8f, 1, Ease.OutBack(messageAge / 0.22f));
            if (wordLeft <= 0) return;
            wordLeft -= Time.deltaTime;
            if (wordLeft <= 0) Say("", game.Level.tip);
        }

        void OnGoldTaken(int spike) => SayWord("One spike less!");
        void OnCloseCall(int spike) => SayWord("Close!");

        void SayWord(string word)
        {
            Say(word, game.Level.tip);
            wordLeft = WordTime;
        }

        void OnStateChanged(GameState state)
        {
            Level level = game.Level;
            levelName.text = "LEVEL " + level.number;
            bool lastLevel = level.number == Levels.Count;

            switch (state)
            {
                case GameState.Ready:
                    Say("Tap to start", level.tip);
                    break;
                case GameState.Playing:
                    Say("", level.tip);
                    break;
                case GameState.Lost:
                    Say(Lines.Lost(level, game.Run.GetSpike(game.Run.HitSpike).own), "Tap to try again.");
                    break;
                case GameState.Won:
                    Say($"Level {level.number} clear!", Lines.Won(level, game.Run.Taps, lastLevel));
                    break;
            }

            Color ink = state == GameState.Won ? Palette.WonInk : Palette.Ink;
            levelName.color = big.color = small.color = taps.color = ink;
            homeButton.image.color = skipButton.image.color = ink;
            Color onInk = state == GameState.Won ? Palette.Won : state == GameState.Lost ? Palette.Lost : Palette.World(Levels.WorldOf(level.number));
            homeLabel.color = skipLabel.color = onInk;
            skipButton.gameObject.SetActive(game.CanSkip);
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
            bool possible = game.Run.Taps <= game.Level.goal;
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
