using UnityEngine;

namespace DuskDrift
{
    /// <summary>
    /// Pixel art for everything that sits on the road: pickups (coins, item boxes, shield orbs),
    /// hazards (oil, potholes, cones, road-works barriers), signs, and small effects (smoke, sparks, flame).
    /// Every function returns a square canvas; the race packs them all into one atlas.
    /// </summary>
    public static class PickupSprites
    {
        static Color A(Color c, float a) { c.a = a; return c; }
        static Color Dk(Color c, float f) => Color.Lerp(c, Color.black, f);

        // ---------------- pickups ----------------

        public static PixelCanvas Coin()
        {
            var cv = new PixelCanvas(12) { Wrap = false };
            cv.Disc(6, 6, 5.5f, new Color(0.62f, 0.38f, 0.05f));
            cv.Disc(6, 6, 4.6f, new Color(1f, 0.80f, 0.20f));
            cv.Disc(6, 6, 3.0f, new Color(1f, 0.90f, 0.45f));
            cv.Rect(5, 4, 6, 8, new Color(0.85f, 0.58f, 0.10f));
            cv.Plot(3, 8, Color.white);
            return cv;
        }

        public static PixelCanvas ItemBox()
        {
            var cv = new PixelCanvas(16) { Wrap = false };
            Color dark = new Color(0.20f, 0.10f, 0.45f), body = new Color(0.55f, 0.35f, 0.95f), light = new Color(0.80f, 0.70f, 1f);
            cv.Rect(1, 1, 14, 14, dark);
            cv.Rect(2, 2, 13, 13, body);
            cv.Rect(2, 12, 13, 13, light);
            cv.Rect(2, 2, 2, 13, light);
            string[] q = { ".###.", "#...#", "....#", "...#.", "..#..", ".....", "..#.." };
            for (int y = 0; y < q.Length; y++)
                for (int x = 0; x < 5; x++)
                    if (q[y][x] == '#') cv.Plot(5 + x, 11 - y, Color.white);
            return cv;
        }

        public static PixelCanvas ShieldOrb()
        {
            var cv = new PixelCanvas(16) { Wrap = false };
            cv.Disc(8, 8, 7.5f, new Color(0.05f, 0.30f, 0.55f));
            cv.Disc(8, 8, 6.4f, new Color(0.25f, 0.75f, 1f));
            cv.Disc(8, 8, 4.2f, new Color(0.10f, 0.45f, 0.80f));
            cv.Disc(8, 8, 3.2f, new Color(0.55f, 0.90f, 1f));
            cv.Rect(7, 5, 8, 10, Color.white);
            cv.Rect(5, 8, 10, 8, Color.white);
            return cv;
        }

        /// <summary>Soft bubble drawn over a shielded car.</summary>
        public static PixelCanvas ShieldBubble()
        {
            var cv = new PixelCanvas(32) { Wrap = false };
            for (int y = 0; y < 32; y++)
                for (int x = 0; x < 32; x++)
                {
                    float dx = x + 0.5f - 16f, dy = (y + 0.5f - 13f) * 1.25f, d = Mathf.Sqrt(dx * dx + dy * dy) / 15.5f;
                    if (d > 1f || y < 1) continue;
                    float ring = Mathf.Clamp01(1f - Mathf.Abs(d - 0.93f) / 0.09f);
                    float fill = 0.12f + 0.12f * d * d;
                    cv.Px[y * 32 + x] = new Color(0.45f, 0.9f, 1f, Mathf.Clamp01(ring * 0.85f + fill));
                }
            cv.Plot(10, 22, A(Color.white, 0.8f)); cv.Plot(11, 23, A(Color.white, 0.8f)); cv.Plot(9, 20, A(Color.white, 0.6f));
            return cv;
        }

        // ---------------- hazards (flat, seen from a low angle) ----------------

        /// <summary>Oil slick, drawn flat on the road.</summary>
        public static PixelCanvas Oil(System.Random r)
        {
            var cv = new PixelCanvas(32) { Wrap = false };
            var dark = new Color(0.05f, 0.03f, 0.10f, 0.92f);
            for (int i = 0; i < 6; i++)
                cv.Disc(16 + (float)(r.NextDouble() - 0.5) * 12f, 16 + (float)(r.NextDouble() - 0.5) * 8f, 4.5f + (float)r.NextDouble() * 3f, dark);
            cv.Ellipse(16, 16, 11f, 7f, 0, dark);
            cv.Ellipse(11, 19, 4f, 1.6f, 0, new Color(0.45f, 0.30f, 0.80f, 0.6f));
            cv.Ellipse(21, 13, 3f, 1.2f, 0, new Color(0.35f, 0.85f, 0.75f, 0.5f));
            return cv;
        }

