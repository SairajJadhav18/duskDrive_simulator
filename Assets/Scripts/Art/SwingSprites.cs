using UnityEngine;

namespace DuskDrift
{
    /// <summary>Pixel art for the wrecking balls (castle) and bomber planes (beach). Square canvases, packed into the race atlas.</summary>
    public static class SwingSprites
    {
        static Color C(string hex) => ThemePalette.Hex(hex);
        static Color A(Color c, float a) { c.a = a; return c; }

        /// <summary>Soft round shadow; tinted and sized by the caller.</summary>
        public static PixelCanvas Shadow()
        {
            var cv = new PixelCanvas(16) { Wrap = false };
            cv.Disc(8, 8, 7.5f, new Color(0f, 0f, 0f, 0.25f));
            cv.Disc(8, 8, 6f, new Color(0f, 0f, 0f, 0.35f));
            cv.Disc(8, 8, 4f, new Color(0f, 0f, 0f, 0.4f));
            return cv;
        }

        /// <summary>Spiked iron ball with a bright rim so it reads against dark castle walls.</summary>
        public static PixelCanvas Ball()
        {
            var cv = new PixelCanvas(24) { Wrap = false };
            Color outline = C("#0B080E"), rim = C("#C9C2D6"), dark = C("#2A2433"), mid = C("#5E566C"), lite = C("#A79FB8"), red = C("#E0383E");
            for (int i = 0; i < 8; i++)
            {
                float a = i * Mathf.PI / 4f;
                cv.Line(12 + Mathf.Cos(a) * 8f, 12 + Mathf.Sin(a) * 8f, 12 + Mathf.Cos(a) * 11.5f, 12 + Mathf.Sin(a) * 11.5f, 3f, outline);
                cv.Line(12 + Mathf.Cos(a) * 8f, 12 + Mathf.Sin(a) * 8f, 12 + Mathf.Cos(a) * 10.5f, 12 + Mathf.Sin(a) * 10.5f, 1.5f, rim);
            }
            cv.Disc(12, 12, 9.5f, outline);
            cv.Disc(12, 12, 8.6f, rim);
            cv.Disc(12, 12, 7.8f, dark);
            cv.Disc(12, 12, 6.8f, mid);
            cv.Disc(10, 14, 4.5f, lite);
            cv.Rect(5, 11, 19, 12, red);     // warning band round the middle
            cv.Disc(9, 15, 2f, Color.white);
            cv.Rect(11, 20, 12, 22, outline);   // eye bolt
            return cv;
        }

        public static PixelCanvas Chain()
        {
            var cv = new PixelCanvas(8) { Wrap = false };
            Color outline = C("#0B080E"), lite = C("#D3CDDF"), mid = C("#8A829A");
            for (int y = 0; y < 8; y++)
            {
                bool link = y % 4 < 2;
                if (link) { cv.Rect(1, y, 6, y, outline); cv.Rect(2, y, 5, y, y % 4 == 0 ? lite : mid); }
                else cv.Rect(3, y, 4, y, outline);
            }
            return cv;
        }

        /// <summary>Flat hazard-striped strip laid across the road under the swing, so the danger zone is visible early.</summary>
        public static PixelCanvas WarnStrip()
        {
            var cv = new PixelCanvas(32) { Wrap = false };
            Color yel = new Color(1f, 0.78f, 0.1f, 0.85f), blk = new Color(0.08f, 0.05f, 0.06f, 0.85f);
            for (int y = 0; y < 32; y++)
                for (int x = 0; x < 32; x++)
                    cv.Plot(x, y, ((x + y) / 4) % 2 == 0 ? yel : blk);
            return cv;
        }

        public static PixelCanvas Pylon()
        {
            var cv = new PixelCanvas(8) { Wrap = false };
            Color dark = C("#22141C"), mid = C("#4B2B33"), lite = C("#7A4A4F");
            cv.Rect(1, 0, 6, 7, dark);
            cv.Rect(2, 0, 5, 7, mid);
            cv.Rect(2, 0, 2, 7, lite);
            for (int y = 1; y < 8; y += 3) cv.Rect(1, y, 6, y, dark);
            return cv;
        }

        /// <summary>The cross beam: red and black hazard stripes.</summary>
        public static PixelCanvas Beam()
        {
            var cv = new PixelCanvas(32) { Wrap = false };
            Color red = C("#FFC21A"), blk = C("#1A0F14");   // yellow and black, easier to spot than red on dark stone
            for (int y = 0; y < 32; y++)
                for (int x = 0; x < 32; x++)
                    cv.Plot(x, y, ((x + y) / 4) % 2 == 0 ? red : blk);
            cv.Rect(0, 31, 31, 31, C("#FF8A7A"));
            cv.Rect(0, 0, 31, 0, blk);
            return cv;
        }

