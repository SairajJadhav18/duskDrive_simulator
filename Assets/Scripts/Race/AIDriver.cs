using UnityEngine;

namespace DuskDrift
{
    /// <summary>
    /// Rival driver. Brakes for bends it can see coming, picks the clearest of the five lanes past traffic,
    /// road works and hazards, grabs item boxes when its hands are empty, and uses boost, shield and items.
    /// A gentle rubber band keeps the pack close to the player.
    /// </summary>
    public class AIDriver : CarInputSource
    {
        public float Skill = 0.93f;        // fraction of the car's top speed it is willing to use
        public bool RubberBand = true;
        public float LaneBias;              // small personal offset inside a lane

        int lane = 2;
        float replan, itemTimer, boostTimer;
        readonly System.Random rng;

        public AIDriver(float skill, int seed)
        {
            Skill = skill;
            rng = new System.Random(seed);
            LaneBias = ((float)rng.NextDouble() - 0.5f) * 0.08f;
            itemTimer = 2f + (float)rng.NextDouble() * 4f;
        }

        float Rand => (float)rng.NextDouble();

        /// <summary>How far ahead lane l is free (world units), looking out to range.</summary>
        float Clearance(Racer self, RaceWorld w, int l, float range, out float blockerSpeed)
        {
            var t = w.Track;
            float x = RoadTrack.LaneX(l);
            float best = range;
            blockerSpeed = 1e9f;
            float half = self.HalfWidth + 0.04f;

            // Road works close the lane completely
            for (float d = 0f; d < range; d += 400f)
                if (w.ClosedAt(self.Z + d, l)) { if (d < best) { best = d; blockerSpeed = 0f; } break; }

            foreach (var c in w.Traffic)
            {
                if (Mathf.Abs(c.X - x) > half + c.Width * 0.5f) continue;
                float dz = t.DeltaZ(self.Z, c.Z) - c.Length * 0.5f;
                if (dz > -200f && dz < best) { best = Mathf.Max(0f, dz); blockerSpeed = c.Speed; }
            }
            foreach (var h in w.Hazards)
            {
                if (h.Down || Mathf.Abs(h.X - x) > half + h.Width * 0.5f) continue;
                float dz = t.DeltaZ(self.Z, h.Z);
                // potholes and cones only count as "half" blocked: worth avoiding, not worth braking for
                float eff = h.Kind == HazardKind.Pothole || h.Kind == HazardKind.Cone ? dz * 1.6f : dz;
                if (dz > -100f && eff < best) { best = Mathf.Max(0f, eff); if (h.Kind == HazardKind.Barrier) blockerSpeed = 0f; }
            }
            foreach (var r in w.Racers)
            {
                if (r == self || Mathf.Abs(r.X - x) > half + r.HalfWidth) continue;
                float dz = t.DeltaZ(self.Z, r.Z) - r.Length;
                if (dz > -100f && dz < best && r.Speed < self.Speed * 0.97f) { best = Mathf.Max(0f, dz) * 1.5f; blockerSpeed = r.Speed; }
            }
            return best;
        }

