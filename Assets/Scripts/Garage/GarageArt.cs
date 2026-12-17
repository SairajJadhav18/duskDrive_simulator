using UnityEngine;

namespace DuskDrift
{
    /// <summary>
    /// Paints the lit garage behind the car-select turntable: back wall with a roller door, neon strip lights,
    /// tyre stacks and a tool cabinet, a tiled floor in perspective, spotlights and the turntable itself.
    /// 320 x 180 pixels, shown with point filtering.
    /// </summary>
    public static class GarageArt
    {
        public const int W = 320, H = 180;
        public const int FloorY = 74;                         // where the back wall meets the floor
        public static readonly Vector2 Turntable = new Vector2(160f, 50f);

        static Color Hx(string s) => ThemePalette.Hex(s);

        public static Color[] Paint()
        {
            var px = new Color[W * H];
            void Set(int x, int y, Color c)
            {
                if (x < 0 || y < 0 || x >= W || y >= H) return;
                var d = px[y * W + x];
                float a = c.a + d.a * (1f - c.a);
                px[y * W + x] = a <= 0f ? Color.clear : new Color((c.r * c.a + d.r * d.a * (1f - c.a)) / a, (c.g * c.a + d.g * d.a * (1f - c.a)) / a, (c.b * c.a + d.b * d.a * (1f - c.a)) / a, a);
            }
            void Rect(int x0, int y0, int x1, int y1, Color c) { for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) Set(x, y, c); }
            void Ellipse(float cx, float cy, float rx, float ry, Color c)
            {
                for (int y = Mathf.FloorToInt(cy - ry); y <= Mathf.CeilToInt(cy + ry); y++)
                    for (int x = Mathf.FloorToInt(cx - rx); x <= Mathf.CeilToInt(cx + rx); x++)
                    {
                        float dx = (x + 0.5f - cx) / rx, dy = (y + 0.5f - cy) / ry;
                        if (dx * dx + dy * dy <= 1f) Set(x, y, c);
                    }
            }

            Color wallTop = Hx("#141327"), wallLow = Hx("#2B2748"), seam = Hx("#100F1F");
            Color floorFar = Hx("#2E2A48"), floorNear = Hx("#0E0D1A"), grid = Hx("#3B3660");
            Color pink = Hx("#FF4F9A"), cyan = Hx("#4CE0FF");

            // Back wall with panel seams
            for (int y = FloorY; y < H; y++)
            {
                Color c = Color.Lerp(wallLow, wallTop, (y - FloorY) / (float)(H - FloorY));
                for (int x = 0; x < W; x++) px[y * W + x] = c;
            }
            for (int x = 0; x < W; x += 40) Rect(x, FloorY, x, H - 1, seam);
            Rect(0, 128, W - 1, 128, seam);

            // Roller door
            Rect(98, FloorY, 222, 150, Hx("#24223B"));
            for (int y = FloorY + 3; y < 150; y += 5) Rect(99, y, 221, y, Hx("#1A1830"));
            Rect(96, 150, 224, 153, Hx("#3D3960"));
            Rect(96, FloorY, 97, 153, Hx("#3D3960")); Rect(223, FloorY, 224, 153, Hx("#3D3960"));
            Rect(150, FloorY + 4, 170, FloorY + 5, Hx("#5A557F"));

            // Neon strips with glow
            for (int k = 0; k < 2; k++)
            {
                Color c = k == 0 ? pink : cyan;
                int y = k == 0 ? 166 : 160;
                int x0 = k == 0 ? 20 : 180, x1 = k == 0 ? 140 : 300;
                for (int g = 6; g >= 1; g--) Rect(x0 - g, y - g, x1 + g, y + g, new Color(c.r, c.g, c.b, 0.05f));
                Rect(x0, y, x1, y + 1, Color.Lerp(c, Color.white, 0.5f));
            }

            Rect(252, FloorY, 300, 122, Hx("#B8323F"));
            for (int y = FloorY + 6; y < 120; y += 9) { Rect(254, y, 298, y + 6, Hx("#D1414F")); Rect(270, y + 2, 282, y + 3, Hx("#E8E8F0")); }
            Rect(250, 122, 302, 125, Hx("#6E1F28"));
            Rect(262, 126, 268, 132, Hx("#FFD166")); Rect(280, 126, 290, 130, Hx("#4CC9F0"));

