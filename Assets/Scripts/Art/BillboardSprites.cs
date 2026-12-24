using UnityEngine;

namespace DuskDrift
{
    /// <summary>
    /// Side-on pixel-art billboards that stand beside the road. All are 64x64, bottom-centre pivot.
    /// Each Make function takes the colours it needs so every level can restyle them.
    /// </summary>
    public static class BillboardSprites
    {
        public const int Size = 64;
        static Color A(Color c, float a) { c.a = a; return c; }
        static Color Dk(Color c, float f) => Color.Lerp(c, Color.black, f);
        static Color Lt(Color c, float f) => Color.Lerp(c, Color.white, f);
        static float R(System.Random r, float a, float b) => a + (b - a) * (float)r.NextDouble();
        public static readonly Vector2 Pivot = new Vector2(0.5f, 0f);

        public static Sprite ToSprite(PixelCanvas c) => c.ToSprite(Size, false, Pivot);

        // ---------- beach ----------

        public static PixelCanvas Palm(Color leaf, float lean, System.Random r)
        {
            var cv = new PixelCanvas(Size) { Wrap = false };
            Color bark = new Color(0.52f, 0.34f, 0.20f), barkDk = Dk(bark, 0.28f);
            float topX = 32f + lean, topY = 38f;
            for (float t = 0f; t <= 1f; t += 0.015f)
            {
                float x = Mathf.Lerp(32f, topX, t * t) + Mathf.Sin(t * 3f) * lean * 0.15f;
                float y = t * topY;
                float w = Mathf.Lerp(3.2f, 2f, t);
                cv.Disc(x, y, w, ((int)(y / 3f)) % 2 == 0 ? bark : barkDk);
            }
            Color dark = Dk(leaf, 0.3f), light = Lt(leaf, 0.18f);
            int fronds = 8;
            for (int pass = 0; pass < 2; pass++)
                for (int f = 0; f < fronds; f++)
                {
                    float a = Mathf.Lerp(-10f, 190f, f / (fronds - 1f)) * Mathf.Deg2Rad;
                    float len = R(r, 19f, 25f);
                    for (float t = 0.05f; t <= 1f; t += 0.03f)
                    {
                        float x = topX + Mathf.Cos(a) * len * t;
                        float y = topY + Mathf.Sin(a) * len * t * 0.8f - 17f * t * t;
                        float w = Mathf.Lerp(3.4f, 0.9f, t);
                        cv.Disc(x, y, pass == 0 ? w / 2f : w / 3.4f, pass == 0 ? dark : (f % 2 == 0 ? leaf : light));
                    }
                }
            cv.Disc(topX - 1.5f, topY - 1f, 2.2f, new Color(0.30f, 0.18f, 0.10f));
            cv.Disc(topX + 1.5f, topY - 1.5f, 2.0f, new Color(0.36f, 0.22f, 0.12f));
            return cv;
        }

        public static PixelCanvas Umbrella(Color c1, Color c2)
        {
            var cv = new PixelCanvas(Size) { Wrap = false };
            cv.Rect(31, 0, 32, 34, new Color(0.45f, 0.30f, 0.20f));
            cv.Ellipse(32, 1.5f, 10, 2.4f, 0, A(Color.black, 0.22f));
            for (int x = 6; x <= 58; x++)
                for (int y = 30; y <= 44; y++)
                {
                    float dx = (x + 0.5f - 32f) / 26f, dy = (y + 0.5f - 30f) / 14f;
                    if (dx * dx + dy * dy > 1f) continue;
                    int sector = Mathf.FloorToInt((x - 6) / 6.5f);
                    Color c = sector % 2 == 0 ? c1 : c2;
                    if (dy > 0.72f) c = Lt(c, 0.2f);
                    if (y == 30 || y == 31) c = Dk(c, 0.28f);
                    cv.Plot(x, y, c);
                }
            for (int x = 6; x <= 58; x += 6) cv.Disc(x + 3f, 29.2f, 1.4f, Dk(x / 6 % 2 == 0 ? c1 : c2, 0.2f));
            cv.Disc(32, 45f, 1.6f, new Color(0.85f, 0.75f, 0.35f));
            return cv;
        }

