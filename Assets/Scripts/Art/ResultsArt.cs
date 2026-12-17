using UnityEngine;

namespace DuskDrift
{
    /// <summary>
    /// Pixel art for the results screen: trophy, checkered flags, reward icons, stopwatch and the restart arrow.
    /// Every function returns a square canvas (bottom-up rows).
    /// </summary>
    public static class ResultsArt
    {
        static readonly Color Outline = new Color(0.09f, 0.06f, 0.13f);

        /// <summary>Paints a picture from strings (top row first). Each character is looked up in the key; '.' is empty.</summary>
        static void Stamp(PixelCanvas cv, int ox, int oy, string[] rows, string keys, Color[] cols)
        {
            for (int r = 0; r < rows.Length; r++)
                for (int x = 0; x < rows[r].Length; x++)
                {
                    int k = keys.IndexOf(rows[r][x]);
                    if (k >= 0) cv.Plot(ox + x, oy + rows.Length - 1 - r, cols[k]);
                }
        }

        /// <summary>Adds a one-pixel dark outline around everything painted so far.</summary>
        static void Outlined(PixelCanvas cv)
        {
            int n = cv.Size;
            var copy = (Color[])cv.Px.Clone();
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    if (copy[y * n + x].a > 0.5f) continue;
                    bool edge = false;
                    for (int dy = -1; dy <= 1 && !edge; dy++)
                        for (int dx = -1; dx <= 1 && !edge; dx++)
                        {
                            if (dx == 0 && dy == 0) continue;
                            int xx = x + dx, yy = y + dy;
                            if (xx >= 0 && yy >= 0 && xx < n && yy < n && copy[yy * n + xx].a > 0.5f) edge = true;
                        }
                    if (edge) cv.Px[y * n + x] = Outline;
                }
        }

        public static PixelCanvas Trophy()
        {
            var cv = new PixelCanvas(40) { Wrap = false };
            Color hi = new Color(1f, 0.95f, 0.62f), gold = new Color(1f, 0.78f, 0.18f), mid = new Color(0.93f, 0.60f, 0.10f),
                  dark = new Color(0.66f, 0.36f, 0.06f), wood = new Color(0.36f, 0.20f, 0.20f), woodHi = new Color(0.52f, 0.30f, 0.28f),
                  plate = new Color(0.98f, 0.86f, 0.45f);
            string[] art =
            {
                "......gggggggggggggggggggggg......",
                ".....ghhhhhhhggggggggggggmmmd.....",
                ".ggggghhhhhgggggggggggggmmmmdgggg.",
                "gmmmmghhhhgggggggggggggmmmmmdmmmmd",
                "gm...ghhhhgggggggggggggmmmmmd...md",
                "gm...ghhhgggggggggggggmmmmmmd...md",
                "gm...ghhhgggggggggggggmmmmmmd...md",
                ".gm..ghhhggggggggggggmmmmmmmd..md.",
                "..gm.ghhgggggggggggggmmmmmmmd.md..",
                "...gmmghhggggggggggggmmmmmmdmmd...",
                "....ggghhgggggggggggmmmmmmmdd.....",
                "......ghhggggggggggmmmmmmmdd......",
                ".......ghgggggggggmmmmmmmdd.......",
                "........gggggggggmmmmmmdd.........",
                "..........gggggmmmmmmdd...........",
                "............ggmmmmdd..............",
                ".............gmmmdd...............",
                "..............gmdd................",
                "..............gmdd................",
                ".............ggmmdd...............",
                "...........gghhgmmmdd.............",
                "..........ggggggmmmmdd............",
                ".........wwwwwwwwwwwwwwww.........",
                ".........WWWWWWWWWWWWWWWw.........",
                ".........WWWWppppppWWWWWw.........",
                ".........WWWWppppppWWWWWw.........",
                ".........WWWWWWWWWWWWWWWw.........",
                "........wwwwwwwwwwwwwwwwww........",
            };
            Stamp(cv, 3, 6, art, "hgmdwWp", new[] { hi, gold, mid, dark, wood, woodHi, plate });
            // a star on the cup and a sparkle
            Stamp(cv, 15, 23, new[] { "..h..", ".hhh.", "hhhhh", ".hhh.", ".h.h." }, "h", new[] { Color.white });
            Outlined(cv);
            Stamp(cv, 31, 34, new[] { ".w.", "www", ".w." }, "w", new[] { Color.white });
            return cv;
        }

