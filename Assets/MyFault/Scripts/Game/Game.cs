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

        /// <summary>The level as it is now. In endless mode this is the stage.</summary>
        public Level Level { get; private set; }

        public bool Endless => Level.endless;
        public int LossesInARow { get; private set; }

        /// <summary>How many shields the player used in this run.</summary>
        public int ShieldsUsed { get; private set; }

        /// <summary>True after an endless run that went further than ever before.</summary>
        public bool NewBest { get; private set; }

        /// <summary>The star is still possible, or already won.</summary>
        public bool StarPossible => ShieldsUsed == 0 && Run.Taps <= Level.goal;

        /// <summary>Which background colour belongs here, counted from 1.</summary>
        public int World => Endless ? Run.DotsCollected / MyFault.Endless.StageDots + 1 : Levels.WorldOf(Level.number);

        /// <summary>True while the main screen covers the game.</summary>
        public bool Paused { get; set; }

        /// <summary>Time passed since the last fixed step, to draw smooth movement between steps.</summary>
        public double Leftover => leftover;

        public bool CanSkip => State == GameState.Lost && !Endless && LossesInARow >= LossesToSkip && Level.number < Levels.Count;
        public bool CanUseShield => State == GameState.Lost && Progress.Shields > 0;

        public event Action LevelLoaded;
        public event Action<GameState> StateChanged;
        public event Action Tapped;

        /// <summary>The number of the dot that was just collected.</summary>
        public event Action<int> DotCollected;

        /// <summary>The number of the spike that the gold dot just took away.</summary>
        public event Action<int> GoldTaken;

        /// <summary>The number of the spike that the last tap only just got away from.</summary>
        public event Action<int> CloseCall;

        /// <summary>The player took a shield dot. False if they already had all shields.</summary>
        public event Action<bool> ShieldTaken;

        /// <summary>The player took the bomb in time.</summary>
        public event Action BombTaken;

        /// <summary>The bomb blew up and left its spikes.</summary>
        public event Action BombExploded;

        /// <summary>The number of the spike that broke on the shield, or -1 if the shield brought back some time.</summary>
        public event Action<int> ShieldUsed;

        /// <summary>Endless mode goes on with something new.</summary>
        public event Action StageChanged;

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
            // Coming back in the middle of a run would be an unfair loss, so the run waits for a tap.
            if (!paused || State != GameState.Playing) return;
            SaveEndless();
            SetState(GameState.Ready);
        }

        public void Load(int number)
        {
            if (Level == null || Level.number != number) LossesInARow = 0;
            Begin(Levels.Get(number));
        }

        /// <summary>Starts endless mode. The dots are somewhere else every time.</summary>
        public void LoadEndless() => Begin(MyFault.Endless.Stage(0, UnityEngine.Random.Range(1, int.MaxValue)));

        // The best run counts too when the player leaves before it is over.
        void SaveEndless()
        {
            if (Level != null && Endless) NewBest |= Progress.FinishEndless(Run.DotsCollected);
        }

        void Begin(Level level)
        {
            SaveEndless();
            Level = level;
            Run = new Run(level);
            leftover = 0;
            ShieldsUsed = 0;
            NewBest = false;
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
                    if (Endless) LoadEndless();
                    else Load(Level.number);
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

        /// <summary>The spike that ended the run breaks, or there is some time again. The run goes on from there after a tap.</summary>
        public void UseShield()
        {
            if (!CanUseShield || !Progress.TakeShield()) return;
            int spike = Run.HitSpike;
            Run.UseShield();
            ShieldsUsed++;
            ShieldUsed?.Invoke(spike);
            SetState(GameState.Ready);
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

                if (result == StepResult.Shield)
                {
                    ShieldTaken?.Invoke(Progress.AddShield());
                    continue;
                }

                if (result == StepResult.Bomb)
                {
                    BombTaken?.Invoke();
                    continue;
                }

                if (result == StepResult.Boom)
                {
                    BombExploded?.Invoke();
                    continue;
                }

                if (result == StepResult.Lost)
                {
                    LossesInARow++;
                    // After a shield the same run can go even further, and that is still the new best.
                    SaveEndless();
                    SetState(GameState.Lost);
                    return;
                }

                DotCollected?.Invoke(Run.DotsCollected - 1);
                if (Run.Level != Level)
                {
                    Level = Run.Level;
                    StageChanged?.Invoke();
                }

                if (result != StepResult.Won) continue;
                Progress.Beat(Level.number, Run.Taps, ShieldsUsed > 0);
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