        /// <summary>Pothole, drawn flat on the road: a dark broken hole with a lighter cracked rim.</summary>
        public static PixelCanvas Pothole(Color road, System.Random r)
        {
            var cv = new PixelCanvas(32) { Wrap = false };
            Color rim = Color.Lerp(road, Color.white, 0.18f), hole = Dk(road, 0.65f), deep = Dk(road, 0.85f);
            for (int i = 0; i < 7; i++)
                cv.Disc(16 + (float)(r.NextDouble() - 0.5) * 14f, 16 + (float)(r.NextDouble() - 0.5) * 8f, 3.5f + (float)r.NextDouble() * 3f, rim);
            cv.Ellipse(16, 16, 11f, 7.5f, 0, rim);
            cv.Ellipse(16, 15.5f, 9.5f, 6f, 0, hole);
            cv.Ellipse(16.5f, 15f, 6f, 3.5f, 0, deep);
            // cracks running out from the hole
            for (int k = 0; k < 4; k++)
            {
                float a = (float)r.NextDouble() * 6.28f;
                cv.Line(16 + Mathf.Cos(a) * 9f, 16 + Mathf.Sin(a) * 6f, 16 + Mathf.Cos(a) * 15f, 16 + Mathf.Sin(a) * 9.5f, 1f, hole);
            }
            return cv;
        }

        // ---------------- hazards (standing) ----------------

        public static PixelCanvas Cone()
        {
            var cv = new PixelCanvas(16) { Wrap = false };
            Color orange = new Color(1f, 0.45f, 0.10f), stripe = new Color(0.98f, 0.97f, 0.92f);
            cv.Ellipse(8, 1, 7f, 1.6f, 0, A(Color.black, 0.3f));
            cv.Rect(1, 0, 14, 1, Dk(orange, 0.35f));              // base
            for (int y = 2; y <= 14; y++)
            {
                float half = Mathf.Lerp(5.5f, 0.9f, (y - 2) / 12f);
                Color c = (y >= 5 && y <= 6) || (y >= 10 && y <= 11) ? stripe : orange;
                for (int x = Mathf.RoundToInt(8 - half); x < Mathf.RoundToInt(8 + half); x++)
                    cv.Plot(x, y, x < 7 ? c : Dk(c, 0.15f));
            }
            return cv;
        }

        /// <summary>Road-works barrier board with red and white chevrons on two legs.</summary>
        public static PixelCanvas Barrier(int dir)
        {
            var cv = new PixelCanvas(32) { Wrap = false };
            Color red = new Color(0.90f, 0.16f, 0.18f), white = new Color(0.98f, 0.96f, 0.92f), leg = new Color(0.30f, 0.30f, 0.34f);
            cv.Ellipse(16, 1, 15f, 1.6f, 0, A(Color.black, 0.3f));
            cv.Rect(4, 0, 5, 9, leg); cv.Rect(26, 0, 27, 9, leg);
            cv.Rect(2, 0, 7, 1, leg); cv.Rect(24, 0, 29, 1, leg);
            cv.Rect(0, 9, 31, 19, Dk(red, 0.4f));
            for (int y = 10; y <= 18; y++)
                for (int x = 1; x <= 30; x++)
                {
                    int k = dir >= 0 ? x + y : x - y + 40;
                    cv.Plot(x, y, (k / 5) % 2 == 0 ? red : white);
                }
            // amber warning lamp
            cv.Rect(15, 20, 16, 21, leg);
            cv.Disc(15.5f, 23.5f, 2.4f, new Color(1f, 0.72f, 0.15f));
            cv.Plot(15, 24, new Color(1f, 0.95f, 0.7f));
            return cv;
        }

        /// <summary>Road-works warning sign: a yellow diamond with a digger symbol, standing at the roadside.</summary>
        public static PixelCanvas RoadWorksSign()
        {
            var cv = new PixelCanvas(64) { Wrap = false };
            Color yellow = new Color(1f, 0.78f, 0.12f), ink = new Color(0.12f, 0.10f, 0.12f), pole = new Color(0.35f, 0.36f, 0.42f);
            cv.Ellipse(32, 1.5f, 8, 2f, 0, A(Color.black, 0.3f));
            cv.Rect(30, 0, 33, 26, pole);
            var outer = new[] { new Vector2(32, 60), new Vector2(58, 36), new Vector2(32, 12), new Vector2(6, 36) };
            var inner = new[] { new Vector2(32, 57), new Vector2(55, 36), new Vector2(32, 15), new Vector2(9, 36) };
            cv.Poly(outer, ink);
            cv.Poly(inner, yellow);
            // simple digger: body, arm, bucket, tracks
            cv.Rect(22, 28, 34, 33, ink);
            cv.Rect(26, 34, 31, 38, ink);
            cv.Line(34, 33, 41, 42, 2f, ink);
            cv.Line(41, 42, 45, 34, 2f, ink);
            cv.Rect(43, 30, 47, 34, ink);
            cv.Rect(21, 25, 35, 26, ink);
            return cv;
        }

