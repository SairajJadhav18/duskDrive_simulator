using UnityEngine;

namespace DuskDrift
{
    /// <summary>
    /// Arcade top-down car. Grip is faked by bleeding off sideways velocity every physics step;
    /// holding Drift lowers grip so the car slides. Drifting charges the boost meter.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    public class CarController : MonoBehaviour
    {
        [Header("Engine")]
        public float acceleration = 20f;
        public float maxSpeed = 17f;
        public float reverseMaxSpeed = 6f;
        public float brakeForce = 28f;
        public float coastDamping = 1.2f;

        [Header("Handling")]
        public float turnSpeed = 200f;
        [Tooltip("Sideways velocity kept per physics step (50 Hz). Lower = grippier.")]
        [Range(0f, 1f)] public float grip = 0.88f;
        [Range(0f, 1f)] public float driftGrip = 0.975f;
        public float driftTurnMultiplier = 1.35f;
        public float speedForFullSteer = 6f;
        public float driftSlideThreshold = 3f;

        [Header("Boost")]
        public float boostSpeedMultiplier = 1.35f;
        public float boostAccelMultiplier = 1.7f;
        public float boostChargePerSecond = 0.35f;
        public float boostDrainPerSecond = 0.5f;

        [Header("Off road")]
        public float offRoadSpeedMultiplier = 0.55f;
        public float offRoadDamping = 2.5f;

        public CarInputSource input;
        public bool InputEnabled { get; set; } = true;
        public bool OffRoad { get; set; }

        public float Speed => rb != null ? rb.GetVelocity().magnitude : 0f;
        public float ForwardSpeed { get; private set; }
        public float LateralSpeed { get; private set; }
        public bool IsDrifting { get; private set; }
        public bool IsBoosting { get; private set; }
        public float Boost01 { get; private set; }

        /// <summary>Fired on collisions with the impact speed. The camera uses it for shake.</summary>
        public event System.Action<float> Impact;

        Rigidbody2D rb;
        CarInputState state;

        void Awake() => rb = GetComponent<Rigidbody2D>();

        void Update()
        {
            state = InputEnabled && input != null ? input.Read() : default;
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            Vector2 fwd = transform.up;
            Vector2 right = transform.right;
            Vector2 v = rb.GetVelocity();
            ForwardSpeed = Vector2.Dot(v, fwd);
            LateralSpeed = Vector2.Dot(v, right);

            // Boost meter
            IsBoosting = state.Boost && Boost01 > 0f && ForwardSpeed > 1f;
            if (IsBoosting) Boost01 = Mathf.Max(0f, Boost01 - boostDrainPerSecond * dt);
            IsDrifting = Mathf.Abs(LateralSpeed) > driftSlideThreshold && v.magnitude > 5f;
            if (IsDrifting && !IsBoosting) Boost01 = Mathf.Min(1f, Boost01 + boostChargePerSecond * dt);

            float topSpeed = maxSpeed * (IsBoosting ? boostSpeedMultiplier : 1f) * (OffRoad ? offRoadSpeedMultiplier : 1f);
            float accel = acceleration * (IsBoosting ? boostAccelMultiplier : 1f);
            float throttle = IsBoosting ? 1f : state.Throttle;

            // Engine and brakes
            if (throttle > 0.01f)
            {
                if (ForwardSpeed < topSpeed) rb.AddForce(fwd * accel * throttle * rb.mass);
            }
            else if (throttle < -0.01f)
            {
                if (ForwardSpeed > 0.5f) rb.AddForce(fwd * brakeForce * throttle * rb.mass);
                else if (ForwardSpeed > -reverseMaxSpeed) rb.AddForce(fwd * acceleration * 0.6f * throttle * rb.mass);
            }

            // Rolling resistance
            float damping = Mathf.Abs(throttle) < 0.01f ? coastDamping : 0.15f;
            if (state.Drift) damping += 0.6f;
            if (OffRoad) damping += offRoadDamping;
            rb.SetDamping(damping);

            // Ease back under the speed cap (after a boost ends or when hitting grass)
            v = rb.GetVelocity();
            if (v.magnitude > topSpeed * 1.02f)
                rb.SetVelocity(Vector2.Lerp(v, v.normalized * topSpeed, 3f * dt));

            // Tyre grip: keep forward velocity, bleed sideways velocity
            v = rb.GetVelocity();
            Vector2 forwardVel = fwd * Vector2.Dot(v, fwd);
            Vector2 sideVel = right * Vector2.Dot(v, right);
            float keep = Mathf.Pow(state.Drift ? driftGrip : grip, dt * 50f);
            rb.SetVelocity(forwardVel + sideVel * keep);

            // Steering scales with speed and flips when reversing
            float speedFactor = Mathf.Clamp01(Mathf.Abs(ForwardSpeed) / speedForFullSteer);
            float dir = ForwardSpeed >= -0.1f ? 1f : -1f;
            float turn = state.Steer * turnSpeed * speedFactor * dir * (state.Drift ? driftTurnMultiplier : 1f);
            rb.MoveRotation(rb.rotation - turn * dt);
        }

        void OnCollisionEnter2D(Collision2D c) => Impact?.Invoke(c.relativeVelocity.magnitude);

        public void ResetState(Vector2 pos, float angle)
        {
            if (rb == null) rb = GetComponent<Rigidbody2D>();
            rb.SetVelocity(Vector2.zero);
            rb.angularVelocity = 0f;
            rb.position = pos;
            rb.rotation = angle;
            transform.SetPositionAndRotation(pos, Quaternion.Euler(0, 0, angle));
            Boost01 = 0f;
            IsBoosting = IsDrifting = false;
            state = default;
        }
    }
}
