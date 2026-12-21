using System.Collections.Generic;
using UnityEngine;

namespace DuskDrift
{
    /// <summary>
    /// The whole race as plain data: the road, racers, traffic, hazards, pickups, effects, laps and the
    /// lights-out start. No MonoBehaviour, so it can be stepped and tested outside Unity.
    /// </summary>
    public class RaceWorld
    {
        public enum Phase { Countdown, Racing, Finished }

        /// <summary>How hard bends throw cars outwards (half-widths per second per unit of curve at reference speed).</summary>
        public const float Centrifugal = 0.2f;

        public readonly RoadTrack Track;
        public readonly LevelTheme Theme;
        public readonly List<Racer> Racers = new List<Racer>();
        public readonly List<Racer> Standings = new List<Racer>();
        public readonly List<TrafficCar> Traffic = new List<TrafficCar>();
        public readonly List<Hazard> Hazards = new List<Hazard>();
        /// <summary>Wrecking balls (castle) and bomber planes (beach); see SwingHazards.cs.</summary>
        public SwingHazards Swing;
        public readonly List<Pickup> Pickups = new List<Pickup>();
        public readonly List<RoadWorks> Works = new List<RoadWorks>();
        public readonly List<Particle> Particles = new List<Particle>();
        public readonly List<StylePop> StylePops = new List<StylePop>();
        /// <summary>How many times each kind of style move (NEAR MISS, DRIFT, SMASH, OVERTAKE...) the player pulled off this race.</summary>
        public readonly Dictionary<string, int> StyleCounts = new Dictionary<string, int>();
        /// <summary>1 right after a near miss or skim, fading to 0: the camera kicks and speed lines burst.</summary>
        public float Punch;
        float wallSkim;
        public Racer Player { get; private set; }
        /// <summary>Time trial: a replay car drawn translucent. Not in Racers, so it collides with nothing and is not ranked.</summary>
        public Racer Ghost;
        public bool GhostVisible;

        int laps = 3;
        /// <summary>Laps to win. A point-to-point level is always a single run.</summary>
        public int TotalLaps { get => Track.Open ? 1 : laps; set => laps = value; }
        public float LightsDelay = 0.8f, LightInterval = 0.8f;
        public Phase CurrentPhase { get; private set; }
        public float RaceTime { get; private set; }
        public float StartClock { get; private set; }
        public int LightsLit { get; private set; }
        public float Dt { get; private set; }
        /// <summary>Game-speed factor for the big-jump slow motion (1 = normal). Set by GameBootstrap, which scales the dt it passes to Step; RaceTime counts game time, so lap times are unaffected.</summary>
        public float SlowMo = 1f;
        public float Shake;                   // camera shake, decays
        /// <summary>Tyre marks left by drifting and spinning cars.</summary>
        public readonly List<SkidMark> Skids = new List<SkidMark>();
        /// <summary>1 the moment the player lights the nitro, fading to 0 over a fraction of a second: flash, kick and shake.</summary>
        public float NitroKick;
        bool playerWasBoosting;
        const int MaxSkids = 500;
        public const float SkidLife = 7f;
        public System.Random Rng;
        int finishedCount;
        float holdTime;
        int lastPlayerPlace = -1;
        float particleTimer;

        public RaceWorld(RoadTrack track, LevelTheme theme, int seed)
        {
            Track = track; Theme = theme;
            Rng = new System.Random(seed);
            BuildCourse(seed);
            Swing = new SwingHazards(this, seed);
        }

        float R() => (float)Rng.NextDouble();
        float R(float a, float b) => a + (b - a) * (float)Rng.NextDouble();

        // ======================================================================
        // Course: road works, potholes, pickups, traffic
        // ======================================================================

