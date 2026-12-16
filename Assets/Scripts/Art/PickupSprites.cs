using UnityEngine;

namespace DuskDrift
{
    /// <summary>Pixel sprites for coins, item boxes, shield orbs, oil slicks and the shield ring.</summary>
    public static class PickupSprites
    {
        static Color Alpha(Color c, float a) { c.a = a; return c; }

        public static Sprite Coin()
        {
            var cv = new PixelCanvas(12);
            cv.Disc(6, 6, 5.5f, new Color(0.62f, 0.38f, 0.05f));
            cv.Disc(6, 6, 4.6f, new Color(1f, 0.80f, 0.20f));
            cv.Disc(6, 6, 3.0f, new Color(1f, 0.90f, 0.45f));
            cv.Rect(5, 4, 6, 8, new Color(0.85f, 0.58f, 0.10f));
            cv.Plot(3, 8, Color.white);
            return cv.ToSprite(12f);
        }

        public static Sprite ItemBox()
        {
            var cv = new PixelCanvas(16);
            Color dark = new Color(0.20f, 0.10f, 0.45f), body = new Color(0.55f, 0.35f, 0.95f), light = new Color(0.80f, 0.70f, 1f);
            cv.Rect(1, 1, 14, 14, dark);
            cv.Rect(2, 2, 13, 13, body);
            cv.Rect(2, 12, 13, 13, light);
            cv.Rect(2, 2, 2, 13, light);
            string[] q = { ".###.", "#...#", "....#", "...#.", "..#..", ".....", "..#.." };
            for (int y = 0; y < q.Length; y++)
                for (int x = 0; x < 5; x++)
                    if (q[y][x] == '#') cv.Plot(5 + x, 11 - y, Color.white);
            return cv.ToSprite(12f);
        }

        public static Sprite ShieldOrb()
        {
            var cv = new PixelCanvas(16);
            cv.Disc(8, 8, 7.5f, new Color(0.05f, 0.30f, 0.55f));
            cv.Disc(8, 8, 6.4f, new Color(0.25f, 0.75f, 1f));
            cv.Disc(8, 8, 4.2f, new Color(0.10f, 0.45f, 0.80f));
            cv.Disc(8, 8, 3.2f, new Color(0.55f, 0.90f, 1f));
            cv.Rect(7, 5, 8, 10, Color.white);
            cv.Rect(5, 8, 10, 8, Color.white);
            return cv.ToSprite(10f);
        }

        public static Sprite Oil(System.Random r)
        {
            var cv = new PixelCanvas(32);
            var dark = new Color(0.05f, 0.03f, 0.10f, 0.92f);
            for (int i = 0; i < 6; i++)
                cv.Disc(16 + (float)(r.NextDouble() - 0.5) * 9f, 16 + (float)(r.NextDouble() - 0.5) * 9f, 4.5f + (float)r.NextDouble() * 3f, dark);
            cv.Disc(16, 16, 7f, dark);
            cv.Ellipse(12, 19, 3.2f, 1.6f, 30, new Color(0.45f, 0.30f, 0.80f, 0.55f));
            cv.Plot(20, 13, new Color(0.35f, 0.85f, 0.75f, 0.6f));
            return cv.ToSprite(8f);
        }

        public static Sprite ShieldRing()
        {
            var cv = new PixelCanvas(48);
            for (int y = 0; y < 48; y++)
                for (int x = 0; x < 48; x++)
                {
                    float dx = x + 0.5f - 24f, dy = y + 0.5f - 24f, d = Mathf.Sqrt(dx * dx + dy * dy) / 24f;
                    if (d > 1f) continue;
                    float ring = Mathf.Clamp01(1f - Mathf.Abs(d - 0.92f) / 0.08f);
                    float fill = 0.14f * d * d;
                    cv.Px[y * 48 + x] = new Color(0.45f, 0.9f, 1f, Mathf.Clamp01(ring * 0.9f + fill));
                }
            return cv.ToSprite(16f, true);
        }
    }
}
