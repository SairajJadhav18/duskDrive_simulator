using UnityEngine;

namespace DuskDrift
{
    /// <summary>
    /// Smooth, lit HUD art painted in code: the 3D rev gauge (chrome bezel, recessed face, blade needle, glass)
    /// and the start-lights gantry (glossy light pods with visors, lenses, chrome banner, checkered flag).
    /// Everything is shaded from one light at the upper left so the pieces read as solid objects.
    /// Canvases are y-up, like every PixelCanvas.
    /// </summary>
    public static class HudArt
    {
        // light from the upper left, towards the viewer
        const float Lx = -0.42f, Ly = 0.56f, Lz = 0.71f;

        static readonly Color SteelDark = new Color(0.10f, 0.12f, 0.18f);
        static readonly Color SteelMid = new Color(0.36f, 0.42f, 0.55f);
        static readonly Color SteelLight = new Color(0.86f, 0.92f, 1.00f);

        static float Smooth(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        static Color Lerp3(Color a, Color b, Color c, float t) =>
            t < 0.5f ? Color.Lerp(a, b, t * 2f) : Color.Lerp(b, c, (t - 0.5f) * 2f);

        /// <summary>
        /// Shades a rounded chrome rim. (dx, dy) is the outward direction in the canvas plane and t runs
        /// from 0 at the outer edge to 1 at the inner edge, so the rim bulges towards the viewer in the middle.
        /// </summary>
        static Color Chrome(float dx, float dy, float t, float gloss = 1f)
        {
            float th = Mathf.Lerp(12f, 168f, t) * Mathf.Deg2Rad;
            float nx = dx * Mathf.Cos(th), ny = dy * Mathf.Cos(th), nz = Mathf.Sin(th);
            float diff = Mathf.Max(0f, nx * Lx + ny * Ly + nz * Lz);
            // a chrome surface mostly shows its surroundings: bright "sky" above, dark "ground" below
            float env = Smooth(-0.35f, 0.45f, ny * 0.85f - nx * 0.3f + 0.08f);
            Color c = Lerp3(SteelDark, SteelMid, SteelLight, env);
            c *= 0.55f + 0.55f * diff;
            // specular: half vector between light and viewer
            float hx = Lx, hy = Ly, hz = Lz + 1f, hl = Mathf.Sqrt(hx * hx + hy * hy + hz * hz);
            float spec = Mathf.Pow(Mathf.Max(0f, (nx * hx + ny * hy + nz * hz) / hl), 36f) * gloss;
            c += new Color(spec, spec, spec) * 0.9f;
            c.a = 1f;
            return c;
        }

        /// <summary>Signed distance to a rounded box centred at the origin (negative inside).</summary>
        static float RoundBox(float px, float py, float hw, float hh, float r)
        {
            float qx = Mathf.Abs(px) - hw + r, qy = Mathf.Abs(py) - hh + r;
            float ox = Mathf.Max(qx, 0f), oy = Mathf.Max(qy, 0f);
            return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
        }

        static void RoundBoxNormal(float px, float py, float hw, float hh, float r, out float nx, out float ny)
        {
            const float e = 0.5f;
            nx = RoundBox(px + e, py, hw, hh, r) - RoundBox(px - e, py, hw, hh, r);
            ny = RoundBox(px, py + e, hw, hh, r) - RoundBox(px, py - e, hw, hh, r);
            float l = Mathf.Sqrt(nx * nx + ny * ny);
            if (l < 1e-5f) { nx = 0f; ny = 1f; } else { nx /= l; ny /= l; }
        }

        static Color Over(Color s, Color d)
        {
            float a = s.a + d.a * (1f - s.a);
            if (a <= 0.0001f) return Color.clear;
            float k = d.a * (1f - s.a);
            return new Color((s.r * s.a + d.r * k) / a, (s.g * s.a + d.g * k) / a, (s.b * s.a + d.b * k) / a, a);
        }

        static void Blend(PixelCanvas cv, int x, int y, Color c)
        {
            if (c.a <= 0f || x < 0 || y < 0 || x >= cv.Size || y >= cv.Size) return;
            int i = y * cv.Size + x;
            cv.Px[i] = Over(c, cv.Px[i]);
        }

        // ------------------------------------------------------------------ rev gauge

        /// <summary>Dial angle in degrees, clockwise from straight up, for a value 0..1 (same as the HUD).</summary>
        public static float DialAngle(float v01) => -135f + 270f * v01;

        /// <summary>Face radius as a fraction of the canvas half-size. The HUD lines its numbers up with it.</summary>
        public const float FaceR = 0.84f;

        /// <summary>
        /// The gauge body: brushed chrome bezel with a rounded profile, a dark groove, and the recessed face
        /// with an inner shadow under the bezel, fine ticks, the red zone from 8 to 10 and a soft centre glow.
        /// </summary>
        public static PixelCanvas GaugeBody(int n = 512)
        {
            var cv = new PixelCanvas(n) { Wrap = false };
            float c = n / 2f, R = n / 2f - 2f;
            Color faceIn = new Color(0.10f, 0.10f, 0.24f), faceOut = new Color(0.025f, 0.02f, 0.07f);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float px = x + 0.5f - c, py = y + 0.5f - c;
                    float d = Mathf.Sqrt(px * px + py * py), r = d / R;
                    if (r > 1f + 1f / R) continue;
                    float dx = d > 0.001f ? px / d : 0f, dy = d > 0.001f ? py / d : 1f;
                    Color col;
                    if (r > 0.90f)
                    {
                        col = Chrome(dx, dy, (1f - r) / 0.10f);
                        // brushed: faint concentric streaks
                        float br = Mathf.Sin(d * 2.1f) * 0.5f + Mathf.Sin(d * 5.3f + 1f) * 0.5f;
                        col = Color.Lerp(col, col * (1f + 0.06f * br), 1f);
                        col.a = 1f;
                    }
                    else if (r > FaceR + 0.02f)
                    {
                        // groove between bezel and face: dark, lit a little on the lower right where it faces the light
                        float t = (r - FaceR - 0.02f) / (0.90f - FaceR - 0.02f);
                        float lip = Mathf.Max(0f, -(dx * Lx + dy * Ly)) * 0.25f;
                        col = Color.Lerp(new Color(0.02f, 0.02f, 0.04f), new Color(0.12f, 0.13f, 0.2f), lip + 0.25f * Mathf.Sin(t * Mathf.PI));
                        col.a = 1f;
                    }
                    else
                    {
                        float t = r / (FaceR + 0.02f);
                        col = Color.Lerp(faceIn, faceOut, Smooth(0.05f, 1f, t));
                        // fine concentric machining
                        col *= 1f + 0.035f * Mathf.Sin(d * 1.7f);
                        // inner shadow: the bezel shades the upper-left of the recessed face
                        float edge = Smooth(0.80f, 1f, t);
                        float facing = Mathf.Clamp01(0.5f + 0.5f * (dx * -Lx + dy * Ly) / 0.7f);
                        col = Color.Lerp(col, Color.black, edge * (0.35f + 0.5f * facing));
                        // the opposite lip catches a thin rim of light
                        col += new Color(0.25f, 0.3f, 0.45f) * (Smooth(0.975f, 1f, t) * Mathf.Clamp01(-(dx * Lx + dy * Ly)));
                        col.a = 1f;
                    }
                    col.a = Mathf.Clamp01(R + 0.5f - d);
                    cv.Px[y * n + x] = col;
                }

            float fr = FaceR * R;
            // red zone band 8..10 with a glow underneath
            for (int pass = 0; pass < 2; pass++)
                for (float v = 0.8f; v <= 1.0001f; v += 0.0015f)
                {
                    float a = DialAngle(v) * Mathf.Deg2Rad;
                    float sx = Mathf.Sin(a), sy = Mathf.Cos(a);
                    float r0 = pass == 0 ? 0.80f : 0.885f, r1 = pass == 0 ? 0.99f : 0.965f;
                    for (float rr = r0; rr <= r1; rr += 0.5f / fr)
                    {
                        float k = pass == 0 ? 0.28f * Mathf.Sin((rr - r0) / (r1 - r0) * Mathf.PI) : 1f;
                        var col = pass == 0 ? new Color(1f, 0.12f, 0.2f, k) : new Color(1f, 0.18f, 0.28f, 0.95f);
                        Blend(cv, Mathf.FloorToInt(c + sx * rr * fr), Mathf.FloorToInt(c + sy * rr * fr), col);
                    }
                }
            // ticks: majors every 1000 rpm, minors every 200
            for (int i = 0; i <= 50; i++)
            {
                bool major = i % 5 == 0, red = i >= 40;
                float a = DialAngle(i / 50f) * Mathf.Deg2Rad;
                float r0 = major ? 0.80f : 0.875f, r1 = 0.965f, w = major ? 0.022f : 0.009f;
                Color col = red ? new Color(1f, 0.85f, 0.88f) : (major ? Color.white : new Color(0.7f, 0.82f, 1f, 0.8f));
                Tick(cv, c, fr, a, r0, r1, w * fr, col);
            }
            return cv;
        }