        void BuildCourse(int seed)
        {
            var t = Track;
            int N = t.Count;
            float L = t.Length;
            var rng = new System.Random(seed * 31 + 5);
            float Rr() => (float)rng.NextDouble();

            // --- Road works: four lane closures on calm stretches, spread round the lap ---
            int zones = 4;
            for (int k = 0; k < zones; k++)
            {
                int from = (int)(N * (0.12f + 0.22f * k)), best = -1;
                float bestScore = 1e9f;
                for (int s = from; s < from + N / 8; s += 5)
                {
                    float m = 0f;
                    for (int i = -60; i < 60; i++) m = Mathf.Max(m, Mathf.Abs(t.Curve[t.Wrap(s + i)]));
                    for (int i = -80; i < 60 + 34; i += 4) if (t.IsTunnel(t.Wrap(s + i))) m += 100f;      // not inside a tunnel
                    if (t.InJumpZone((s + 100) * RoadTrack.SegLen) || s + 100 >= N) m += 100f;          // nor on the jump
                    if (m < bestScore) { bestScore = m; best = s; }
                }
                if (best < 0) continue;
                int len = 34;
                bool left = rng.Next(2) == 0;
                int closed = rng.Next(1, 3);              // one or two lanes
                var w = new RoadWorks
                {
                    StartZ = best * RoadTrack.SegLen,
                    EndZ = (best + len) * RoadTrack.SegLen,
                    LaneMin = left ? 0 : RoadTrack.Lanes - closed,
                    LaneMax = left ? closed - 1 : RoadTrack.Lanes - 1
                };
                Works.Add(w);
                float side = left ? -1f : 1f;
                // Warning signs before the zone, on the closed side
                t.AddScenery(best - 45, new SceneryItem { sprite = LevelKit.RoadWorksSign, offset = side * 1.7f, scale = 1f });
                t.AddScenery(best - 25, new SceneryItem { sprite = left ? LevelKit.MergeRight : LevelKit.MergeLeft, offset = side * 1.7f, scale = 1f });
                // Taper: one barrier per closed lane, staggered, outermost first
                for (int i = 0; i < closed; i++)
                {
                    int lane = left ? i : RoadTrack.Lanes - 1 - i;
                    AddHazard(HazardKind.Barrier, (best + i * 4) * RoadTrack.SegLen, RoadTrack.LaneX(lane), left ? 1 : -1);
                }
                // Cones along the edge of the closure, barrier rows inside it
                float edge = left ? -1f + RoadTrack.LaneWidth * closed + 0.03f : 1f - RoadTrack.LaneWidth * closed - 0.03f;
                for (int s = best + closed * 4; s <= best + len; s += 2)
                    AddHazard(HazardKind.Cone, s * RoadTrack.SegLen + 40f, edge, 0);
                for (int s = best + 12; s < best + len; s += 10)
                    for (int lane = w.LaneMin; lane <= w.LaneMax; lane++)
                        AddHazard(HazardKind.Barrier, s * RoadTrack.SegLen, RoadTrack.LaneX(lane), left ? 1 : -1);
            }

            // --- Coins: short lines that weave between lanes ---
            for (int s = 60; s < N - 30; s += 70 + rng.Next(40))
            {
                int lane = rng.Next(RoadTrack.Lanes);
                int drift = rng.Next(3) - 1;
                for (int k = 0; k < 6; k++)
                {
                    float z = (s + k * 2) * RoadTrack.SegLen;
                    float x = RoadTrack.LaneX(lane) + drift * k * 0.06f;
                    if (Mathf.Abs(x) > 0.85f) break;
                    if (ClosedAt(z, RoadTrack.LaneOf(x)) || t.InJumpZone(z)) break;
                    Pickups.Add(new Pickup { Kind = PickupKind.Coin, Z = z, X = x });
                }
            }
            // --- Item boxes: a row across the open lanes every so often ---
            for (int s = 220; s < N - 40; s += 420 + rng.Next(120))
                for (int lane = 0; lane < RoadTrack.Lanes; lane++)
                {
                    float z = s * RoadTrack.SegLen;
                    if (!ClosedAt(z, lane) && !t.InJumpZone(z)) Pickups.Add(new Pickup { Kind = PickupKind.ItemBox, Z = z, X = RoadTrack.LaneX(lane) });
                }
            // --- Shield orbs: rare, one at a time ---
            for (int s = 400; s < N - 40; s += 650 + rng.Next(200))
            {
                int lane = rng.Next(RoadTrack.Lanes);
                float z = s * RoadTrack.SegLen;
                if (!ClosedAt(z, lane) && !t.InJumpZone(z)) Pickups.Add(new Pickup { Kind = PickupKind.ShieldOrb, Z = z, X = RoadTrack.LaneX(lane) });
            }

            // --- Traffic: slow minivans and box trucks ---
            int cars = N / 115;
            for (int i = 0; i < cars; i++)
            {
                bool truck = Rr() < 0.4f;
                var c = new TrafficCar
                {
                    Kind = truck ? TrafficKind.BoxTruck : TrafficKind.Minivan,
                    Variant = rng.Next(4),
                    Width = truck ? 0.42f : 0.36f,
                    Length = truck ? 950f : 680f,
                    CruiseSpeed = CarSpec.ReferenceSpeed * (truck ? R01(rng, 0.30f, 0.40f) : R01(rng, 0.40f, 0.52f)),
                    LaneTimer = R01(rng, 3f, 12f)
                };
                c.Z = Mathf.Lerp(0.04f, 0.96f, (i + Rr() * 0.6f) / cars) * L;
                if (t.InJumpZone(c.Z)) c.Z = 0.5f * L;
                int lane = rng.Next(RoadTrack.Lanes);
                for (int tries = 0; tries < 5 && ClosedAt(c.Z, lane); tries++) lane = rng.Next(RoadTrack.Lanes);
                c.X = c.TargetX = RoadTrack.LaneX(lane);
                c.Speed = c.CruiseSpeed;
                Traffic.Add(c);
            }
        }

