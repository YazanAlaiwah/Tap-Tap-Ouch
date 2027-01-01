using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace TapTapOuch
{
    /// <summary>
    /// The main screen with the play button, the daily level, all levels, endless mode, the balls and the settings.
    /// It comes after the game in every frame, so that the space bar that presses play doesn't start the level too.
    /// </summary>
    [DefaultExecutionOrder(10)]
    public sealed class Home : MonoBehaviour
    {
        // The little player that runs round the play button: seconds per round, and between two jumps.
        const float RoundTime = 3.6f, JumpWait = 1.1f, JumpTime = 0.06f;

        // How wide the ring is in its picture, from the middle of the line to the middle of the line.
        const float RingSize = 6;

        [SerializeField] Game game;
        [SerializeField] LookList looks;
        [SerializeField] Sounds sounds;

        [Header("Main screen")]
        [SerializeField] GameObject panel;
        [SerializeField] TMP_Text title;
        [Tooltip("As wide as the middle of the line.")]
        [SerializeField] RectTransform ring;
        [SerializeField] Image ringPicture;
        [SerializeField] RectTransform runner;
        [SerializeField] Image runnerBall;
        [SerializeField] Button play;
        [SerializeField] TMP_Text playLabel;
        [SerializeField] TMP_Text level;
        [SerializeField] Button daily;
        [SerializeField] TMP_Text dailyLabel;

        [Tooltip("Shown until the player has won the daily level.")]
        [SerializeField] GameObject newDaily;
        [SerializeField] Button endless;
        [SerializeField] TMP_Text endlessLabel;
        [SerializeField] Button settings;
        [SerializeField] TMP_Text settingsLabel;

        [Header("Levels")]
        [SerializeField] LevelsScreen levelsScreen;
        [SerializeField] Button levels;
        [SerializeField] TMP_Text levelsLabel;
        [SerializeField] Button levelsBack;

        [Header("Balls")]
        [SerializeField] BallList ballList;
        [SerializeField] BallsScreen ballsScreen;
        [SerializeField] Button balls;
        [SerializeField] TMP_Text ballsLabel;
        [SerializeField] Button ballsBack;

        [Tooltip("Shown when there is a new ball or a present that the player hasn't seen yet.")]
        [SerializeField] GameObject newBall;

        [Header("Settings")]
        [SerializeField] GameObject settingsPanel;
        [SerializeField] TMP_Text settingsTitle;
        [SerializeField] TMP_Text soundName;
        [SerializeField] Button sound;
        [SerializeField] TMP_Text soundLabel;
        [SerializeField] TMP_Text musicName;
        [SerializeField] Button music;
        [SerializeField] TMP_Text musicLabel;
        [SerializeField] TMP_Text vibrationName;
        [SerializeField] Button vibration;
        [SerializeField] TMP_Text vibrationLabel;
        [SerializeField] TMP_Text languageName;
        [SerializeField] Button language;
        [SerializeField] TMP_Text languageLabel;
        [SerializeField] Button back;

        [Header("Languages")]
        [SerializeField] LanguageScreen languageScreen;
        [SerializeField] Button languageBack;

        float clock, side = 1;

        void Awake()
        {
            play.onClick.AddListener(Play);
            daily.onClick.AddListener(PlayDaily);
            endless.onClick.AddListener(PlayEndless);
            levels.onClick.AddListener(() => ShowLevels(true));
            levelsBack.onClick.AddListener(() => ShowLevels(false));
            levelsScreen.Chosen += PlayLevel;
            balls.onClick.AddListener(() => ShowBalls(true));
            ballsBack.onClick.AddListener(() => ShowBalls(false));
            settings.onClick.AddListener(() => ShowSettings(true));
            back.onClick.AddListener(() => ShowSettings(false));
            sound.onClick.AddListener(SwitchSound);
            music.onClick.AddListener(SwitchMusic);
            vibration.onClick.AddListener(SwitchVibration);
            language.onClick.AddListener(() => ShowLanguages(true));
            languageBack.onClick.AddListener(() => ShowLanguages(false));
            if (!Site.Now.Vibrates) HideVibration();
            // Writes the texts behind the language screen again.
            Words.Changed += LoadLatest;
        }

        void OnDestroy() => Words.Changed -= LoadLatest;

        void Start() => Show();

        void Update()
        {
            // The Android back button arrives as Escape.
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) GoBack();
            else if (keyboard != null && OnTop && (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame)) Play();
            if (panel.activeSelf) MoveRunner(Time.unscaledDeltaTime);
        }

        // The main screen is open, and no other screen is over it.
        bool OnTop => panel.activeSelf && !settingsPanel.activeSelf && !ballsScreen.gameObject.activeSelf && !languageScreen.gameObject.activeSelf && !levelsScreen.gameObject.activeSelf;

        /// <summary>Leaves the level and shows the main screen.</summary>
        public void Open()
        {
            sounds.Button();
            Show();
        }

        /// <summary>Only for testing: makes another level the latest one.</summary>
        public void GoTo(int number)
        {
            sounds.Button();
            Progress.SetLatest(number);
            LoadLatest();
            ShowSwitches();
        }

        void Show()
        {
            LoadLatest();
            game.Paused = true;
            panel.SetActive(true);
            settingsPanel.SetActive(false);
            levelsScreen.gameObject.SetActive(false);
            ballsScreen.gameObject.SetActive(false);
            languageScreen.gameObject.SetActive(false);
        }

        void LoadLatest()
        {
            game.Load(Progress.Latest);
            LookList.Look look = Look;
            Color color = look.OnDark;
            ringPicture.sprite = look.ring;
            ringPicture.color = look.plain ? look.ink : Color.white;
            ringPicture.rectTransform.sizeDelta = look.ring.bounds.size * (ring.rect.width / RingSize);
            title.color = look.ink;
            play.image.color = daily.image.color = levels.image.color = endless.image.color = balls.image.color = settings.image.color = look.ink;
            playLabel.color = level.color = dailyLabel.color = levelsLabel.color = endlessLabel.color = ballsLabel.color = settingsLabel.color = look.back;
            settingsTitle.color = soundName.color = musicName.color = vibrationName.color = languageName.color = color;
            back.image.color = ballsBack.image.color = levelsBack.image.color = language.image.color = languageBack.image.color = color;
            level.text = Words.Get(Levels.Get(Progress.Latest).boss ? "BOSS LEVEL {0}" : "LEVEL {0}", Progress.Latest);
            languageLabel.text = Words.Language.name;
            newDaily.SetActive(!Progress.HasWonDaily(Daily.Today));
            ShowBall();
        }

        LookList.Look Look => looks.Of(Levels.WorldOf(Progress.Latest));

        /// <summary>The colour of the world where the player is, for the dark screens.</summary>
        public Color Color => Look.OnDark;

        void ShowBall()
        {
            runnerBall.sprite = ballList.Chosen.sprite;
            bool gift = Gift.Today(ballList) >= 0 && !Progress.GiftSeen;
            newBall.SetActive(gift || ballList.OpenCount > Progress.BallsSeen);
            ballsLabel.text = Words.Get(gift ? "GIFT" : "BALLS");
        }

        void Play()
        {
            sounds.Button();
            panel.SetActive(false);
            game.Paused = false;
        }

        void PlayDaily()
        {
            game.LoadDaily();
            Play();
        }

        void PlayLevel(int number)
        {
            levelsScreen.gameObject.SetActive(false);
            game.Load(number);
            Play();
        }

        void PlayEndless()
        {
            game.LoadEndless();
            Play();
        }

        void ShowBalls(bool show)
        {
            sounds.Button();
            if (show) ballsScreen.Open(Color);
            else ballsScreen.gameObject.SetActive(false);
            ShowBall();
            // The ring behind this screen already shows the chosen ball.
            if (!show) game.Load(Progress.Latest);
        }

        void ShowLevels(bool show)
        {
            sounds.Button();
            if (show) levelsScreen.Open(Color);
            else levelsScreen.gameObject.SetActive(false);
        }

        void ShowSettings(bool show)
        {
            sounds.Button();
            settingsPanel.SetActive(show);
            ShowSwitches();
        }

        void ShowLanguages(bool show)
        {
            sounds.Button();
            if (show) languageScreen.Open(Color);
            else languageScreen.gameObject.SetActive(false);
            settingsPanel.SetActive(!show);
            ShowSwitches();
        }

        void SwitchSound()
        {
            Settings.Sound = !Settings.Sound;
            sounds.Button();
            ShowSwitches();
        }

        void SwitchMusic()
        {
            Settings.Music = !Settings.Music;
            sounds.Button();
            ShowSwitches();
        }

        void SwitchVibration()
        {
            Settings.Vibration = !Settings.Vibration;
            sounds.Button();
            ShowSwitches();
        }

        void ShowSwitches()
        {
            Show(sound, soundLabel, Settings.Sound);
            Show(music, musicLabel, Settings.Music);
            Show(vibration, vibrationLabel, Settings.Vibration);
        }

        void Show(Button button, TMP_Text label, bool on)
        {
            label.text = Words.Get(on ? "ON" : "OFF");
            button.image.color = on ? back.image.color : Palette.Off;
        }

        void GoBack()
        {
            if (languageScreen.gameObject.activeSelf) ShowLanguages(false);
            else if (settingsPanel.activeSelf) ShowSettings(false);
            else if (ballsScreen.gameObject.activeSelf) ShowBalls(false);
            else if (levelsScreen.gameObject.activeSelf) ShowLevels(false);
            else if (!panel.activeSelf) Open();
            else if (Site.Now.CanClose) Application.Quit();
        }

        // Its row goes away, and the language moves up into the gap.
        void HideVibration()
        {
            var row = (RectTransform)vibrationName.transform.parent;
            row.gameObject.SetActive(false);
            ((RectTransform)languageName.transform.parent).anchoredPosition = row.anchoredPosition;
        }

        void MoveRunner(float dt)
        {
            clock += dt;
            float angle = clock / RoundTime * Mathf.PI * 2;
            float wanted = (int)(clock / JumpWait) % 2 == 0 ? 1 : -1;
            side = Mathf.MoveTowards(side, wanted, dt * 2 / JumpTime);
            float distance = ring.rect.width / 2 * (1 + side * 0.14f);
            runner.anchoredPosition = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * distance;
            runnerBall.rectTransform.localRotation = Quaternion.Euler(0, 0, -300 * clock);
        }
    }
}