        public static PixelCanvas Boulder(Color rock, System.Random r)
        {
            var cv = new PixelCanvas(Size) { Wrap = false };
            Color dark = Dk(rock, 0.35f), light = Lt(rock, 0.3f);
            cv.Ellipse(32, 1.5f, 24, 3f, 0, A(Color.black, 0.25f));
            var parts = new[] { new Vector3(26, 11, 12), new Vector3(38, 10, 10), new Vector3(32, 15, 11) };
            foreach (var p in parts) cv.Ellipse(p.x, p.y, p.z, p.z * 0.78f, 0, dark);
            foreach (var p in parts) cv.Ellipse(p.x - 0.8f, p.y + 0.8f, p.z - 1.5f, (p.z - 1.5f) * 0.78f, 0, rock);
            foreach (var p in parts) cv.Ellipse(p.x - 3f, p.y + 3.5f, p.z * 0.4f, p.z * 0.25f, 20, light);
            cv.Line(34, 6, 38, 14, 1f, dark);
            return cv;
        }

        public static PixelCanvas Shrub(Color leaf, System.Random r)
        {
            var cv = new PixelCanvas(Size) { Wrap = false };
            Color dark = Dk(leaf, 0.35f), light = Lt(leaf, 0.2f);
            cv.Ellipse(32, 1.5f, 18, 2.4f, 0, A(Color.black, 0.22f));
            for (int i = 0; i < 9; i++) cv.Disc(32f + R(r, -14, 14), 7f + R(r, 0, 9), R(r, 5, 8), dark);
            for (int i = 0; i < 9; i++) cv.Disc(32f + R(r, -13, 13), 8f + R(r, 0, 9), R(r, 4, 7), leaf);
            for (int i = 0; i < 6; i++) cv.Disc(30f + R(r, -10, 10), 12f + R(r, 0, 7), R(r, 2, 3.5f), light);
            return cv;
        }

        // ---------- desert ----------

        public static PixelCanvas Cactus(Color green, Color flower, bool twoArms)
        {
            var cv = new PixelCanvas(Size) { Wrap = false };
            Color dark = Dk(green, 0.35f), light = Lt(green, 0.22f);
            cv.Ellipse(32, 1.5f, 14, 2.4f, 0, A(Color.black, 0.22f));
            void Limb(int x0, int x1, int y0, int y1)
            {
                cv.Rect(x0, y0, x1, y1, green);
                cv.Rect(x0, y0, x0, y1, dark);
                cv.Rect(x0 + 1, y0, x0 + 1, y1, light);
                cv.Disc((x0 + x1 + 1) / 2f, y1 + 0.5f, (x1 - x0 + 1) / 2f, green);
            }
            Limb(29, 35, 2, 50);
            cv.Rect(31, 6, 31, 48, dark);
            cv.Rect(33, 6, 33, 48, dark);
            cv.Rect(21, 24, 29, 27, green); cv.Rect(21, 24, 29, 24, dark);
            Limb(20, 24, 24, 38);
            if (twoArms)
            {
                cv.Rect(35, 30, 43, 33, green); cv.Rect(35, 30, 43, 30, dark);
                Limb(40, 44, 30, 44);
            }
            cv.Disc(32f, 53f, 2.1f, flower); cv.Disc(32f, 53f, 1f, Lt(flower, 0.6f));
            return cv;
        }

        public static PixelCanvas MesaPillar(Color top, Color mid, Color low, System.Random r)
        {
            var cv = new PixelCanvas(Size) { Wrap = false };
            cv.Ellipse(32, 1.5f, 24, 3f, 0, A(Color.black, 0.22f));
            for (int y = 0; y < 62; y++)
            {
                float t = y / 62f;
                float half = Mathf.Lerp(24f, 14f, Mathf.Pow(t, 0.8f)) + Mathf.Sin(y * 0.55f) * 1.6f + (y > 54 ? -(y - 54) * 1.2f : 0f);
                int band = (y / 7) % 3;
                Color baseC = t > 0.78f ? top : (band == 0 ? mid : (band == 1 ? low : Lt(mid, 0.05f)));
                for (int x = 0; x < 64; x++)
                {
                    float dx = x + 0.5f - 32f;
                    if (Mathf.Abs(dx) > half) continue;
                    Color c = baseC;
                    if (dx > half * 0.35f) c = Dk(c, 0.25f);          // shaded right side
                    else if (dx < -half * 0.55f) c = Lt(c, 0.12f);
                    if (y % 7 == 0) c = Dk(c, 0.12f);
                    cv.Plot(x, y + 1, c);
                }
            }
            for (int i = 0; i < 12; i++) cv.Plot(r.Next(16, 48), r.Next(4, 55), Dk(mid, 0.4f));
            return cv;
        }

