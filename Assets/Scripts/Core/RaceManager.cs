using System.Collections.Generic;
using UnityEngine;

namespace DuskDrift
{
    /// <summary>Countdown, race clock, lap times, standings, finish, pause and instant restart.</summary>
    public class RaceManager : MonoBehaviour
    {
        public enum State { Countdown, Racing, Finished }

        public static RaceManager Instance { get; private set; }

        public int totalLaps = 3;

        [Header("Lights-out start")]
        public float lightsDelay = 0.8f;
        public float lightInterval = 0.8f;
        public Vector2 holdRange = new Vector2(0.7f, 1.8f);

        public State CurrentState { get; private set; }
        public float RaceTime { get; private set; }
        /// <summary>Seconds since the start sequence began.</summary>
        public float StartClock { get; private set; }
        /// <summary>How many of the five start lights are on (0 to 5).</summary>
        public int LightsLit { get; private set; }
        /// <summary>Seconds since the lights went out. Negative until they do.</summary>
        public float SinceLightsOut => CurrentState == State.Countdown ? -1f : RaceTime;
        float holdTime;
        public bool Paused { get; private set; }
        public RacerProgress Player { get; private set; }
        public readonly List<RacerProgress> Racers = new List<RacerProgress>();
        public readonly List<RacerProgress> Standings = new List<RacerProgress>();
        public float BestLapRecord { get; private set; } = -1f;

        string bestLapKey = "DuskDrift.BestLap";
        int finishedCount;

        void Awake()
        {
            Instance = this;
            BestLapRecord = PlayerPrefs.GetFloat(bestLapKey, -1f);
        }

        /// <summary>Best laps are saved per level.</summary>
        public void SetLevelKey(string key)
        {
            bestLapKey = "DuskDrift.BestLap." + key;
            BestLapRecord = PlayerPrefs.GetFloat(bestLapKey, -1f);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Time.timeScale = 1f;
        }

        public void Register(RacerProgress r)
        {
            Racers.Add(r);
            if (r.IsPlayer) Player = r;
        }

        public void StartRace()
        {
            finishedCount = 0;
            RaceTime = 0f;
            StartClock = 0f;
            LightsLit = 0;
            holdTime = Random.Range(holdRange.x, holdRange.y);   // nobody can anticipate the start
            CurrentState = State.Countdown;
            foreach (var r in Racers) r.car.InputEnabled = false;
        }

        public void Restart()
        {
            SetPaused(false);
            foreach (var r in Racers) r.ResetToSpawn();
            foreach (var p in FindObjectsByType<Pickup>(FindObjectsSortMode.None)) p.ResetPickup();
            StartRace();
        }

        void SetPaused(bool p)
        {
            Paused = p;
            Time.timeScale = p ? 0f : 1f;
        }

        void Update()
        {
            if (GameInput.RestartPressed()) { Restart(); return; }
            if (GameInput.PausePressed()) SetPaused(!Paused);
            if (Paused) return;

            if (CurrentState == State.Countdown)
            {
                StartClock += Time.deltaTime;
                LightsLit = Mathf.Clamp(Mathf.FloorToInt((StartClock - lightsDelay) / lightInterval) + 1, 0, 5);
                float lightsOutAt = lightsDelay + 4f * lightInterval + holdTime;
                if (StartClock >= lightsOutAt)
                {
                    LightsLit = 0;
                    CurrentState = State.Racing;
                    RaceTime = 0f;
                    foreach (var r in Racers) r.car.InputEnabled = true;
                }
            }
            else
            {
                RaceTime += Time.deltaTime;
            }

            Standings.Clear();
            Standings.AddRange(Racers);
            Standings.Sort((a, b) =>
            {
                if (a.Finished && b.Finished) return a.FinishPlace.CompareTo(b.FinishPlace);
                if (a.Finished) return -1;
                if (b.Finished) return 1;
                return b.TotalSamples.CompareTo(a.TotalSamples);
            });
        }

        public int PlaceOf(RacerProgress r) => Standings.IndexOf(r) + 1;

        /// <summary>Called by RacerProgress the first time a car reaches a new lap.</summary>
        public void OnLineCrossed(RacerProgress r)
        {
            if (CurrentState == State.Countdown || r.Finished) return;

            if (r.Lap > 1)
            {
                float lapTime = RaceTime - r.LapStartTime;
                r.LastLapTime = lapTime;
                if (r.BestLapTime < 0f || lapTime < r.BestLapTime) r.BestLapTime = lapTime;
                if (r.IsPlayer && (BestLapRecord < 0f || lapTime < BestLapRecord))
                {
                    BestLapRecord = lapTime;
                    PlayerPrefs.SetFloat(bestLapKey, lapTime);
                    PlayerPrefs.Save();
                }
            }
            r.LapStartTime = RaceTime;

            if (r.Lap > totalLaps)
            {
                r.Finished = true;
                r.FinishTime = RaceTime;
                r.FinishPlace = ++finishedCount;
                if (r.IsPlayer)
                {
                    CurrentState = State.Finished;
                    if (r.autopilot != null) r.car.input = r.autopilot;   // cool-down lap on autopilot
                }
            }
        }

        public static string FormatTime(float t)
        {
            if (t < 0f) return "--:--.--";
            int m = (int)(t / 60f);
            return $"{m}:{t - m * 60f:00.00}";
        }
    }
}
