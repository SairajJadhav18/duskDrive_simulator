using UnityEngine;

namespace DuskDrift
{
    public enum HorizonKind { Clouds, SeaBand, Islands, PalmRow, Mesas, Dunes, Stars, CastleFar, CastleNear }

    /// <summary>
    /// Wide, horizontally tiling skyline strips. Row 0 is the horizon, so every shape is painted upwards.
    /// </summary>
    public static class HorizonArt
    {
        /// <summary>Texture width and height. The renderer shows 36 texels per screen unit, so a pixel here is
        /// about three screen pixels at 1080p.</summary>
        public const int Size = 512;
        const float D = 2f;   // detail factor: shapes are measured in the old 256-pixel units and scaled up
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
            if (kind != HorizonKind.Clouds && kind != HorizonKind.Stars && kind != HorizonKind.SeaBand) Rim(cv);
            return cv;
        }

        /// <summary>
        /// Crisp edges: every solid pixel with sky above it gets a lit rim (dark shapes) or a dark line (light shapes),
        /// and solid pixels beside a gap get a thinner side line. This is what keeps the far layers from looking soft.
        /// </summary>
        static void Rim(PixelCanvas cv)
        {
            int n = Size;
            var src = (Color[])cv.Px.Clone();
            for (int y = 0; y < n - 1; y++)
                for (int x = 0; x < n; x++)
                {
                    var c = src[y * n + x];
                    if (c.a < 0.6f) continue;
                    bool top = src[(y + 1) * n + x].a < 0.3f;
                    bool side = src[y * n + (x + 1) % n].a < 0.3f || src[y * n + (x + n - 1) % n].a < 0.3f;
                    if (!top && !side) continue;
                    float lum = 0.3f * c.r + 0.59f * c.g + 0.11f * c.b;
                    Color e = lum < 0.25f ? Lt(c, top ? 0.28f : 0.14f) : Dk(c, top ? 0.32f : 0.18f);
                    e.a = c.a;
                    cv.Px[y * n + x] = e;
                }
        }

        /// <summary>Highest painted row in each column (0 if empty), below maxY.</summary>
        static int[] Heights(PixelCanvas cv, int maxY)
        {
            var h = new int[Size];
            for (int x = 0; x < Size; x++)
                for (int y = maxY; y >= 0; y--)
                    if (cv.Get(x, y).a > 0.5f) { h[x] = y + 1; break; }
            return h;
        }

        static void Clouds(PixelCanvas cv, System.Random r, Color light, Color shade)
        {
            Color mid = Color.Lerp(light, shade, 0.45f);
            for (int i = 0; i < 11; i++)
            {
                float cx = R(r, 0, Size), cy = R(r, 24, 66) * D, rx = R(r, 18, 40) * D, ry = R(r, 2.5f, 5f) * D;
                // shadowed base, body, then puffs on top
                cv.Ellipse(cx, cy - 1.5f * D, rx, ry, 0, A(shade, 0.9f));
                cv.Ellipse(cx, cy - 0.5f * D, rx * 0.97f, ry * 0.9f, 0, A(mid, 0.95f));
                cv.Ellipse(cx, cy, rx * 0.95f, ry * 0.85f, 0, A(light, 0.97f));
                int puffs = r.Next(2, 5);
                for (int k = 0; k < puffs; k++)
                {
                    float px = cx + R(r, -0.55f, 0.55f) * rx, pr = R(r, 0.3f, 0.5f) * rx;
                    float py = cy + ry * R(r, 0.4f, 0.8f);
                    cv.Ellipse(px, py - 1f, pr, ry * R(r, 0.7f, 1f), 0, A(mid, 0.95f));
                    cv.Ellipse(px, py, pr * 0.96f, ry * R(r, 0.6f, 0.9f), 0, A(light, 0.97f));
                }
                // a dithered band where the shade meets the body, and a bright rim along the top
                for (int x = (int)(cx - rx); x <= (int)(cx + rx); x++)
                {
                    int y = (int)(cy - ry * 0.55f);
                    if (((x + y) & 1) == 0 && cv.Get(x, y).a > 0.5f) cv.Plot(x, y, A(mid, 0.97f));
                }
            }
            var top = Heights(cv, 90 * (int)D);
            for (int x = 0; x < Size; x++)
                if (top[x] > 0) cv.Plot(x, top[x] - 1, A(Lt(light, 0.5f), 1f));
        }

