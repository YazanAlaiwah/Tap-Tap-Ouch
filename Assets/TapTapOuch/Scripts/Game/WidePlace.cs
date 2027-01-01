using TMPro;
using UnityEngine;

namespace TapTapOuch
{
    /// <summary>Where this text or button goes in a wide window. On a phone it stays where it is in the scene.</summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class WidePlace : MonoBehaviour
    {
        [SerializeField] Vector2 anchorMin = new Vector2(0.5f, 0.5f);
        [SerializeField] Vector2 anchorMax = new Vector2(0.5f, 0.5f);
        [SerializeField] Vector2 pivot = new Vector2(0.5f, 0.5f);
        [SerializeField] Vector2 position;
        [SerializeField] Vector2 size;
        [SerializeField] float scale = 1;

        [Tooltip("The same words with other line breaks. Empty if they stay as they are.")]
        [SerializeField, TextArea] string words;

        struct Place
        {
            public Vector2 anchorMin, anchorMax, pivot, position, size;
            public float scale;
            public string words;
        }

        Place? normal;

        public void Use(bool wide)
        {
            normal ??= Now();
            Move(wide ? new Place { anchorMin = anchorMin, anchorMax = anchorMax, pivot = pivot, position = position, size = size, scale = scale, words = words } : normal.Value);
        }

        Place Now()
        {
            var rect = (RectTransform)transform;
            string text = TryGetComponent(out TMP_Text label) ? label.text : "";
            return new Place { anchorMin = rect.anchorMin, anchorMax = rect.anchorMax, pivot = rect.pivot, position = rect.anchoredPosition, size = rect.sizeDelta, scale = rect.localScale.x, words = text };
        }

        void Move(Place place)
        {
            var rect = (RectTransform)transform;
            rect.anchorMin = place.anchorMin;
            rect.anchorMax = place.anchorMax;
            rect.pivot = place.pivot;
            rect.anchoredPosition = place.position;
            rect.sizeDelta = place.size;
            rect.localScale = Vector3.one * place.scale;
            if (!string.IsNullOrEmpty(words) && TryGetComponent(out TMP_Text label)) label.text = place.words;
        }
    }
}