        static float R01(System.Random r, float a, float b) => a + (b - a) * (float)r.NextDouble();

        void AddHazard(HazardKind kind, float z, float x, int dir)
        {
            float w = kind == HazardKind.Pothole ? 0.24f : kind == HazardKind.Cone ? 0.1f : kind == HazardKind.Barrier ? 0.36f : 0.3f;
            Hazards.Add(new Hazard { Kind = kind, Z = Track.WrapZ(z), X = x, Width = w, Dir = dir });
        }

        /// <summary>Is this lane closed by road works at z?</summary>
        public bool ClosedAt(float z, int lane)
        {
            z = Track.WrapZ(z);
            foreach (var w in Works)
                if (z >= w.StartZ - 200f && z <= w.EndZ + 200f && w.Closes(lane)) return true;
            return false;
        }

        // ======================================================================
        // Racers and the start
        // ======================================================================

        public void AddRacer(Racer r, int gridSlot)
        {
            int row = gridSlot / 2, col = gridSlot % 2;
            r.SetSpawn(-350f - row * 650f - col * 220f, col == 0 ? RoadTrack.LaneX(1) : RoadTrack.LaneX(3));
            r.Z = Track.WrapZ(r.Distance);
            Racers.Add(r);
            if (r.IsPlayer) Player = r;
        }

        public void StartRace()
        {
            finishedCount = 0;
            RaceTime = 0f; StartClock = 0f; LightsLit = 0;
            holdTime = R(0.7f, 1.8f);   // nobody can anticipate the start
            CurrentPhase = Phase.Countdown;
            lastPlayerPlace = -1;
            StylePops.Clear(); Particles.Clear(); Skids.Clear(); StyleCounts.Clear(); NitroKick = 0f; playerWasBoosting = false;
            foreach (var r in Racers) { r.ResetToSpawn(); r.InputEnabled = false; r.Z = Track.WrapZ(r.Distance); }
            foreach (var p in Pickups) { p.Active = true; p.Respawn = 0f; }
            Swing?.Reset();
            Hazards.RemoveAll(h => h.Kind == HazardKind.Oil);
            foreach (var h in Hazards) { h.Down = false; h.FlyH = 0f; h.FlyX = 0f; }
            UpdateStandings();
        }

        public float LightsOutAt => LightsDelay + 4f * LightInterval + holdTime;

        // ======================================================================
        // Step
        // ======================================================================

        public void Step(float dt)
        {
            dt = Mathf.Min(dt, 0.05f);
            Dt = dt;
            Shake = Mathf.Max(0f, Shake - dt * 2.5f);
            Punch = Mathf.Max(0f, Punch - dt * 2.2f);
            NitroKick = Mathf.Max(0f, NitroKick - dt * 2.6f);

            bool frozen = CurrentPhase == Phase.Countdown;
            if (frozen)
            {
                StartClock += dt;
                LightsLit = Mathf.Clamp(Mathf.FloorToInt((StartClock - LightsDelay) / LightInterval) + 1, 0, 5);
                if (StartClock >= LightsOutAt)
                {
                    LightsLit = 0;
                    CurrentPhase = Phase.Racing;
                    RaceTime = 0f;
                    frozen = false;
                    foreach (var r in Racers) r.InputEnabled = true;
                }
            }
            else RaceTime += dt;

            StepTraffic(dt);
            foreach (var r in Racers)
            {
                int before = Mathf.FloorToInt(r.Distance / Track.Length);
                r.Step(this, dt, frozen);
                int after = Mathf.FloorToInt(r.Distance / Track.Length);
                if (after > before && after >= 1 && after > r.LapsDone) LapCompleted(r, after);
            }
            if (!frozen)
            {
                RacerCollisions();
                TrafficCollisions(dt);
                HazardsAndPickups(dt);
                Swing?.Step(dt);
                WallSkims(dt);
            }
            if (Player != null)
            {
                if (Player.IsBoosting && !playerWasBoosting && CurrentPhase == Phase.Racing)
                {
                    NitroKick = 1f;
                    Shake = Mathf.Max(Shake, 0.45f);
                    Punch = Mathf.Max(Punch, 0.7f);
                    for (int i = 0; i < 10; i++)
                        Emit(ParticleKind.Spark, Player.Z - Player.Length * 0.5f, Player.X + R(-0.1f, 0.1f), R(20f, 90f),
                            Player.Speed * R(0.2f, 0.6f), R(-0.5f, 0.5f), R(100f, 500f), R(0.25f, 0.5f), R(30f, 60f));
                }
                playerWasBoosting = Player.IsBoosting;
            }
            StepParticles(dt);
            for (int i = StylePops.Count - 1; i >= 0; i--)
            {
                StylePops[i].Age += dt;
                if (StylePops[i].Age > 1.6f) StylePops.RemoveAt(i);
            }
            UpdateStandings();
        }