        static void Tick(PixelCanvas cv, float c, float fr, float a, float r0, float r1, float w, Color col)
        {
            float sx = Mathf.Sin(a), sy = Mathf.Cos(a);
            float ax = c + sx * r0 * fr, ay = c + sy * r0 * fr, bx = c + sx * r1 * fr, by = c + sy * r1 * fr;
            int x0 = Mathf.FloorToInt(Mathf.Min(ax, bx) - w - 2), x1 = Mathf.CeilToInt(Mathf.Max(ax, bx) + w + 2);
            int y0 = Mathf.FloorToInt(Mathf.Min(ay, by) - w - 2), y1 = Mathf.CeilToInt(Mathf.Max(ay, by) + w + 2);
            float len = (r1 - r0) * fr;
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float px = x + 0.5f - ax, py = y + 0.5f - ay;
                    float along = px * sx + py * sy, across = Mathf.Abs(px * sy - py * sx);
                    float cov = Mathf.Clamp01(w / 2f + 0.5f - across) * Mathf.Clamp01(Mathf.Min(along + 0.5f, len + 0.5f - along));
                    if (cov <= 0f) continue;
                    // a little shadow on the lower right of every tick makes them look printed on a raised ring
                    Blend(cv, x + 1, y - 1, new Color(0f, 0f, 0f, cov * 0.5f));
                    Blend(cv, x, y, new Color(col.r, col.g, col.b, col.a * cov));
                }
        }

