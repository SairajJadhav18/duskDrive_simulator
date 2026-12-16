using UnityEngine;

namespace DuskDrift
{
    /// <summary>Paints the tileable pixel-art textures for every parallax layer kind.</summary>
    public static class ParallaxArt
    {
        public static PixelCanvas Generate(ParallaxLayerSpec s, int seed)
        {
            var cv = new PixelCanvas(s.textureSize);
            var rng = new System.Random(seed);
            switch (s.kind)
            {
                case LayerKind.Water: Water(cv, rng, s); break;
                case LayerKind.WaveCrests: WaveCrests(cv, rng, s); break;
                case LayerKind.SandBars: SandBars(cv, rng, s); break;
                case LayerKind.CloudShadows: CloudShadows(cv, rng, s); break;
                case LayerKind.DuneRipples: DuneRipples(cv, s, rng); break;
                case LayerKind.DuneShade: DuneShade(cv, rng, s); break;
                case LayerKind.Pebbles: Pebbles(cv, rng, s); break;
                case LayerKind.DustStreaks: DustStreaks(cv, rng, s); break;
                case LayerKind.ShojiVoid: ShojiVoid(cv, rng, s); break;
                case LayerKind.TatamiSlabs: TatamiSlabs(cv, rng, s); break;
                case LayerKind.Beams: Beams(cv, rng, s); break;
                case LayerKind.Embers: Embers(cv, rng, s); break;
                case LayerKind.CrimsonMist: CrimsonMist(cv, rng, s); break;
            }
            return cv;
        }

        static float R(System.Random r) => (float)r.NextDouble();
        static float R(System.Random r, float a, float b) => a + (b - a) * (float)r.NextDouble();
        static Color Alpha(Color c, float a) { c.a = a; return c; }

        // ---------------- Beach ----------------

        static void Water(PixelCanvas cv, System.Random r, ParallaxLayerSpec s)
        {
            int n = cv.Size;
            cv.Fill(s.colorA);
            for (int i = 0; i < 7; i++) cv.Ellipse(R(r) * n, R(r) * n, R(r, 10, 24), R(r, 6, 14), R(r) * 180f, Alpha(s.colorC, 0.28f));
            for (int i = 0; i < 16; i++)
            {
                float x = R(r) * n, y = R(r) * n; int len = r.Next(6, 15);
                for (int k = 0; k < len; k++) cv.Plot((int)x + k, (int)y, Color.Lerp(s.colorA, s.colorB, 0.4f));
            }
            for (int i = 0; i < 55; i++)
            {
                int x = r.Next(n), y = r.Next(n);
                cv.Plot(x, y, Alpha(s.colorB, 0.9f));
                if (r.Next(2) == 0) cv.Plot(x + 1, y, Alpha(s.colorB, 0.6f));
            }
        }

        static void WaveCrests(PixelCanvas cv, System.Random r, ParallaxLayerSpec s)
        {
            int n = cv.Size;
            for (int i = 0; i < 22; i++)
            {
                float x = R(r) * n, y = R(r) * n; int len = r.Next(8, 20); float ph = R(r) * 6f;
                for (int k = 0; k < len; k++)
                {
                    int yy = (int)y + Mathf.RoundToInt(Mathf.Sin(k * 0.55f + ph) * 1.3f);
                    cv.Plot((int)x + k, yy, Alpha(s.colorA, 0.85f));
                    cv.Plot((int)x + k, yy - 1, Alpha(s.colorA, 0.25f));
                }
            }
        }

        static void SandBars(PixelCanvas cv, System.Random r, ParallaxLayerSpec s)
        {
            int n = cv.Size;
            for (int b = 0; b < 6; b++)
            {
                float cx = R(r) * n, cy = R(r) * n;
                int discs = r.Next(3, 6);
                var pts = new Vector3[discs];
                for (int d = 0; d < discs; d++)
                    pts[d] = new Vector3(cx + R(r, -14, 14), cy + R(r, -9, 9), R(r, 7, 15));
                foreach (var p in pts) cv.Disc(p.x, p.y, p.z + 3f, Alpha(s.colorC, 0.6f));
                foreach (var p in pts) cv.Disc(p.x, p.y, p.z + 1.5f, s.colorB);
                foreach (var p in pts) cv.Disc(p.x, p.y, p.z, s.colorA);
                for (int k = 0; k < 14; k++)
                {
                    var p = pts[r.Next(discs)];
                    cv.Plot((int)(p.x + R(r, -p.z, p.z) * 0.6f), (int)(p.y + R(r, -p.z, p.z) * 0.6f), Alpha(s.colorB, 0.7f));
                }
            }
        }