        void LapCompleted(Racer r, int laps)
        {
            r.LapsDone = laps;
            if (r.Finished) return;
            float lapTime = RaceTime - r.LapStartTime;
            r.LastLapTime = lapTime;
            if (r.BestLapTime < 0f || lapTime < r.BestLapTime) r.BestLapTime = lapTime;
            r.LapStartTime = RaceTime;
            if (r.LapsDone >= TotalLaps)
            {
                r.Finished = true;
                r.FinishTime = RaceTime;
                r.FinishPlace = ++finishedCount;
                if (r.IsPlayer)
                {
                    CurrentPhase = Phase.Finished;
                    if (r.Autopilot != null) r.Input = r.Autopilot;    // cool-down lap on autopilot
                }
            }
        }

        void UpdateStandings()
        {
            Standings.Clear();
            Standings.AddRange(Racers);
            Standings.Sort((a, b) =>
            {
                if (a.Finished && b.Finished) return a.FinishPlace.CompareTo(b.FinishPlace);
                if (a.Finished) return -1;
                if (b.Finished) return 1;
                return b.Distance.CompareTo(a.Distance);
            });
            if (Player != null && CurrentPhase == Phase.Racing)
            {
                int place = PlaceOf(Player);
                if (lastPlayerPlace > 0 && place < lastPlayerPlace) AddStyle("OVERTAKE", 100 * (lastPlayerPlace - place));
                lastPlayerPlace = place;
            }
        }

        public int PlaceOf(Racer r) => Standings.IndexOf(r) + 1;

        public void AddStyle(string text, int points)
        {
            if (text == "NEAR MISS" || text == "CLOSE CALL" || text == "WALL SKIM") Punch = 1f;
            if (points <= 0 || Player == null) return;
            Player.Style += points;
            StyleCounts[text] = (StyleCounts.TryGetValue(text, out var n) ? n : 0) + 1;
            StylePops.Add(new StylePop { Text = text, Points = points });
            if (StylePops.Count > 4) StylePops.RemoveAt(0);
        }

        // ---------------- traffic ----------------

        void StepTraffic(float dt)
        {
            foreach (var c in Traffic)
            {
                c.PlayerTouch += dt;
                c.Spin = Mathf.MoveTowards(c.Spin, 0f, dt * 2f);
                // Nobody parks on the ramp: traffic that reaches it reappears well back, out of sight
                if (Track.InJumpZone(c.Z)) c.Z = Track.WrapZ(Track.Length * 0.08f);
                // Follow slower traffic in the same lane, change lanes now and then, avoid road works
                float want = c.CruiseSpeed;
                foreach (var o in Traffic)
                {
                    if (o == c) continue;
                    float dz = Track.DeltaZ(c.Z, o.Z);
                    if (dz > 0f && dz < 1600f && Mathf.Abs(o.X - c.X) < 0.35f) want = Mathf.Min(want, o.Speed * (dz < 900f ? 0.9f : 1f));
                }
                int lane = RoadTrack.LaneOf(c.TargetX);
                bool blockedAhead = ClosedAt(c.Z + 2500f, lane) || want < c.CruiseSpeed * 0.95f;
                c.LaneTimer -= dt;
                if (blockedAhead || c.LaneTimer <= 0f)
                {
                    int step = Rng.Next(2) == 0 ? -1 : 1;
                    for (int k = 0; k < 2; k++, step = -step)
                    {
                        int nl = lane + step;
                        if (nl < 0 || nl >= RoadTrack.Lanes || ClosedAt(c.Z + 2500f, nl) || ClosedAt(c.Z, nl)) continue;
                        if (!LaneClearForTraffic(c, RoadTrack.LaneX(nl))) continue;
                        c.TargetX = RoadTrack.LaneX(nl);
                        break;
                    }
                    c.LaneTimer = R(6f, 14f);
                }
                c.Speed = Mathf.MoveTowards(c.Speed, want, CarSpec.ReferenceSpeed * 0.15f * dt);
                c.X = Mathf.MoveTowards(c.X, c.TargetX, 0.35f * dt);
                if (Mathf.Abs(c.KnockV) > 0.01f)
                {
                    c.X += c.KnockV * dt;
                    c.KnockV = Mathf.MoveTowards(c.KnockV, 0f, dt * 6f);
                    c.X = Mathf.Clamp(c.X, -1.2f, 1.2f);
                    if (Mathf.Abs(c.KnockV) < 0.05f) c.TargetX = RoadTrack.LaneX(RoadTrack.LaneOf(c.X));
                }
                c.Z = Track.WrapZ(c.Z + c.Speed * dt);
            }
        }