        static void SeaBand(PixelCanvas cv, System.Random r, Color sea, Color glint, Color sunGlow)
        {
            int rows = (int)(7 * D);
            for (int y = 0; y < rows; y++)
                for (int x = 0; x < Size; x++)
                {
                    Color c = Color.Lerp(Dk(sea, 0.3f), sea, y / (rows - 1f));
                    if (y % 3 == 0 && ((x / 3 + y) % 5 == 0)) c = Lt(c, 0.12f);   // long swell lines
                    cv.Plot(x, y, c);
                }
            for (int x = 0; x < Size; x++) cv.Plot(x, rows - 1, Lt(sea, 0.35f));   // bright horizon line
            for (int i = 0; i < 180; i++)
            {
                int x = r.Next(Size), y = r.Next(0, rows - 1), len = r.Next(1, 5);
                var c = r.Next(3) == 0 ? sunGlow : glint;
                for (int k = 0; k < len; k++) cv.Plot(x + k, y, A(c, k == 0 || k == len - 1 ? 0.6f : 0.95f));
            }
        }

        static void Palm(PixelCanvas cv, System.Random r, float px, float baseY, float h, float lean, Color col, Color hi)
        {
            for (float t = 0f; t <= 1f; t += 0.02f)
            {
                float x = px + lean * t * t, y = baseY + h * t;
                cv.Disc(x, y, Mathf.Lerp(1.6f, 1.0f, t), col);
            }
            // trunk rings
            for (float t = 0.08f; t < 0.95f; t += 0.09f)
                cv.Plot(Mathf.RoundToInt(px + lean * t * t + 1f), Mathf.RoundToInt(baseY + h * t), hi);
            float tx = px + lean, ty = baseY + h;
            int fronds = r.Next(7, 10);
            for (int f = 0; f < fronds; f++)
            {
                float ang = Mathf.Lerp(-20f, 200f, f / (fronds - 1f)) * Mathf.Deg2Rad;
                float len = R(r, 8, 13) * D * 0.9f, droop = R(r, 5, 8) * D * 0.5f;
                Vector2 prev = new Vector2(tx, ty);
                for (float t = 0.08f; t <= 1f; t += 0.06f)
                {
                    var p = new Vector2(tx + Mathf.Cos(ang) * len * t, ty + Mathf.Sin(ang) * len * t * 0.7f - droop * t * t);
                    cv.Disc(p.x, p.y, Mathf.Lerp(1.2f, 0.6f, t), col);
                    // leaflets hanging off the frond
                    if (t > 0.25f && ((int)(t * 30f)) % 2 == 0)
                    {
                        float l = Mathf.Lerp(3.2f, 1.5f, t);
                        cv.Line(p.x, p.y, p.x + (p.x - prev.x) * 0.3f, p.y - l, 1f, col);
                    }
                    prev = p;
                }
            }
            cv.Disc(tx, ty - 1f, 2f, col);   // coconuts
        }

        static void Islands(PixelCanvas cv, System.Random r, Color col, Color hi)
        {
            for (int i = 0; i < 4; i++)
            {
                float cx = i * 64f * D + R(r, 10, 50) * D, w = R(r, 18, 34) * D, h = R(r, 5, 11) * D;
                for (int x = -(int)w; x <= (int)w; x++)
                {
                    float t = x / w;
                    int top = Mathf.RoundToInt(h * Mathf.Sqrt(Mathf.Max(0f, 1f - t * t)) + Mathf.Sin(x * 0.35f) * 1.6f + Mathf.Sin(x * 1.3f) * 0.6f);
                    for (int y = 0; y < top; y++)
                    {
                        Color c = col;
                        if (y >= top - 2) c = Lt(col, 0.15f);                    // lit ridge
                        else if (x > w * 0.25f && ((x + y) & 1) == 0) c = Dk(col, 0.12f);   // shaded side
                        if (y < 2) c = Dk(col, 0.2f);                            // waterline
                        cv.Plot((int)cx + x, y, c);
                    }
                }
                int palms = r.Next(2, 5);
                for (int p = 0; p < palms; p++)
                {
                    float px = cx + R(r, -w * 0.55f, w * 0.55f);
                    float t = (px - cx) / w;
                    float baseY = h * Mathf.Sqrt(Mathf.Max(0f, 1f - t * t)) - 2f;
                    Palm(cv, r, px, baseY, R(r, 7, 12) * D * 0.9f, R(r, -3, 3), col, Lt(col, 0.12f));
                }
            }
        }