        // ---------- castle ----------

        public static PixelCanvas StoneLantern(Color glow, Color stone)
        {
            var cv = new PixelCanvas(Size) { Wrap = false };
            Color dk = Dk(stone, 0.35f), lt = Lt(stone, 0.18f);
            cv.Disc(32f, 29f, 17f, A(glow, 0.18f));
            cv.Disc(32f, 29f, 11f, A(glow, 0.22f));
            cv.Ellipse(32, 1.5f, 13, 2.2f, 0, A(Color.black, 0.3f));
            cv.Rect(23, 0, 40, 4, stone); cv.Rect(23, 0, 40, 0, dk); cv.Rect(23, 4, 40, 4, lt);
            cv.Rect(28, 5, 35, 20, stone); cv.Rect(28, 5, 28, 20, lt); cv.Rect(35, 5, 35, 20, dk);
            cv.Rect(22, 21, 41, 23, stone); cv.Rect(22, 21, 41, 21, dk);
            cv.Rect(25, 24, 38, 36, dk);
            cv.Rect(26, 25, 37, 35, glow);
            cv.Rect(26, 25, 37, 35, A(Color.white, 0.12f));
            cv.Rect(31, 25, 32, 35, dk); cv.Rect(26, 30, 37, 30, dk);
            cv.Disc(32f, 30f, 3.2f, Lt(glow, 0.55f));
            cv.Poly(new[] { new Vector2(19, 37), new Vector2(45, 37), new Vector2(40, 43), new Vector2(24, 43) }, stone);
            cv.Poly(new[] { new Vector2(19, 37), new Vector2(23, 37), new Vector2(17, 40) }, stone);
            cv.Poly(new[] { new Vector2(45, 37), new Vector2(41, 37), new Vector2(47, 40) }, stone);
            cv.Rect(19, 37, 45, 37, dk);
            cv.Rect(29, 44, 35, 46, stone); cv.Disc(32f, 49f, 2.6f, lt);
            return cv;
        }

        public static PixelCanvas ShojiScreen(Color paper, Color wood, Color glow)
        {
            var cv = new PixelCanvas(Size) { Wrap = false };
            Color dk = Dk(wood, 0.3f);
            cv.Ellipse(32, 1.5f, 28, 2.4f, 0, A(Color.black, 0.3f));
            cv.Rect(4, 0, 8, 46, wood); cv.Rect(56, 0, 60, 46, wood);
            cv.Rect(4, 0, 4, 46, dk); cv.Rect(56, 0, 56, 46, dk);
            cv.Rect(2, 44, 62, 47, wood); cv.Rect(2, 44, 62, 44, dk);
            cv.Rect(9, 6, 55, 43, Lt(paper, 0.05f));
            cv.Rect(9, 6, 55, 43, A(glow, 0.22f));
            for (int x = 9; x <= 55; x += 8) cv.Rect(x, 6, x + 1, 43, wood);
            for (int y = 6; y <= 43; y += 8) cv.Rect(9, y, 55, y + 1, wood);
            cv.Rect(9, 6, 55, 7, dk);
            cv.Rect(9, 40, 55, 43, wood);
            return cv;
        }