        bool LaneClearForTraffic(TrafficCar c, float x)
        {
            foreach (var o in Traffic)
                if (o != c && Mathf.Abs(o.X - x) < 0.3f && Mathf.Abs(Track.DeltaZ(c.Z, o.Z)) < 1400f) return false;
            return true;
        }

        // ---------------- collisions ----------------

        void RacerCollisions()
        {
            for (int i = 0; i < Racers.Count; i++)
                for (int j = i + 1; j < Racers.Count; j++)
                {
                    var a = Racers[i]; var b = Racers[j];
                    if (Mathf.Abs(a.Air - b.Air) > 150f) continue;     // one is flying over the other
                    float dz = Track.DeltaZ(a.Z, b.Z);                 // > 0: b is ahead of a
                    float lenSum = (a.Length + b.Length) * 0.5f;
                    float dx = b.X - a.X, wSum = a.HalfWidth + b.HalfWidth;
                    if (Mathf.Abs(dz) >= lenSum || Mathf.Abs(dx) >= wSum) continue;

                    float overlapZ = lenSum - Mathf.Abs(dz), overlapX = wSum - Mathf.Abs(dx);
                    float ma = a.Mass, mb = b.Mass;
                    if (overlapX / wSum > overlapZ / lenSum)
                    {
                        // Nose to tail: share momentum, push apart along the road
                        var back = dz > 0f ? a : b; var front = dz > 0f ? b : a;
                        float mBack = back.Mass, mFront = front.Mass;
                        if (back.Speed > front.Speed)
                        {
                            float v = (mBack * back.Speed + mFront * front.Speed) / (mBack + mFront);
                            float diff = back.Speed - front.Speed;
                            back.Speed = v - diff * 0.15f * mFront / (mBack + mFront);
                            front.Speed = v + diff * 0.15f * mBack / (mBack + mFront);
                            float hit = diff / CarSpec.ReferenceSpeed;
                            if (hit > 0.08f) { back.RaiseImpact(hit); front.RaiseImpact(hit); }
                        }
                        back.Distance -= overlapZ * mFront / (mBack + mFront);
                        front.Distance += overlapZ * mBack / (mBack + mFront);
                        back.Z = Track.WrapZ(back.Distance); front.Z = Track.WrapZ(front.Distance);
                    }
                    else
                    {
                        // Side by side: shove apart, the heavier car moves less
                        float s = Mathf.Sign(dx == 0f ? 1f : dx);
                        a.X -= s * overlapX * mb / (ma + mb);
                        b.X += s * overlapX * ma / (ma + mb);
                        a.Speed *= 0.995f; b.Speed *= 0.995f;
                        if (a.IsPlayer || b.IsPlayer) Shake = Mathf.Max(Shake, 0.15f);
                    }
                }
        }