        /// <summary>Lane-closed sign: a blue board with arrows showing which side to merge to.</summary>
        public static PixelCanvas MergeSign(int dir)
        {
            var cv = new PixelCanvas(64) { Wrap = false };
            Color blue = new Color(0.12f, 0.36f, 0.78f), white = new Color(0.98f, 0.97f, 0.95f), pole = new Color(0.35f, 0.36f, 0.42f);
            cv.Ellipse(32, 1.5f, 8, 2f, 0, A(Color.black, 0.3f));
            cv.Rect(30, 0, 33, 22, pole);
            cv.Rect(6, 22, 57, 58, white);
            cv.Rect(8, 24, 55, 56, blue);
            // three lane arrows; the closed one bends over (dir = side the traffic should move to)
            for (int k = 0; k < 3; k++)
            {
                int x = 17 + k * 15;
                bool closed = dir > 0 ? k == 0 : k == 2;
                if (!closed) { cv.Rect(x - 1, 28, x + 1, 46, white); cv.Poly(new[] { new Vector2(x - 5, 46), new Vector2(x + 6, 46), new Vector2(x + 0.5f, 53) }, white); }
                else
                {
                    cv.Rect(x - 1, 28, x + 1, 36, white);
                    cv.Line(x, 36, x + dir * 8, 46, 3f, white);
                    cv.Rect(x - 5, 39, x + 5, 41, new Color(0.9f, 0.15f, 0.2f));
                }
            }
            return cv;
        }

        /// <summary>Warning sign before the big jump: a yellow diamond with a ramp and a car mid-leap.</summary>
        public static PixelCanvas JumpSign()
        {
            var cv = new PixelCanvas(64) { Wrap = false };
            Color yellow = new Color(1f, 0.82f, 0.12f), ink = new Color(0.1f, 0.09f, 0.12f), pole = new Color(0.35f, 0.36f, 0.42f);
            cv.Ellipse(32, 1.5f, 8, 2f, 0, A(Color.black, 0.3f));
            cv.Rect(30, 0, 33, 20, pole);
            // diamond board
            cv.Poly(new[] { new Vector2(32, 21), new Vector2(61, 40), new Vector2(32, 62), new Vector2(3, 40) }, ink);
            cv.Poly(new[] { new Vector2(32, 24), new Vector2(57, 40), new Vector2(32, 58), new Vector2(7, 40) }, yellow);
            // ramp wedge and a little car in the air above it
            cv.Poly(new[] { new Vector2(14, 31), new Vector2(34, 31), new Vector2(34, 41) }, ink);
            cv.Rect(30, 47, 44, 50, ink);
            cv.Rect(33, 50, 40, 53, ink);
            cv.Disc(33, 46, 2.4f, ink); cv.Disc(42, 46, 2.4f, ink);
            // speed marks under the car
            cv.Rect(44, 41, 50, 41, ink); cv.Rect(46, 38, 51, 38, ink);
            return cv;
        }

        // ---------------- effects ----------------

        public static PixelCanvas Smoke()
        {
            var cv = new PixelCanvas(16) { Wrap = false };
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 16; x++)
                {
                    float dx = x + 0.5f - 8f, dy = y + 0.5f - 8f, d = Mathf.Sqrt(dx * dx + dy * dy) / 7.5f;
                    if (d > 1f) continue;
                    float a = (1f - d * d) * 0.85f;
                    float lit = dy > 0 ? 1f : 0.88f;
                    cv.Px[y * 16 + x] = new Color(lit, lit, lit, a);
                }
            return cv;
        }

        /// <summary>A dark, soft-edged tyre streak, stretched along the road for skid marks.</summary>
        public static PixelCanvas Skid()
        {
            var cv = new PixelCanvas(16) { Wrap = false };
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 16; x++)
                {
                    float d = Mathf.Abs(x + 0.5f - 8f) / 8f;
                    float a = Mathf.Clamp01((1f - d) * 2.2f) * (0.8f + 0.2f * (((x * 7 + y * 3) % 5) / 4f));
                    cv.Px[y * 16 + x] = new Color(0.04f, 0.04f, 0.05f, a);
                }
            return cv;
        }

        public static PixelCanvas Spark()
        {
            var cv = new PixelCanvas(8) { Wrap = false };
            cv.Disc(4, 4, 3.5f, new Color(1f, 0.6f, 0.15f, 0.7f));
            cv.Disc(4, 4, 2f, new Color(1f, 0.95f, 0.6f));
            return cv;
        }

        /// <summary>Exhaust flame for boosting, pointing up the screen (towards the camera it looks like a blue-white cone).</summary>
        public static PixelCanvas Flame()
        {
            var cv = new PixelCanvas(16) { Wrap = false };
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 16; x++)
                {
                    float dx = (x + 0.5f - 8f) / 7f, dy = (y + 0.5f - 7f) / 7f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d > 1f) continue;
                    Color c = d < 0.35f ? new Color(1f, 1f, 0.95f) : (d < 0.65f ? new Color(0.45f, 0.85f, 1f) : new Color(0.35f, 0.45f, 1f, 0.7f));
                    cv.Px[y * 16 + x] = c;
                }
            return cv;
        }
    }
}
