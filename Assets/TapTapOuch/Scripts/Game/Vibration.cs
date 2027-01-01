using UnityEngine;

namespace TapTapOuch
{
    /// <summary>A small click in the hand on every tap, a stronger buzz on a spike or an explosion and a little drum roll after winning. Only Android phones do this.</summary>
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
            game.BombExploded += Hit;
        }

        void OnDisable()
        {
            game.StateChanged -= OnStateChanged;
            game.Tapped -= Tap;
            game.BombExploded -= Hit;
        }

        void OnStateChanged(GameState state)
        {
            if (state == GameState.Playing) Tap();
            else if (state == GameState.Lost) Hit();
            else if (state == GameState.Won) Win();
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        const int StrongestAmplitude = 255, DefaultAmplitude = -1, ClickEffect = 0, Android10 = 29;

        // Off, on, off, on ... in milliseconds, and how strong each part is. It ends with the longest one.
        static readonly long[] WinTimes = { 0, 25, 60, 25, 60, 70 };
        static readonly int[] WinStrengths = { 0, 110, 0, 170, 0, 255 };

        AndroidJavaObject vibrator, tap, hit, win;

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
                win = effect.CallStatic<AndroidJavaObject>("createWaveform", WinTimes, WinStrengths, -1);
            }
            catch (AndroidJavaException problem)
            {
                // The game is just as good without it.
                Debug.LogWarning("No vibration on this phone: " + problem.Message);
            }
        }

        void Tap() => Play(tap);
        void Hit() => Play(hit);
        void Win() => Play(win);

        void Play(AndroidJavaObject effect)
        {
            if (vibrator != null && effect != null && Settings.Vibration) vibrator.Call("vibrate", effect);
        }

        void OnDestroy()
        {
            vibrator?.Dispose();
            tap?.Dispose();
            hit?.Dispose();
            win?.Dispose();
        }

        // Never called. Unity sees it and asks Android for the permission to vibrate.
        [UnityEngine.Scripting.Preserve]
        static void AskForPermission() => Handheld.Vibrate();
#else
        void Tap() { }
        void Hit() { }
        void Win() { }
#endif
    }
}
