using System.Collections.Generic;
using UnityEngine;

namespace DuskDrift
{
    /// <summary>A wrecking ball on a chain, hung from a gantry across the road. It swings from side to side.</summary>
    public class WreckingBall
    {
        public float Z;
        public float Phase;                       // where in the swing it starts, radians
        public float Angle;                       // current chain angle from vertical, radians (+ = towards +X)
        public float X;                           // ball centre across the road, in road half-widths
        public float Height;                      // ball centre height above the road, world units
        public bool Dangerous;                    // low enough to hit a car
        public float PrevAngle;
    }

    public enum BombState { Falling, Blast, Crater }

    /// <summary>A bomb dropped by a bomber: it falls, bursts, then leaves a smouldering crater.</summary>
    public class Bomb
    {
        public float Z, X;
        public BombState State;
        public float Age;                         // seconds in the current state
        public float Smoke;                       // timer for crater smoke
    }

    /// <summary>A stretch of road a bomber plane flies across and bombs when the leading car gets close.</summary>
    public class BombRun
    {
        public float Z;
        public bool Armed = true;                 // can trigger again (the player has passed it since the last run)
        public bool Active;
        public float T;                           // seconds since the plane appeared
        public float PlaneX, Dir;                 // plane across the road in half-widths, and its heading (+1 / -1)
        public float DropTimer;
    }

    /// <summary>
    /// Swinging hazards for the race: wrecking balls over the road on the castle level, and bomber planes on the
    /// beach level. Everything is plain data stepped by the race world, with no physics components. Each hazard shows
    /// a warning first: the ball's shadow sweeps the road, and a bomb's red target blinks where it will land.
    /// </summary>
    public class SwingHazards
    {
        public const float BallPivotHeight = 1150f;
        public const float BallChain = 1000f;
        public const float BallRadius = 140f;
        public const float SwingAmplitude = 1.0f;     // radians
        public const float SwingPeriod = 2.5f;        // seconds
        const float LethalHeight = 390f;              // ball centre below this height hits cars

        public const float PlaneHeight = 1350f;
        public const float PlaneSpeed = 1.8f;         // half-widths per second across the road
        public const float FallTime = 1.0f;
        public const float BlastTime = 0.6f;
        public const float CraterTime = 4f;
        const float BlastRadius = 0.30f, CraterRadius = 0.20f;
        const float ArriveEta = 2.6f;                 // the plane shows up when the leader is this many seconds away

        public readonly List<WreckingBall> Balls = new List<WreckingBall>();
        public readonly List<BombRun> Runs = new List<BombRun>();
        public readonly List<Bomb> Bombs = new List<Bomb>();
        public float Clock;

        readonly RaceWorld world;
        readonly System.Random rng;

        public bool Any => Balls.Count > 0 || Runs.Count > 0;

        public SwingHazards(RaceWorld w, int seed)
        {
            world = w;
            rng = new System.Random(seed * 13 + 7);
            var t = w.Track;
            int N = t.Count;
            switch (w.Theme.id)
            {
                case LevelId.Castle:
                    // A gantry every so often on stretches clear of the tunnel, the jump and the road works
                    for (int s = 260; s < N - 320; s += 330 + rng.Next(0, 90))
                        if (Clear(s, 60)) Balls.Add(new WreckingBall { Z = s * RoadTrack.SegLen, Phase = (float)rng.NextDouble() * 6.28f });
                    break;
                case LevelId.Beach:
                    for (int k = 0; k < 6; k++)
                    {
                        int s = (int)(N * (0.09f + 0.155f * k)) + rng.Next(0, 30);
                        if (Clear(s, 70)) Runs.Add(new BombRun { Z = s * RoadTrack.SegLen });
                    }
                    break;
            }
            Step(0f);
        }

        bool Clear(int seg, int margin)
        {
            var t = world.Track;
            for (int i = -margin; i <= margin; i += 5)
                if (t.IsTunnel(t.Wrap(seg + i))) return false;
            if (t.HasJump && (seg + margin) * RoadTrack.SegLen >= t.JumpZoneStart - 40f * RoadTrack.SegLen) return false;
            float z = seg * RoadTrack.SegLen;
            foreach (var w in world.Works)
                if (z > w.StartZ - margin * RoadTrack.SegLen && z < w.EndZ + margin * RoadTrack.SegLen) return false;
            return true;
        }