        /// <summary>Bomber plane, side view, nose to the right.</summary>
        public static PixelCanvas Plane()
        {
            var cv = new PixelCanvas(32) { Wrap = false };
            Color body = C("#5A6B4C"), belly = C("#3C4A34"), dark = C("#1F2619"), lite = C("#93A57F"), red = C("#D8343F");
            cv.Ellipse(15, 16, 13, 4.2f, 0, body);
            cv.Ellipse(15, 14.5f, 12, 2.2f, 0, lite);
            cv.Ellipse(15, 13, 12, 1.6f, 0, belly);
            cv.Poly(new[] { new Vector2(2, 17), new Vector2(0, 24), new Vector2(5, 24), new Vector2(8, 18) }, body);   // tail fin
            cv.Poly(new[] { new Vector2(2, 15), new Vector2(0, 12), new Vector2(7, 14) }, belly);
            cv.Poly(new[] { new Vector2(11, 18), new Vector2(10, 27), new Vector2(16, 27), new Vector2(19, 18) }, belly); // far wing
            cv.Poly(new[] { new Vector2(12, 14), new Vector2(9, 6), new Vector2(15, 6), new Vector2(19, 14) }, body);    // near wing
            cv.Rect(9, 6, 15, 6, dark);
            cv.Ellipse(22, 19, 3.5f, 2.4f, 0, C("#9AD9F0"));   // canopy
            cv.Rect(26, 12, 28, 20, dark);                       // prop
            cv.Rect(27, 8, 28, 24, A(dark, 0.45f));
            cv.Disc(28, 16, 1.5f, red);
            cv.Rect(7, 15, 8, 16, red);
            return cv;
        }

        public static PixelCanvas PlaneShadow()
        {
            var cv = new PixelCanvas(32) { Wrap = false };
            Color s = new Color(0f, 0f, 0f, 0.4f);
            cv.Ellipse(16, 16, 14, 2.2f, 0, s);
            cv.Poly(new[] { new Vector2(13, 16), new Vector2(11, 3), new Vector2(15, 3), new Vector2(19, 16) }, s);
            cv.Poly(new[] { new Vector2(13, 16), new Vector2(11, 29), new Vector2(15, 29), new Vector2(19, 16) }, s);
            return cv;
        }

        public static PixelCanvas Bomb()
        {
            var cv = new PixelCanvas(12) { Wrap = false };
            Color dark = C("#15171C"), mid = C("#3A3F4A"), red = C("#E0383E");
            cv.Ellipse(6, 5.5f, 3.4f, 5f, 0, dark);
            cv.Ellipse(5.3f, 6.2f, 1.4f, 3f, 0, mid);
            cv.Rect(5, 9, 6, 11, dark);
            cv.Rect(2, 9, 3, 11, mid); cv.Rect(8, 9, 9, 11, mid);   // fins
            cv.Rect(5, 0, 6, 1, red);
            return cv;
        }

        /// <summary>The blinking target on the road where a bomb will land.</summary>
        public static PixelCanvas Reticle()
        {
            var cv = new PixelCanvas(24) { Wrap = false };
            Color red = new Color(1f, 0.15f, 0.15f, 0.95f), glow = new Color(1f, 0.2f, 0.2f, 0.28f);
            cv.Disc(12, 12, 11.5f, glow);
            for (int a = 0; a < 360; a += 4)
            {
                float r = a * Mathf.Deg2Rad;
                cv.Plot(Mathf.RoundToInt(12 + Mathf.Cos(r) * 10.5f), Mathf.RoundToInt(12 + Mathf.Sin(r) * 10.5f), red);
                cv.Plot(Mathf.RoundToInt(12 + Mathf.Cos(r) * 9.5f), Mathf.RoundToInt(12 + Mathf.Sin(r) * 9.5f), red);
            }
            cv.Rect(11, 2, 12, 21, red);
            cv.Rect(2, 11, 21, 12, red);
            cv.Disc(12, 12, 2f, Color.white);
            return cv;
        }

        public static PixelCanvas Blast()
        {
            var cv = new PixelCanvas(32) { Wrap = false };
            cv.Disc(16, 14, 14f, C("#B8281C"));
            cv.Disc(15, 15, 11.5f, C("#FF6A1F"));
            cv.Disc(15, 16, 8.5f, C("#FFB62E"));
            cv.Disc(15, 17, 5f, C("#FFF1A8"));
            cv.Disc(9, 24, 4f, C("#FF6A1F")); cv.Disc(23, 22, 3.5f, C("#FF6A1F")); cv.Disc(16, 28, 3f, C("#B8281C"));
            return cv;
        }

        public static PixelCanvas Scorch(System.Random rng)
        {
            var cv = new PixelCanvas(24) { Wrap = false };
            cv.Disc(12, 12, 11f, new Color(0.05f, 0.04f, 0.04f, 0.45f));
            cv.Disc(12, 12, 8f, new Color(0.04f, 0.03f, 0.03f, 0.8f));
            cv.Disc(12, 12, 4.5f, new Color(0.02f, 0.02f, 0.02f, 0.95f));
            for (int i = 0; i < 9; i++)
                cv.Plot(5 + rng.Next(14), 5 + rng.Next(14), i % 2 == 0 ? C("#FF7A22") : C("#FFB62E"));
            return cv;
        }
    }
}