            // Floor in perspective
            var vp = new Vector2(160f, 104f);
            for (int y = 0; y < FloorY; y++)
            {
                Color c = Color.Lerp(floorNear, floorFar, y / (float)FloorY);
                for (int x = 0; x < W; x++) px[y * W + x] = c;
            }
            for (int i = -12; i <= 12; i++)
            {
                float bx = 160f + i * 40f;
                for (int y = 0; y < FloorY; y++)
                {
                    float t = y / vp.y;
                    int x = Mathf.RoundToInt(Mathf.Lerp(bx, vp.x, t));
                    Set(x, y, new Color(grid.r, grid.g, grid.b, 0.7f));
                }
            }
            float[] rows = { 4f, 14f, 27f, 41f, 56f, 70f };
            foreach (var ry in rows) Rect(0, (int)ry, W - 1, (int)ry, new Color(grid.r, grid.g, grid.b, 0.55f));
            Rect(0, FloorY - 1, W - 1, FloorY, Hx("#4A4570"));

            // Tyre stacks (left): each tyre is a short cylinder lying flat, drawn bottom to top so the upper ones
            // sit on the lower ones. The side is the rounded tread: lit from the upper left, bulging in the middle,
            // with a dark crease where two tyres meet and fine diagonal sipes. Only the top tyre shows its sidewall,
            // with a moulded ring, faded lettering and the dark hole with its bead.
            Color rubberHi = Hx("#4A4A5C"), rubber = Hx("#2A2A35"), rubberDk = Hx("#14141B"), crease = Hx("#060609");
            Color wallHi = Hx("#3E3E4E"), wallMid = Hx("#2A2A36"), wallDk = Hx("#1B1B24"), letter = Hx("#8A7A48");
            void Tyre(float cx, float baseY, float rx, float ry, float h, int phase, bool showTop, float ao = 1f)
            {
                for (int x = Mathf.FloorToInt(cx - rx); x <= Mathf.CeilToInt(cx + rx); x++)
                {
                    float u = (x + 0.5f - cx) / rx;                    // -1 left .. 1 right
                    if (Mathf.Abs(u) > 1f) continue;
                    float ell = ry * Mathf.Sqrt(1f - u * u);
                    float side = Mathf.Clamp01(0.62f - 0.55f * u - 0.25f * u * u);   // lit from the left, falls off at the rim
                    int y0 = Mathf.RoundToInt(baseY - ell), y1 = Mathf.RoundToInt(baseY + h - ell);
                    float ang = Mathf.Asin(Mathf.Clamp(u, -1f, 1f));          // sipes bunch up toward the edges
                    for (int y = y0; y <= y1; y++)
                    {
                        float v = (y - y0 + 0.5f) / (y1 - y0 + 1f);          // 0 bottom .. 1 top of the band
                        float bulge = Mathf.Sin(v * Mathf.PI);                // rounded profile
                        float l = side * (0.35f + 0.65f * bulge) + (v > 0.55f ? 0.12f * bulge : 0f);
                        Color c = l < 0.5f ? Color.Lerp(rubberDk, rubber, l * 2f) : Color.Lerp(rubber, rubberHi, (l - 0.5f) * 2f);
                        // fine diagonal sipes on the tread face only, faint and lighter-dark
                        float sp = (ang * 7f + Mathf.Abs(v - 0.5f) * 1.4f + phase * 0.37f) % 1f;   // chevron tread
                        if (sp < 0f) sp += 1f;
                        if (v > 0.2f && v < 0.85f && sp < 0.22f && Mathf.Abs(u) < 0.95f) c = Color.Lerp(c, rubberDk, 0.45f);
                        // neon bounce from the sign on the far right edge, and darker low in the stack
                        if (u > 0.78f) c = Color.Lerp(c, Hx("#5FD8F0"), (u - 0.78f) * 0.9f * bulge);
                        c = Color.Lerp(Color.black, c, ao);
                        if (y == y0) c = crease;                              // seam with the tyre below / the floor
                        else if (y == y0 + 1) c = Color.Lerp(c, crease, 0.5f);
                        Set(x, y, c);
                    }
                }
                if (!showTop) return;
                float top = baseY + h;
                Ellipse(cx, top, rx, ry, rubberDk);
                Ellipse(cx - 0.5f, top + 0.2f, rx - 0.7f, ry - 0.5f, wallMid);
                Ellipse(cx - 1.5f, top + 0.9f, rx * 0.7f, ry * 0.55f, wallHi);     // soft sheen on the lit side
                Ellipse(cx, top, rx * 0.8f, ry * 0.76f, wallMid);
                for (int k = 0; k < 96; k++)
                {
                    float a = k / 96f * Mathf.PI * 2f;
                    int ox = Mathf.RoundToInt(cx + Mathf.Cos(a) * rx * 0.8f), oy = Mathf.RoundToInt(top + Mathf.Sin(a) * ry * 0.76f);
                    Set(ox, oy, wallDk);                                    // moulded ring
                    // faded lettering on the near half: short dashes in two words
                    if (Mathf.Sin(a) < -0.15f && (k % 24) < 11 && (k % 4) != 3)
                        Set(Mathf.RoundToInt(cx + Mathf.Cos(a) * rx * 0.9f), Mathf.RoundToInt(top + Mathf.Sin(a) * ry * 0.88f), letter);
                }
                // hole: bead lip, then the dark inside showing the inner wall on the far side
                Ellipse(cx, top, rx * 0.58f, ry * 0.52f, Hx("#55556A"));
                Ellipse(cx, top - 0.4f, rx * 0.55f, ry * 0.48f, Hx("#1E1E28"));
                Ellipse(cx, top - 1.2f, rx * 0.52f, ry * 0.4f, Hx("#050508"));
            }
            // back stack (4 high) then the front one (3 high), plus one tyre lying on the floor in front
            float[] stackX = { 50f, 26f };
            int[] stackN = { 4, 3 };
            float[] stackY = { FloorY + 5f, FloorY + 1f };
            for (int st = 0; st < 2; st++)
            {
                float sx = stackX[st];
                Ellipse(sx + 3, stackY[st] - 2.5f, 19, 6, new Color(0f, 0f, 0f, 0.45f));   // contact shadow
                for (int i = 0; i < stackN[st]; i++)
                {
                    float jitter = ((i * 37 + st * 11) % 5 - 2f) * 0.7f;
                    Tyre(sx + jitter, stackY[st] + i * 7f, 16f, 5.5f, 7f, i * 3 + st, i == stackN[st] - 1, 0.72f + 0.28f * (i + 1f) / stackN[st]);
                }
            }
            Ellipse(80, FloorY - 5f, 14, 4.2f, new Color(0f, 0f, 0f, 0.4f));
            Tyre(78f, FloorY - 3f, 12.5f, 4.3f, 5f, 5, true);