        static void CloudShadows(PixelCanvas cv, System.Random r, ParallaxLayerSpec s)
        {
            int n = cv.Size;
            for (int i = 0; i < 6; i++)
            {
                float cx = R(r) * n, cy = R(r) * n;
                for (int k = 0; k < r.Next(3, 6); k++)
                    cv.Ellipse(cx + R(r, -16, 16), cy + R(r, -7, 7), R(r, 9, 20), R(r, 5, 10), R(r, -15, 15), s.colorA);
            }
        }

        // ---------------- Sand ----------------

        static void DuneRipples(PixelCanvas cv, ParallaxLayerSpec s, System.Random r)
        {
            int n = cv.Size;
            float t = 2f * Mathf.PI / n, ph = R(r) * 6f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float w = Mathf.Sin(t * (3 * x + 2 * y) + 1.6f * Mathf.Sin(t * (x - 2 * y) + ph));
                    cv.Px[y * n + x] = w > 0.86f ? s.colorB : (w < -0.9f ? s.colorC : s.colorA);
                }
        }

        static void DuneShade(PixelCanvas cv, System.Random r, ParallaxLayerSpec s)
        {
            int n = cv.Size;
            for (int i = 0; i < 5; i++)
            {
                float cx = R(r) * n, cy = R(r) * n, ang = R(r, -35, 35), rx = R(r, 16, 28), ry = R(r, 6, 11);
                cv.Ellipse(cx, cy, rx, ry, ang, Alpha(s.colorB, 0.5f));
                cv.Ellipse(cx - 3, cy + 3, rx * 0.8f, ry * 0.7f, ang, Alpha(s.colorA, 0.55f));
            }
        }

        static void Pebbles(PixelCanvas cv, System.Random r, ParallaxLayerSpec s)
        {
            int n = cv.Size;
            for (int i = 0; i < 38; i++)
            {
                float x = R(r) * n, y = R(r) * n, rad = R(r, 1f, 2.6f);
                cv.Disc(x + 0.6f, y - 0.6f, rad, Alpha(Color.black, 0.25f));
                cv.Disc(x, y, rad, s.colorA);
                cv.Plot((int)(x - rad * 0.4f), (int)(y + rad * 0.4f), s.colorB);
            }
            for (int i = 0; i < 9; i++)
            {
                float x = R(r) * n, y = R(r) * n;
                for (int k = -1; k <= 1; k++) cv.Line(x, y, x + k * 2f, y + 3f, 1f, s.colorC);
            }
        }

        static void DustStreaks(PixelCanvas cv, System.Random r, ParallaxLayerSpec s)
        {
            int n = cv.Size;
            for (int i = 0; i < 14; i++)
            {
                float x = R(r) * n, y = R(r) * n, len = R(r, 10, 30);
                cv.Line(x, y, x + len, y + R(r, -1.5f, 1.5f), 1f, Alpha(s.colorA, R(r, 0.5f, 1f)));
            }
        }

        // ---------------- Castle ----------------

        static void ShojiVoid(PixelCanvas cv, System.Random r, ParallaxLayerSpec s)
        {
            int n = cv.Size;
            cv.Fill(s.colorA);
            for (int i = 0; i < 4; i++) cv.Disc(R(r) * n, R(r) * n, R(r, 16, 30), Alpha(s.colorC, 0.10f));
            float[] tilts = { -34f, -18f, 11f, 23f, 38f, -8f, 52f };
            for (int i = 0; i < 7; i++)
            {
                float cx = R(r) * n, cy = R(r) * n, w = R(r, 22, 34), h = R(r, 30, 44), a = tilts[i];
                cv.RotRect(cx, cy, w + 3, h + 3, a, s.colorA);
                cv.RotRect(cx, cy, w, h, a, Alpha(s.colorB, 0.9f));
                cv.RotRect(cx, cy, w - 4, h - 4, a, Color.Lerp(s.colorB, s.colorC, 0.35f));
                var frame = Color.Lerp(s.colorA, s.colorB, 0.25f);
                for (int k = 1; k < 4; k++)
                {
                    float lx = -w / 2 + k * w / 4f;
                    var p0 = PixelCanvas.Rot(cx, cy, lx, -h / 2, a); var p1 = PixelCanvas.Rot(cx, cy, lx, h / 2, a);
                    cv.Line(p0.x, p0.y, p1.x, p1.y, 1.2f, frame);
                }
                for (int k = 1; k < 5; k++)
                {
                    float ly = -h / 2 + k * h / 5f;
                    var p0 = PixelCanvas.Rot(cx, cy, -w / 2, ly, a); var p1 = PixelCanvas.Rot(cx, cy, w / 2, ly, a);
                    cv.Line(p0.x, p0.y, p1.x, p1.y, 1.2f, frame);
                }
            }
        }

