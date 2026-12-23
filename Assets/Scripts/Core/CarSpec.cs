using UnityEngine;

namespace DuskDrift
{
    public enum CarModel { Racecar = 0, DuneBuggy = 1, Truck = 2 }

    /// <summary>
    /// Everything that makes one car type different: the numbers that feed CarController plus the
    /// text and 0-10 stat bars shown in the garage. Edit the numbers to rebalance; the chase-view physics converts them below.
    /// </summary>
    public class CarSpec
    {
        public const int Count = 3;

        public CarModel model;
        public string name, type, blurb;

        public float maxSpeed, acceleration, brakeForce, grip, driftGrip, turnSpeed, mass, offRoadSpeedMultiplier;
        public Vector2 colliderSize;
        public float wheelHalfWidth, rearAxleY, tailY;   // where skid marks and the boost flame appear

        // Garage stat bars (0-10), derived from the real numbers so the sheet never lies.
        public float SpeedStat => Stat(maxSpeed, 10f, 22f);
        public float BrakingStat => Stat(brakeForce, 12f, 38f);
        public float TractionStat => 0.6f * Stat(grip, 0.96f, 0.80f) + 0.4f * Stat(offRoadSpeedMultiplier, 0.4f, 0.9f);
        public float PowerStat => Stat(acceleration, 14f, 33f);
        public float WeightStat => Stat(mass, 0.5f, 2.2f);

        static float Stat(float v, float lo, float hi) => Mathf.Clamp(Mathf.InverseLerp(lo, hi, v) * 10f, 0.5f, 10f);

        // ---------- chase-view driving numbers (world units: the road is 2000 wide, a segment is 200 long) ----------

        /// <summary>GAME PACE: scales every car's top speed, traffic speeds and the bend reference together. 1 = original, lower = slower.</summary>
        public const float PaceScale = 0.85f;
        /// <summary>World units per second per point of maxSpeed (before PaceScale).</summary>
        public const float UnitsPerSpeed = 650f;
        /// <summary>Speed that the bend physics is measured against (the racecar's top speed).</summary>
        public const float ReferenceSpeed = 19f * UnitsPerSpeed * PaceScale;
        /// <summary>Top speed in world units per second.</summary>
        public float TopSpeed => maxSpeed * UnitsPerSpeed * PaceScale;
        public float Accel => acceleration * 150f;
        public float Brake => brakeForce * 420f;
        /// <summary>Sideways speed at full lock and full speed, in road half-widths per second.</summary>
        public float SteerRate => 2.1f * turnSpeed / 195f;
        /// <summary>How well the car resists being thrown outwards in bends (1 = racecar).</summary>
        public float CornerGrip => 1f + 2.5f * (0.84f - grip);
        /// <summary>Car width in road half-widths (a lane is 0.4).</summary>
        public float Width => model == CarModel.Truck ? 0.40f : (model == CarModel.DuneBuggy ? 0.36f : 0.34f);
        /// <summary>How hard potholes hit (1 = full).</summary>
        public float BumpFeel => model == CarModel.Racecar ? 1f : (model == CarModel.DuneBuggy ? 0.3f : 0.45f);

        /// <summary>The car as the player has tuned it in the garage: each of the three upgrades has three levels.</summary>
        public static CarSpec Upgraded(CarModel m)
        {
            var c = Get(m);
            int engine = Progress.UpgradeLevel(m, UpgradeKind.Engine);
            int brakes = Progress.UpgradeLevel(m, UpgradeKind.Brakes);
            int tyres = Progress.UpgradeLevel(m, UpgradeKind.Tyres);
            c.acceleration *= 1f + 0.06f * engine;
            c.maxSpeed *= 1f + 0.025f * engine;
            c.brakeForce *= 1f + 0.08f * brakes;
            c.grip -= 0.012f * tyres;                        // lower grip number = holds the road better
            c.offRoadSpeedMultiplier = Mathf.Min(0.95f, c.offRoadSpeedMultiplier + 0.04f * tyres);
            return c;
        }

        public static CarSpec Get(CarModel m)
        {
            switch (m)
            {
                case CarModel.DuneBuggy:
                    return new CarSpec
                    {
                        model = m, name = "DUNE BUGGY", type = "OFF-ROAD",
                        blurb = "Light and bouncy. Barely slows down on grass and sand, and loves cutting corners.",
                        maxSpeed = 17.6f, acceleration = 22f, brakeForce = 24f, grip = 0.88f, driftGrip = 0.97f,
                        turnSpeed = 215f, mass = 0.8f, offRoadSpeedMultiplier = 0.85f,
                        colliderSize = new Vector2(1.15f, 1.65f), wheelHalfWidth = 0.62f, rearAxleY = -0.5f, tailY = -0.95f
                    };
                case CarModel.Truck:
                    return new CarSpec
                    {
                        model = m, name = "MONSTER TRUCK", type = "HEAVYWEIGHT",
                        blurb = "Huge torque and a lot of mass. Slow to turn, but it shoves rivals aside and shrugs off walls.",
                        maxSpeed = 16.8f, acceleration = 27f, brakeForce = 20f, grip = 0.93f, driftGrip = 0.98f,
                        turnSpeed = 160f, mass = 2.0f, offRoadSpeedMultiplier = 0.75f,
                        colliderSize = new Vector2(1.15f, 2.3f), wheelHalfWidth = 0.55f, rearAxleY = -0.62f, tailY = -1.25f
                    };
                default:
                    return new CarSpec
                    {
                        model = CarModel.Racecar, name = "RACECAR", type = "ROAD RACER",
                        blurb = "Fast and sharp on tarmac. Brakes hard and grips well, but hates the grass.",
                        maxSpeed = 19f, acceleration = 25f, brakeForce = 32f, grip = 0.84f, driftGrip = 0.975f,
                        turnSpeed = 195f, mass = 1.0f, offRoadSpeedMultiplier = 0.5f,
                        colliderSize = new Vector2(0.95f, 1.7f), wheelHalfWidth = 0.5f, rearAxleY = -0.5f, tailY = -1.0f
                    };
            }
        }
    }
}
