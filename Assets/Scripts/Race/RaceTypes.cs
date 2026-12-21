using UnityEngine;

namespace DuskDrift
{
    public enum HazardKind { Pothole, Cone, Barrier, Oil }

    /// <summary>Something on the road you would rather not hit. Z is a position on the loop, X in road half-widths.</summary>
    public class Hazard
    {
        public HazardKind Kind;
        public float Z, X, Width;
        public int Dir;                 // barrier chevron direction
        public bool Down;               // knocked over (cones, barriers)
        public float DownTime;          // seconds since knocked over
        public float FlyX, FlyH, FlyVX, FlyVH;   // knocked-over objects tumble away
        public float Life = -1f;        // dropped oil fades out; -1 = permanent
        public Racer Owner;             // who dropped the oil
        public float SkimCooldown;      // the player skimmed past it recently (no repeat style points)
    }

    public enum PickupKind { Coin, ItemBox, ShieldOrb }

    public class Pickup
    {
        public PickupKind Kind;
        public float Z, X;
        public bool Active = true;
        public float Respawn;
    }

    public enum TrafficKind { Minivan, BoxTruck }

    /// <summary>Slow road traffic driving the same way as the race. A moving obstacle.</summary>
    public class TrafficCar
    {
        public TrafficKind Kind;
        public int Variant;
        public float Z, X, TargetX, Speed, CruiseSpeed;
        public float Width, Length;
        public float LaneTimer;
        public float KnockV;            // sideways shove after being rammed by a shielded car
        public float Spin;              // visual wobble after a hit
        public bool PlayerWasBehind;
        public float PlayerTouch;       // seconds since the player touched it (for near misses)
    }

    /// <summary>A lane closure: barriers and cones block lanes [LaneMin, LaneMax] from StartZ to EndZ.</summary>
    public class RoadWorks
    {
        public float StartZ, EndZ;
        public int LaneMin, LaneMax;
        public bool Closes(int lane) => lane >= LaneMin && lane <= LaneMax;
    }

    public enum ParticleKind { Smoke, Dust, Spark }

    public class Particle
    {
        public ParticleKind Kind;
        public float Z, X, H;          // X in half-widths, H height in world units
        public float VZ, VX, VH;
        public float Life, MaxLife, Size;
    }

    /// <summary>A strip of tyre rubber left on the road by a drifting or spinning car; fades away.</summary>
    public class SkidMark
    {
        public float Z, X, Length, Width, Age;   // X in half-widths of the road, Z and sizes in world units
    }

    public class StylePop
    {
        public string Text;
        public int Points;
        public float Age;
    }
}