        /// <summary>A waving checkered flag on a pole. dir = 1 flies to the right, -1 to the left.</summary>
        public static PixelCanvas Flag(int dir)
        {
            var cv = new PixelCanvas(32) { Wrap = false };
            Color pole = new Color(0.78f, 0.80f, 0.88f), poleDk = new Color(0.45f, 0.46f, 0.58f), w = new Color(0.97f, 0.97f, 1f), k = new Color(0.13f, 0.12f, 0.18f);
            int px = dir > 0 ? 3 : 28;
            for (int y = 1; y < 30; y++) { cv.Plot(px, y, pole); cv.Plot(px + (dir > 0 ? 1 : -1), y, poleDk); }
            cv.Disc(px + 0.5f, 30f, 1.6f, new Color(1f, 0.8f, 0.2f));
            const int fw = 22, fh = 16;
            for (int x = 0; x < fw; x++)
            {
                int top = 29 + Mathf.RoundToInt(Mathf.Sin(x * 0.38f) * 1.5f) - x / 8;
                bool fold = Mathf.Cos(x * 0.38f) < -0.4f;   // the side of each ripple facing away from the light
                for (int y = 0; y < fh; y++)
                {
                    Color c = ((x / 4) + (y / 4)) % 2 == 0 ? w : k;
                    if (fold) c = Color.Lerp(c, k, 0.25f);
                    cv.Plot(dir > 0 ? px + 2 + x : px - 2 - x, top - y, c);
                }
            }
            Outlined(cv);
            return cv;
        }

        public static PixelCanvas Star()
        {
            var cv = new PixelCanvas(16) { Wrap = false };
            Color hi = new Color(1f, 0.95f, 0.6f), body = new Color(1f, 0.72f, 0.18f), dk = new Color(0.85f, 0.45f, 0.08f);
            var pts = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float a = (90f + i * 36f) * Mathf.Deg2Rad, r = i % 2 == 0 ? 7.2f : 3.2f;
                pts[i] = new Vector2(8f + Mathf.Cos(a) * r, 7.6f + Mathf.Sin(a) * r);
            }
            cv.Poly(pts, body);
            cv.Rect(7, 6, 8, 9, hi);
            cv.Rect(9, 3, 11, 4, dk);
            Outlined(cv);
            return cv;
        }

        public static PixelCanvas Coin()
        {
            var cv = new PixelCanvas(16) { Wrap = false };
            cv.Disc(8, 8, 7f, new Color(0.80f, 0.48f, 0.06f));
            cv.Disc(8, 8, 6f, new Color(1f, 0.80f, 0.20f));
            cv.Disc(7.5f, 8.5f, 4f, new Color(1f, 0.90f, 0.45f));
            cv.Rect(7, 5, 8, 11, new Color(0.85f, 0.56f, 0.10f));
            cv.Rect(4, 10, 4, 11, Color.white);
            Outlined(cv);
            return cv;
        }

        public static PixelCanvas Stopwatch()
        {
            var cv = new PixelCanvas(16) { Wrap = false };
            Color rim = new Color(0.80f, 0.84f, 0.95f), face = new Color(0.16f, 0.13f, 0.30f), hand = new Color(1f, 0.82f, 0.3f);
            cv.Rect(7, 13, 8, 15, rim);
            cv.Rect(6, 15, 9, 15, rim);
            cv.Disc(8, 7, 6.2f, rim);
            cv.Disc(8, 7, 4.6f, face);
            cv.Line(8, 7, 8, 10.5f, 1f, hand);
            cv.Line(8, 7, 10.5f, 7, 1f, hand);
            Outlined(cv);
            return cv;
        }

        /// <summary>A circular "try again" arrow in white, drawn on a transparent square.</summary>
        public static PixelCanvas RestartArrow()
        {
            var cv = new PixelCanvas(24) { Wrap = false };
            for (int a = 60; a <= 335; a += 3)
            {
                float r = a * Mathf.Deg2Rad;
                cv.Disc(12f + Mathf.Cos(r) * 7f, 12f + Mathf.Sin(r) * 7f, 1.5f, Color.white);
            }
            // arrow head at the 60 degree end, pointing clockwise into the gap
            float h = 60f * Mathf.Deg2Rad;
            var at = new Vector2(12f + Mathf.Cos(h) * 7f, 12f + Mathf.Sin(h) * 7f);
            var t = new Vector2(Mathf.Sin(h), -Mathf.Cos(h));   // clockwise tangent
            var n = new Vector2(Mathf.Cos(h), Mathf.Sin(h));    // outward
            cv.Poly(new[] { at + n * 4.5f, at + t * 5f, at - n * 4.5f }, Color.white);
            return cv;
        }
    }
}
