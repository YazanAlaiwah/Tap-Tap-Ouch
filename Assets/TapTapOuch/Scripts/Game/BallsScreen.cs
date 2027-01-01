using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TapTapOuch
{
    /// <summary>All the balls. The player chooses one here, and sees how to get the others: with stars, from a boss, or for one day as a present.</summary>
    public sealed class BallsScreen : MonoBehaviour
    {
        [SerializeField] Sounds sounds;
        [SerializeField] BallList balls;
        [SerializeField] TMP_Text title;
        [SerializeField] TMP_Text stars;
        [SerializeField] Image starIcon;
        [SerializeField] RectTransform big;
        [SerializeField] Image bigBall;
        [SerializeField] TMP_Text bigName;

        [Header("One of each for every ball")]
        [SerializeField] Button[] buttons;
        [SerializeField] Image[] pictures;

        [Tooltip("The ring around the chosen ball.")]
        [SerializeField] Image[] marks;
        [SerializeField] TMP_Text[] prices;
        [SerializeField] Image[] priceStars;

        [Tooltip("For a word instead of a price.")]
        [SerializeField] TMP_Text[] notes;

        Color color;
        float age;

        void Awake()
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                int index = i;
                buttons[i].onClick.AddListener(() => Choose(index));
            }
        }

        /// <summary>Shows the screen in the colour of the world where the player is.</summary>
        public void Open(Color world)
        {
            color = world;
            gameObject.SetActive(true);
            Progress.SeeBalls(balls.OpenCount);
            if (Gift.Today(balls) >= 0) Progress.SeeGift();
            Paint();
        }

        void Update()
        {
            age += Time.unscaledDeltaTime;
            big.localScale = Vector3.one * Mathf.LerpUnclamped(0.7f, 1, Ease.OutBack(age / 0.25f));
            bigBall.rectTransform.localRotation = Quaternion.Euler(0, 0, -50 * Time.unscaledTime);
        }

        void Choose(int index)
        {
            sounds.Button();
            if (!balls.IsOpen(index))
            {
                if (index == Gift.Today(balls))
                {
                    Progress.UseGift();
                    Paint();
                    return;
                }

                if (balls.Get(index).boss > 0)
                {
                    bigName.text = Words.Get("BEAT THE BOSS OF LEVEL {0}", balls.Get(index).boss);
                    return;
                }

                int missing = balls.Get(index).stars - Progress.Stars;
                bigName.text = missing == 1 ? Words.Get("1 MORE STAR") : Words.Get("{0} MORE STARS", missing);
                return;
            }
            Progress.ChooseBall(index);
            Paint();
        }

        void Paint()
        {
            age = 0;
            title.color = stars.color = starIcon.color = bigName.color = color;
            stars.text = $"{Progress.Stars} / {Levels.Count}";
            bigBall.sprite = balls.Chosen.sprite;
            int gift = Gift.Today(balls), chosen = balls.ChosenIndex;
            string chosenName = Words.Upper(Words.Get(balls.Chosen.name));
            bigName.text = chosen == gift ? Words.Get("{0}: ONLY TODAY", chosenName) : chosenName;
            for (int i = 0; i < buttons.Length; i++)
            {
                bool open = balls.IsOpen(i);
                pictures[i].sprite = balls.Get(i).sprite;
                int boss = balls.Get(i).boss;
                pictures[i].color = Palette.Fade(Color.white, open || i == gift ? 1 : 0.25f);
                marks[i].color = color;
                marks[i].enabled = i == chosen;
                prices[i].text = balls.Get(i).stars.ToString();
                prices[i].color = priceStars[i].color = Palette.Off;
                bool price = !open && i != gift && boss == 0;
                prices[i].gameObject.SetActive(price);
                priceStars[i].gameObject.SetActive(price);
                notes[i].gameObject.SetActive(!open && !price);
                notes[i].text = i == gift ? Words.Get("GIFT") : Words.Get("LEVEL {0}", boss);
                notes[i].color = i == gift ? color : Palette.Off;
            }
        }
    }
}