        public static PixelCanvas LanternPole(Color glow, Color wood)
        {
            var cv = new PixelCanvas(Size) { Wrap = false };
            Color dk = Dk(wood, 0.3f);
            cv.Ellipse(32, 1.5f, 10, 2f, 0, A(Color.black, 0.3f));
            cv.Rect(30, 0, 33, 56, wood); cv.Rect(30, 0, 30, 56, dk);
            cv.Rect(30, 52, 50, 54, wood);
            cv.Rect(48, 38, 49, 54, dk);
            cv.Disc(49f, 32f, 15f, A(glow, 0.16f));
            cv.Ellipse(49, 32, 7, 9, 0, Dk(glow, 0.35f));
            cv.Ellipse(49, 32, 6, 8, 0, glow);
            cv.Ellipse(49, 33, 3.2f, 5f, 0, Lt(glow, 0.55f));
            cv.Rect(43, 40, 55, 41, new Color(0.95f, 0.78f, 0.35f));
            cv.Rect(43, 23, 55, 24, new Color(0.95f, 0.78f, 0.35f));
            cv.Rect(44, 28, 54, 28, Dk(glow, 0.4f)); cv.Rect(44, 36, 54, 36, Dk(glow, 0.4f));
            return cv;
        }

        public static PixelCanvas Torii(Color lacquer, Color dark)
        {
            var cv = new PixelCanvas(Size) { Wrap = false };
            Color lt = Lt(lacquer, 0.15f);
            cv.Ellipse(32, 1.5f, 28, 2.6f, 0, A(Color.black, 0.3f));
            cv.Rect(10, 0, 15, 46, lacquer); cv.Rect(49, 0, 54, 46, lacquer);
            cv.Rect(10, 0, 10, 46, lt); cv.Rect(49, 0, 49, 46, lt);
            cv.Rect(15, 0, 15, 46, Dk(lacquer, 0.3f)); cv.Rect(54, 0, 54, 46, Dk(lacquer, 0.3f));
            cv.Rect(9, 0, 16, 3, dark); cv.Rect(48, 0, 55, 3, dark);
            cv.Rect(7, 33, 57, 37, lacquer); cv.Rect(7, 33, 57, 33, Dk(lacquer, 0.25f));
            cv.Poly(new[] { new Vector2(2, 44), new Vector2(62, 44), new Vector2(58, 50), new Vector2(6, 50) }, dark);
            cv.Poly(new[] { new Vector2(2, 44), new Vector2(6, 44), new Vector2(0, 49) }, dark);
            cv.Poly(new[] { new Vector2(62, 44), new Vector2(58, 44), new Vector2(64, 49) }, dark);
            cv.Rect(4, 51, 60, 53, lacquer);
            cv.Rect(30, 37, 34, 44, dark);
            return cv;
        }

        // ---------- the venue: grandstands and floodlight towers ----------

