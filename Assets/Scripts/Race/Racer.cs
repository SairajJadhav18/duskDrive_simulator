using System;
using UnityEngine;

namespace DuskDrift
{
    /// <summary>
    /// One car in the race and its arcade driving model. There is no physics engine: the car lives on the
    /// road as (Distance along the loop, X across the road, Speed). Bends push it outwards, steering pushes back,
    /// drifting trades speed for a tighter line and charges the boost tank.
    /// </summary>
    public class Racer
    {
        public string Name;
        /// <summary>Which baked car sprite to draw (see CarArtCatalog). Unknown ids fall back to the class default.</summary>
        public string ArtId;
        public Color Color;
        public bool IsPlayer;
        public CarSpec Spec;
        public CarInputSource Input;
        public CarInputSource Autopilot;
        public int SpriteId;                 // index of this car's rear-view sprite in the atlas

        // ---- where it is ----
        /// <summary>Distance driven since the start line (negative on the grid). Never wraps.</summary>
        public float Distance;
        public float X;                      // road half-widths, 0 = centre
        public float Speed;                  // world units per second
        public float Z;                      // Distance wrapped onto the loop (set each step)
        public float SteerSmoothed;
        public float CapBonus = 1f;          // AI catch-up

        // ---- gadgets ----
        public readonly EngineSim Engine = new EngineSim();
        public float Boost01 = 0.35f;
        public bool IsBoosting;
        public bool Drifting;
        public int DriftDir;
        public float DriftTime;
        public float TurboTime;
        public float SpinTime;
        public float ShieldTime;
        public float ShieldCharge01;
        public const float ShieldDuration = 4f;
        public PowerUp Held = PowerUp.None;
        public int Coins;
        public bool OffRoad;
        public CarInputState LastInput;

        // ---- feel ----
        public float Lean;                   // -1..1 visual body roll
        public float BumpTime;               // pothole bounce
        public float HitFlash;
        public float HazardCooldown;
        public float WallScrape;
        public float SpinAngle;

        // ---- in the air (the big jump) ----
        public const float Gravity = 10500f;      // world units per second squared
        public const float MaxLaunch = 8200f;     // fastest climb a ramp can give
        public bool Airborne;
        public int OilHits;                  // how many oil slicks this car has hit (the music reacts to the player's)
        public float Air;                        // height above the road under the car
        public float WorldY;                     // absolute height while airborne
        public float VY;
        public float AirTime;
        public enum Trick { None, Spin, Roll, Tilt }
        public Trick TrickKind;                  // the air trick being performed (none on the ground)
        public float TrickT;                     // 0..1 progress through it
        public float TrickDir = 1f;              // +1 = towards the right, -1 = towards the left
        float nextTiltDir = 1f;
        bool trickPicked;                        // this flight already has its trick
        /// <summary>The player's car hangs at the top of the jump until a trick is chosen (Q, E or C).</summary>
        public bool Hovering;
        public float HoverTime;
        const float HoverTimeout = 15f;          // safety net: picks a spin by itself so the game can never stay stuck
        public event Action<float> Impact;   // strength 0..1, for camera shake and sound later

        // ---- race ----
        public bool InputEnabled;
        public int LapsDone;
        public int Lap => LapsDone + 1;
        public float LapStartTime, LastLapTime = -1f, BestLapTime = -1f;
        public bool Finished;
        public float FinishTime;
        public int FinishPlace;
        public int Style;

        public bool ShieldActive => ShieldTime > 0f;
        public float Mass => Spec.mass * (ShieldActive ? 3f : 1f);
        public float HalfWidth => Spec.Width * 0.5f;
        public float Length => Spec.model == CarModel.Truck ? 520f : 420f;

        float spawnDistance, spawnX;

        public void SetSpawn(float distance, float x)
        {
            spawnDistance = distance; spawnX = x;
            ResetToSpawn();
        }