        static void PalmRow(PixelCanvas cv, System.Random r, Color col)
        {
            for (int y = 0; y < 4; y++)
                for (int x = 0; x < Size; x++) cv.Plot(x, y, col);
            for (int x = 0; x < Size; x++)   // bushes along the base
            {
                int h = 4 + Mathf.RoundToInt(2.5f + 2.5f * Mathf.Sin(x * 0.21f) + 1.5f * Mathf.Sin(x * 0.57f));
                for (int y = 4; y < h; y++) cv.Plot(x, y, col);
            }
            int count = 16;
            for (int i = 0; i < count; i++)
            {
                float px = i * Size / (float)count + R(r, -8, 8);
                Palm(cv, r, px, 3f, R(r, 14, 34) * D, R(r, -8, 8), col, Lt(col, 0.1f));
            }
        }

        static void Mesas(PixelCanvas cv, System.Random r, Color face, Color shade, Color top)
        {
            float p1 = R(r, 0, 6), p2 = R(r, 0, 6), p3 = R(r, 0, 6);
            float t = 2f * Mathf.PI / Size;
            var hs = new int[Size];
            for (int x = 0; x < Size; x++)
            {
                float raw = 0.55f * Mathf.Sin(t * 2f * x + p1) + 0.3f * Mathf.Sin(t * 5f * x + p2) + 0.15f * Mathf.Sin(t * 11f * x + p3);
                int h = (int)(8 * D) + Mathf.FloorToInt((raw + 1f) * 0.5f * 5f) * (int)(8 * D);   // stepped plateaus
                h += (x * 7 + (int)(p1 * 10)) % 5 == 0 ? 1 : 0;   // a ragged rim
                hs[x] = h;
            }
            Color band = Color.Lerp(face, shade, 0.4f), crack = Dk(shade, 0.15f);
            for (int x = 0; x < Size; x++)
            {
                int h = hs[x];
                // vertical erosion streaks, fixed per column
                bool streak = Mathf.Sin(x * 0.9f + p2 * 3f) > 0.82f;
                for (int y = 0; y < h; y++)
                {
                    int layer = (y + (int)(Mathf.Sin(x * 0.05f + p3) * 2f)) / 4;
                    Color col = layer % 3 == 0 ? band : (layer % 3 == 1 ? face : Lt(face, 0.06f));
                    if ((y + (int)(Mathf.Sin(x * 0.05f + p3) * 2f)) % 4 == 0) col = Color.Lerp(col, shade, 0.25f);   // thin strata line
                    if (streak && y < h - 4 && y > 2) col = Color.Lerp(col, crack, 0.5f);
                    if (y >= h - 4) col = top;
                    if (y == h - 1) col = Lt(top, 0.25f);
                    if (y < 4) col = Color.Lerp(col, shade, 0.5f);   // dusty base
                    cv.Plot(x, y, col);
                }
            }
            for (int x = 1; x < Size; x++)   // shaded right edge of each plateau and a lit left edge
            {
                int h0 = hs[x - 1], h1 = hs[x];
                if (h1 < h0 - 2) for (int y = h1; y < h0; y++) { cv.Plot(x - 1, y, shade); cv.Plot(x - 2, y, shade); cv.Plot(x - 3, y, Color.Lerp(shade, face, 0.5f)); }
                if (h1 > h0 + 2) for (int y = h0; y < h1 - 4; y++) cv.Plot(x, y, Lt(face, 0.15f));
            }
            // scattered boulders at the foot
            for (int i = 0; i < 40; i++)
            {
                float bx = R(r, 0, Size), br = R(r, 1.2f, 2.6f);
                cv.Disc(bx, br * 0.6f, br, shade);
                cv.Plot((int)bx, (int)(br), Lt(shade, 0.2f));
            }
        }

        static void Dunes(PixelCanvas cv, System.Random r, Color sand, Color shade)
        {
            float p1 = R(r, 0, 6), p2 = R(r, 0, 6);
            float t = 2f * Mathf.PI / Size;
            Color lit = Lt(sand, 0.22f);
            for (int x = 0; x < Size; x++)
            {
                float f = Mathf.Sin(t * 3f * x + p1) * 0.6f + Mathf.Sin(t * 7f * x + p2) * 0.4f;
                float slope = Mathf.Cos(t * 3f * x + p1) * 0.6f * 3f + Mathf.Cos(t * 7f * x + p2) * 0.4f * 7f;
                int h = (int)(6 * D) + Mathf.RoundToInt(7f * D * (f + 1f));
                for (int y = 0; y < h; y++)
                {
                    Color c = slope > 0f ? sand : Color.Lerp(sand, shade, 0.45f);   // the lee side is darker
                    if (y > h - 5) c = slope > 0f ? lit : sand;
                    // wind ripples: wavy lines that follow the dune
                    if ((y + (int)(Mathf.Sin(x * 0.11f) * 2f + x * 0.08f)) % 6 == 0 && y < h - 5) c = Color.Lerp(c, shade, 0.35f);
                    if (y < 4) c = shade;
                    cv.Plot(x, y, c);
                }
            }
            for (int i = 0; i < 25; i++)   // dry shrubs
            {
                float bx = R(r, 0, Size);
                cv.Disc(bx, 4f, R(r, 1.5f, 2.8f), Dk(shade, 0.25f));
            }
        }

