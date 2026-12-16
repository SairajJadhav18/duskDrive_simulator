using UnityEngine;

namespace DuskDrift
{
    public enum HorizonKind { Clouds, SeaBand, Islands, PalmRow, Mesas, Dunes, Stars, CastleFar, CastleNear }

    /// <summary>
    /// Wide, horizontally tiling skyline strips. Row 0 is the horizon, so every shape is painted upwards.
    /// </summary>
    public static class HorizonArt
    {
        public const int Size = 256;
        static float R(System.Random r, float a, float b) => a + (b - a) * (float)r.NextDouble();
        static Color A(Color c, float a) { c.a = a; return c; }
        static Color Dk(Color c, float f) => Color.Lerp(c, Color.black, f);
        static Color Lt(Color c, float f) => Color.Lerp(c, Color.white, f);

        public static PixelCanvas Generate(HorizonKind kind, Color a, Color b, Color c, int seed)
        {
            var cv = new PixelCanvas(Size);
            var r = new System.Random(seed);
            switch (kind)
            {
                case HorizonKind.Clouds: Clouds(cv, r, a, b); break;
                case HorizonKind.SeaBand: SeaBand(cv, r, a, b, c); break;
                case HorizonKind.Islands: Islands(cv, r, a, b); break;
                case HorizonKind.PalmRow: PalmRow(cv, r, a); break;
                case HorizonKind.Mesas: Mesas(cv, r, a, b, c); break;
                case HorizonKind.Dunes: Dunes(cv, r, a, b); break;
                case HorizonKind.Stars: Stars(cv, r, a, b); break;
                case HorizonKind.CastleFar: Castle(cv, r, a, b, c, true); break;
                case HorizonKind.CastleNear: Castle(cv, r, a, b, c, false); break;
            }
            return cv;
        }

        static void Clouds(PixelCanvas cv, System.Random r, Color light, Color shade)
        {
            for (int i = 0; i < 9; i++)
            {
                float cx = R(r, 0, Size), cy = R(r, 24, 66), rx = R(r, 18, 40), ry = R(r, 2.5f, 5f);
                cv.Ellipse(cx, cy - 1.5f, rx, ry, 0, A(shade, 0.85f));
                cv.Ellipse(cx, cy, rx * 0.95f, ry * 0.85f, 0, A(light, 0.95f));
                cv.Ellipse(cx + rx * 0.3f, cy + ry * 0.7f, rx * 0.45f, ry * 0.9f, 0, A(light, 0.95f));
                cv.Ellipse(cx - rx * 0.25f, cy + ry * 0.6f, rx * 0.35f, ry * 0.8f, 0, A(light, 0.95f));
            }
        }

        static void SeaBand(PixelCanvas cv, System.Random r, Color sea, Color glint, Color sunGlow)
        {
            for (int y = 0; y < 7; y++)
                for (int x = 0; x < Size; x++)
                    cv.Plot(x, y, Color.Lerp(sea, Dk(sea, 0.25f), 1f - y / 6f));
            for (int i = 0; i < 70; i++)
            {
                int x = r.Next(Size), y = r.Next(0, 6);
                cv.Plot(x, y, A(r.Next(3) == 0 ? sunGlow : glint, 0.9f));
                if (r.Next(2) == 0) cv.Plot(x + 1, y, A(glint, 0.7f));
            }
        }

        static void Islands(PixelCanvas cv, System.Random r, Color col, Color hi)
        {
            for (int i = 0; i < 4; i++)
            {
                float cx = i * 64f + R(r, 10, 50), w = R(r, 18, 34), h = R(r, 5, 11);
                for (int x = -(int)w; x <= (int)w; x++)
                {
                    float t = x / w;
                    int top = Mathf.RoundToInt(h * Mathf.Sqrt(Mathf.Max(0f, 1f - t * t)) + Mathf.Sin(x * 0.7f) * 0.8f);
                    for (int y = 0; y < top; y++) cv.Plot((int)cx + x, y, y > top - 2 ? Lt(col, 0.12f) : col);
                }
                int palms = r.Next(2, 5);
                for (int p = 0; p < palms; p++)
                {
                    float px = cx + R(r, -w * 0.6f, w * 0.6f);
                    float baseY = h * 0.8f, topY = baseY + R(r, 7, 12);
                    cv.Line(px, baseY, px + R(r, -1.5f, 1.5f), topY, 1.2f, col);
                    for (int f = 0; f < 5; f++)
                    {
                        float ang = Mathf.Lerp(-20f, 200f, f / 4f) * Mathf.Deg2Rad;
                        cv.Line(px, topY, px + Mathf.Cos(ang) * 5f, topY + Mathf.Sin(ang) * 3f - 1.5f, 1.2f, col);
                    }
                }
            }
        }

