using UnityEngine;
using UnityEngine.UI;

namespace TapTapOuch
{
    /// <summary>
    /// Keeps the texts and buttons in step with the ring. Phones and tablets are taller than wide, but the window of a browser can have any shape.
    /// In a wide window the ring is much bigger, and what is above and below it on a phone moves to its sides.
    /// </summary>
    [RequireComponent(typeof(Canvas), typeof(CanvasScaler))]
    public sealed class ScreenFit : MonoBehaviour
    {
        // Width divided by height. Up to a tablet the size follows both, and in a wide window only the height, like the ring.
        const float Tablet = 0.75f, Square = 1, Wide = 1.5f;
        const float FollowBoth = 0.5f, FollowHeight = 1;

        // How much of the screen the ring with its spikes may fill: of the width, and of the height on a phone and in a wide window.
        const float PartOfWidth = 0.92f, PartOfHeight = 0.53f, PartOfWideHeight = 0.85f;

        // In a wide window the texts are only under the ring, so it sits a bit higher. Compared to half the height.
        const float WideLift = 0.105f;

        [Tooltip("Everything that has another place in a wide window.")]
        [SerializeField] WidePlace[] places;

        Camera view;
        CanvasScaler scaler;
        bool? wide;

        void Awake()
        {
            view = GetComponent<Canvas>().worldCamera;
            scaler = GetComponent<CanvasScaler>();
            Update();
        }

        void Update()
        {
            float aspect = view.aspect;
            scaler.matchWidthOrHeight = Match(aspect);
            if (wide == IsWide(aspect)) return;
            wide = IsWide(aspect);
            foreach (WidePlace place in places) place.Use(wide.Value);
        }

        public static float Match(float aspect) => Mathf.Lerp(FollowBoth, FollowHeight, Mathf.InverseLerp(Tablet, Square, aspect));

        public static bool IsWide(float aspect) => aspect >= Wide;

        /// <summary>Half the height of the picture that the camera has to show, if the ring with its spikes reaches this far from the middle.</summary>
        public static float HalfHeight(float aspect, float reach) => IsWide(aspect) ? reach / PartOfWideHeight : Mathf.Max(reach / PartOfWidth / aspect, reach / PartOfHeight);

        /// <summary>How far the middle of the ring is above the middle of the screen, compared to half the height.</summary>
        public static float Lift(float aspect) => IsWide(aspect) ? WideLift : 0;
    }
}