        public void ResetToSpawn()
        {
            Distance = spawnDistance; X = spawnX; Speed = 0f; SteerSmoothed = 0f;
            Boost01 = 0.35f; IsBoosting = false; Drifting = false; DriftTime = 0f; TurboTime = 0f; SpinTime = 0f;
            ShieldTime = 0f; ShieldCharge01 = 0f; Held = PowerUp.None; Coins = 0; Lean = 0f; BumpTime = 0f; HitFlash = 0f;
            LapsDone = 0; LapStartTime = 0f; LastLapTime = -1f; BestLapTime = -1f; Finished = false; FinishTime = 0f; FinishPlace = 0;
            Style = 0; CapBonus = 1f; SpinAngle = 0f;
            Airborne = false; Air = 0f; WorldY = 0f; VY = 0f; AirTime = 0f;
            TrickKind = Trick.None; TrickT = 0f; trickPicked = false; Hovering = false; HoverTime = 0f;
            Engine.Reset();
        }

        public void RaiseImpact(float strength)
        {
            HitFlash = Mathf.Max(HitFlash, 0.25f);
            Impact?.Invoke(Mathf.Clamp01(strength));
        }

        /// <summary>Advance the car by dt. frozen = on the grid before the lights go out (engine revs only).</summary>
        public void Step(RaceWorld w, float dt, bool frozen)
        {
            var track = w.Track;
            var inp = Input != null ? Input.Read(this, w) : default(CarInputState);
            if (!InputEnabled && !frozen) inp = default(CarInputState);
            LastInput = inp;

            float top = Spec.TopSpeed;
            if (frozen)
            {
                Engine.Rev(Mathf.Max(0f, inp.Throttle), dt);
                Z = track.WrapZ(Distance);
                return;
            }

            HitFlash = Mathf.Max(0f, HitFlash - dt);
            BumpTime = Mathf.Max(0f, BumpTime - dt);
            HazardCooldown = Mathf.Max(0f, HazardCooldown - dt);

            bool spinning = SpinTime > 0f;
            if (spinning)
            {
                SpinTime -= dt;
                SpinAngle += dt * 900f;
                inp.Throttle = 0f; inp.Steer = 0f; inp.Drift = false; inp.Boost = false;
                Speed = Mathf.MoveTowards(Speed, 0f, Spec.Brake * 0.35f * dt);
            }
            else SpinAngle = 0f;

            SteerSmoothed = Mathf.MoveTowards(SteerSmoothed, inp.Steer, dt * 5.5f);

            // ---- boost, turbo ----
            bool wantsBoost = inp.Boost && Boost01 > 0.01f && Speed > 0.2f * top;
            if (wantsBoost) Boost01 = Mathf.Max(0f, Boost01 - dt / 3.2f);
            if (TurboTime > 0f) TurboTime -= dt;
            IsBoosting = wantsBoost || TurboTime > 0f;

            float cap = top * CapBonus * (IsBoosting ? 1.22f : 1f);
            float ax = Mathf.Abs(X);
            OffRoad = ax > 1f + RoadView.RumbleFraction;
            if (OffRoad) cap *= Spec.offRoadSpeedMultiplier;
            else if (ax > 1f) cap *= Mathf.Lerp(1f, 0.9f, Spec.BumpFeel);   // rumble strip

            // ---- throttle and brakes ----
            if (inp.Throttle > 0.01f)
            {
                if (Speed < 0f) Speed += Spec.Brake * inp.Throttle * dt;
                else if (Speed < cap)
                {
                    float f = Speed / cap;
                    Speed += Spec.Accel * inp.Throttle * (1f - 0.6f * f * f) * (IsBoosting ? 1.7f : 1f) * dt;
                    Speed = Mathf.Min(Speed, cap);
                }
            }
            else if (inp.Throttle < -0.01f)
            {
                if (Speed > 0f) Speed = Mathf.Max(0f, Speed + Spec.Brake * inp.Throttle * dt);
                else Speed = Mathf.Max(-0.18f * top, Speed + Spec.Accel * 0.5f * inp.Throttle * dt);
            }
            else Speed = Mathf.MoveTowards(Speed, 0f, top * 0.1f * dt);
            if (IsBoosting && Speed > 0.3f * top && Speed < cap) Speed = Mathf.Min(cap, Speed + Spec.Accel * 0.4f * dt);
            if (Speed > cap) Speed = Mathf.MoveTowards(Speed, cap, top * (OffRoad ? 0.9f : 0.35f) * dt);

            float refV = CarSpec.ReferenceSpeed;
            float sp = Speed / refV;

            // ---- drift ----
            if (!Drifting && inp.Drift && Mathf.Abs(SteerSmoothed) > 0.3f && sp > 0.4f && !spinning)
            {
                Drifting = true; DriftDir = SteerSmoothed > 0f ? 1 : -1; DriftTime = 0f;
            }
            if (Drifting && (!inp.Drift || sp < 0.28f || spinning || OffRoad))
            {
                if (DriftTime > 0.6f && !spinning)
                {
                    Boost01 = Mathf.Min(1f, Boost01 + Mathf.Min(0.4f, DriftTime * 0.14f));
                    if (IsPlayer) w.AddStyle("DRIFT", Mathf.RoundToInt(DriftTime * 120f / 10f) * 10);
                }
                Drifting = false; DriftTime = 0f;
            }
            if (Drifting)
            {
                DriftTime += dt;
                Speed -= top * 0.05f * dt;
            }

            // ---- sideways: steering versus the bend ----
            float curve = track.CurveAt(Z);
            float grip = Mathf.Clamp01(Mathf.Abs(Speed) / refV * 1.6f) * (Airborne ? 0.2f : 1f);
            float steer = Drifting ? Mathf.Clamp(DriftDir * 0.55f + SteerSmoothed * 0.75f, -1.3f, 1.3f) : SteerSmoothed;
            float steerRate = Spec.SteerRate * (Drifting ? 1.4f : 1f);
            X += steer * steerRate * grip * dt * (Speed < 0f ? -1f : 1f);
            X -= RaceWorld.Centrifugal * curve * sp * Mathf.Abs(sp) * dt / Spec.CornerGrip * (Drifting ? 0.85f : 1f);

            // ---- walls ----
            float lim = RoadView.WallOffset - HalfWidth;
            WallScrape = Mathf.Max(0f, WallScrape - dt);
            if (Mathf.Abs(X) > lim)
            {
                X = Mathf.Sign(X) * lim;
                if (Speed > 0.25f * top && WallScrape <= 0f)
                {
                    Speed *= Spec.model == CarModel.Truck ? 0.85f : 0.78f;
                    RaiseImpact(Speed / refV * 0.6f);
                    w.Sparks(this, Mathf.Sign(X));
                    WallScrape = 0.35f;
                }
                else Speed *= 1f - 0.6f * dt;
                X -= Mathf.Sign(X) * 0.02f;
            }

            float zBefore = Z;
            if (!Hovering) Distance += Speed * dt;
            Z = track.WrapZ(Distance);
            StepAir(w, track, zBefore, dt, top, inp);

            // ---- shield and power-ups ----
            if (ShieldTime > 0f) ShieldTime -= dt;
            else ShieldCharge01 = Mathf.Min(1f, ShieldCharge01 + dt / 40f);
            if (inp.ShieldPressed && ShieldCharge01 >= 1f && ShieldTime <= 0f)
            {
                ShieldTime = ShieldDuration; ShieldCharge01 = 0f;
            }
            if (inp.PowerUpPressed && Held != PowerUp.None) UsePowerUp(w);

            Engine.Step(Speed, top, inp.Throttle, dt);
            float leanTarget = spinning ? 0f : Mathf.Clamp(steer * Mathf.Min(1f, sp * 1.5f) + (Drifting ? DriftDir * 0.4f : 0f), -1.2f, 1.2f);
            Lean = Mathf.MoveTowards(Lean, leanTarget, dt * 4f);
        }

