namespace DuskDrift
{
    public enum PowerUp { None, Turbo, Refill, OilDrop }

    public static class PowerUpInfo
    {
        public static string Label(PowerUp p)
        {
            switch (p)
            {
                case PowerUp.Turbo: return "TURBO";
                case PowerUp.Refill: return "OVERCHARGE";
                case PowerUp.OilDrop: return "OIL DROP";
                default: return "-";
            }
        }
    }
}
