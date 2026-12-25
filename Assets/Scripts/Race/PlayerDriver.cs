using UnityEngine;

namespace DuskDrift
{
    /// <summary>
    /// Keyboard, mouse and gamepad driver for the player car.
    /// Keys: W/S gas and brake, A/D steer, Space drift, Left Shift boost, Q shield, E power-up.
    /// In the air: Q spin, E barrel roll, C side tilt.
    /// Mouse: hold left button for gas, right button to brake; while a button is held the car steers
    /// towards the side of the screen the cursor is on. Steering keys always win over the mouse.
    /// </summary>
    public class PlayerDriver : CarInputSource
    {
        public float mouseSteerRange = 0.28f;   // fraction of the screen width from the centre for full lock
        public float mouseDeadZone = 0.025f;

        public override CarInputState Read(Racer self, RaceWorld world)
        {
            var s = new CarInputState
            {
                Throttle = GameInput.Throttle(),
                Steer = GameInput.Steer(),
                Drift = GameInput.Drift(),
                Boost = GameInput.Boost(),
                ShieldPressed = GameInput.ShieldPressed(),
                PowerUpPressed = GameInput.PowerUpPressed()
            };

            // In the air Q, E and C do tricks; the shield and the held item stay untouched until the wheels are down
            if (self.Airborne)
            {
                s.TrickSpin = s.ShieldPressed;
                s.TrickRoll = s.PowerUpPressed;
                s.TrickTilt = GameInput.TrickTiltPressed();
                s.ShieldPressed = false;
                s.PowerUpPressed = false;
            }

            bool gas = GameInput.MouseGas(), brake = GameInput.MouseBrake();
            if (gas) s.Throttle = Mathf.Max(s.Throttle, 1f);
            else if (brake) s.Throttle = Mathf.Min(s.Throttle, -1f);

            if (GameSettings.MouseSteer && (gas || brake) && Mathf.Abs(s.Steer) < 0.01f && Screen.width > 0)
            {
                float off = GameInput.MousePosition().x / Screen.width - 0.5f;
                if (Mathf.Abs(off) > mouseDeadZone)
                    s.Steer = Mathf.Clamp((off - Mathf.Sign(off) * mouseDeadZone) * GameSettings.MouseSensitivity / mouseSteerRange, -1f, 1f);
            }
            return s;
        }
    }
}
