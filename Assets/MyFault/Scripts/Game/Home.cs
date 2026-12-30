using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MyFault
{
    /// <summary>The main screen with the play button, and the settings behind it.</summary>
    public sealed class Home : MonoBehaviour
    {
        // The little player that runs round the play button: seconds per round, and between two jumps.
        const float RoundTime = 3.6f, JumpWait = 1.1f, JumpTime = 0.06f;

        [SerializeField] Game game;
        [SerializeField] Sounds sounds;

        [Header("Main screen")]
        [SerializeField] Image panel;
        [SerializeField] RectTransform ring;
        [SerializeField] RectTransform runner;
        [SerializeField] Button play;
        [SerializeField] TMP_Text playLabel;
        [SerializeField] TMP_Text level;
        [SerializeField] Button settings;
        [SerializeField] TMP_Text settingsLabel;

        [Header("Settings")]
        [SerializeField] GameObject settingsPanel;
        [SerializeField] TMP_Text settingsTitle;
        [SerializeField] TMP_Text soundName;
        [SerializeField] Button sound;
        [SerializeField] TMP_Text soundLabel;
        [SerializeField] TMP_Text vibrationName;
        [SerializeField] Button vibration;
        [SerializeField] TMP_Text vibrationLabel;
        [SerializeField] Button back;

        float clock, side = 1;

        void Awake()
        {
            play.onClick.AddListener(Play);
            settings.onClick.AddListener(() => ShowSettings(true));
            back.onClick.AddListener(() => ShowSettings(false));
            sound.onClick.AddListener(SwitchSound);
            vibration.onClick.AddListener(SwitchVibration);
        }

        void Start() => Show();

        void Update()
        {
            // The Android back button arrives as Escape.
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame) GoBack();
            if (panel.gameObject.activeSelf) MoveRunner(Time.unscaledDeltaTime);
        }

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
            panel.gameObject.SetActive(true);
            settingsPanel.SetActive(false);
        }

        void LoadLatest()
        {
            game.Load(Progress.Latest);
            Color color = Palette.World(Levels.WorldOf(Progress.Latest));
            panel.color = playLabel.color = settingsLabel.color = color;
            settingsTitle.color = soundName.color = vibrationName.color = back.image.color = color;
            level.text = "LEVEL " + Progress.Latest;
        }

        void Play()
        {
            sounds.Button();
            panel.gameObject.SetActive(false);
            game.Paused = false;
        }

        void ShowSettings(bool show)
        {
            sounds.Button();
            settingsPanel.SetActive(show);
            ShowSwitches();
        }

        void SwitchSound()
        {
            Settings.Sound = !Settings.Sound;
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
            Show(vibration, vibrationLabel, Settings.Vibration);
        }

        void Show(Button button, TMP_Text label, bool on)
        {
            label.text = on ? "ON" : "OFF";
            button.image.color = on ? back.image.color : Palette.Off;
        }

        void GoBack()
        {
            if (settingsPanel.activeSelf) ShowSettings(false);
            else if (!panel.gameObject.activeSelf) Open();
            else Application.Quit();
        }

        void MoveRunner(float dt)
        {
            clock += dt;
            float angle = clock / RoundTime * Mathf.PI * 2;
            float wanted = (int)(clock / JumpWait) % 2 == 0 ? 1 : -1;
            side = Mathf.MoveTowards(side, wanted, dt * 2 / JumpTime);
            float distance = ring.rect.width / 2 * (0.98f + side * 0.14f);
            runner.anchoredPosition = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * distance;
        }
    }
}
