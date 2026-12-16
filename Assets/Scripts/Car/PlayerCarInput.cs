namespace DuskDrift
{
    /// <summary>Keyboard / gamepad driver for the player car.</summary>
    public class PlayerCarInput : CarInputSource
    {
        public override CarInputState Read()
        {
            return new CarInputState
            {
                Throttle = GameInput.Throttle(),
                Steer = GameInput.Steer(),
                Drift = GameInput.Drift(),
                Boost = GameInput.Boost()
            };
        }
    }
}