        void TrafficCollisions(float dt)
        {
            foreach (var r in Racers)
                foreach (var c in Traffic)
                {
                    if (r.Air > 150f) continue;
                    float dz = Track.DeltaZ(r.Z, c.Z);            // > 0: the van is ahead of the car
                    float lenSum = (r.Length + c.Length) * 0.5f;
                    float dx = c.X - r.X, wSum = r.HalfWidth + c.Width * 0.5f;

                    // Near misses for the player: passing close without touching
                    if (r.IsPlayer)
                    {
                        bool behind = dz > 0f;
                        if (c.PlayerWasBehind && !behind && Mathf.Abs(dz) < 2000f && c.PlayerTouch > 0.6f &&
                            Mathf.Abs(dx) < wSum + 0.14f && r.Speed > 0.55f * CarSpec.ReferenceSpeed)
                            AddStyle("NEAR MISS", 50);
                        c.PlayerWasBehind = behind;
                    }

                    if (Mathf.Abs(dz) >= lenSum || Mathf.Abs(dx) >= wSum) continue;
                    if (r.IsPlayer) c.PlayerTouch = 0f;
                    float overlapZ = lenSum - Mathf.Abs(dz), overlapX = wSum - Mathf.Abs(dx);

                    if (r.ShieldActive)
                    {
                        // Shield: barge the van out of the way and keep going
                        float s = Mathf.Sign(dx == 0f ? 1f : dx);
                        if (Mathf.Abs(c.KnockV) < 0.5f)
                        {
                            c.KnockV = s * 2.6f; c.Spin = 1f; c.Speed *= 0.8f;
                            r.Speed *= 0.97f;
                            r.RaiseImpact(0.25f);
                            if (r.IsPlayer) { AddStyle("SMASH", 150); Shake = Mathf.Max(Shake, 0.35f); }
                        }
                        continue;
                    }

                    if (overlapX / wSum > overlapZ / lenSum)
                    {
                        if (dz > 0f)
                        {
                            // Rear-ended a slow van: big loss of speed
                            float hit = Mathf.Max(0f, r.Speed - c.Speed) / CarSpec.ReferenceSpeed;
                            r.Speed = Mathf.Min(r.Speed, c.Speed * 0.8f);
                            r.Distance -= overlapZ + 10f;
                            c.Spin = Mathf.Max(c.Spin, 0.4f);
                            if (hit > 0.05f)
                            {
                                r.RaiseImpact(0.4f + hit);
                                Sparks(r, 0f);
                                if (r.IsPlayer) Shake = Mathf.Max(Shake, 0.5f + hit * 0.5f);
                            }
                        }
                        else
                        {
                            // The van ran into a stopped or reversing car: nudge it forwards
                            r.Speed = Mathf.Max(r.Speed, c.Speed);
                            r.Distance += overlapZ;
                        }
                        r.Z = Track.WrapZ(r.Distance);
                    }
                    else
                    {
                        float s = Mathf.Sign(dx == 0f ? 1f : dx);
                        r.X -= s * overlapX;
                        r.Speed *= 1f - 0.8f * dt;
                        if (r.IsPlayer) Shake = Mathf.Max(Shake, 0.2f);
                    }
                }
        }

        /// <summary>Riding right along the wall at speed without touching it scores when you peel away.</summary>
        void WallSkims(float dt)
        {
            var p = Player;
            if (p == null || p.Finished) { wallSkim = 0f; return; }
            float gap = RoadView.WallOffset - p.HalfWidth - Mathf.Abs(p.X);
            bool close = gap < 0.09f && gap > 0.004f && p.Speed > 0.55f * CarSpec.ReferenceSpeed;
            if (p.WallScrape > 0f) { wallSkim = 0f; return; }
            if (close) { wallSkim += dt; return; }
            if (wallSkim > 0.35f) AddStyle("WALL SKIM", 40 + 10 * Mathf.RoundToInt(12f * Mathf.Min(wallSkim, 2f)));
            wallSkim = 0f;
        }

        void HazardsAndPickups(float dt)
        {
            // Knocked-over cones and barriers tumble, then pop back up after a while
            for (int i = Hazards.Count - 1; i >= 0; i--)
            {
                var h = Hazards[i];
                if (h.Kind == HazardKind.Oil && h.Life >= 0f)
                {
                    h.Life -= dt;
                    if (h.Life <= 0f) { Hazards.RemoveAt(i); continue; }
                }
                if (h.SkimCooldown > 0f) h.SkimCooldown -= dt;
                if (!h.Down) continue;
                h.DownTime += dt;
                h.FlyVH -= 2600f * dt;
                h.FlyH = Mathf.Max(0f, h.FlyH + h.FlyVH * dt);
                h.FlyX += h.FlyVX * dt;
                if (h.FlyH <= 0f) h.FlyVX = Mathf.MoveTowards(h.FlyVX, 0f, dt * 3f);
                if (h.DownTime > 12f) { h.Down = false; h.FlyX = 0f; h.FlyH = 0f; }
            }

            foreach (var r in Racers)
            {
                if (r.Air > 150f) continue;
                foreach (var h in Hazards)
                {
                    if (h.Down) continue;
                    float dz = Track.DeltaZ(r.Z, h.Z);
                    float reach = h.Kind == HazardKind.Barrier ? r.Length * 0.5f + 40f : r.Length * 0.4f;
                    if (Mathf.Abs(dz) > reach) continue;
                    float gap = Mathf.Abs(h.X - r.X) - (r.HalfWidth + h.Width * 0.5f);
                    if (gap > 0f)
                    {
                        // Threading past a road-works barrier or cone by a whisker
                        if (r.IsPlayer && gap < 0.1f && h.SkimCooldown <= 0f && h.Kind != HazardKind.Pothole && h.Kind != HazardKind.Oil &&
                            r.Speed > 0.5f * CarSpec.ReferenceSpeed && Mathf.Abs(dz) < 60f)
                        {
                            h.SkimCooldown = 3f;
                            AddStyle("CLOSE CALL", h.Kind == HazardKind.Barrier ? 60 : 30);
                        }
                        continue;
                    }
                    HitHazard(r, h, dz);
                }
                foreach (var p in Pickups)
                {
                    if (!p.Active) continue;
                    if (Mathf.Abs(Track.DeltaZ(r.Z, p.Z)) > 220f || Mathf.Abs(p.X - r.X) > r.HalfWidth + 0.1f) continue;
                    Collect(r, p);
                }
            }
            foreach (var p in Pickups)
                if (!p.Active && (p.Respawn -= dt) <= 0f) p.Active = true;
        }

