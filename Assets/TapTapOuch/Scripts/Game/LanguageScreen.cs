using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TapTapOuch
{
    /// <summary>All the languages. Each one is written the way its own players read it.</summary>
    public sealed class LanguageScreen : MonoBehaviour
    {
        [SerializeField] Sounds sounds;
        [SerializeField] Translator translator;
        [SerializeField] TMP_Text title;

        [Header("One of each for every language")]
        [SerializeField] Button[] buttons;
        [SerializeField] TMP_Text[] names;

        Color color;

        void Awake()
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                Language language = Words.Languages[i];
                translator.Style(names[i], language);
                names[i].text = language.name;
                buttons[i].onClick.AddListener(() => Choose(language));
            }
        }

        /// <summary>Shows the screen in the colour of the world where the player is.</summary>
        public void Open(Color world)
        {
            color = world;
            gameObject.SetActive(true);
            Paint();
        }

        void Choose(Language language)
        {
            sounds.Button();
            Words.Choose(language);
            Paint();
        }

        void Paint()
        {
            title.color = color;
            for (int i = 0; i < buttons.Length; i++) buttons[i].image.color = Words.Languages[i] == Words.Language ? color : Palette.Off;
        }
    }
}
