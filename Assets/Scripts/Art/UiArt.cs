using UnityEngine;

namespace DuskDrift
{
    public enum ButtonSkin { Steel, Green, Orange, Pink }
    public enum Glyph { Left, Right, Check, Close, Restart, Menu, Pause, Play, Back }

    /// <summary>
    /// Pixel-art pieces for the menus: chunky bevelled buttons (dark steel, green, orange, pink) with
    /// steel-blue rims, rounded metal-rimmed bars, framed panels, sunken insets and small icon glyphs.
    /// The frames are drawn nine-sliced (see UiKit), so each one is a small square canvas.
    /// </summary>
    public static class UiArt
    {
        public const int ButtonSize = 16, ButtonBorder = 6;
        public const int BarW = 16, BarBorder = 6;
        public const int PanelSize = 24, PanelBorder = 9;
        public const int InsetSize = 12, InsetBorder = 4;
        public const int GlyphSize = 12;

        static readonly Color Ink = new Color(0.07f, 0.06f, 0.12f);
        static readonly Color RimHi = new Color(0.70f, 0.80f, 0.95f);
        static readonly Color Rim = new Color(0.47f, 0.57f, 0.76f);
        static readonly Color RimDk = new Color(0.27f, 0.33f, 0.50f);

        static bool Corner(int x, int y, int n, int cut)
        {
            int dx = Mathf.Min(x, n - 1 - x), dy = Mathf.Min(y, n - 1 - y);
            return dx + dy < cut;
        }

        /// <summary>Face colours (top, bottom, highlight) for each skin.</summary>
        static void Face(ButtonSkin skin, out Color top, out Color bottom, out Color shine, out Color rimHi, out Color rim, out Color rimDk)
        {
            rimHi = RimHi; rim = Rim; rimDk = RimDk;
            switch (skin)
            {
                case ButtonSkin.Green:
                    top = new Color(0.36f, 0.82f, 0.30f); bottom = new Color(0.13f, 0.52f, 0.17f); shine = new Color(0.70f, 0.98f, 0.55f);
                    rimHi = new Color(0.90f, 1f, 0.80f); rim = new Color(0.55f, 0.78f, 0.45f); rimDk = new Color(0.10f, 0.32f, 0.14f);
                    break;
                case ButtonSkin.Orange:
                    top = new Color(1f, 0.66f, 0.16f); bottom = new Color(0.88f, 0.38f, 0.05f); shine = new Color(1f, 0.86f, 0.45f);
                    rimHi = new Color(1f, 0.92f, 0.65f); rim = new Color(0.98f, 0.62f, 0.22f); rimDk = new Color(0.55f, 0.22f, 0.05f);
                    break;
                case ButtonSkin.Pink:
                    top = new Color(0.95f, 0.30f, 0.50f); bottom = new Color(0.62f, 0.10f, 0.30f); shine = new Color(1f, 0.62f, 0.75f);
                    rimHi = new Color(1f, 0.80f, 0.88f); rim = new Color(0.88f, 0.45f, 0.62f); rimDk = new Color(0.40f, 0.06f, 0.20f);
                    break;
                default:
                    top = new Color(0.22f, 0.21f, 0.30f); bottom = new Color(0.10f, 0.09f, 0.16f); shine = new Color(0.36f, 0.36f, 0.48f);
                    break;
            }
        }

        /// <summary>A bevelled button: dark outline, two-tone rim (light on top), inner line, shaded face.</summary>
        public static PixelCanvas Button(ButtonSkin skin)
        {
            const int n = ButtonSize;
            var cv = new PixelCanvas(n) { Wrap = false };
            Face(skin, out var top, out var bottom, out var shine, out var rimHi, out var rim, out var rimDk);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    if (Corner(x, y, n, 3)) continue;
                    int d = Mathf.Min(Mathf.Min(x, n - 1 - x), Mathf.Min(y, n - 1 - y));
                    Color c;
                    if (d == 0 || Corner(x, y, n, 4)) c = Ink;
                    else if (d <= 2) c = y >= n / 2 ? (d == 1 ? rimHi : rim) : (d == 1 ? rim : rimDk);
                    else if (d == 3) c = Ink;
                    else
                    {
                        float t = (y - 4f) / (n - 9f);
                        c = Color.Lerp(bottom, top, t);
                        if (y == n - 5) c = shine;
                    }
                    cv.Plot(x, y, c);
                }
            return cv;
        }

