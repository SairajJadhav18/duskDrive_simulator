using UnityEngine;

namespace DuskDrift
{
    /// <summary>
    /// Time-trial bookkeeping, no MonoBehaviour: records the player's run while it happens, replays the best saved
    /// run on a translucent ghost car, works out the live gap to the ghost, and saves a new best when the run finishes.
    /// Call Tick once per frame after RaceWorld.Step.
    /// </summary>
    public class TimeTrialState
    {
        public readonly RaceWorld World;
        public readonly LevelId Level;
        public readonly CarModel Car;
        public readonly string Path;

        /// <summary>The ghost car. Lives in World.Ghost, not in World.Racers, so nothing collides with it.</summary>
        public readonly Racer Ghost;
        /// <summary>The best run so far (what the ghost replays), or null on a first visit.</summary>
        public GhostRun Best { get; private set; }
        /// <summary>The run being driven now.</summary>
        public GhostRun Current { get; private set; }
        /// <summary>The best time before this run, or -1. Set once the run finishes.</summary>
        public float PreviousBest { get; private set; } = -1f;
        public bool NewRecord { get; private set; }
        public bool HasDelta { get; private set; }
        /// <summary>Seconds ahead (negative) or behind (positive) the ghost at the player's current spot.</summary>
        public float Delta { get; private set; }

        bool saved;
        int lapsLogged;

        public TimeTrialState(RaceWorld world, LevelId level, CarModel car, string artId, CarSpec spec)
        {
            World = world; Level = level; Car = car;
            Path = GhostRun.PathFor(level, car, world.TotalLaps);
            Best = GhostRun.Load(Path);
            if (Best != null && Best.Laps != world.TotalLaps) Best = null;
            Ghost = new Racer { Name = "GHOST", ArtId = artId, Spec = spec, Color = new Color(0.6f, 0.9f, 1f) };
            world.Ghost = Ghost;
            world.GhostVisible = Best != null;
            Current = new GhostRun { Laps = world.TotalLaps };
            if (Best != null) Best.Apply(0f, Ghost, world.Track);
        }

        public float BestTime => Best != null ? Best.FinishTime : -1f;

        public void Tick()
        {
            var p = World.Player;
            if (p == null) return;

            switch (World.CurrentPhase)
            {
                case RaceWorld.Phase.Countdown:
                    // (Re)starting: throw away the half-driven run and put the ghost back on the grid
                    Current = new GhostRun { Laps = World.TotalLaps };
                    saved = false; NewRecord = false; HasDelta = false; lapsLogged = 0; PreviousBest = -1f;
                    break;

                case RaceWorld.Phase.Racing:
                    for (int guard = 0; guard < 8 && Current.Count / GhostRun.Hz <= World.RaceTime; guard++) Current.Add(p);
                    LogLaps(p);
                    if (Best != null)
                    {
                        float t = Best.TimeAtDistance(p.Distance);
                        HasDelta = t >= 0f;
                        if (HasDelta) Delta = World.RaceTime - t;
                    }
                    break;

                case RaceWorld.Phase.Finished:
                    LogLaps(p);
                    if (!saved && p.Finished)
                    {
                        saved = true;
                        Current.FinishTime = p.FinishTime;
                        Current.Add(p);
                        if (Best == null || p.FinishTime < Best.FinishTime - 0.001f)
                        {
                            PreviousBest = Best != null ? Best.FinishTime : -1f;
                            NewRecord = true;
                            Current.Save(Path);
                            Best = Current;
                        }
                        else PreviousBest = Best.FinishTime;
                    }
                    break;
            }

            // The ghost replays the saved best; once the player has just beaten it, it steps aside
            bool show = false;
            if (Best != null && !(World.CurrentPhase == RaceWorld.Phase.Finished && NewRecord))
            {
                float t = World.CurrentPhase == RaceWorld.Phase.Countdown ? 0f : World.RaceTime;
                show = Best.Apply(t, Ghost, World.Track);
            }
            World.GhostVisible = show;
        }

        void LogLaps(Racer p)
        {
            while (lapsLogged < p.LapsDone && Current.LapTimes.Count < p.LapsDone)
            {
                // LastLapTime is the most recent lap; with several laps finishing in one frame (never in practice) it is all we have
                Current.LapTimes.Add(p.LastLapTime);
                lapsLogged++;
            }
        }
    }
}
