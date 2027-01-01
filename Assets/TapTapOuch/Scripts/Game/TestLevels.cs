using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace TapTapOuch
{
    /// <summary>
    /// Only for testing: jumps to any level from the settings screen.
    /// Before the release, delete the "Test Levels" object from the scene, this file, Site.HasTestLevels, Home.GoTo and Progress.SetLatest.
    /// </summary>
    public sealed class TestLevels : MonoBehaviour
    {
        [SerializeField] Home home;
        [SerializeField] TMP_Text level;

        [Tooltip("Each button moves by the step with the same number.")]
        [SerializeField] Button[] buttons;
        [SerializeField] int[] steps;

        void Awake()
        {
            if (!Site.Now.HasTestLevels) gameObject.SetActive(false);
            for (int i = 0; i < buttons.Length; i++)
            {
                int step = steps[i];
                buttons[i].onClick.AddListener(() => Move(step));
            }
        }

        void OnEnable() => Paint();

        void Move(int step)
        {
            home.GoTo(Progress.Latest + step);
            Paint();
        }

        void Paint()
        {
            Color color = home.Color;
            level.text = Words.Get("LEVEL {0}", Progress.Latest);
            level.color = color;
            foreach (Button button in buttons) button.image.color = color;
        }
    }
}
