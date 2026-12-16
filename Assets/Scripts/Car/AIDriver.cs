using UnityEngine;

namespace DuskDrift
{
    /// <summary>
    /// Follows the track centre line with a wandering lane offset, brakes for corners it can see coming,
    /// boosts on straights, backs out when stuck, and gets a gentle catch-up nudge relative to the player.
    /// Also used as the player's autopilot after they cross the finish line.
    /// </summary>
    public class AIDriver : CarInputSource
    {
        [Range(0.6f, 1.1f)] public float skill = 0.9f;
        public float lookAhead = 6f;
        public float lookAheadPerSpeed = 0.45f;
        public bool rubberBand = true;

        TrackPath track;
        RacerProgress progress;
        CarController car;
        float noiseSeed;
        float stuckTimer, reverseTimer, longStuckTimer;
        bool boostRun;
        float powerUpDelay;

        public void Setup(TrackPath t, RacerProgress p, CarController c, float aiSkill)
        {
            track = t; progress = p; car = c; skill = aiSkill;
            noiseSeed = Random.value * 100f;
        }

        public override CarInputState Read()
        {
            var s = new CarInputState();
            if (track == null || progress == null || progress.Index < 0) return s;

            float dt = Time.deltaTime;
            float spacing = track.Spacing;
            float speed = car.Speed;
            int idx = progress.Index;

            // Steer at a point ahead on the racing line
            int ahead = Mathf.Max(2, Mathf.RoundToInt((lookAhead + speed * lookAheadPerSpeed) / spacing));
            int ti = idx + ahead;
            float lane = (Mathf.PerlinNoise(noiseSeed, Time.time * 0.15f) - 0.5f) * track.HalfWidth;
            Vector2 target = track.Point(ti) + track.Normal(ti) * lane;
            Vector2 to = target - (Vector2)transform.position;
            float angle = Vector2.SignedAngle(transform.up, to);
            s.Steer = Mathf.Clamp(-angle / 35f, -1f, 1f);

            // Slow down for upcoming bends
            float effectiveSkill = skill + CatchUp();
            float bend = track.AngleAhead(idx + ahead / 2, Mathf.RoundToInt(18f / spacing));
            float cornerSpeed = car.maxSpeed * effectiveSkill * Mathf.Lerp(1f, 0.45f, Mathf.InverseLerp(10f, 90f, bend));
            if (speed > cornerSpeed + 1.5f) s.Throttle = -0.6f;
            else if (speed > cornerSpeed) s.Throttle = 0.2f;
            else s.Throttle = 1f;
            s.Drift = bend > 70f && speed > cornerSpeed && Mathf.Abs(angle) > 25f;

            // Boost on straights once the meter is decent, then burn it all
            if (!boostRun && car.Boost01 > 0.6f && bend < 12f) boostRun = true;
            if (car.Boost01 <= 0f || bend > 30f) boostRun = false;
            s.Boost = boostRun;

            // Use whatever power-up we are holding after a short think
            if (car.Held != PowerUp.None)
            {
                powerUpDelay += dt;
                bool good = car.Held == PowerUp.OilDrop || bend < 15f;
                if (powerUpDelay > 1.5f && good) { s.PowerUpPressed = true; powerUpDelay = 0f; }
            }
            else powerUpDelay = 0f;

            // Stuck against a wall: reverse out, and as a last resort hop back onto the road
            if (speed < 1f) { stuckTimer += dt; longStuckTimer += dt; }
            else { stuckTimer = 0f; longStuckTimer = Mathf.Max(0f, longStuckTimer - dt); }
            if (stuckTimer > 1.2f) { reverseTimer = 1f; stuckTimer = 0f; }
            if (reverseTimer > 0f)
            {
                reverseTimer -= dt;
                s.Throttle = -1f;
                s.Steer = -s.Steer;
                s.Drift = s.Boost = false;
            }
            if (longStuckTimer > 6f)
            {
                longStuckTimer = 0f;
                progress.RespawnOnTrack();
            }
            return s;
        }

        float CatchUp()
        {
            var race = RaceManager.Instance;
            if (!rubberBand || race == null || race.Player == null || race.Player == progress) return 0f;
            float gap = (progress.TotalSamples - race.Player.TotalSamples) * track.Spacing; // + = AI ahead
            return -Mathf.Clamp(gap / 400f, -0.08f, 0.08f);
        }
    }
}
