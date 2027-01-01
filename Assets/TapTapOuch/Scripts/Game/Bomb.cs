using UnityEngine;

namespace TapTapOuch
{
    /// <summary>
    /// Draws a bomb with a burning fuse around it: a small one for the bomb dot, and a big one in the middle of the ring when the player has to hurry.
    /// The spark runs along the fuse, and when it gets to the bomb the time is over.
    /// </summary>
    public sealed class Bomb : MonoBehaviour
    {
        const int Points = 120;
        const float AshStrength = 0.16f, PopTime = 0.25f;

        // With this much of the time left the bomb starts to blink and to swell.
        const float Panic = 0.34f;

        [SerializeField] SpriteRenderer body;
        [SerializeField] SpriteRenderer shine;
        [SerializeField] LineRenderer fuse;
        [SerializeField] LineRenderer ash;
        [SerializeField] SpriteRenderer spark;
        [SerializeField] SpriteRenderer sparkMiddle;

        [Header("Sizes")]
        [SerializeField] float bodySize = 2;
        [SerializeField] float fuseFrom = 1.2f;
        [SerializeField] float fuseTo = 1.86f;
        [SerializeField] float fuseTurns = 1.5f;
        [SerializeField] float fuseWidth = 0.1f;
        [SerializeField] float sparkSize = 0.5f;

        float age;

        /// <summary>Where the spark is now, as seen from the bomb.</summary>
        public Vector3 Spark { get; private set; }

        public void Hide()
        {
            age = 0;
            if (gameObject.activeSelf) gameObject.SetActive(false);
        }

        /// <summary>Draws the bomb with this much of its time left, from 1 to 0.</summary>
        public void Draw(float left, bool burning, Color color, Color ink, float clock, float dt)
        {
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            age += dt;
            float pop = Ease.OutBack(age / PopTime);
            float panic = burning ? Mathf.Clamp01((Panic - left) / Panic) : 0;
            float blink = panic > 0 ? Mathf.Clamp01(0.5f + Mathf.Sin(clock * 24)) : 0;

            // A bomb always stands upright, also when the screen turns.
            transform.rotation = Quaternion.Euler(0, 0, panic * 5 * Mathf.Sin(clock * 41));
            body.color = Color.Lerp(color, Palette.Lost, blink * 0.9f);
            body.transform.localScale = shine.transform.localScale = Vector3.one * (bodySize * pop * (1 + 0.1f * panic * (0.5f + 0.5f * Mathf.Sin(clock * 24))));

            Lay(ash, 1, pop, Palette.Fade(ink, AshStrength));
            Lay(fuse, left, pop, ink);
            Spark = Along(left) * pop;
            spark.gameObject.SetActive(burning);
            sparkMiddle.gameObject.SetActive(burning);
            if (!burning) return;
            float flicker = sparkSize * (1 + 0.22f * Mathf.Sin(clock * 37) + 0.12f * Mathf.Sin(clock * 61));
            spark.transform.localPosition = Spark;
            sparkMiddle.transform.localPosition = Spark + 0.01f * Vector3.back;
            spark.transform.localScale = Vector3.one * flicker;
            sparkMiddle.transform.localScale = Vector3.one * (flicker * 0.62f);
            spark.transform.localRotation = Quaternion.Euler(0, 0, clock * 260);
            sparkMiddle.transform.localRotation = Quaternion.Euler(0, 0, -clock * 340);
        }

        // Only the part of the fuse that is not burnt yet.
        void Lay(LineRenderer line, float length, float pop, Color color)
        {
            int count = Mathf.Max(2, Mathf.CeilToInt(Points * length) + 1);
            line.positionCount = count;
            line.widthMultiplier = fuseWidth * pop;
            line.startColor = line.endColor = color;
            for (int i = 0; i < count; i++) line.SetPosition(i, Along(Mathf.Min(i / (float)Points, length)) * pop);
        }

        // The fuse starts on top of the bomb and goes round it. 0 is at the bomb, 1 is the far end.
        Vector3 Along(float part)
        {
            float angle = part * fuseTurns * Mathf.PI * 2;
            return new Vector3(Mathf.Sin(angle), Mathf.Cos(angle), 0) * Mathf.Lerp(fuseFrom, fuseTo, part);
        }
    }
}