        static void PalmRow(PixelCanvas cv, System.Random r, Color col)
        {
            for (int x = 0; x < Size; x++) cv.Plot(x, 0, col);
            for (int x = 0; x < Size; x++) cv.Plot(x, 1, col);
            int count = 14;
            for (int i = 0; i < count; i++)
            {
                float px = i * Size / (float)count + R(r, -4, 4);
                float h = R(r, 14, 34), lean = R(r, -4, 4);
                for (float t = 0f; t <= 1f; t += 0.03f) cv.Disc(px + lean * t * t, 1 + h * t, 1.1f, col);
                float tx = px + lean, ty = 1 + h;
                int fronds = r.Next(6, 9);
                for (int f = 0; f < fronds; f++)
                {
                    float ang = Mathf.Lerp(-15f, 195f, f / (fronds - 1f)) * Mathf.Deg2Rad;
                    float len = R(r, 8, 13);
                    for (float t = 0.1f; t <= 1f; t += 0.07f)
                        cv.Disc(tx + Mathf.Cos(ang) * len * t, ty + Mathf.Sin(ang) * len * t * 0.7f - 6f * t * t, 1.1f, col);
                }
            }
        }

        static void Mesas(PixelCanvas cv, System.Random r, Color face, Color shade, Color top)
        {
            float p1 = R(r, 0, 6), p2 = R(r, 0, 6), p3 = R(r, 0, 6);
            float t = 2f * Mathf.PI / Size;
            for (int x = 0; x < Size; x++)
            {
                float raw = 0.55f * Mathf.Sin(t * 2f * x + p1) + 0.3f * Mathf.Sin(t * 5f * x + p2) + 0.15f * Mathf.Sin(t * 11f * x + p3);
                int h = 8 + Mathf.FloorToInt((raw + 1f) * 0.5f * 5f) * 8;   // stepped plateaus
                for (int y = 0; y < h; y++)
                {
                    Color col = (y / 5) % 2 == 0 ? face : Color.Lerp(face, shade, 0.45f);
                    if (y >= h - 2) col = top;
                    cv.Plot(x, y, col);
                }
            }
            for (int x = 1; x < Size; x++)   // shaded right edge of each plateau
            {
                int h0 = 0, h1 = 0;
                for (int y = 0; y < 60; y++) { if (cv.Get(x - 1, y).a > 0.5f) h0 = y + 1; if (cv.Get(x, y).a > 0.5f) h1 = y + 1; }
                if (h1 < h0) for (int y = h1; y < h0; y++) { cv.Plot(x - 1, y, shade); cv.Plot(x - 2, y, shade); }
            }
        }

        static void Dunes(PixelCanvas cv, System.Random r, Color sand, Color shade)
        {
            float p1 = R(r, 0, 6), p2 = R(r, 0, 6);
            float t = 2f * Mathf.PI / Size;
            for (int x = 0; x < Size; x++)
            {
                int h = 6 + Mathf.RoundToInt(7f * (Mathf.Sin(t * 3f * x + p1) * 0.6f + Mathf.Sin(t * 7f * x + p2) * 0.4f + 1f));
                for (int y = 0; y < h; y++) cv.Plot(x, y, y > h - 3 ? Lt(sand, 0.22f) : (y < 3 ? shade : sand));
            }
        }

        static void Stars(PixelCanvas cv, System.Random r, Color a, Color b)
        {
            for (int i = 0; i < 90; i++)
            {
                int x = r.Next(Size), y = r.Next(10, 75);
                var c = r.Next(4) == 0 ? b : a;
                cv.Plot(x, y, A(c, R(r, 0.4f, 1f)));
                if (r.Next(10) == 0) { cv.Plot(x + 1, y, A(c, 0.5f)); cv.Plot(x - 1, y, A(c, 0.5f)); cv.Plot(x, y + 1, A(c, 0.5f)); cv.Plot(x, y - 1, A(c, 0.5f)); }
            }
        }