        /// <summary>Take off at the ramp's lip, fly, land. The ground never moves; only this car's height does.</summary>
        void StepAir(RaceWorld w, RoadTrack track, float zBefore, float dt, float top, CarInputState inp)
        {
            if (!Airborne)
            {
                Air = 0f;
                if (track.HasJump && Speed > 0.25f * top)
                {
                    float toLip = track.DeltaZ(zBefore, track.JumpLipZ), moved = track.DeltaZ(zBefore, Z);
                    if (toLip > 0f && toLip <= moved)
                    {
                        Airborne = true;
                        WorldY = track.JumpLipY;
                        VY = Mathf.Min(MaxLaunch, track.JumpSlope * Speed);
                        AirTime = 0f;
                        TrickKind = Trick.None; TrickT = 0f; trickPicked = false; Hovering = false; HoverTime = 0f;
                        Drifting = false; DriftTime = 0f;
                        w.TookOff(this);
                    }
                }
                return;
            }
            // The player must pick a trick: from the moment the car leaves the ramp it hangs in the air until Q, E or C is pressed
            if (IsPlayer && !trickPicked && TrickKind == Trick.None)
            {
                Hovering = true;
                HoverTime += dt;
                Air = WorldY - track.YAt(Z);
                StepTrick(w, dt, inp);
                if (TrickKind == Trick.None && HoverTime > HoverTimeout) TrickKind = Trick.Spin;
                if (TrickKind != Trick.None) { trickPicked = true; Hovering = false; }
                else return;
            }
            AirTime += dt;
            VY -= Gravity * dt;
            WorldY += VY * dt;
            Air = WorldY - track.YAt(Z);
            StepTrick(w, dt, inp);
            if (Air <= 0f && VY < 0f)
            {
                TrickKind = Trick.None; TrickT = 0f; Hovering = false; trickPicked = false;
                float impact = Mathf.Clamp01(-VY / MaxLaunch);
                Airborne = false; Air = 0f;
                Speed *= 1f - 0.07f * impact;
                BumpTime = Mathf.Max(BumpTime, 0.2f + 0.35f * impact);
                w.Landed(this, impact, AirTime);
                VY = 0f;
            }
        }

