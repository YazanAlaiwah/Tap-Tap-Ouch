using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MyFault
{
    public enum GameState { Ready, Playing, Lost, Won }

    /// <summary>Runs one level at a time and is the only owner of the game state. The ring and the texts listen to it.</summary>
    public sealed class Game : MonoBehaviour
    {
        // After losing or winning, ignore taps for a moment so a late tap doesn't skip the result.
        const float ResultPause = 0.38f;

        // A stuck player can skip the level after this many losses. Later this is where an ad could go.
        const int LossesToSkip = 8;

        float stateTime;
        double leftover;

        public GameState State { get; private set; }
        public Run Run { get; private set; }
        public Level Level { get; private set; }
        public int LossesInARow { get; private set; }

        /// <summary>True while the main screen covers the game.</summary>
        public bool Paused { get; set; }

        /// <summary>Time passed since the last fixed step, to draw smooth movement between steps.</summary>
        public double Leftover => leftover;

        public bool CanSkip => State == GameState.Lost && LossesInARow >= LossesToSkip && Level.number < Levels.Count;

        public event Action LevelLoaded;
        public event Action<GameState> StateChanged;
        public event Action Tapped;

        /// <summary>The number of the dot that was just collected.</summary>
        public event Action<int> DotCollected;

        /// <summary>The number of the spike that the gold dot just took away.</summary>
        public event Action<int> GoldTaken;

        /// <summary>The number of the spike that the last tap only just got away from.</summary>
        public event Action<int> CloseCall;

        void Awake()
        {
            // Smooth on fast screens without asking old phones for more than they can do.
            Application.targetFrameRate = Mathf.Clamp(Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value), 60, 120);
        }

        void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.spaceKey.wasPressedThisFrame) Press();
            Advance(Time.deltaTime);
        }

        void OnApplicationPause(bool paused)
        {
            // Coming back in the middle of a run would be an unfair loss, so the level starts again.
            if (paused && State == GameState.Playing) Load(Level.number);
        }

        public void Load(int number)
        {
            if (Level == null || Level.number != number) LossesInARow = 0;
            Level = Levels.Get(number);
            Run = new Run(Level);
            leftover = 0;
            LevelLoaded?.Invoke();
            SetState(GameState.Ready);
        }

        /// <summary>The one control of the game.</summary>
        public void Press()
        {
            if (Paused) return;
            switch (State)
            {
                case GameState.Ready:
                    SetState(GameState.Playing);
                    break;
                case GameState.Playing:
                    Run.Tap();
                    Tapped?.Invoke();
                    if (Run.CloseSpike >= 0) CloseCall?.Invoke(Run.CloseSpike);
                    break;
                case GameState.Lost:
                    if (stateTime < ResultPause) return;
                    Load(Level.number);
                    SetState(GameState.Playing);
                    break;
                case GameState.Won:
                    if (stateTime < ResultPause) return;
                    Load(Mathf.Min(Level.number + 1, Levels.Count));
                    break;
            }
        }

        public void Skip()
        {
            if (!CanSkip) return;
            Progress.Unlock(Level.number + 1);
            Load(Level.number + 1);
        }

        public void Advance(float seconds)
        {
            if (Paused) return;
            stateTime += seconds;
            if (State != GameState.Playing) return;

            // After a hiccup, slow down instead of jumping into a spike.
            leftover += Math.Min(seconds, 0.05f);
            while (leftover >= Run.StepTime)
            {
                leftover -= Run.StepTime;
                int goldSpike = Run.GoldSpike;
                StepResult result = Run.Step();
                if (result == StepResult.None) continue;
                if (result == StepResult.Gold)
                {
                    GoldTaken?.Invoke(goldSpike);
                    continue;
                }

                if (result == StepResult.Lost)
                {
                    LossesInARow++;
                    SetState(GameState.Lost);
                    return;
                }

                DotCollected?.Invoke(Run.DotsCollected - 1);
                if (result != StepResult.Won) continue;
                Progress.Beat(Level.number, Run.Taps);
                LossesInARow = 0;
                SetState(GameState.Won);
                return;
            }
        }

        void SetState(GameState state)
        {
            State = state;
            stateTime = 0;
            StateChanged?.Invoke(state);
        }
    }
}
