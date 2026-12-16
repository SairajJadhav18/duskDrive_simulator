using UnityEngine;

namespace DuskDrift
{
    /// <summary>Pixel-art props (top-down view) painted in code.</summary>
    public static class DecorSprites
    {
        const float PPU = 8f;
        static float R(System.Random r, float a, float b) => a + (b - a) * (float)r.NextDouble();

        public static Sprite Palm(Color leaf, System.Random r)
        {
            var cv = new PixelCanvas(32);
            Color dark = Color.Lerp(leaf, Color.black, 0.3f), light = Color.Lerp(leaf, Color.white, 0.2f);
            int fronds = 8;
            float off = R(r, 0, 40);
            for (int pass = 0; pass < 2; pass++)
                for (int f = 0; f < fronds; f++)
                {
                    float a = (off + f * 360f / fronds + R(r, -8, 8)) * Mathf.Deg2Rad;
                    float len = R(r, 11, 14), bend = R(r, -1.8f, 1.8f);
                    for (float t = 0.1f; t <= 1f; t += 0.04f)
                    {
                        float d = t * len, side = Mathf.Sin(t * Mathf.PI) * bend;
                        float x = 16f + Mathf.Cos(a) * d - Mathf.Sin(a) * side;
                        float y = 16f + Mathf.Sin(a) * d + Mathf.Cos(a) * side;
                        float w = Mathf.Lerp(3.2f, 0.8f, t);
                        cv.Disc(x, y, pass == 0 ? w / 2f : w / 4f, pass == 0 ? dark : light);
                    }
                }
            cv.Disc(16, 16, 2.8f, new Color(0.30f, 0.18f, 0.10f));
            cv.Disc(15.4f, 16.6f, 1.2f, new Color(0.50f, 0.32f, 0.18f));
            return cv.ToSprite(PPU);
        }

        public static Sprite Umbrella(Color c1, Color c2)
        {
            var cv = new PixelCanvas(24);
            for (int y = 0; y < 24; y++)
                for (int x = 0; x < 24; x++)
                {
                    float dx = x + 0.5f - 12f, dy = y + 0.5f - 12f, d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d > 11f) continue;
                    int sector = Mathf.FloorToInt((Mathf.Atan2(dy, dx) + Mathf.PI) / (2f * Mathf.PI) * 8f);
                    Color c = sector % 2 == 0 ? c1 : c2;
                    if (d > 10f) c = Color.Lerp(c, Color.black, 0.25f);
                    else if (dx + dy < -6f) c = Color.Lerp(c, Color.white, 0.12f);
                    cv.Plot(x, y, c);
                }
            cv.Disc(12, 12, 1.4f, new Color(0.25f, 0.18f, 0.14f));
            return cv.ToSprite(PPU);
        }

        public static Sprite Rock(Color color, System.Random r)
        {
            var cv = new PixelCanvas(16);
            Color dark = Color.Lerp(color, Color.black, 0.3f), light = Color.Lerp(color, Color.white, 0.3f);
            var pts = new Vector3[3];
            for (int i = 0; i < 3; i++) pts[i] = new Vector3(8f + R(r, -2.5f, 2.5f), 8f + R(r, -2.5f, 2.5f), R(r, 3f, 4.6f));
            foreach (var p in pts) cv.Disc(p.x + 0.6f, p.y - 0.6f, p.z, dark);
            foreach (var p in pts) cv.Disc(p.x, p.y, p.z, color);
            foreach (var p in pts) cv.Disc(p.x - 0.9f, p.y + 0.9f, p.z * 0.5f, light);
            cv.Plot(9, 6, dark); cv.Plot(10, 6, dark); cv.Plot(10, 5, dark);
            return cv.ToSprite(PPU);
        }

        public static Sprite Cactus(Color green, Color flower)
        {
            var cv = new PixelCanvas(16);
            Color dark = Color.Lerp(green, Color.black, 0.35f), light = Color.Lerp(green, Color.white, 0.25f);
            cv.Disc(8.5f, 7.5f, 6.5f, Alpha(Color.black, 0.25f));
            cv.Disc(8, 8, 6.3f, dark);
            cv.Disc(8, 8, 5.4f, green);
            for (int k = 0; k < 8; k++)
            {
                float a = k * Mathf.PI / 4f;
                cv.Line(8 + Mathf.Cos(a) * 2.2f, 8 + Mathf.Sin(a) * 2.2f, 8 + Mathf.Cos(a) * 5.6f, 8 + Mathf.Sin(a) * 5.6f, 1f, dark);
                cv.Plot(Mathf.RoundToInt(8 + Mathf.Cos(a) * 6.6f), Mathf.RoundToInt(8 + Mathf.Sin(a) * 6.6f), light);
            }
            cv.Disc(8, 8, 2f, light);
            cv.Disc(8, 8, 1.1f, flower);
            return cv.ToSprite(PPU);
        }

        public static Sprite Lantern(Color c)
        {
            var cv = new PixelCanvas(12);
            cv.Disc(6, 6, 5.4f, new Color(0.16f, 0.04f, 0.06f));
            cv.Disc(6, 6, 4.4f, c);
            cv.Disc(6, 6, 2.8f, Color.Lerp(c, new Color(1f, 0.95f, 0.7f), 0.65f));
            cv.Rect(1, 6, 10, 6, Alpha(new Color(0.16f, 0.04f, 0.06f), 0.45f));
            cv.Rect(6, 1, 6, 10, Alpha(new Color(0.16f, 0.04f, 0.06f), 0.45f));
            cv.Disc(6, 6, 1.2f, new Color(1f, 0.98f, 0.85f));
            return cv.ToSprite(PPU);
        }

        public static Sprite Shoji(Color paper, Color frame)
        {
            var cv = new PixelCanvas(32);
            cv.Rect(3, 5, 28, 26, Alpha(Color.black, 0.0f));
            cv.Rect(4, 8, 27, 23, frame);
            cv.Rect(5, 9, 26, 22, paper);
            cv.Rect(8, 11, 23, 20, Color.Lerp(paper, Color.white, 0.12f));
            for (int x = 10; x <= 22; x += 4) cv.Rect(x, 9, x, 22, frame);
            for (int y = 12; y <= 20; y += 4) cv.Rect(5, y, 26, y, frame);
            return cv.ToSprite(PPU);
        }

        public static Sprite Glow()
        {
            var cv = new PixelCanvas(32);
            for (int y = 0; y < 32; y++)
                for (int x = 0; x < 32; x++)
                {
                    float dx = x + 0.5f - 16f, dy = y + 0.5f - 16f, d = Mathf.Sqrt(dx * dx + dy * dy) / 16f;
                    if (d < 1f) cv.Px[y * 32 + x] = new Color(1f, 1f, 1f, Mathf.Pow(1f - d, 2f));
                }
            return cv.ToSprite(PPU, true);
        }

        static Color Alpha(Color c, float a) { c.a = a; return c; }
    }
}
