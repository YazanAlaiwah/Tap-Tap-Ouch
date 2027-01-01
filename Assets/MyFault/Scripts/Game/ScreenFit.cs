using UnityEngine;
using UnityEngine.UI;

namespace MyFault
{
    /// <summary>
    /// Keeps the texts and buttons in step with the ring. Phones and tablets are taller than wide, but the window of a browser can have any shape.
    /// </summary>
    [RequireComponent(typeof(CanvasScaler))]
    public sealed class ScreenFit : MonoBehaviour
    {
        // Width divided by height. Up to a tablet the size follows both, and in a wide window only the height, like the ring.
        const float Tablet = 0.75f, Wide = 1;
        const float FollowBoth = 0.5f, FollowHeight = 1;

        CanvasScaler scaler;

        void Awake()
        {
            scaler = GetComponent<CanvasScaler>();
            Update();
        }

        void Update() => scaler.matchWidthOrHeight = Match((float)Screen.width / Screen.height);

        public static float Match(float aspect) => Mathf.Lerp(FollowBoth, FollowHeight, Mathf.InverseLerp(Tablet, Wide, aspect));
    }
}