        /// <summary>
        /// An endless castle of tilted rooms and pagoda roofs, drawn as a skyline. The far layer is dim with
        /// lit windows; the near layer is nearly black with strings of red lanterns.
        /// </summary>
        static void Castle(PixelCanvas cv, System.Random r, Color wall, Color roof, Color glow, bool far)
        {
            int blocks = far ? 9 : 6;
            for (int i = 0; i < blocks; i++)
            {
                float cx = (i + R(r, 0.1f, 0.9f)) * Size / blocks;
                float w = far ? R(r, 16, 30) : R(r, 20, 36), h = far ? R(r, 22, 58) : R(r, 14, 40);
                float tilt = R(r, -14, 14);
                float baseY = far ? R(r, 0, 8) : 0f;
                // body
                cv.RotRect(cx, baseY + h / 2f, w, h, tilt, wall);
                // stacked pagoda roofs
                int tiers = r.Next(1, far ? 4 : 3);
                for (int tier = 0; tier < tiers; tier++)
                {
                    float ty = baseY + h * (0.45f + 0.28f * tier) + 3f;
                    float tw = w * (1.25f - tier * 0.18f);
                    var c0 = PixelCanvas.Rot(cx, baseY + h / 2f, 0f, ty - (baseY + h / 2f), tilt);
                    cv.Poly(new[]
                    {
                        PixelCanvas.Rot(c0.x, c0.y, -tw * 0.62f, -1f, tilt), PixelCanvas.Rot(c0.x, c0.y, tw * 0.62f, -1f, tilt),
                        PixelCanvas.Rot(c0.x, c0.y, tw * 0.30f, 5f, tilt), PixelCanvas.Rot(c0.x, c0.y, -tw * 0.30f, 5f, tilt)
                    }, roof);
                    var tip = PixelCanvas.Rot(c0.x, c0.y, -tw * 0.62f, -1f, tilt);
                    cv.Disc(tip.x, tip.y + 1f, 1.3f, roof);
                    var tip2 = PixelCanvas.Rot(c0.x, c0.y, tw * 0.62f, -1f, tilt);
                    cv.Disc(tip2.x, tip2.y + 1f, 1.3f, roof);
                }
                if (far)
                {
                    int rows = (int)(h / 7f), cols = Mathf.Max(1, (int)(w / 7f));
                    for (int ry = 0; ry < rows; ry++)
                        for (int cxw = 0; cxw < cols; cxw++)
                            if (r.Next(3) != 0)
                            {
                                var p = PixelCanvas.Rot(cx, baseY + h / 2f, (cxw - (cols - 1) / 2f) * 7f, (ry - (rows - 1) / 2f) * 7f - 2f, tilt);
                                cv.Plot((int)p.x, (int)p.y, A(glow, R(r, 0.5f, 1f)));
                                cv.Plot((int)p.x + 1, (int)p.y, A(glow, 0.8f));
                            }
                }
            }
            if (!far)
            {
                // strings of red lanterns hanging between points
                for (int s = 0; s < 4; s++)
                {
                    float x0 = s * 64f + R(r, 0, 14), x1 = x0 + R(r, 40, 56), y0 = R(r, 34, 52);
                    for (float t = 0f; t <= 1f; t += 0.012f)
                        cv.Plot((int)Mathf.Lerp(x0, x1, t), (int)(y0 - 7f * Mathf.Sin(t * Mathf.PI)), wall);
                    for (int l = 1; l < 6; l++)
                    {
                        float t = l / 6f;
                        float lx = Mathf.Lerp(x0, x1, t), ly = y0 - 7f * Mathf.Sin(t * Mathf.PI) - 2f;
                        cv.Disc(lx, ly, 4.5f, A(glow, 0.2f));
                        cv.Ellipse(lx, ly - 2f, 2f, 2.6f, 0, glow);
                        cv.Plot((int)lx, (int)ly - 1, Lt(glow, 0.6f));
                    }
                }
            }
        }

        // ---------- sun and moon ----------

        /// <summary>A big sun with the stripe cut-outs of a retro sunset, or a plain moon when stripes = false.</summary>
        public static PixelCanvas Sun(int size, Color top, Color bottom, bool stripes)
        {
            var cv = new PixelCanvas(size);
            float c = size / 2f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = x + 0.5f - c, dy = y + 0.5f - c, d = Mathf.Sqrt(dx * dx + dy * dy);
                    if (d > c - 1f) continue;
                    float t = y / (float)size;
                    if (stripes && t < 0.5f)
                    {
                        int band = (int)(t * 2f * 7f);
                        if (y % Mathf.Max(3, size / 14) < band * 0.5f + 0.5f) continue;
                    }
                    cv.Plot(x, y, Color.Lerp(bottom, top, t));
                }
            return cv;
        }

        public static PixelCanvas Glow(int size, Color col)
        {
            var cv = new PixelCanvas(size);
            float c = size / 2f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Mathf.Sqrt((x + 0.5f - c) * (x + 0.5f - c) + (y + 0.5f - c) * (y + 0.5f - c)) / c;
                    if (d < 1f) cv.Px[y * size + x] = new Color(col.r, col.g, col.b, Mathf.Pow(1f - d, 2f) * col.a);
                }
            return cv;
        }
    }
}