            // Spotlight beams from the ceiling onto the turntable
            for (int beam = -1; beam <= 1; beam += 2)
            {
                float topX = 160f + beam * 70f;
                for (int y = (int)Turntable.y; y < H; y++)
                {
                    float t = (y - Turntable.y) / (H - Turntable.y);
                    float cx = Mathf.Lerp(Turntable.x + beam * 10f, topX, t);
                    float half = Mathf.Lerp(78f, 8f, t);
                    for (int x = Mathf.FloorToInt(cx - half); x <= Mathf.CeilToInt(cx + half); x++)
                    {
                        float edge = 1f - Mathf.Abs(x - cx) / half;
                        Set(x, y, new Color(1f, 0.95f, 0.85f, 0.07f * Mathf.Clamp01(edge * 2f)));
                    }
                }
                Ellipse(topX, H - 3, 9, 3, Hx("#FFF4D6"));
            }

            // Light pool and turntable
            for (int k = 6; k >= 1; k--) Ellipse(Turntable.x, Turntable.y, 92 + k * 8, 22 + k * 3, new Color(1f, 0.9f, 0.8f, 0.03f));
            Ellipse(Turntable.x, Turntable.y - 3, 92, 22, Hx("#08070F"));
            Ellipse(Turntable.x, Turntable.y, 92, 22, Hx("#3A3658"));
            Ellipse(Turntable.x, Turntable.y + 1, 86, 19, Hx("#2A2744"));
            for (int i = 0; i < 36; i++)
            {
                float a = i * 10f * Mathf.Deg2Rad;
                Color c = i % 2 == 0 ? cyan : pink;
                Set(Mathf.RoundToInt(Turntable.x + Mathf.Cos(a) * 89f), Mathf.RoundToInt(Turntable.y + Mathf.Sin(a) * 20.5f), c);
            }
            return px;
        }

        public static Texture2D Texture()
        {
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "Garage" };
            tex.SetPixels(Paint());
            tex.Apply();
            return tex;
        }
    }
}
