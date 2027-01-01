using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TapTapOuch
{
    /// <summary>All the levels, some on each page. The player can play every old level again, for example to get a star that is missing.</summary>
    public sealed class LevelsScreen : MonoBehaviour
    {
        // A star that is still missing, and a level that is still closed.
        const float Missing = 0.35f, Closed = 0.45f;

        [SerializeField] Sounds sounds;
        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text stars;
        [SerializeField] Image starIcon;
        [SerializeField] Button before;
        [SerializeField] Button after;

        [Header("One of each for every level on a page")]
        [SerializeField] Button[] buttons;
        [SerializeField] TMP_Text[] numbers;

        [Tooltip("The full circle behind the newest level.")]
        [SerializeField] Image[] marks;
        [SerializeField] Image[] levelStars;

        Color color;
        int page;

        /// <summary>The player wants to play this level.</summary>
        public event Action<int> Chosen;

        int Pages => (Levels.Count + buttons.Length - 1) / buttons.Length;

        void Awake()
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                int place = i;
                buttons[i].onClick.AddListener(() => Choose(page * buttons.Length + place + 1));
            }
            before.onClick.AddListener(() => Turn(-1));
            after.onClick.AddListener(() => Turn(1));
        }

        /// <summary>Shows the page with the newest level, in the colour of the world where the player is.</summary>
        public void Open(Color world)
        {
            color = world;
            page = (Progress.Latest - 1) / buttons.Length;
            gameObject.SetActive(true);
            Paint();
        }

        void Turn(int pages)
        {
            sounds.Button();
            page = Mathf.Clamp(page + pages, 0, Pages - 1);
            Paint();
        }

        void Choose(int level)
        {
            if (level <= Progress.Latest) Chosen?.Invoke(level);
        }

        void Paint()
        {
            title.color = stars.color = starIcon.color = before.image.color = after.image.color = color;
            stars.text = $"{Progress.Stars} / {Levels.Count}";
            before.gameObject.SetActive(page > 0);
            after.gameObject.SetActive(page < Pages - 1);
            for (int i = 0; i < buttons.Length; i++)
            {
                int level = page * buttons.Length + i + 1;
                buttons[i].gameObject.SetActive(level <= Levels.Count);
                if (level > Levels.Count) continue;
                bool open = level <= Progress.Latest, newest = level == Progress.Latest, star = Progress.HasStar(level);
                buttons[i].interactable = open;
                numbers[i].text = level.ToString();
                numbers[i].color = newest ? Palette.Ink : open ? color : Palette.Fade(Palette.Off, Closed);
                marks[i].enabled = newest;
                marks[i].color = color;
                levelStars[i].enabled = open && (star || !newest);
                levelStars[i].color = star ? Palette.Star : Palette.Fade(Palette.Off, Missing);
            }
        }
    }
}
