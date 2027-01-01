using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MyFault
{
    /// <summary>All the balls. The player chooses one here, and sees how many stars the next one needs.</summary>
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
            Progress.SeeBalls(balls.OpenWith(Progress.Stars));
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
            bigName.text = Words.Upper(Words.Get(balls.Chosen.name));
            for (int i = 0; i < buttons.Length; i++)
            {
                bool open = balls.IsOpen(i);
                pictures[i].sprite = balls.Get(i).sprite;
                pictures[i].color = Palette.Fade(Color.white, open ? 1 : 0.25f);
                marks[i].color = color;
                marks[i].enabled = i == balls.ChosenIndex;
                prices[i].text = balls.Get(i).stars.ToString();
                prices[i].color = priceStars[i].color = Palette.Off;
                prices[i].gameObject.SetActive(!open);
                priceStars[i].gameObject.SetActive(!open);
            }
        }
    }
}
