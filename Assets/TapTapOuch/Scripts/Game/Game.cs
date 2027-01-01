using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace TapTapOuch
{
    public enum GameState { Ready, Playing, Lost, Won }

    /// <summary>Runs one level at a time and is the only owner of the game state. The ring and the texts listen to it.</summary>
    public sealed class Game : MonoBehaviour
    {
        // After losing or winning, ignore taps for a moment so a late tap doesn't skip the result.
        const float ResultPause = 0.38f;

        // A stuck player can skip the level after this many losses. Later this is where an ad could go.
        const int LossesToSkip = 4;

        float stateTime;
        double leftover;

        public GameState State { get; private set; }
        public Run Run { get; private set; }

        /// <summary>The level as it is now. In endless mode this is the stage.</summary>
        public Level Level { get; private set; }

        public bool Endless => Level.endless;

        /// <summary>The day of the daily level that is played now, or 0 for all other levels.</summary>
        public int Day { get; private set; }

        public bool Daily => Day > 0;
        public int LossesInARow { get; private set; }

        /// <summary>True after an endless run that went further than ever before.</summary>
        public bool NewBest { get; private set; }

        /// <summary>The star is still possible, or already won.</summary>
        public bool StarPossible => Run.Taps <= Level.goal;

        /// <summary>Which look belongs here, counted from 1.</summary>
        public int World => Endless ? Run.DotsCollected / TapTapOuch.Endless.StageDots + 1 : Daily ? TapTapOuch.Daily.WorldOf(Day) : Levels.WorldOf(Level.number);

        /// <summary>True while the main screen covers the game.</summary>
        public bool Paused { get; set; }

        /// <summary>Time passed since the last fixed step, to draw smooth movement between steps.</summary>
        public double Leftover => leftover;

        /// <summary>Only the newest level. From an old one the player can go anywhere.</summary>
        public bool CanSkip => State == GameState.Lost && !Endless && !Daily && LossesInARow >= LossesToSkip && Level.number == Progress.Latest && Level.number < Levels.Count;

        /// <summary>The player won a level, but the star is still missing.</summary>
        public bool MissedStar => State == GameState.Won && !Daily && !StarPossible;

        public event Action LevelLoaded;
        public event Action<GameState> StateChanged;
        public event Action Tapped;

        /// <summary>The number of the dot that was just collected.</summary>
        public event Action<int> DotCollected;

        /// <summary>The number of the spike that the gold dot just took away.</summary>
        public event Action<int> GoldTaken;

        /// <summary>The number of the spike that the last tap only just got away from.</summary>
        public event Action<int> CloseCall;

        /// <summary>The player took the bomb in time.</summary>
        public event Action BombTaken;

        /// <summary>The bomb blew up and left its spikes.</summary>
        public event Action BombExploded;

        /// <summary>Endless mode goes on with something new.</summary>
        public event Action StageChanged;

        void Awake()
        {
            // Smooth on fast screens without asking old phones for more than they can do. A browser knows best by itself.
            Application.targetFrameRate = Site.Now.InBrowser ? -1 : Mathf.Clamp(Mathf.RoundToInt((float)Screen.currentResolution.refreshRateRatio.value), 60, 120);
        }

        void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.spaceKey.wasPressedThisFrame) Press();
            Advance(Time.deltaTime);
        }

        void OnApplicationPause(bool paused)
        {
            if (paused) WaitForTap();
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused && Site.Now.InBrowser) WaitForTap();
        }

        // Coming back in the middle of a run would be an unfair loss, so the run waits for a tap.
        void WaitForTap()
        {
            if (State != GameState.Playing) return;
            SaveEndless();
            SetState(GameState.Ready);
        }

        public void Load(int number)
        {
            if (Level == null || Daily || Level.number != number) LossesInARow = 0;
            Begin(Levels.Get(number));
        }

        /// <summary>Starts endless mode. The dots are somewhere else every time.</summary>
        public void LoadEndless() => Begin(TapTapOuch.Endless.Stage(0, UnityEngine.Random.Range(1, int.MaxValue)));

        /// <summary>Starts the level of today. It stays the same until the player leaves it, also after midnight.</summary>
        public void LoadDaily()
        {
            LossesInARow = 0;
            BeginDaily(TapTapOuch.Daily.Today);
        }

        void BeginDaily(int day) => Begin(TapTapOuch.Daily.Get(day), day);

        /// <summary>The same level again, and it starts at once.</summary>
        public void Again()
        {
            if (Endless) LoadEndless();
            else if (Daily) BeginDaily(Day);
            else Load(Level.number);
            SetState(GameState.Playing);
        }

        // The best run counts too when the player leaves before it is over.
        void SaveEndless()
        {
            if (Level != null && Endless) NewBest |= Progress.FinishEndless(Run.DotsCollected);
        }

        void Begin(Level level, int day = 0)
        {
            SaveEndless();
            Level = level;
            Day = day;
            Run = new Run(level);
            leftover = 0;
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
                    Again();
                    break;
                case GameState.Won:
                    if (stateTime < ResultPause) return;
                    if (Daily) BeginDaily(Day);
                    else Load(Progress.After(Level.number));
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
                    SaveEndless();
                    if (Daily) Progress.FinishDaily(Day, false);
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
                if (Daily) Progress.FinishDaily(Day, true);
                else Progress.Beat(Level.number, Run.Taps);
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