        static void TatamiSlabs(PixelCanvas cv, System.Random r, ParallaxLayerSpec s)
        {
            int n = cv.Size;
            float[] tilts = { -32f, 18f, -20f, 38f, 27f, 100f };
            for (int i = 0; i < 6; i++)
            {
                float cx = R(r) * n, cy = R(r) * n, w = R(r, 36, 52), h = w * 0.5f, a = tilts[i];
                cv.RotRect(cx + 1.5f, cy - 1.5f, w + 3, h + 3, a, Alpha(Color.black, 0.35f));
                cv.RotRect(cx, cy, w + 2, h + 2, a, s.colorC);
                cv.RotRect(cx, cy, w, h, a, s.colorA);
                for (int k = -(int)(h / 6); k <= (int)(h / 6); k++)
                {
                    var p0 = PixelCanvas.Rot(cx, cy, -w / 2 + 2, k * 3f, a); var p1 = PixelCanvas.Rot(cx, cy, w / 2 - 2, k * 3f, a);
                    cv.Line(p0.x, p0.y, p1.x, p1.y, 1f, Alpha(s.colorB, 0.35f));
                }
                for (int e = -1; e <= 1; e += 2)
                {
                    var p0 = PixelCanvas.Rot(cx, cy, e * (w / 2 - 3), -h / 2, a); var p1 = PixelCanvas.Rot(cx, cy, e * (w / 2 - 3), h / 2, a);
                    cv.Line(p0.x, p0.y, p1.x, p1.y, 1.5f, s.colorC);
                }
            }
        }

        static void Beams(PixelCanvas cv, System.Random r, ParallaxLayerSpec s)
        {
            int n = cv.Size;
            for (int i = 0; i < 8; i++)
            {
                float cx = R(r) * n, cy = R(r) * n, len = R(r, 40, 70), w = R(r, 3, 5), a = R(r, -50, 50) + (r.Next(2) * 90f);
                cv.RotRect(cx + 1.5f, cy - 1.5f, len, w, a, Alpha(Color.black, 0.35f));
                cv.RotRect(cx, cy, len, w, a, s.colorA);
                var p0 = PixelCanvas.Rot(cx, cy, -len / 2, w * 0.25f, a); var p1 = PixelCanvas.Rot(cx, cy, len / 2, w * 0.25f, a);
                cv.Line(p0.x, p0.y, p1.x, p1.y, 1f, Alpha(s.colorB, 0.7f));
            }
            for (int i = 0; i < 4; i++)
            {
                float cx = R(r) * n, cy = R(r) * n, a = R(r, -30, 30);
                cv.RotRect(cx + 2f, cy - 2f, 8, 8, a, Alpha(Color.black, 0.35f));
                cv.RotRect(cx, cy, 8, 8, a, s.colorA);
                cv.RotRect(cx, cy, 5, 5, a, Color.Lerp(s.colorA, s.colorB, 0.5f));
            }
        }

        static void Embers(PixelCanvas cv, System.Random r, ParallaxLayerSpec s)
        {
            int n = cv.Size;
            for (int i = 0; i < 12; i++) cv.Disc(R(r) * n, R(r) * n, 3.5f, Alpha(s.colorC, 0.22f));
            for (int i = 0; i < 46; i++)
            {
                int x = r.Next(n), y = r.Next(n);
                var c = r.Next(3) == 0 ? s.colorB : s.colorA;
                cv.Plot(x, y, c);
                if (r.Next(3) == 0) cv.Plot(x + 1, y, Alpha(c, 0.7f));
            }
        }

        static void CrimsonMist(PixelCanvas cv, System.Random r, ParallaxLayerSpec s)
        {
            int n = cv.Size;
            for (int i = 0; i < 8; i++)
            {
                float cx = R(r) * n, cy = R(r) * n;
                for (int k = 0; k < 4; k++)
                    cv.Ellipse(cx + R(r, -14, 14), cy + R(r, -6, 6), R(r, 12, 26), R(r, 5, 11), R(r, -10, 10), Alpha(s.colorA, 0.6f));
            }
        }
    }
}