        void HitHazard(Racer r, Hazard h, float dz)
        {
            float refV = CarSpec.ReferenceSpeed;
            switch (h.Kind)
            {
                case HazardKind.Pothole:
                    if (r.HazardCooldown > 0f || r.ShieldActive) return;
                    r.Speed *= 1f - 0.2f * r.Spec.BumpFeel;
                    r.BumpTime = 0.35f;
                    r.HazardCooldown = 0.4f;
                    r.RaiseImpact(0.3f * r.Spec.BumpFeel + 0.1f);
                    if (r.IsPlayer) Shake = Mathf.Max(Shake, 0.35f * r.Spec.BumpFeel + 0.1f);
                    break;
                case HazardKind.Cone:
                    Knock(h, r, 0.6f);
                    if (!r.ShieldActive) r.Speed *= 0.94f;
                    if (r.IsPlayer) Shake = Mathf.Max(Shake, 0.12f);
                    break;
                case HazardKind.Barrier:
                    Knock(h, r, 1f);
                    if (r.ShieldActive) { r.Speed *= 0.95f; if (r.IsPlayer) AddStyle("SMASH", 100); break; }
                    float hit = Mathf.Max(0f, r.Speed) / refV;
                    r.Speed *= 0.4f;
                    r.RaiseImpact(0.5f + hit * 0.5f);
                    Sparks(r, 0f);
                    if (r.IsPlayer) Shake = Mathf.Max(Shake, 0.6f);
                    break;
                case HazardKind.Oil:
                    if (h.Owner == r || r.ShieldActive || r.SpinTime > 0f || r.HazardCooldown > 0f) return;
                    r.SpinTime = 1.1f;
                    r.OilHits++;
                    r.Speed *= 0.75f;
                    r.HazardCooldown = 1.5f;
                    if (r.Drifting) { r.Drifting = false; r.DriftTime = 0f; }
                    break;
            }
        }

        void Knock(Hazard h, Racer r, float strength)
        {
            h.Down = true; h.DownTime = 0f;
            h.FlyVX = (h.X >= r.X ? 1f : -1f) * R(0.8f, 1.6f) * strength;
            h.FlyVH = R(700f, 1100f) * strength;
            h.FlyH = 1f;
        }

        void Collect(Racer r, Pickup p)
        {
            p.Active = false;
            switch (p.Kind)
            {
                case PickupKind.Coin:
                    p.Respawn = 8f;
                    r.Coins++;
                    r.Boost01 = Mathf.Min(1f, r.Boost01 + 0.04f);
                    if (r.IsPlayer) r.Style += 10;
                    break;
                case PickupKind.ItemBox:
                    p.Respawn = 5f;
                    if (r.Held == PowerUp.None)
                    {
                        // Cars further back get the stronger items
                        float back = (PlaceOf(r) - 1f) / Mathf.Max(1f, Racers.Count - 1f);
                        float roll = R() + back * 0.35f;
                        r.Held = roll < 0.4f ? PowerUp.OilDrop : (roll < 0.85f ? PowerUp.Turbo : PowerUp.Refill);
                    }
                    break;
                case PickupKind.ShieldOrb:
                    p.Respawn = 12f;
                    r.ShieldCharge01 = 1f;
                    break;
            }
        }

        public void DropOil(Racer r)
        {
            Hazards.Add(new Hazard
            {
                Kind = HazardKind.Oil, Z = Track.WrapZ(r.Z - r.Length), X = r.X, Width = 0.3f, Life = 25f, Owner = r
            });
        }

