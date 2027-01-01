using UnityEngine;

namespace TapTapOuch
{
    /// <summary>
    /// Gray clouds that lie on the ring and hide it, with a gap around the player.
    /// Every cloud is a group of round puffs. A puff shrinks when the gap comes near and grows back behind it.
    /// </summary>
    public sealed class Clouds : MonoBehaviour
    {
        const int PuffsAround = 26;
        const int ShadeOrder = 6, LightOrder = 7;

        // Three rows of puffs, compared to the ring's radius. Together they cover the longest spikes on both sides.
        static readonly float[] RowDistance = { 0.83f, 1.14f, 0.99f };
        static readonly float[] RowSize = { 0.20f, 0.20f, 0.19f };

        [SerializeField] SpriteRenderer puffPrefab;

        struct Puff
        {
            public SpriteRenderer shade, light;
            public float angle, distance, size, sway;
        }

        Puff[] puffs;

        void Awake()
        {
            // The same clouds every time, so a level can be learned.
            var random = new System.Random(5);
            puffs = new Puff[RowDistance.Length * PuffsAround];
            for (int i = 0; i < puffs.Length; i++)
            {
                int row = i / PuffsAround;
                puffs[i] = new Puff
                {
                    shade = Make(Palette.CloudShade, ShadeOrder),
                    light = Make(Palette.Cloud, LightOrder),
                    angle = (i % PuffsAround + row * 0.5f + 0.3f * (float)random.NextDouble()) * 2 * Mathf.PI / PuffsAround,
                    distance = RowDistance[row] + 0.02f * (float)random.NextDouble(),
                    size = RowSize[row] * (1 + 0.22f * (float)random.NextDouble()),
                    sway = 2 * Mathf.PI * (float)random.NextDouble()
                };
            }
        }

        SpriteRenderer Make(Color color, int order)
        {
            SpriteRenderer sprite = Instantiate(puffPrefab, transform);
            sprite.color = color;
            sprite.sortingOrder = order;
            return sprite;
        }

        /// <param name="gap">The middle of the gap.</param>
        /// <param name="gapSize">No cloud comes closer to the middle of the gap than this.</param>
        /// <param name="radius">The ring's radius.</param>
        public void Draw(Vector2 gap, float gapSize, float radius, float clock)
        {
            foreach (Puff puff in puffs)
            {
                float angle = puff.angle + 0.02f * Mathf.Sin(clock * 0.9f + puff.sway);
                Vector2 place = new Vector2(Mathf.Sin(angle), Mathf.Cos(angle)) * (puff.distance * radius);
                float size = Mathf.Min(puff.size * radius, Vector2.Distance(place, gap) - gapSize);
                bool visible = size > 0.02f;
                puff.shade.enabled = puff.light.enabled = visible;
                if (!visible) continue;
                puff.shade.transform.localPosition = place;
                puff.shade.transform.localScale = Vector3.one * (size * 2);
                puff.light.transform.localPosition = place + new Vector2(-0.09f, 0.13f) * size;
                puff.light.transform.localScale = Vector3.one * (size * 1.7f);
            }
        }
    }
}