        /// <summary>
        /// The needle, pointing up, with its pivot at the canvas centre. A bevelled blade: the left face is
        /// lit, the right face is in shade, the ridge between them catches a highlight, the tip glows.
        /// Tail reaches 0.2 of the half-size below the pivot, tip reaches 0.96 above it.
        /// </summary>
        public static PixelCanvas Needle(int n = 512)
        {
            var cv = new PixelCanvas(n) { Wrap = false };
            float c = n / 2f, H = n / 2f;
            float tail = -0.22f * H, tip = 0.96f * H;
            Color lit = new Color(1f, 0.45f, 0.55f), shade = new Color(0.62f, 0.06f, 0.2f), ridge = new Color(1f, 0.86f, 0.9f);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float px = x + 0.5f - c, py = y + 0.5f - c;
                    if (py < tail - 1f || py > tip + 1f) continue;
                    float t = (py - tail) / (tip - tail);
                    float half = py < 0f ? Mathf.Lerp(0.034f, 0.05f, (py - tail) / -tail) * H : Mathf.Lerp(0.05f, 0.008f, Mathf.Pow(py / tip, 0.85f)) * H;
                    float u = px / half;                       // -1..1 across the blade
                    float cov = Mathf.Clamp01(half + 0.5f - Mathf.Abs(px)) * Mathf.Clamp01(Mathf.Min(py - tail + 0.5f, tip + 0.5f - py));
                    if (cov <= 0f) continue;
                    Color col = u < 0f ? Color.Lerp(lit, Color.Lerp(lit, shade, 0.25f), -u) : Color.Lerp(Color.Lerp(shade, lit, 0.15f), shade, u);
                    col = Color.Lerp(col, ridge, Mathf.Clamp01(1f - Mathf.Abs(u + 0.08f) * 7f) * 0.85f);
                    // the tip is painted with glowing paint
                    float glow = Smooth(0.72f, 0.95f, t);
                    col = Color.Lerp(col, new Color(1f, 0.92f, 0.95f), glow * 0.6f);
                    // the tail counterweight is dark metal
                    if (py < -0.02f * H) col = Color.Lerp(new Color(0.28f, 0.3f, 0.38f), new Color(0.1f, 0.1f, 0.14f), (u + 1f) * 0.5f);
                    col.a = cov;
                    cv.Px[y * n + x] = col;
                }
            return cv;
        }

        /// <summary>A chrome dome cap for the needle pivot.</summary>
        public static PixelCanvas Hub(int n = 128)
        {
            var cv = new PixelCanvas(n) { Wrap = false };
            float c = n / 2f, R = n / 2f - 1f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float px = (x + 0.5f - c) / R, py = (y + 0.5f - c) / R;
                    float d2 = px * px + py * py;
                    if (d2 > 1.02f) continue;
                    float nz = Mathf.Sqrt(Mathf.Max(0f, 1f - d2));
                    float d = Mathf.Sqrt(d2);
                    Color col;
                    if (d > 0.78f) col = Chrome(d > 0f ? px / d : 0f, d > 0f ? py / d : 1f, (1f - d) / 0.22f * 0.5f + 0.1f);
                    else
                    {
                        // dark lacquered dome
                        float diff = Mathf.Max(0f, px * Lx + py * Ly + nz * Lz);
                        col = Color.Lerp(new Color(0.06f, 0.05f, 0.1f), new Color(0.3f, 0.28f, 0.42f), diff);
                        float hx = Lx, hy = Ly, hz = Lz + 1f, hl = Mathf.Sqrt(hx * hx + hy * hy + hz * hz);
                        float spec = Mathf.Pow(Mathf.Max(0f, (px * hx + py * hy + nz * hz) / hl), 60f);
                        col += new Color(1f, 1f, 1f) * spec;
                    }
                    col.a = Mathf.Clamp01((1f - Mathf.Sqrt(d2)) * R + 0.5f);
                    cv.Px[y * n + x] = col;
                }
            return cv;
        }

        /// <summary>The glass over the face: a curved reflection along the top-left and a small glint.</summary>
        public static PixelCanvas Glass(int n = 512)
        {
            var cv = new PixelCanvas(n) { Wrap = false };
            float c = n / 2f, R = (n / 2f - 2f) * (FaceR + 0.03f);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float px = x + 0.5f - c, py = y + 0.5f - c;
                    float d = Mathf.Sqrt(px * px + py * py);
                    if (d > R) continue;
                    // crescent: inside the face but outside a circle shifted down-right
                    float sx = px - R * 0.16f, sy = py + R * 0.22f;
                    float d2 = Mathf.Sqrt(sx * sx + sy * sy);
                    float cres = Smooth(R * 0.94f, R * 1.02f, d2) * Smooth(R, R * 0.9f, d);
                    float vert = Smooth(-0.2f, 0.8f, py / R);
                    float a = cres * 0.20f * vert;
                    // broad faint sheen over the whole upper half
                    a += 0.05f * Smooth(0f, 1f, py / R) * Smooth(R, R * 0.7f, d);
                    // glint
                    float gx = px + R * 0.5f, gy = py - R * 0.55f;
                    a += 0.55f * Mathf.Exp(-(gx * gx + gy * gy) / (R * R * 0.0025f));
                    cv.Px[y * n + x] = new Color(0.9f, 0.95f, 1f, Mathf.Clamp01(a));
                }
            return cv;
        }

        /// <summary>
        /// A small round LED for the shift lights: a domed lens, coloured by the caller with GUI.color.
        /// lit = bright core and hot centre; off = dark tinted glass with only the specular left.
        /// </summary>
        public static PixelCanvas Led(bool lit, int n = 64)
        {
            var cv = new PixelCanvas(n) { Wrap = false };
            float c = n / 2f, R = n / 2f - 1f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float px = (x + 0.5f - c) / R, py = (y + 0.5f - c) / R;
                    float d = Mathf.Sqrt(px * px + py * py);
                    if (d > 1.02f) continue;
                    Color col;
                    if (d > 0.8f) col = Chrome(px / d, py / d, (1f - d) / 0.2f, 0.6f) * 0.8f;
                    else
                    {
                        float k = d / 0.8f;
                        col = lit ? Color.Lerp(Color.white, Color.Lerp(Color.white, new Color(0.75f, 0.75f, 0.75f), 0.5f), Smooth(0f, 1f, k))
                                  : Color.Lerp(new Color(0.35f, 0.35f, 0.35f), new Color(0.12f, 0.12f, 0.12f), k);
                        float gx = px + 0.3f, gy = py - 0.35f;
                        col += new Color(1f, 1f, 1f) * (Mathf.Exp(-(gx * gx + gy * gy) / 0.03f) * 0.8f);
                    }
                    col.a = Mathf.Clamp01((1f - d) * R + 0.5f);
                    cv.Px[y * n + x] = col;
                }
            return cv;
        }

        /// <summary>A dark rounded glass window with an inner shadow, for the digital speed readout (nine-slice, border 24).</summary>
        public static PixelCanvas Lcd(int n = 128)
        {
            var cv = new PixelCanvas(n) { Wrap = false };
            float c = n / 2f, hw = n / 2f - 1f, r = 22f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float px = x + 0.5f - c, py = y + 0.5f - c;
                    float d = RoundBox(px, py, hw, hw, r);
                    if (d > 0.5f) continue;
                    RoundBoxNormal(px, py, hw, hw, r, out float nx, out float ny);
                    Color col;
                    if (d > -6f) col = Chrome(nx, ny, -d / 6f, 0.7f) * 0.85f;
                    else
                    {
                        col = Color.Lerp(new Color(0.01f, 0.03f, 0.05f), new Color(0.03f, 0.08f, 0.1f), Smooth(-hw, 0f, -py));
                        // inner shadow along the top edge
                        col = Color.Lerp(col, Color.black, Smooth(-14f, -6f, d) * Mathf.Clamp01(0.4f + ny));
                    }
                    col.a = Mathf.Clamp01(0.5f - d);
                    cv.Px[y * n + x] = col;
                }
            return cv;
        }

        // ------------------------------------------------------------------ start lights

        /// <summary>
        /// One light pod, drawn upright in the middle half of a square canvas: a glossy black housing with
        /// two lamp sockets (top for red, bottom for green), each under a hood, with small side flaps.
        /// Lamp centres: (0.5, 0.70) and (0.5, 0.30) of the canvas, lens radius 0.15.
        /// </summary>
        public static PixelCanvas Pod(int n = 256)
        {
            var cv = new PixelCanvas(n) { Wrap = false };
            float c = n / 2f;
            float hw = n * 0.20f, hh = n * 0.47f, rr = n * 0.07f;
            float[] lampY = { n * 0.70f, n * 0.30f };
            float lensR = n * 0.15f;

            // side flaps behind the housing (trapezoids that get narrower outward), one pair per lamp
            foreach (float ly in lampY)
                for (int side = -1; side <= 1; side += 2)
                    for (int y = 0; y < n; y++)
                        for (int x = 0; x < n; x++)
                        {
                            float px = (x + 0.5f - c) * side, py = y + 0.5f - ly;
                            if (px < hw - 4f) continue;
                            float out01 = (px - hw) / (n * 0.11f);
                            if (out01 > 1f) continue;
                            float top = Mathf.Lerp(n * 0.11f, n * 0.05f, out01), bot = Mathf.Lerp(-n * 0.12f, -n * 0.02f, out01);
                            float cov = Mathf.Clamp01(Mathf.Min(top - py, py - bot) + 0.5f) * Mathf.Clamp01((1f - out01) * n * 0.11f + 0.5f);
                            if (cov <= 0f) continue;
                            float lit = side < 0 ? 0.32f : 0.16f;
                            lit += 0.12f * Smooth(bot, top, py);
                            Color col = new Color(lit * 0.55f, lit * 0.58f, lit * 0.75f, cov);
                            if (top - py < 2.5f) col = Color.Lerp(col, SteelMid, 0.6f);
                            Blend(cv, x, y, col);
                        }

            // housing: glossy black, bevelled edges, a vertical sheen on the left
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float px = x + 0.5f - c, py = y + 0.5f - c;
                    float d = RoundBox(px, py, hw, hh, rr);
                    if (d > 0.5f) continue;
                    RoundBoxNormal(px, py, hw, hh, rr, out float nx, out float ny);
                    Color col;
                    float bev = n * 0.03f;
                    if (d > -bev)
                    {
                        col = Chrome(nx, ny, -d / bev, 0.8f);
                        col = Color.Lerp(col, new Color(0.05f, 0.05f, 0.08f), 0.55f);
                    }
                    else
                    {
                        float u = px / hw;
                        col = Color.Lerp(new Color(0.09f, 0.09f, 0.12f), new Color(0.03f, 0.03f, 0.05f), Smooth(-1f, 1f, u));
                        col += new Color(0.28f, 0.3f, 0.36f) * (Mathf.Exp(-(u + 0.55f) * (u + 0.55f) / 0.02f) * 0.8f);   // sheen stripe
                        col += new Color(0.1f, 0.1f, 0.14f) * Smooth(0.2f, 1f, py / hh);
                    }
                    col.a = Mathf.Clamp01(0.5f - d);
                    Blend(cv, x, y, col);
                }

            // lamp sockets with hoods
            foreach (float ly in lampY)
            {
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float px = x + 0.5f - c, py = y + 0.5f - ly;
                        float d = Mathf.Sqrt(px * px + py * py);
                        // hood: a thick arc over the top half, sticking out of the housing a little
                        float hr0 = lensR * 1.08f, hr1 = lensR * 1.42f;
                        if (d > hr0 - 0.5f && d < hr1 + 0.5f && py > -lensR * 0.25f)
                        {
                            float t = (d - hr0) / (hr1 - hr0);
                            float cov = Mathf.Clamp01(Mathf.Min(d - hr0, hr1 - d) + 0.5f) * Mathf.Clamp01(py + lensR * 0.25f + 0.5f);
                            Color col = Chrome(px / d, py / d, 1f - Mathf.Clamp01(t), 0.9f);
                            col = Color.Lerp(col, new Color(0.04f, 0.04f, 0.07f), 0.6f);
                            col.a = cov;
                            Blend(cv, x, y, col);
                        }
                        // socket ring and dark recess
                        if (d < lensR * 1.1f)
                        {
                            float cov = Mathf.Clamp01(lensR * 1.1f - d + 0.5f);
                            float t = Mathf.Clamp01((d - lensR) / (lensR * 0.1f));
                            Color col = d > lensR ? Color.Lerp(new Color(0.01f, 0.01f, 0.02f), new Color(0.2f, 0.22f, 0.3f), Mathf.Max(0f, (px * -Lx - py * Ly) / d) * t)
                                                  : new Color(0.01f, 0.01f, 0.015f);
                            col.a = cov;
                            Blend(cv, x, y, col);
                        }
                    }
            }
            return cv;
        }

        /// <summary>Pod lamp centres and lens radius, as fractions of the pod canvas, for the HUD.</summary>
        public static readonly float[] PodLampY = { 0.70f, 0.30f };
        public const float PodLensR = 0.15f;

        /// <summary>
        /// A lamp lens: a domed glass with fresnel rings. lit = glowing from inside with a hot centre;
        /// off = dark tinted glass. Coloured in the painting (white stays white, so tint is baked).
        /// </summary>
        public static PixelCanvas Lens(Color tint, bool lit, int n = 128)
        {
            var cv = new PixelCanvas(n) { Wrap = false };
            float c = n / 2f, R = n / 2f - 1f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float px = (x + 0.5f - c) / R, py = (y + 0.5f - c) / R;
                    float d = Mathf.Sqrt(px * px + py * py);
                    if (d > 1.02f) continue;
                    float nz = Mathf.Sqrt(Mathf.Max(0f, 1f - d * d));
                    float ring = 0.5f + 0.5f * Mathf.Sin(d * 26f);
                    Color col;
                    if (lit)
                    {
                        Color core = Color.Lerp(Color.white, tint, 0.35f);
                        col = Color.Lerp(core, tint, Smooth(0.05f, 0.75f, d));
                        col = Color.Lerp(col, tint * 0.75f, Smooth(0.75f, 1f, d));
                        col *= 0.92f + 0.12f * ring;
                    }
                    else
                    {
                        col = Color.Lerp(tint * 0.28f, tint * 0.12f, Smooth(0f, 1f, d));
                        col *= 0.85f + 0.2f * ring;
                        // a dim reflection of the bottom of the glass
                        col += tint * (0.12f * Smooth(0.2f, 0.9f, -py) * nz);
                    }
                    // specular highlights: a soft big one and a sharp glint, upper left
                    float gx = px + 0.35f, gy = py - 0.38f;
                    float glint = Mathf.Exp(-(gx * gx + gy * gy) / 0.02f) * 0.9f + Mathf.Exp(-(gx * gx + gy * gy) / 0.12f) * 0.22f;
                    col += new Color(1f, 1f, 1f) * glint;
                    col.a = Mathf.Clamp01((1f - d) * R + 0.5f);
                    cv.Px[y * n + x] = col;
                }
            return cv;
        }

        /// <summary>
        /// The banner the pods hang on: a chrome rounded frame around dark smoked glass with a reflection
        /// band along the top. Nine-slice with border 40 of 128.
        /// </summary>
        /// <summary>A rounded diamond marquee board: dark gold rim, cream face lit brightest in the middle. Drawn stretched wide.</summary>
        public static PixelCanvas SignBoard(int n = 256)
        {
            var cv = new PixelCanvas(n) { Wrap = false };
            float c = n / 2f, hw = n * 0.345f, r = n * 0.085f, rim = n * 0.028f, k = 0.70710678f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float px = x + 0.5f - c, py = y + 0.5f - c;
                    float u = (px + py) * k, v = (px - py) * k;
                    float d = RoundBox(u, v, hw, hw, r);
                    if (d > 0.7f) continue;
                    Color col;
                    if (d > -rim) col = Color.Lerp(new Color(0.42f, 0.30f, 0.09f), new Color(0.80f, 0.60f, 0.22f), Smooth(-rim, 0f, -Mathf.Abs(d + rim * 0.5f) * 2f + rim));
                    else if (d > -rim - n * 0.008f) col = new Color(0.97f, 0.93f, 0.8f);
                    else
                    {
                        float glow = 1f - Smooth(0f, hw, Mathf.Sqrt(px * px + py * py * 0.9f));
                        col = Color.Lerp(new Color(0.96f, 0.90f, 0.74f), new Color(1f, 0.99f, 0.93f), glow);
                    }
                    col.a = Mathf.Clamp01(0.7f - d);
                    cv.Px[y * n + x] = col;
                }
            return cv;
        }

        public static PixelCanvas Banner(int n = 128)
        {
            var cv = new PixelCanvas(n) { Wrap = false };
            float c = n / 2f, hw = n / 2f - 1f, r = 30f, rim = 12f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float px = x + 0.5f - c, py = y + 0.5f - c;
                    float d = RoundBox(px, py, hw, hw, r);
                    if (d > 0.5f) continue;
                    RoundBoxNormal(px, py, hw, hw, r, out float nx, out float ny);
                    Color col;
                    if (d > -rim) col = Chrome(nx, ny, -d / rim);
                    else if (d > -rim - 3f) col = new Color(0.02f, 0.02f, 0.04f);
                    else
                    {
                        col = Color.Lerp(new Color(0.05f, 0.05f, 0.09f), new Color(0.16f, 0.17f, 0.24f), Smooth(-hw, hw, py));
                        col = Color.Lerp(col, Color.black, Smooth(-rim - 14f, -rim - 3f, d) * 0.6f);
                    }
                    col.a = Mathf.Clamp01(0.5f - d) * (d > -rim - 3f ? 1f : 0.92f);
                    cv.Px[y * n + x] = col;
                }
            return cv;
        }

        /// <summary>A 4×4 checkered cloth tile with soft fibre shading. Tiles; drawn in strips to make it wave.</summary>
        public static PixelCanvas Checker(int n = 256)
        {
            var cv = new PixelCanvas(n);
            int cell = n / 4;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    bool white = ((x / cell) + (y / cell)) % 2 == 0;
                    float weave = 0.03f * Mathf.Sin(x * 1.9f) * Mathf.Sin(y * 1.7f);
                    float v = white ? 0.93f + weave : 0.07f + weave;
                    cv.Px[y * n + x] = new Color(v, v, v * 1.02f, 1f);
                }
            return cv;
        }
    }
}