        /// <summary>Seconds a trick takes at normal pace; it speeds up if the car would land first, so every trick ends before touchdown.</summary>
        const float TrickSeconds = 0.8f, TrickMinAir = 0.35f, TrickMargin = 0.1f;

        void StepTrick(RaceWorld w, float dt, CarInputState inp)
        {
            // time left until the wheels touch (flat road assumed, which is how the jump is built)
            float g = Gravity;
            float tLand = (VY + Mathf.Sqrt(Mathf.Max(0f, VY * VY + 2f * g * Mathf.Max(0f, Air)))) / g;

            if (TrickKind == Trick.None)
            {
                Trick want = inp.TrickSpin ? Trick.Spin : inp.TrickRoll ? Trick.Roll : inp.TrickTilt ? Trick.Tilt : Trick.None;
                if (want == Trick.None || tLand < TrickMinAir) return;
                TrickKind = want; TrickT = 0f; trickPicked = true;
                if (Mathf.Abs(inp.Steer) > 0.2f) TrickDir = Mathf.Sign(inp.Steer);
                else { TrickDir = nextTiltDir; nextTiltDir = -nextTiltDir; }
                return;
            }
            float rate = 1f / TrickSeconds;
            float need = (1f - TrickT) / Mathf.Max(0.04f, tLand - TrickMargin);
            TrickT += Mathf.Max(rate, need) * dt;
            if (TrickT >= 1f)
            {
                TrickT = 1f;
                if (IsPlayer)
                    switch (TrickKind)
                    {
                        case Trick.Spin: w.AddStyle("SPIN", 200); break;
                        case Trick.Roll: w.AddStyle("BARREL ROLL", 300); break;
                        case Trick.Tilt: w.AddStyle("SIDE TILT", 150); break;
                    }
                TrickKind = Trick.None; TrickT = 0f;
            }
        }

        public void UsePowerUp(RaceWorld w)
        {
            switch (Held)
            {
                case PowerUp.Turbo: TurboTime = 2.6f; break;
                case PowerUp.Refill: Boost01 = 1f; ShieldCharge01 = 1f; break;
                case PowerUp.OilDrop: w.DropOil(this); break;
            }
            Held = PowerUp.None;
        }
    }
}