        /// <summary>The empty bar: a rounded slot with a metal rim. Draw the fill inside it.</summary>
        public static PixelCanvas BarFrame()
        {
            const int n = BarW;
            var cv = new PixelCanvas(n) { Wrap = false };
            Color slot = new Color(0.10f, 0.10f, 0.15f), slotHi = new Color(0.17f, 0.17f, 0.24f);
            Color metalHi = new Color(0.98f, 0.86f, 0.62f), metal = new Color(0.78f, 0.60f, 0.38f), metalDk = new Color(0.45f, 0.32f, 0.20f);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    if (Corner(x, y, n, 4)) continue;
                    int d = Mathf.Min(Mathf.Min(x, n - 1 - x), Mathf.Min(y, n - 1 - y));
                    Color c;
                    if (d == 0 || Corner(x, y, n, 5)) c = Ink;
                    else if (d <= 2) c = y >= n / 2 ? (d == 1 ? metalHi : metal) : (d == 1 ? metal : metalDk);
                    else c = y <= 4 ? slotHi : slot;
                    cv.Plot(x, y, c);
                }
            return cv;
        }

        /// <summary>The bar's fill: white with a highlight band and a darker bottom, so a tint gives any colour.</summary>
        public static PixelCanvas BarFill()
        {
            const int n = BarW;
            var cv = new PixelCanvas(n) { Wrap = false };
            for (int y = 3; y < n - 3; y++)
                for (int x = 3; x < n - 3; x++)
                {
                    if (Corner(x - 3, y - 3, n - 6, 2)) continue;
                    float v = y >= n - 6 ? 1f : (y <= 4 ? 0.62f : 0.82f);
                    Color c = new Color(v, v, v);
                    if (y == n - 5 && x > 4 && x < n - 5) c = new Color(1f, 1f, 1f, 0.999f);   // the shine row (UiKit lays a light strip over it)
                    cv.Plot(x, y, c);
                }
            return cv;
        }

        /// <summary>A framed panel: outline, steel rim, a gold pin line and a deep navy inside.</summary>
        public static PixelCanvas Panel()
        {
            const int n = PanelSize;
            var cv = new PixelCanvas(n) { Wrap = false };
            Color inside = new Color(0.12f, 0.11f, 0.24f), insideHi = new Color(0.16f, 0.15f, 0.31f), gold = new Color(1f, 0.80f, 0.30f);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    if (Corner(x, y, n, 4)) continue;
                    int d = Mathf.Min(Mathf.Min(x, n - 1 - x), Mathf.Min(y, n - 1 - y));
                    Color c;
                    if (d == 0 || Corner(x, y, n, 5)) c = Ink;
                    else if (d <= 3) c = y >= n / 2 ? (d == 1 ? RimHi : Rim) : (d == 1 ? Rim : RimDk);
                    else if (d == 4) c = Ink;
                    else if (d == 6) c = new Color(gold.r * 0.8f, gold.g * 0.7f, gold.b * 0.5f, 0.9f);
                    else c = d < 9 ? insideHi : inside;
                    cv.Plot(x, y, c);
                }
            return cv;
        }

        /// <summary>A sunken box for numbers: dark inside, shadow on top, light lip at the bottom.</summary>
        public static PixelCanvas Inset()
        {
            const int n = InsetSize;
            var cv = new PixelCanvas(n) { Wrap = false };
            Color inside = new Color(0.06f, 0.06f, 0.13f, 0.95f), shadow = new Color(0.02f, 0.02f, 0.05f), lip = new Color(0.34f, 0.36f, 0.56f);
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    if (Corner(x, y, n, 2)) continue;
                    int d = Mathf.Min(Mathf.Min(x, n - 1 - x), Mathf.Min(y, n - 1 - y));
                    Color c = d == 0 ? (y == 0 ? lip : shadow) : (y >= n - 3 ? shadow : inside);
                    cv.Plot(x, y, c);
                }
            return cv;
        }

        /// <summary>A cream icon with a dark outline, for the square orange buttons. Restart is drawn at twice the detail.</summary>
        public static PixelCanvas Icon(Glyph g)
        {
            if (g == Glyph.Restart) return Restart();
            var cv = new PixelCanvas(GlyphSize) { Wrap = false };
            string[] rows;
            switch (g)
            {
                case Glyph.Left: rows = new[] { "............", "......##....", ".....###....", "....###.....", "...###......", "..###.......", "..###.......", "...###......", "....###.....", ".....###....", "......##....", "............" }; break;
                case Glyph.Right: rows = new[] { "............", "....##......", "....###.....", ".....###....", "......###...", ".......###..", ".......###..", "......###...", ".....###....", "....###.....", "....##......", "............" }; break;
                case Glyph.Check: rows = new[] { "............", "............", ".........##.", "........###.", ".......###..", ".##...###...", ".###.###....", "..#####.....", "...###......", "....#.......", "............", "............" }; break;
                case Glyph.Close: rows = new[] { "............", ".##......##.", ".###....###.", "..###..###..", "...######...", "....####....", "....####....", "...######...", "..###..###..", ".###....###.", ".##......##.", "............" }; break;
                case Glyph.Menu: rows = new[] { "............", ".##.#######.", ".##.#######.", "............", ".##.#######.", ".##.#######.", "............", ".##.#######.", ".##.#######.", "............", "............", "............" }; break;
                case Glyph.Pause: rows = new[] { "............", "..###..###..", "..###..###..", "..###..###..", "..###..###..", "..###..###..", "..###..###..", "..###..###..", "..###..###..", "..###..###..", "............", "............" }; break;
                case Glyph.Play: rows = new[] { "............", "..##........", "..####......", "..######....", "..########..", "..#########.", "..########..", "..######....", "..####......", "..##........", "............", "............" }; break;
                case Glyph.Back: rows = new[] { "............", "....#.......", "...##.......", "..########..", ".#########..", "..########..", "...##....##.", "....#....##.", ".........##.", "....######..", "....#####...", "............" }; break;
                default: rows = new string[0]; break;
            }
            Color cream = new Color(1f, 0.95f, 0.80f);
            for (int r = 0; r < rows.Length; r++)
                for (int x = 0; x < rows[r].Length && x < GlyphSize; x++)
                    if (rows[r][x] == '#') cv.Plot(x, GlyphSize - 1 - r, cream);
            Outline(cv);
            return cv;
        }

        /// <summary>A circular arrow, 24 pixels, cream with a dark outline.</summary>
        static PixelCanvas Restart()
        {
            var cv = new PixelCanvas(GlyphSize * 2) { Wrap = false };
            Color cream = new Color(1f, 0.95f, 0.80f);
            for (int a = 75; a <= 345; a += 2)
            {
                float r = a * Mathf.Deg2Rad;
                cv.Disc(12f + Mathf.Cos(r) * 6.5f, 11.5f + Mathf.Sin(r) * 6.5f, 1.9f, cream);
            }
            float h = 75f * Mathf.Deg2Rad;
            var at = new Vector2(12f + Mathf.Cos(h) * 6.5f, 11.5f + Mathf.Sin(h) * 6.5f);
            var t = new Vector2(Mathf.Sin(h), -Mathf.Cos(h));   // clockwise
            var n = new Vector2(Mathf.Cos(h), Mathf.Sin(h));
            cv.Poly(new[] { at + n * 5f - t * 1f, at + t * 6f, at - n * 5f - t * 1f }, cream);
            Outline(cv);
            return cv;
        }

        static void Outline(PixelCanvas cv)
        {
            var copy = (Color[])cv.Px.Clone();
            int n = cv.Size;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    if (copy[y * n + x].a > 0.5f) continue;
                    for (int k = 0; k < 4; k++)
                    {
                        int xx = x + (k == 0 ? 1 : k == 1 ? -1 : 0), yy = y + (k == 2 ? 1 : k == 3 ? -1 : 0);
                        if (xx >= 0 && yy >= 0 && xx < n && yy < n && copy[yy * n + xx].a > 0.5f) { cv.Px[y * n + x] = new Color(0.35f, 0.12f, 0.02f); break; }
                    }
                }
        }
    }
}