        public void Reset()
        {
            Clock = 0f;
            Bombs.Clear();
            foreach (var r in Runs) { r.Armed = true; r.Active = false; r.T = 0f; }
            Step(0f);
        }

        public void Step(float dt)
        {
            Clock += dt;
            StepBalls();
            if (dt <= 0f) return;
            StepRuns(dt);
            StepBombs(dt);
            if (world.CurrentPhase == RaceWorld.Phase.Racing) HitRacers();
        }

        // ---------------- wrecking balls ----------------

        void StepBalls()
        {
            foreach (var b in Balls)
            {
                b.PrevAngle = b.Angle;
                b.Angle = SwingAmplitude * Mathf.Sin(Clock * Mathf.PI * 2f / SwingPeriod + b.Phase);
                b.X = Mathf.Sin(b.Angle) * BallChain / RoadTrack.HalfWidth;
                b.Height = BallPivotHeight - BallChain * Mathf.Cos(b.Angle);
                b.Dangerous = b.Height < LethalHeight;
            }
        }

        // ---------------- bomber planes ----------------

        void StepRuns(float dt)
        {
            var p = world.Player;
            if (p == null) return;
            foreach (var run in Runs)
            {
                float ahead = world.Track.DeltaZ(p.Z, run.Z);
                if (!run.Active)
                {
                    if (!run.Armed) { if (ahead < -3000f) run.Armed = true; continue; }
                    float eta = ahead / Mathf.Max(p.Speed, CarSpec.ReferenceSpeed * 0.4f);
                    if (ahead > 0f && eta < ArriveEta && world.CurrentPhase == RaceWorld.Phase.Racing)
                    {
                        run.Active = true; run.Armed = false; run.T = 0f;
                        run.Dir = rng.Next(2) == 0 ? 1f : -1f;
                        run.PlaneX = -run.Dir * 2.4f;
                        run.DropTimer = 0.35f;
                    }
                    continue;
                }
                run.T += dt;
                run.PlaneX += run.Dir * PlaneSpeed * dt;
                run.DropTimer -= dt;
                if (run.DropTimer <= 0f && Mathf.Abs(run.PlaneX) < 1.2f)
                {
                    run.DropTimer = 0.42f + (float)rng.NextDouble() * 0.2f;
                    Bombs.Add(new Bomb { Z = run.Z + ((float)rng.NextDouble() - 0.5f) * 500f, X = run.PlaneX });
                }
                if (Mathf.Abs(run.PlaneX) > 2.6f && run.T > 1f) run.Active = false;
            }
        }

        void StepBombs(float dt)
        {
            for (int i = Bombs.Count - 1; i >= 0; i--)
            {
                var b = Bombs[i];
                b.Age += dt;
                switch (b.State)
                {
                    case BombState.Falling:
                        if (b.Age >= FallTime) { b.State = BombState.Blast; b.Age = 0f; Burst(b); }
                        break;
                    case BombState.Blast:
                        if (b.Age >= BlastTime) { b.State = BombState.Crater; b.Age = 0f; }
                        break;
                    case BombState.Crater:
                        b.Smoke -= dt;
                        if (b.Smoke <= 0f && NearPlayer(b.Z, 14000f))
                        {
                            b.Smoke = 0.18f;
                            Emit(ParticleKind.Smoke, b.Z, b.X + ((float)rng.NextDouble() - 0.5f) * 0.2f, 60f, 0f, 0f, 500f, 1.1f, 220f);
                        }
                        if (b.Age >= CraterTime) Bombs.RemoveAt(i);
                        break;
                }
            }
        }

        bool NearPlayer(float z, float range) => world.Player != null && Mathf.Abs(world.Track.DeltaZ(world.Player.Z, z)) < range;

        void Emit(ParticleKind k, float z, float x, float h, float vz, float vx, float vh, float life, float size)
        {
            if (world.Particles.Count > 400) return;
            world.Particles.Add(new Particle { Kind = k, Z = z, X = x, H = h, VZ = vz, VX = vx, VH = vh, Life = life, MaxLife = life, Size = size });
        }

