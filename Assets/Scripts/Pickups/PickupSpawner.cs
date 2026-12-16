using UnityEngine;

namespace DuskDrift
{
    /// <summary>Scatters coins, item boxes, shield orbs and oil slicks around the circuit.</summary>
    public static class PickupSpawner
    {
        public static Transform Build(TrackPath track, int seed)
        {
            var root = new GameObject("Pickups").transform;
            var rng = new System.Random(seed + 101);
            var coin = PickupSprites.Coin();
            var box = PickupSprites.ItemBox();
            var orb = PickupSprites.ShieldOrb();
            int n = track.Count;
            float hw = track.HalfWidth;

            Vector2 At(float frac, float lateral)
            {
                int i = track.Wrap(Mathf.RoundToInt(frac * n));
                return track.Point(i) + track.Normal(i) * lateral;
            }

            // Item boxes: a row of three across the road
            foreach (float f in new[] { 0.12f, 0.33f, 0.56f, 0.79f })
                for (int k = -1; k <= 1; k++)
                    Pickup.Create(PickupKind.ItemBox, box, At(f, k * hw * 0.5f), 1f, root, 0.7f);

            // Shield orbs
            foreach (float f in new[] { 0.22f, 0.67f, 0.9f })
                Pickup.Create(PickupKind.ShieldOrb, orb, At(f, ((float)rng.NextDouble() - 0.5f) * hw), 1f, root, 0.7f);

            // Coin lines that weave a little
            foreach (float f in new[] { 0.07f, 0.17f, 0.27f, 0.39f, 0.47f, 0.6f, 0.72f, 0.84f })
            {
                float lat = ((float)rng.NextDouble() - 0.5f) * hw;
                for (int c = 0; c < 7; c++)
                {
                    float w = Mathf.Sin(c * 0.7f) * hw * 0.25f;
                    Pickup.Create(PickupKind.Coin, coin, At(f + c * 3.2f / n, Mathf.Clamp(lat + w, -hw * 0.8f, hw * 0.8f)), 1f, root, 0.5f);
                }
            }

            // Oil slicks
            var oil = PickupSprites.Oil(rng);
            foreach (float f in new[] { 0.15f, 0.45f, 0.7f })
                Pickup.Create(PickupKind.Oil, oil, At(f, ((float)rng.NextDouble() - 0.5f) * hw * 1.2f), 0.7f, root, 2.2f);

            return root;
        }
    }
}
