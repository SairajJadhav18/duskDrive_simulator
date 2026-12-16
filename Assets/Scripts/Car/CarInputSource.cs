using UnityEngine;

namespace DuskDrift
{
    public struct CarInputState
    {
        public float Throttle;   // -1 brake/reverse .. +1 gas
        public float Steer;      // -1 left .. +1 right
        public bool Drift;
        public bool Boost;
        public bool ShieldPressed;    // edge-triggered (true for one frame)
        public bool PowerUpPressed;   // edge-triggered
    }

    /// <summary>Anything that can drive a car: the player, the AI, a replay ghost later on.</summary>
    public abstract class CarInputSource : MonoBehaviour
    {
        public abstract CarInputState Read();
    }
}