        /// <summary>
        /// A grandstand full of spectators, side-on, painted on a 128 px canvas so every person has a face, hair, clothes and arms.
        /// Frame 0 has them sitting; frame 1 has arms up, mouths open and bobbing, so swapping the two makes the crowd cheer.
        /// </summary>
        public static PixelCanvas Grandstand(Color roof, Color trim, Color wall, int frame, int seed)
        {
            var cv = new PixelCanvas(128) { Wrap = false };
            var r = new System.Random(seed);
            Color[] shirts = { new Color(0.91f, 0.21f, 0.29f), new Color(1f, 0.78f, 0.23f), new Color(0.22f, 0.72f, 0.94f), new Color(0.95f, 0.95f, 0.95f), new Color(1f, 0.54f, 0.23f), new Color(0.3f, 0.78f, 0.42f), new Color(0.66f, 0.38f, 0.94f), new Color(0.16f, 0.29f, 0.78f) };
            Color[] skins = { new Color(0.95f, 0.79f, 0.66f), new Color(0.88f, 0.65f, 0.49f), new Color(0.72f, 0.48f, 0.32f), new Color(0.5f, 0.31f, 0.2f) };
            Color[] hairs = { new Color(0.16f, 0.11f, 0.08f), new Color(0.42f, 0.23f, 0.11f), new Color(0.85f, 0.66f, 0.25f), new Color(0.78f, 0.29f, 0.17f), new Color(0.1f, 0.1f, 0.16f), new Color(0.72f, 0.72f, 0.77f) };
            Color ink = new Color(0.1f, 0.07f, 0.15f);
            cv.Ellipse(64, 2f, 58, 3.5f, 0, A(Color.black, 0.3f));
            cv.Rect(8, 0, 119, 109, Lt(wall, 0.08f));                                  // back wall
            for (int t = 0; t < 5; t++)
            {
                int y0 = 13 + t * 14;
                cv.Rect(8, y0 - 2, 119, y0 - 1, Dk(wall, 0.2f)); cv.Rect(8, y0, 119, y0, Lt(wall, 0.18f));   // the step
                for (int i = 0; i < 11; i++)
                {
                    int x = 10 + i * 10 + (t & 1) * 5;
                    float h = (float)r.NextDouble(), h2 = (float)r.NextDouble(), h3 = (float)r.NextDouble(), h4 = (float)r.NextDouble();
                    if (h < 0.04f || x + 9 > 117) continue;
                    bool up = frame == 1 && h2 < 0.55f, up2 = frame == 1 && h2 < 0.3f, bob = frame == 1 && h3 < 0.5f, mouth = frame == 1 && h4 < 0.6f;
                    int by = y0 + 1 + (bob ? 1 : 0);
                    Color sh = shirts[(int)(h * 97f) % shirts.Length], sk = skins[(int)(h2 * 41f) % skins.Length], hr = hairs[(int)(h3 * 53f) % hairs.Length];
                    int style = (int)(h4 * 30f) % 3;                                   // 0 short hair, 1 long hair, 2 cap
                    Color shDk = Dk(sh, 0.32f), skDk = Dk(sk, 0.18f);
                    // arms first, so the body sits over them
                    if (up) { cv.Rect(x - 1, by + 3, x, by + 8, sh); cv.Rect(x - 1, by + 9, x, by + 12, sk); }
                    else cv.Rect(x - 1, by, x, by + 4, sh);
                    if (up2) { cv.Rect(x + 7, by + 3, x + 8, by + 8, shDk); cv.Rect(x + 7, by + 9, x + 8, by + 12, sk); }
                    else cv.Rect(x + 7, by, x + 8, by + 4, shDk);
                    cv.Rect(x, by, x + 7, by + 5, sh);                                   // torso
                    cv.Rect(x, by + 5, x + 7, by + 5, Lt(sh, 0.28f)); cv.Rect(x + 5, by, x + 7, by + 4, shDk);
                    if (i % 3 == 0) cv.Rect(x + 2, by + 2, x + 4, by + 2, Color.white);    // a stripe on some shirts
                    cv.Rect(x + 3, by + 6, x + 4, by + 6, skDk);                         // neck
                    cv.Rect(x + 1, by + 7, x + 6, by + 12, sk);                          // head
                    cv.Rect(x + 1, by + 7, x + 6, by + 7, skDk);                         // chin shade
                    cv.Rect(x + 2, by + 10, x + 2, by + 10, ink); cv.Rect(x + 5, by + 10, x + 5, by + 10, ink);   // eyes
                    if (mouth) cv.Rect(x + 3, by + 8, x + 4, by + 9, new Color(0.9f, 0.31f, 0.38f)); else cv.Rect(x + 3, by + 8, x + 4, by + 8, new Color(0.63f, 0.25f, 0.25f));
                    if (style == 0) { cv.Rect(x + 1, by + 12, x + 6, by + 13, hr); cv.Rect(x, by + 10, x, by + 12, hr); cv.Rect(x + 7, by + 10, x + 7, by + 12, hr); }
                    else if (style == 1) { cv.Rect(x + 1, by + 12, x + 6, by + 13, hr); cv.Rect(x, by + 6, x, by + 12, hr); cv.Rect(x + 7, by + 6, x + 7, by + 12, hr); }
                    else { cv.Rect(x + 1, by + 12, x + 6, by + 13, shDk); cv.Rect(x, by + 11, x + 7, by + 11, sh); cv.Rect(x + 1, by + 11, x + 1, by + 12, hr); }
                }
            }
            for (int i = 0; i < 3; i++) cv.Rect(8 + i * 38, 0, 44 + i * 38, 11, i == 1 ? trim : Dk(trim, 0.35f));   // sponsor boards along the front
            for (int i = 0; i < 3; i++) cv.Rect(14 + i * 38, 4, 38 + i * 38, 4, i == 1 ? Dk(trim, 0.5f) : trim);
            cv.Rect(4, 100, 123, 111, roof); cv.Rect(4, 111, 123, 112, Lt(roof, 0.4f)); cv.Rect(4, 100, 123, 101, Dk(roof, 0.4f));   // canopy
            cv.Rect(4, 0, 7, 111, Dk(roof, 0.25f)); cv.Rect(120, 0, 123, 111, Dk(roof, 0.25f));                                      // roof supports
            for (int x = 12; x < 120; x += 12) cv.Rect(x, 95, x + 2, 98, new Color(1f, 0.85f, 0.45f));                              // lamps under the canopy
            for (int x = 16; x < 116; x += 24) { cv.Rect(x, 113, x + 1, 124, Lt(roof, 0.7f)); cv.Rect(x + 2, 118 + (frame == 1 && (x / 24) % 2 == 0 ? 1 : 0), x + 10, 124, trim); }   // flags on the roof
            return cv;
        }