        void Burst(Bomb b)
        {
            if (!NearPlayer(b.Z, 20000f)) return;
            for (int i = 0; i < 14; i++)
            {
                float a = (float)rng.NextDouble() * 6.28f;
                Emit(ParticleKind.Spark, b.Z, b.X, 80f, Mathf.Cos(a) * 9000f, Mathf.Sin(a) * 1.4f, 1500f + (float)rng.NextDouble() * 1500f, 0.5f, 50f);
            }
            for (int i = 0; i < 6; i++)
                Emit(ParticleKind.Smoke, b.Z, b.X + ((float)rng.NextDouble() - 0.5f) * 0.4f, 100f, 0f, 0f, 700f, 1.3f, 300f);
            if (NearPlayer(b.Z, 9000f)) world.Shake = Mathf.Max(world.Shake, 0.5f);
            GameAudio.Play(Sfx.Thud, 0.9f, 0.55f);
        }

        // ---------------- hits ----------------

        void HitRacers()
        {
            foreach (var r in world.Racers)
            {
                if (r.Air > 150f) continue;
                foreach (var b in Balls)
                {
                    if (!b.Dangerous) continue;
                    float dz = world.Track.DeltaZ(r.Z, b.Z);
                    if (Mathf.Abs(dz) > BallRadius + r.Length * 0.35f) continue;
                    if (Mathf.Abs(b.X - r.X) > BallRadius / RoadTrack.HalfWidth + r.HalfWidth) continue;
                    Smash(r, b.Angle - b.PrevAngle);
                }
                foreach (var b in Bombs)
                {
                    if (b.State == BombState.Falling) continue;
                    float rad = b.State == BombState.Blast ? BlastRadius : CraterRadius;
                    if (Mathf.Abs(world.Track.DeltaZ(r.Z, b.Z)) > rad * RoadTrack.HalfWidth + r.Length * 0.35f) continue;
                    if (Mathf.Abs(b.X - r.X) > rad + r.HalfWidth) continue;
                    if (b.State == BombState.Blast) Blast(r); else Crater(r);
                }
            }
        }

        /// <summary>The ball hits: the car spins and loses most of its speed. A shield bounces it off.</summary>
        void Smash(Racer r, float swingDir)
        {
            if (r.HazardCooldown > 0f) return;
            if (r.ShieldActive)
            {
                r.HazardCooldown = 0.6f;
                if (r.IsPlayer) { world.AddStyle("SMASH", 100); world.Shake = Mathf.Max(world.Shake, 0.3f); }
                return;
            }
            r.SpinTime = 1.2f;
            r.Speed *= 0.5f;
            r.HazardCooldown = 1.6f;
            r.RaiseImpact(0.9f);
            r.X = Mathf.Clamp(r.X + Mathf.Sign(swingDir) * 0.12f, -0.9f, 0.9f);
            if (r.Drifting) { r.Drifting = false; r.DriftTime = 0f; }
            world.Sparks(r, 0f);
            if (r.IsPlayer) world.Shake = Mathf.Max(world.Shake, 0.8f);
        }

        void Blast(Racer r)
        {
            if (r.HazardCooldown > 0f) return;
            if (r.ShieldActive) { r.HazardCooldown = 0.6f; if (r.IsPlayer) world.AddStyle("SMASH", 100); return; }
            r.SpinTime = 1.1f;
            r.Speed *= 0.6f;
            r.HazardCooldown = 1.5f;
            r.RaiseImpact(0.8f);
            if (r.Drifting) { r.Drifting = false; r.DriftTime = 0f; }
            world.Sparks(r, 0f);
            if (r.IsPlayer) world.Shake = Mathf.Max(world.Shake, 0.7f);
        }

        void Crater(Racer r)
        {
            if (r.HazardCooldown > 0f || r.ShieldActive) return;
            r.Speed *= 1f - 0.25f * r.Spec.BumpFeel;
            r.BumpTime = 0.4f;
            r.HazardCooldown = 0.5f;
            r.RaiseImpact(0.3f * r.Spec.BumpFeel + 0.1f);
            if (r.IsPlayer) world.Shake = Mathf.Max(world.Shake, 0.4f);
        }
    }
}
