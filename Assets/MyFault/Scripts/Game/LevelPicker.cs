using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MyFault
{
    /// <summary>The screen with all levels, one world per page.</summary>
    public sealed class LevelPicker : MonoBehaviour
    {
        [SerializeField] Game game;
        [SerializeField] GameObject panel;
        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text stars;
        [SerializeField] Button previous;
        [SerializeField] Button next;
        [SerializeField] Button back;
        [SerializeField] TMP_Text backLabel;
        [SerializeField] LevelButton[] buttons;

        int world = 1;

        void Awake()
        {
            previous.onClick.AddListener(() => Show(world - 1));
            next.onClick.AddListener(() => Show(world + 1));
            back.onClick.AddListener(Close);
            foreach (LevelButton button in buttons) button.Chosen += Choose;
            panel.SetActive(false);
        }

        void Update()
        {
            // The Android back button arrives as Escape.
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame) return;
            if (panel.activeSelf) Close(); else Open();
        }

        public void Open()
        {
            if (game.State == GameState.Playing) game.Load(game.Level.number);
            game.Paused = true;
            panel.SetActive(true);
            Show(Levels.WorldOf(game.Level.number));
        }

        public void Close()
        {
            panel.SetActive(false);
            game.Paused = false;
        }

        void Choose(int level)
        {
            Close();
            game.Load(level);
        }

        void Show(int page)
        {
            world = Mathf.Clamp(page, 1, Levels.WorldCount);
            Color color = Palette.World(world);
            title.text = "WORLD " + world;
            title.color = stars.color = back.image.color = previous.image.color = next.image.color = color;
            backLabel.color = Palette.Ink;
            previous.gameObject.SetActive(world > 1);
            next.gameObject.SetActive(world < Levels.WorldCount);

            int found = 0, first = (world - 1) * Levels.PerWorld + 1;
            for (int i = 0; i < buttons.Length; i++)
            {
                int level = first + i;
                buttons[i].gameObject.SetActive(level <= Levels.Count);
                if (level > Levels.Count) continue;
                buttons[i].Show(level, color, level == game.Level.number);
                if (Progress.HasStar(level)) found++;
            }
            stars.text = $"{found} / {Levels.PerWorld} STARS";
        }
    }
}
