using System.Collections.Generic;
using UnityEngine;

namespace TapTapOuch
{
    /// <summary>Draws what is behind the ring: hills, sea, clouds or just a colour. After losing and winning everything takes the colour of the result.</summary>
    public sealed class Backdrop : MonoBehaviour
    {
        // Everything else in the game is drawn over this.
        const int FirstOrder = -50;

        // How fast colours change, and how much lighter or darker than the background a picture stays after losing and winning.
        const float ColorSpeed = 22, Contrast = 0.5f;

        const float SwaySpeed = 0.7f;

        [SerializeField] Camera view;
        [SerializeField] SpriteRenderer layerPrefab;

        readonly List<SpriteRenderer> pictures = new List<SpriteRenderer>();
        readonly List<Color> colors = new List<Color>();
        LookList.Layer[] layers;
        Color background;
        float clock;

        public void Show(LookList.Look look)
        {
            if (layers == look.layers) return;
            layers = look.layers;
            for (int i = 0; i < Mathf.Max(layers.Length, pictures.Count); i++)
            {
                if (i == pictures.Count)
                {
                    pictures.Add(Instantiate(layerPrefab, transform));
                    colors.Add(Color.clear);
                }
                pictures[i].gameObject.SetActive(i < layers.Length);
                if (i >= layers.Length) continue;
                pictures[i].sprite = layers[i].sprite;
                pictures[i].flipX = layers[i].flip;
                pictures[i].sortingOrder = FirstOrder + i;
                colors[i] = Palette.Fade(layers[i].color, 0);
            }
        }

        /// <param name="result">The colour after losing or winning, or nothing while the level goes on.</param>
        /// <param name="flash">From 0 to 1: how white everything is for a moment.</param>
        /// <param name="reach">How far the ring with its spikes reaches from the middle.</param>
        public void Draw(Color own, Color? result, float flash, float reach, float dt)
        {
            clock += dt;
            float change = 1 - Mathf.Exp(-dt * ColorSpeed);
            Color target = result ?? own;
            background = background.a == 0 ? target : Color.Lerp(background, target, change);
            view.backgroundColor = Color.Lerp(background, Palette.Player, flash);

            // The ring is not always in the middle of the screen.
            float half = view.orthographicSize, side = half * view.aspect, bottom = view.transform.position.y - half, top = bottom + 2 * half;
            for (int i = 0; i < layers.Length; i++)
            {
                LookList.Layer layer = layers[i];
                Color color = result == null ? layer.color : Tone(result.Value, layer.color.grayscale - own.grayscale);
                colors[i] = Color.Lerp(colors[i], color, change);
                pictures[i].color = Color.Lerp(colors[i], Palette.Fade(Palette.Player, colors[i].a), flash);

                Vector2 place = layer.place;
                if (layer.anchor != LookList.Anchor.Ring)
                {
                    bool ground = layer.anchor == LookList.Anchor.Ground;
                    place = new Vector2(layer.wide ? place.x : place.x * side, ground ? Mathf.LerpUnclamped(bottom, -reach, place.y) : Mathf.LerpUnclamped(top, reach, place.y));
                }
                place.x += layer.sway * Mathf.Sin(clock * SwaySpeed + i * 2);
                // A wide picture must reach both sides, also when it is not in the middle.
                float stretch = layer.wide ? Mathf.Max(1, (side + Mathf.Abs(layer.place.x) + layer.sway) / (layer.sprite.bounds.extents.x * layer.size)) : 1;
                pictures[i].transform.localPosition = place;
                pictures[i].transform.localScale = new Vector3(layer.size * stretch, layer.size, 1);
            }
        }

        static Color Tone(Color color, float lighter) => Color.Lerp(color, lighter > 0 ? Color.white : Color.black, Mathf.Abs(lighter) * Contrast);
    }
}
