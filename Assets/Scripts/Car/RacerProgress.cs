using UnityEngine;

namespace DuskDrift
{
    /// <summary>
    /// Tracks where a car is on the circuit and counts laps. A lap only counts after the car has
    /// passed the far side of the track, so you cannot farm laps by wiggling over the line.
    /// </summary>
    public class RacerProgress : MonoBehaviour
    {
        public string DisplayName;
        public Color Color;
        public bool IsPlayer;

        public TrackPath track;
        public CarController car;
        public CarInputSource humanInput;
        public AIDriver autopilot;

        public int Index { get; private set; } = -1;
        public int Lap { get; private set; }          // 0 until the first time over the line
        public float LateralOffset { get; private set; }
        public bool Finished { get; set; }
        public float FinishTime { get; set; }
        public int FinishPlace { get; set; }
        public float LapStartTime { get; set; }
        public float LastLapTime { get; set; } = -1f;
        public float BestLapTime { get; set; } = -1f;

        /// <summary>Distance along the race in track samples, for sorting positions.</summary>
        public int TotalSamples => Lap * track.Count + Mathf.Max(0, Index);

        Vector2 spawnPos;
        float spawnAngle;
        bool passedHalf = true;
        int maxLap;

        public void SetSpawn(Vector2 pos, float angle)
        {
            spawnPos = pos;
            spawnAngle = angle;
            ResetToSpawn();
        }

        public void ResetToSpawn()
        {
            car.ResetState(spawnPos, spawnAngle);
            var fx = GetComponent<CarFX>();
            if (fx != null) fx.ResetFX();
            Index = -1;
            Lap = 0;
            maxLap = 0;
            passedHalf = true;
            Finished = false;
            FinishTime = 0f;
            FinishPlace = 0;
            LastLapTime = BestLapTime = -1f;
            car.ShieldCharges = IsPlayer ? 1 : 0;
            if (IsPlayer && humanInput != null) car.input = humanInput;
        }

        /// <summary>Put the car back on the centre line at its current progress, facing the right way.</summary>
        public void RespawnOnTrack()
        {
            int i = Mathf.Max(0, Index);
            Vector2 t = track.Tangent(i);
            var fx = GetComponent<CarFX>();
            if (fx != null) fx.ResetFX();
            int shield = car.ShieldCharges; var held = car.Held; int coins = car.Coins;
            car.ResetState(track.Point(i), Mathf.Atan2(t.y, t.x) * Mathf.Rad2Deg - 90f);
            car.ShieldCharges = shield; car.Held = held; car.Coins = coins;
        }

        void FixedUpdate()
        {
            if (track == null) return;
            Vector2 pos = transform.position;
            int prev = Index;
            float dist;
            int idx = prev < 0 ? track.FindNearestGlobal(pos, out dist) : track.FindNearest(pos, prev, 30, out dist);
            if (dist > track.HalfWidth * 3f) idx = track.FindNearestGlobal(pos, out dist);
            Index = idx;
            LateralOffset = track.SignedLateral(idx, pos);
            car.OffRoad = Mathf.Abs(LateralOffset) > track.HalfWidth;
            if (prev < 0) return;

            int n = track.Count;
            if (idx > n * 0.4f && idx < n * 0.6f) passedHalf = true;

            if (prev > n * 0.75f && idx < n * 0.25f)          // crossed the line forwards
            {
                if (!passedHalf) return;
                Lap++;
                passedHalf = false;
                if (Lap > maxLap)
                {
                    maxLap = Lap;
                    if (RaceManager.Instance != null) RaceManager.Instance.OnLineCrossed(this);
                }
            }
            else if (prev < n * 0.25f && idx > n * 0.75f)     // backed over the line
            {
                Lap--;
                passedHalf = true;
            }
        }
    }
}