        static void Stars(PixelCanvas cv, System.Random r, Color a, Color b)
        {
            for (int i = 0; i < 260; i++)
            {
                int x = r.Next(Size), y = r.Next(10, 75) * (int)D + r.Next(2);
                var c = r.Next(4) == 0 ? b : a;
                cv.Plot(x, y, A(c, R(r, 0.3f, 1f)));
                if (r.Next(14) == 0)
                {
                    cv.Plot(x + 1, y, A(c, 0.6f)); cv.Plot(x - 1, y, A(c, 0.6f)); cv.Plot(x, y + 1, A(c, 0.6f)); cv.Plot(x, y - 1, A(c, 0.6f));
                    cv.Plot(x + 2, y, A(c, 0.25f)); cv.Plot(x - 2, y, A(c, 0.25f)); cv.Plot(x, y + 2, A(c, 0.25f)); cv.Plot(x, y - 2, A(c, 0.25f));
                }
            }
        }

        /// <summary>
        /// An endless castle of tilted rooms and pagoda roofs, drawn as a skyline. The far layer is dim with
        /// lit windows; the near layer is nearly black with strings of red lanterns.
        /// </summary>
        static void Castle(PixelCanvas cv, System.Random r, Color wall, Color roof, Color glow, bool far)
        {
            int blocks = far ? 10 : 7;
            Color wallHi = Lt(wall, 0.08f), roofHi = Lt(roof, far ? 0.18f : 0.12f), beam = Dk(wall, 0.35f);
            for (int i = 0; i < blocks; i++)
            {
                float cx = (i + R(r, 0.1f, 0.9f)) * Size / blocks;
                float w = (far ? R(r, 16, 30) : R(r, 20, 36)) * D, h = (far ? R(r, 22, 58) : R(r, 14, 40)) * D;
                float tilt = R(r, -14, 14);
                float baseY = far ? R(r, 0, 8) * D : 0f;
                float midY = baseY + h / 2f;
                // body, with a lit left strip and dark beams between floors
                cv.RotRect(cx, midY, w, h, tilt, wall);
                var ls = PixelCanvas.Rot(cx, midY, -w / 2f + 2f, 0f, tilt);
                cv.RotRect(ls.x, ls.y, 3f, h, tilt, wallHi);
                for (float fy = -h / 2f + 9f; fy < h / 2f - 3f; fy += 12f)
                {
                    var c = PixelCanvas.Rot(cx, midY, 0f, fy, tilt);
                    cv.RotRect(c.x, c.y, w, 1.6f, tilt, beam);
                }
                for (float fx = -w / 2f + 6f; fx < w / 2f - 3f; fx += 10f)   // posts
                {
                    var c = PixelCanvas.Rot(cx, midY, fx, 0f, tilt);
                    cv.RotRect(c.x, c.y, 1.4f, h, tilt, beam);
                }
                // stacked pagoda roofs with tile lines and upturned tips
                int tiers = r.Next(1, far ? 4 : 3);
                for (int tier = 0; tier < tiers; tier++)
                {
                    float ty = baseY + h * (0.45f + 0.28f * tier) + 3f * D;
                    float tw = w * (1.25f - tier * 0.18f);
                    var c0 = PixelCanvas.Rot(cx, midY, 0f, ty - midY, tilt);
                    var bl = PixelCanvas.Rot(c0.x, c0.y, -tw * 0.62f, -1f * D, tilt);
                    var br = PixelCanvas.Rot(c0.x, c0.y, tw * 0.62f, -1f * D, tilt);
                    var tr = PixelCanvas.Rot(c0.x, c0.y, tw * 0.30f, 5f * D, tilt);
                    var tl = PixelCanvas.Rot(c0.x, c0.y, -tw * 0.30f, 5f * D, tilt);
                    cv.Poly(new[] { bl, br, tr, tl }, roof);
                    for (float k = 0.15f; k < 1f; k += 0.14f)   // tile ridges
                    {
                        var a0 = Vector2.Lerp(bl, br, k);
                        var a1 = Vector2.Lerp(tl, tr, k);
                        cv.Line(a0.x, a0.y, a1.x, a1.y, 1f, Dk(roof, 0.25f));
                    }
                    cv.Line(tl.x, tl.y, tr.x, tr.y, 1.4f, roofHi);   // lit ridge
                    cv.Line(bl.x, bl.y, br.x, br.y, 1.2f, Dk(roof, 0.35f));   // eave shadow
                    cv.Disc(bl.x - 1f, bl.y + 2f, 1.6f, roof);
                    cv.Disc(br.x + 1f, br.y + 2f, 1.6f, roof);
                    if (tier == tiers - 1)   // a finial on the top roof
                    {
                        var f0 = Vector2.Lerp(tl, tr, 0.5f);
                        cv.Line(f0.x, f0.y, f0.x, f0.y + 6f, 1.2f, roof);
                        cv.Disc(f0.x, f0.y + 6f, 1.3f, glow);
                    }
                }
                if (far)
                {
                    float step = 7f * D * 0.75f;
                    int rows = (int)(h / step), cols = Mathf.Max(1, (int)(w / step));
                    for (int ry = 0; ry < rows; ry++)
                        for (int cxw = 0; cxw < cols; cxw++)
                            if (r.Next(3) != 0)
                            {
                                var p = PixelCanvas.Rot(cx, midY, (cxw - (cols - 1) / 2f) * step, (ry - (rows - 1) / 2f) * step - 3f, tilt);
                                float a = R(r, 0.55f, 1f);
                                cv.Rect((int)p.x, (int)p.y, (int)p.x + 1, (int)p.y + 2, A(glow, a));          // 2x3 window
                                cv.Plot((int)p.x, (int)p.y + 2, A(Lt(glow, 0.4f), a));                       // bright top corner
                                cv.Plot((int)p.x - 1, (int)p.y - 1, A(glow, 0.25f));                          // faint spill
                            }
                }
                else
                {
                    // a few warm doorways and paper windows on the near halls
                    int n = r.Next(1, 4);
                    for (int k = 0; k < n; k++)
                    {
                        var p = PixelCanvas.Rot(cx, midY, R(r, -w * 0.3f, w * 0.3f), R(r, -h * 0.3f, h * 0.2f), tilt);
                        cv.RotRect(p.x, p.y, 5f, 7f, tilt, A(glow, 0.55f));
                        cv.RotRect(p.x, p.y, 1f, 7f, tilt, A(Dk(glow, 0.6f), 0.8f));
                    }
                }
            }
            if (!far)
            {
                // strings of red lanterns hanging between points
                for (int s = 0; s < 4; s++)
                {
                    float x0 = s * 64f * D + R(r, 0, 14) * D, x1 = x0 + R(r, 40, 56) * D, y0 = R(r, 34, 52) * D;
                    for (float t = 0f; t <= 1f; t += 0.004f)
                        cv.Plot((int)Mathf.Lerp(x0, x1, t), (int)(y0 - 14f * Mathf.Sin(t * Mathf.PI)), wall);
                    for (int l = 1; l < 7; l++)
                    {
                        float t = l / 7f;
                        float lx = Mathf.Lerp(x0, x1, t), ly = y0 - 14f * Mathf.Sin(t * Mathf.PI) - 3f;
                        cv.Disc(lx, ly - 3f, 9f, A(glow, 0.12f));                       // glow
                        cv.Rect((int)lx - 1, (int)ly - 1, (int)lx + 1, (int)ly, Dk(wall, 0.2f));   // cap
                        cv.Ellipse(lx, ly - 5f, 4f, 4.8f, 0, glow);                       // paper body
                        cv.Ellipse(lx - 1f, ly - 4.5f, 1.6f, 3f, 0, Lt(glow, 0.45f));    // hot centre
                        for (int rib = -1; rib <= 1; rib++) cv.Line(lx - 3.5f, ly - 5f + rib * 2.6f, lx + 3.5f, ly - 5f + rib * 2.6f, 0.8f, Dk(glow, 0.3f));
                        cv.Rect((int)lx - 1, (int)ly - 11, (int)lx + 1, (int)ly - 10, Dk(wall, 0.2f));  // bottom cap
                        cv.Plot((int)lx, (int)ly - 12, glow);                               // tassel
                        cv.Plot((int)lx, (int)ly - 13, Dk(glow, 0.3f));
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