        /// <summary>A floodlight tower with a lit lamp cluster.</summary>
        public static PixelCanvas FloodTower(Color glow, Color steel)
        {
            var cv = new PixelCanvas(Size) { Wrap = false };
            cv.Ellipse(32, 1.5f, 6, 1.6f, 0, A(Color.black, 0.3f));
            cv.Rect(30, 0, 33, 52, steel); cv.Rect(30, 0, 30, 52, Lt(steel, 0.3f)); cv.Rect(33, 0, 33, 52, Dk(steel, 0.3f));
            for (int y = 6; y < 50; y += 8) { cv.Line(30, y, 33, y + 8, 1f, Dk(steel, 0.35f)); }
            cv.Rect(16, 52, 47, 61, Dk(steel, 0.25f)); cv.Rect(16, 61, 47, 61, Lt(steel, 0.4f));
            for (int j = 0; j < 2; j++) for (int i = 0; i < 6; i++) cv.Rect(18 + i * 5, 53 + j * 4, 21 + i * 5, 55 + j * 4, Lt(glow, 0.55f));
            for (int i = 0; i < 6; i++) cv.Rect(18 + i * 5, 62, 21 + i * 5, 63, A(glow, 0.55f));
            return cv;
        }

        // ---------- signs and gantry ----------

        /// <summary>Warning sign for a bend. dir = -1 for a left bend, +1 for a right bend.</summary>
        public static PixelCanvas ArrowSign(int dir, Color board, Color ink)
        {
            var cv = new PixelCanvas(Size) { Wrap = false };
            cv.Ellipse(32, 1.5f, 8, 2f, 0, A(Color.black, 0.3f));
            cv.Rect(30, 0, 33, 22, new Color(0.35f, 0.36f, 0.42f));
            cv.Rect(8, 22, 55, 55, ink);
            cv.Rect(10, 24, 53, 53, board);
            for (int k = 0; k < 2; k++)
            {
                int x0 = dir > 0 ? 20 + k * 14 : 44 - k * 14;
                for (int i = 0; i < 12; i++)
                {
                    int dx = dir > 0 ? i : -i;
                    int off = i < 6 ? i : 11 - i;
                    cv.Rect(x0 + dx - (dir > 0 ? 0 : 1), 28 + i * 2, x0 + dx + (dir > 0 ? 1 : 0), 29 + i * 2, ink);
                }
            }
            return cv;
        }

        public static PixelCanvas StartArch(Color post, Color banner, Color ink)
        {
            var cv = new PixelCanvas(Size) { Wrap = false };
            cv.Rect(4, 0, 8, 48, post); cv.Rect(55, 0, 59, 48, post);
            cv.Rect(4, 0, 4, 48, Dk(post, 0.3f)); cv.Rect(55, 0, 55, 48, Dk(post, 0.3f));
            cv.Rect(2, 40, 61, 61, ink);
            for (int y = 42; y <= 59; y++)
                for (int x = 4; x <= 59; x++)
                {
                    bool check = ((x / 4) + (y / 4)) % 2 == 0;
                    cv.Plot(x, y, y >= 50 ? (check ? Color.white : ink) : banner);
                }
            for (int x = 8; x < 56; x += 5) cv.Rect(x, 44, x + 2, 47, Lt(banner, 0.5f));
            return cv;
        }
    }
}