        public override CarInputState Read(Racer self, RaceWorld w)
        {
            var s = new CarInputState();
            var t = w.Track;
            var spec = self.Spec;
            float refV = CarSpec.ReferenceSpeed;
            float v = Mathf.Max(0f, self.Speed);
            float dt = w.Dt;

            // ---- target speed from the bends ahead ----
            float look = 1600f + v * 1.1f;
            float maxC = t.MaxCurveAhead(self.Z + 200f, look);
            float hold = spec.SteerRate * 0.8f * spec.CornerGrip;
            float safeSp = maxC < 0.05f ? 9f : Mathf.Sqrt(hold / (RaceWorld.Centrifugal * maxC));
            float target = Mathf.Min(spec.TopSpeed * Skill, safeSp * refV);

            if (RubberBand && w.Player != null && w.Player != self)
            {
                float gap = w.Player.Distance - self.Distance;      // > 0: player is ahead
                self.CapBonus = Mathf.Clamp(1f + gap / 40000f, 0.93f, 1.08f);
                target *= self.CapBonus;
            }
            else self.CapBonus = 1f;

            // ---- lane choice ----
            float range = 900f + v * 1.3f;
            int current = RoadTrack.LaneOf(self.X);
            replan -= dt;
            if (replan <= 0f)
            {
                replan = 0.15f;
                float bestScore = -1e9f;
                int bestLane = lane;
                for (int l = 0; l < RoadTrack.Lanes; l++)
                {
                    float clear = Clearance(self, w, l, range, out _);
                    float score = clear - Mathf.Abs(l - current) * 220f - Mathf.Abs(l - lane) * 120f - Mathf.Abs(l - 2) * 30f;
                    if (self.Held == PowerUp.None)
                        foreach (var p in w.Pickups)
                            if (p.Active && p.Kind != PickupKind.Coin && RoadTrack.LaneOf(p.X) == l)
                            {
                                float dz = t.DeltaZ(self.Z, p.Z);
                                if (dz > 0f && dz < range) { score += 250f; break; }
                            }
                    if (score > bestScore) { bestScore = score; bestLane = l; }
                }
                // Move one lane at a time towards the best lane
                lane = Mathf.Abs(bestLane - current) <= 1 ? bestLane : current + (bestLane > current ? 1 : -1);
            }
            float ownClear = Clearance(self, w, current, range, out float blockerV);

            // ---- steering: cancel the bend's pull, then steer to the lane ----
            float sp = v / refV;
            float curve = t.CurveAt(self.Z);
            float gripNow = Mathf.Clamp01(v / refV * 1.6f);
            float ff = RaceWorld.Centrifugal * curve * sp * sp / spec.CornerGrip / (spec.SteerRate * gripNow + 0.001f);
            float err = RoadTrack.LaneX(lane) + LaneBias - self.X;
            s.Steer = Mathf.Clamp(ff + err * 3.2f, -1f, 1f);

            // ---- throttle ----
            if (ownClear < 300f + v * 0.35f && blockerV < v && lane == current) target = Mathf.Min(target, blockerV * 0.95f);
            target = Mathf.Max(target, 0.16f * refV);     // keep rolling so the car can still steer out
            if (v < target) s.Throttle = 1f;
            else if (v > target * 1.05f) s.Throttle = -1f;
            else s.Throttle = 0.25f;

            // ---- boost on clear straights ----
            boostTimer -= dt;
            if (self.Boost01 > 0.45f && maxC < 2.5f && ownClear > 2500f && boostTimer <= 0f && Rand < 0.02f) boostTimer = 1.5f + Rand * 1.5f;
            s.Boost = boostTimer > 0f && self.Boost01 > 0.02f;

            // ---- shield when about to hit something solid ----
            s.ShieldPressed = self.ShieldCharge01 >= 1f && !self.ShieldActive && ownClear < 500f && blockerV < v * 0.7f && Rand < 0.5f;

            // ---- items ----
            if (self.Held != PowerUp.None)
            {
                itemTimer -= dt;
                if (itemTimer <= 0f)
                {
                    bool use = false;
                    switch (self.Held)
                    {
                        case PowerUp.Turbo: use = maxC < 3f && ownClear > 2000f; break;
                        case PowerUp.Refill: use = self.Boost01 < 0.4f; break;
                        case PowerUp.OilDrop:
                            foreach (var r in w.Racers)
                                if (r != self && Mathf.Abs(r.X - self.X) < 0.3f)
                                {
                                    float dz = t.DeltaZ(self.Z, r.Z);
                                    if (dz < -300f && dz > -2500f) { use = true; break; }
                                }
                            if (itemTimer < -12f) use = true;
                            break;
                    }
                    if (use) { s.PowerUpPressed = true; itemTimer = 2f + Rand * 5f; }
                }
            }
            return s;
        }
    }
}
