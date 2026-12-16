using UnityEngine;

namespace DuskDrift
{
    /// <summary>
    /// Keyboard, mouse and gamepad driver for the player car.
    /// Mouse: hold left button to accelerate towards the cursor, hold right button to brake / reverse.
    /// Steering keys (A / D, arrows, left stick) always win over the mouse.
    /// </summary>
    public class PlayerCarInput : CarInputSource
    {
        public Camera cam;
        public float mouseSteerAngle = 30f;

        public override CarInputState Read()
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

            bool gas = GameInput.MouseGas(), brake = GameInput.MouseBrake();
            if (gas) s.Throttle = Mathf.Max(s.Throttle, 1f);
            else if (brake) s.Throttle = Mathf.Min(s.Throttle, -1f);

            if ((gas || brake) && Mathf.Abs(s.Steer) < 0.01f && cam != null)
            {
                Vector3 mp = GameInput.MousePosition();
                mp.z = -cam.transform.position.z;
                Vector2 to = (Vector2)cam.ScreenToWorldPoint(mp) - (Vector2)transform.position;
                if (to.sqrMagnitude > 1f)
                {
                    float angle = Vector2.SignedAngle(transform.up, to);
                    s.Steer = Mathf.Clamp(-angle / mouseSteerAngle, -1f, 1f);
                }
            }
            return s;
        }
    }
}
