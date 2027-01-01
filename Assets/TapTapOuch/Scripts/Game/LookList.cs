using System;
using UnityEngine;

namespace TapTapOuch
{
    /// <summary>How each world looks: the background, the ring, the spikes and the dots. Nothing here changes the rules.</summary>
    public sealed class LookList : ScriptableObject
    {
        public enum Anchor
        {
            /// <summary>In units, seen from the middle of the ring.</summary>
            Ring,

            /// <summary>From the bottom of the screen (0) up to the ring (1).</summary>
            Ground,

            /// <summary>From the top of the screen (0) down to the ring (1).</summary>
            Sky
        }

        /// <summary>One picture behind the ring. The first one is at the back.</summary>
        [Serializable]
        public struct Layer
        {
            public Sprite sprite;
            public Color color;
            public Anchor anchor;

            [Tooltip("On the ground and in the sky x goes from -1 on the left of the screen to 1 on the right.")]
            public Vector2 place;
            public float size;

            [Tooltip("As wide as the screen, like hills.")]
            public bool wide;
            public bool flip;

            [Tooltip("How far it slowly moves to the left and to the right.")]
            public float sway;
        }

        [Serializable]
        public sealed class Look
        {
            public string name;
            public Color back;

            [Tooltip("The colour of texts, buttons and flat spikes. Dark by day and light at night.")]
            public Color ink;
            public bool night;

            [Tooltip("The ring and the spikes are plain white pictures in the colour of the ink.")]
            public bool plain;
            public Sprite ring;

            [Tooltip("Compared to the ring's radius. Fast roads are exactly as thick.")]
            public float ringWidth;

            [Tooltip("Turns with the screen. Other rings stay as they are, so their light always comes from above.")]
            public bool ringTurns;
            public Sprite spike;
            public Sprite dot;
            public Color dotColor;
            public Color gold;
            public Color road;
            public Color number;

            [Tooltip("The dark side of the number. Invisible for a flat number.")]
            public Color numberSide;
            public Layer[] layers;

            /// <summary>The colour for texts on a dark screen, like the settings.</summary>
            public Color OnDark => night ? ink : back;
        }

        [SerializeField] Look[] looks;
        [SerializeField] Look boss;

        public int Count => looks.Length;

        /// <summary>Worlds are counted from 1. After the last look it starts again.</summary>
        public Look Of(int world) => world == Levels.BossWorld ? boss : looks[(world - 1) % looks.Length];
    }
}
