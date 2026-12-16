using UnityEngine;

namespace DuskDrift
{
    /// <summary>
    /// Arcade top-down car. Grip is faked by bleeding off sideways velocity every physics step;
    /// holding Drift lowers grip so the car slides. Drifting charges the boost meter.
    /// Also owns the shield, the held power-up, coins, spin-outs and the dashboard engine sim.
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

        [Header("Shield and power-ups")]
        public float shieldDuration = 4f;
        public int maxShieldCharges = 2;
        public float shieldMassMultiplier = 2.5f;
        public float turboDuration = 2.5f;
        public float spinDuration = 1.1f;

        public CarInputSource input;
        public bool InputEnabled { get; set; } = true;
        public bool OffRoad { get; set; }
        public float BaseMass { get; set; } = 1f;
        /// <summary>Slick, bouncy physics material used while the shield is up.</summary>
        public PhysicsMaterial2D shieldMaterial;

        public float Speed => rb != null ? rb.GetVelocity().magnitude : 0f;
        public float ForwardSpeed { get; private set; }
        public float LateralSpeed { get; private set; }
        public bool IsDrifting { get; private set; }
        public bool IsBoosting { get; private set; }
        public float Boost01 { get; private set; }
        public float TopSpeed => maxSpeed * boostSpeedMultiplier;
        public float ThrottleInput => state.Throttle;

        public int ShieldCharges { get; set; }
        public float ShieldTime { get; private set; }
        public bool ShieldActive => ShieldTime > 0f;
        public PowerUp Held { get; set; }
        public float TurboTime { get; private set; }
        public float SpinTime { get; private set; }
        public int Coins { get; set; }
        public readonly EngineSim Engine = new EngineSim();

        /// <summary>Fired on collisions with the impact speed. The camera uses it for shake.</summary>
        public event System.Action<float> Impact;
        public event System.Action<PowerUp> PowerUpUsed;

        Rigidbody2D rb;
        Collider2D bodyCollider;
        PhysicsMaterial2D normalMaterial;
        CarInputState state;

        void Awake()
        {
            rb = GetComponent<Rigidbody2D>();
            bodyCollider = GetComponent<Collider2D>();
            if (bodyCollider != null) normalMaterial = bodyCollider.sharedMaterial;
        }

        void Update()
        {
            state = InputEnabled && input != null ? input.Read() : default;
            if (state.ShieldPressed) TryShield();
            if (state.PowerUpPressed) UsePowerUp();
            Engine.Step(ForwardSpeed, TopSpeed, Mathf.Max(0f, state.Throttle), Time.deltaTime);
        }

        public bool TryShield()
        {
            if (ShieldActive || ShieldCharges <= 0 || SpinTime > 0f) return false;
            ShieldCharges--;
            ShieldTime = shieldDuration;
            ApplyShieldPhysics(true);
            return true;
        }

        public void UsePowerUp()
        {
            var p = Held;
            if (p == PowerUp.None) return;
            Held = PowerUp.None;
            switch (p)
            {
                case PowerUp.Turbo: TurboTime = turboDuration; break;
                case PowerUp.Refill: Boost01 = 1f; break;
                case PowerUp.OilDrop: Pickup.DropOil(this, -transform.up * 1.6f + transform.position); break;
            }
            PowerUpUsed?.Invoke(p);
        }

        /// <summary>Oil slick: lose control for a moment. The shield protects against it.</summary>
        public bool SpinOut()
        {
            if (ShieldActive || SpinTime > 0f) return false;
            SpinTime = spinDuration;
            rb.angularVelocity = (Random.value < 0.5f ? -1f : 1f) * 620f;
            Impact?.Invoke(6f);
            return true;
        }

        void ApplyShieldPhysics(bool on)
        {
            if (rb != null) rb.mass = on ? BaseMass * shieldMassMultiplier : BaseMass;
            if (bodyCollider != null && shieldMaterial != null) bodyCollider.sharedMaterial = on ? shieldMaterial : normalMaterial;
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            Vector2 fwd = transform.up;
            Vector2 right = transform.right;
            Vector2 v = rb.GetVelocity();
            ForwardSpeed = Vector2.Dot(v, fwd);
            LateralSpeed = Vector2.Dot(v, right);

            if (ShieldTime > 0f)
            {
                ShieldTime = Mathf.Max(0f, ShieldTime - dt);
                if (ShieldTime <= 0f) ApplyShieldPhysics(false);
            }
            if (TurboTime > 0f) TurboTime = Mathf.Max(0f, TurboTime - dt);
            bool spinning = SpinTime > 0f;
            if (spinning) SpinTime = Mathf.Max(0f, SpinTime - dt);

            CarInputState s = spinning ? default : state;

            // Boost: the meter boost drains, the turbo power-up does not
            bool meterBoost = s.Boost && Boost01 > 0f && ForwardSpeed > 1f;
            IsBoosting = meterBoost || TurboTime > 0f;
            if (meterBoost && TurboTime <= 0f) Boost01 = Mathf.Max(0f, Boost01 - boostDrainPerSecond * dt);
            IsDrifting = Mathf.Abs(LateralSpeed) > driftSlideThreshold && v.magnitude > 5f;
            if (IsDrifting && !IsBoosting) Boost01 = Mathf.Min(1f, Boost01 + boostChargePerSecond * dt);

            float topSpeed = maxSpeed * (IsBoosting ? boostSpeedMultiplier : 1f) * (OffRoad ? offRoadSpeedMultiplier : 1f);
            float accel = acceleration * (IsBoosting ? boostAccelMultiplier : 1f);
            float throttle = IsBoosting ? 1f : s.Throttle;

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
            if (s.Drift) damping += 0.6f;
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
            float gripNow = spinning ? 0.995f : (s.Drift ? driftGrip : grip);
            float keep = Mathf.Pow(gripNow, dt * 50f);
            rb.SetVelocity(forwardVel + sideVel * keep);

            // Steering scales with speed and flips when reversing
            if (!spinning)
            {
                float speedFactor = Mathf.Clamp01(Mathf.Abs(ForwardSpeed) / speedForFullSteer);
                float dir = ForwardSpeed >= -0.1f ? 1f : -1f;
                float turn = s.Steer * turnSpeed * speedFactor * dir * (s.Drift ? driftTurnMultiplier : 1f);
                rb.MoveRotation(rb.rotation - turn * dt);
            }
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
            ShieldTime = TurboTime = SpinTime = 0f;
            Held = PowerUp.None;
            Coins = 0;
            ApplyShieldPhysics(false);
            Engine.Reset();
        }
    }
}
