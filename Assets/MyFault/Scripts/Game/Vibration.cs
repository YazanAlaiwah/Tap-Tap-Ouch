using UnityEngine;

namespace MyFault
{
    /// <summary>A small click in the hand on every tap and a stronger buzz on a spike. Only Android phones do this.</summary>
    public sealed class Vibration : MonoBehaviour
    {
        [SerializeField] Game game;

        [Tooltip("Used on Android 8 and 9. Newer phones have their own click.")]
        [SerializeField, Range(5, 50)] int tapMilliseconds = 20;
        [SerializeField, Range(20, 200)] int hitMilliseconds = 60;

        void OnEnable()
        {
            game.StateChanged += OnStateChanged;
            game.Tapped += Tap;
        }

        void OnDisable()
        {
            game.StateChanged -= OnStateChanged;
            game.Tapped -= Tap;
        }

        void OnStateChanged(GameState state)
        {
            if (state == GameState.Playing) Tap();
            else if (state == GameState.Lost) Hit();
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        const int StrongestAmplitude = 255, DefaultAmplitude = -1, ClickEffect = 0, Android10 = 29;

        AndroidJavaObject vibrator, tap, hit;

        // The effects are made once, so a tap only has to start one.
        void Awake()
        {
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                using var version = new AndroidJavaClass("android.os.Build$VERSION");
                using var effect = new AndroidJavaClass("android.os.VibrationEffect");
                var found = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                if (found == null || !found.Call<bool>("hasVibrator")) return;

                tap = version.GetStatic<int>("SDK_INT") >= Android10
                    ? effect.CallStatic<AndroidJavaObject>("createPredefined", ClickEffect)
                    : effect.CallStatic<AndroidJavaObject>("createOneShot", (long)tapMilliseconds, DefaultAmplitude);
                hit = effect.CallStatic<AndroidJavaObject>("createOneShot", (long)hitMilliseconds, StrongestAmplitude);
                vibrator = found;
            }
            catch (AndroidJavaException problem)
            {
                // The game is just as good without it.
                Debug.LogWarning("No vibration on this phone: " + problem.Message);
            }
        }

        void Tap() => Play(tap);
        void Hit() => Play(hit);

        void Play(AndroidJavaObject effect)
        {
            if (vibrator != null && Settings.Vibration) vibrator.Call("vibrate", effect);
        }

        void OnDestroy()
        {
            vibrator?.Dispose();
            tap?.Dispose();
            hit?.Dispose();
        }

        // Never called. Unity sees it and asks Android for the permission to vibrate.
        [UnityEngine.Scripting.Preserve]
        static void AskForPermission() => Handheld.Vibrate();
#else
        void Tap() { }
        void Hit() { }
#endif
    }
}
