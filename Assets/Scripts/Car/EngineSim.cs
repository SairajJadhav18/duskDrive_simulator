using UnityEngine;

namespace DuskDrift
{
    /// <summary>
    /// Fake gearbox and revs for the dashboard. Six forward gears picked from speed, revs climb inside
    /// each gear, dip on upshifts and bounce off the limiter near the top.
    /// </summary>
    public class EngineSim
    {
        public const int Gears = 6;
        static readonly float[] Bounds = { 0f, 0.16f, 0.31f, 0.47f, 0.63f, 0.80f, 1f };

        /// <summary>0 to 1 across the dial (0 to 10 x1000 rpm).</summary>
        public float Rpm01 { get; private set; } = 0.12f;
        /// <summary>-1 = reverse, 0 = neutral, 1-6 forward.</summary>
        public int Gear { get; private set; }

        float shiftDip;
        float limiter;

        public string GearLabel => Gear < 0 ? "R" : (Gear == 0 ? "N" : Gear.ToString());

        public void Step(float forwardSpeed, float topSpeed, float throttle, float dt)
        {
            float v = Mathf.Abs(forwardSpeed);
            float frac = Mathf.Clamp01(v / Mathf.Max(0.1f, topSpeed));
            int prev = Gear;
            float target;

            if (forwardSpeed < -0.5f)
            {
                Gear = -1;
                target = Mathf.Lerp(0.2f, 0.6f, Mathf.Clamp01(v / 6f));
            }
            else if (v < 0.4f && throttle < 0.05f)
            {
                Gear = 0;
                target = 0.12f;
            }
            else
            {
                if (Gear < 1) Gear = 1;
                while (Gear < Gears && frac > Bounds[Gear]) Gear++;
                while (Gear > 1 && frac < Bounds[Gear - 1] - 0.03f) Gear--;
                float lo = Bounds[Gear - 1], hi = Bounds[Gear];
                float inGear = Mathf.Clamp01((frac - lo) / (hi - lo));
                target = Mathf.Lerp(0.28f, 0.90f, inGear);
                if (throttle < 0.05f) target *= 0.82f;
                else target += 0.05f * throttle;
            }

            if (Gear != prev && Gear > prev && prev > 0) shiftDip = 0.16f;
            shiftDip = Mathf.MoveTowards(shiftDip, 0f, dt * 0.9f);

            if (target > 0.93f) limiter += dt * 38f;
            float wobble = target > 0.93f ? Mathf.Sin(limiter) * 0.025f : 0f;

            float goal = Mathf.Clamp01(target - shiftDip + wobble);
            Rpm01 += (goal - Rpm01) * (1f - Mathf.Exp(-dt * 11f));
        }

        /// <summary>Revving in neutral on the grid.</summary>
        public void Rev(float throttle, float dt)
        {
            Gear = 0;
            float goal = 0.12f + 0.78f * throttle;
            if (goal > 0.86f) { limiter += dt * 38f; goal += Mathf.Sin(limiter) * 0.03f; }
            Rpm01 += (goal - Rpm01) * (1f - Mathf.Exp(-dt * (throttle > 0.05f ? 7f : 4f)));
        }

        public void Reset()
        {
            Rpm01 = 0.12f;
            Gear = 0;
            shiftDip = 0f;
        }
    }
}
