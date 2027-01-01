using UnityEngine;
using UnityEngine.EventSystems;

namespace TapTapOuch
{
    /// <summary>An invisible area behind the buttons. Any finger that lands on it is a tap in the game.</summary>
    public sealed class TapArea : MonoBehaviour, IPointerDownHandler
    {
        [SerializeField] Game game;

        public void OnPointerDown(PointerEventData eventData) => game.Press();
    }
}