        // ---------------- the big jump ----------------

        public void TookOff(Racer r)
        {
            if (r.IsPlayer) Shake = Mathf.Max(Shake, 0.25f);
        }

        public void Landed(Racer r, float impact, float airTime)
        {
            if (r.IsPlayer)
            {
                Shake = Mathf.Max(Shake, 0.35f + 0.5f * impact);
                AddStyle("BIG AIR", Mathf.RoundToInt(airTime * 400f / 10f) * 10);
            }
            if (impact > 0.2f) r.RaiseImpact(impact * 0.8f);
            if (Player != null && Mathf.Abs(Track.DeltaZ(Player.Z, r.Z)) < 14000f)
                for (int i = 0; i < 14; i++)
                {
                    float side = i % 2 == 0 ? -1f : 1f;
                    Emit(ParticleKind.Dust, r.Z, r.X + side * r.HalfWidth * R(0.6f, 1.1f), R(10f, 60f),
                        r.Speed * R(0.2f, 0.5f), side * R(0.3f, 0.9f), R(200f, 900f), R(0.6f, 1.1f), R(120f, 240f));
                }
        }

        // ---------------- particles ----------------

        public void Sparks(Racer r, float side)
        {
            if (Player == null || Mathf.Abs(Track.DeltaZ(Player.Z, r.Z)) > 12000f) return;
            for (int i = 0; i < 10; i++)
                Emit(ParticleKind.Spark, r.Z + r.Length * 0.3f, r.X + side * r.HalfWidth, R(40f, 160f),
                    r.Speed * R(0.6f, 0.9f), -side * R(0.2f, 0.8f) + R(-0.4f, 0.4f), R(400f, 1200f), R(0.3f, 0.6f), R(30f, 60f));
        }

        void Emit(ParticleKind k, float z, float x, float h, float vz, float vx, float vh, float life, float size)
        {
            if (Particles.Count > 400) return;
            Particles.Add(new Particle { Kind = k, Z = z, X = x, H = h, VZ = vz, VX = vx, VH = vh, Life = life, MaxLife = life, Size = size });
        }

        void StepParticles(float dt)
        {
            particleTimer += dt;
            if (particleTimer >= 0.03f)
            {
                particleTimer = 0f;
                foreach (var r in Racers)
                {
                    if (Player != null && Mathf.Abs(Track.DeltaZ(Player.Z, r.Z)) > 9000f) continue;
                    float sp = r.Speed / CarSpec.ReferenceSpeed;
                    if ((r.Drifting || r.SpinTime > 0f) && sp > 0.2f && !r.OffRoad && !r.Airborne)
                        for (int s = -1; s <= 1; s += 2)
                        {
                            if (Skids.Count >= MaxSkids) Skids.RemoveAt(0);
                            Skids.Add(new SkidMark { Z = Track.WrapZ(r.Z - r.Length * 0.4f), X = r.X + s * r.HalfWidth * 0.7f, Length = Mathf.Max(60f, r.Speed * 0.05f), Width = 42f });
                        }
                    bool smoke = (r.Drifting || r.SpinTime > 0f) && sp > 0.2f;
                    bool dust = r.OffRoad && sp > 0.15f;
                    bool spin = CurrentPhase == Phase.Racing && RaceTime < 0.6f && r.LastInput.Throttle > 0.5f;
                    if (!smoke && !dust && !spin) continue;
                    for (int s = -1; s <= 1; s += 2)
                        Emit(dust ? ParticleKind.Dust : ParticleKind.Smoke, r.Z - r.Length * 0.4f, r.X + s * r.HalfWidth * 0.7f, 10f,
                            r.Speed * R(0.5f, 0.75f), s * R(0.05f, 0.25f), R(80f, 220f), R(0.45f, 0.8f), R(90f, 150f));
                }
            }
            for (int i = Skids.Count - 1; i >= 0; i--)
            {
                Skids[i].Age += dt;
                if (Skids[i].Age > SkidLife) Skids.RemoveAt(i);
            }
            for (int i = Particles.Count - 1; i >= 0; i--)
            {
                var p = Particles[i];
                p.Life -= dt;
                if (p.Life <= 0f) { Particles.RemoveAt(i); continue; }
                p.Z = Track.WrapZ(p.Z + p.VZ * dt);
                p.X += p.VX * dt;
                p.H = Mathf.Max(0f, p.H + p.VH * dt);
                if (p.Kind == ParticleKind.Spark) p.VH -= 2600f * dt;
                else { p.Size += dt * 260f; p.VZ *= 1f - 1.5f * dt; }
            }
        }
    }
}
