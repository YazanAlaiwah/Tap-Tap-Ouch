using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MyFault
{
    /// <summary>One round button on the level screen: locked, open, beaten, or beaten with a star.</summary>
    public sealed class LevelButton : MonoBehaviour
    {
        [SerializeField] Button button;
        [SerializeField] Image rim;
        [SerializeField] Image fill;
        [SerializeField] Image star;
        [SerializeField] TMP_Text label;

        int level;

        public event Action<int> Chosen;

        void Awake() => button.onClick.AddListener(() => Chosen?.Invoke(level));

        public void Show(int number, Color world, bool current)
        {
            level = number;
            bool open = Progress.IsOpen(number), beaten = Progress.IsBeaten(number);
            button.interactable = open;
            label.text = number.ToString();
            rim.color = !open ? Palette.Locked : current ? Palette.Player : world;
            fill.color = beaten ? world : Palette.Ink;
            label.color = beaten ? Palette.Ink : !open ? Palette.Locked : current ? Palette.Player : world;
            star.gameObject.SetActive(Progress.HasStar(number));
            star.color = Palette.Player;
        }
    }
}
