using UnityEngine;

namespace TapTapOuch
{
    /// <summary>
    /// The music. It follows the player: faster on a fast road, slower when the player is slow,
    /// and like a record player without power after a loss.
    /// </summary>
    public sealed class Music : MonoBehaviour
    {
        [SerializeField] Game game;
        [SerializeField] AudioSource source;

        [SerializeField, Range(0, 1)] float volume = 0.34f;

        [Tooltip("How much of the player's extra speed the music takes over. 1 would be all of it.")]
        [SerializeField, Range(0, 1)] float follow = 0.45f;

        // Every stage of endless mode is a bit faster than the first one, and so is the music.
        const float NormalSpeed = 1.6f, FollowStage = 0.12f;

        // Compared to the normal volume and tempo.
        const float MenuVolume = 0.7f, LostVolume = 0.3f, LostTempo = 0.6f, WonVolume = 0.45f;

        void Update()
        {
            bool on = Settings.Music && Settings.Sound;
            if (!on)
            {
                source.Pause();
                return;
            }
            if (!source.isPlaying)
            {
                // Pause keeps the place, and a source that never played starts at the beginning.
                source.UnPause();
                if (!source.isPlaying) source.Play();
            }

            float loud = 1, tempo = 1;
            if (game.Paused) loud = MenuVolume;
            else if (game.State == GameState.Lost) (loud, tempo) = (LostVolume, LostTempo);
            else if (game.State == GameState.Won) loud = WonVolume;
            else if (game.State == GameState.Playing)
            {
                tempo = 1 + follow * ((float)game.Run.Speed / game.Level.speed - 1);
                if (game.Endless) tempo += FollowStage * (game.Level.speed - NormalSpeed);
            }

            float smooth = 1 - Mathf.Exp(-Time.unscaledDeltaTime * 9);
            source.volume = Mathf.Lerp(source.volume, volume * loud, smooth);
            source.pitch = Mathf.Lerp(source.pitch, tempo, smooth);
        }
    }
}
