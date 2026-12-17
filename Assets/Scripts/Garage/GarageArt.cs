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

            // Tyre stacks (left) and a tool cabinet (right)
            for (int stack = 0; stack < 2; stack++)
                for (int i = 0; i < 4 - stack; i++)
                {
                    float cx = 30 + stack * 34, cy = FloorY + 6 + i * 10;
                    Ellipse(cx, cy, 15, 6, Hx("#0B0B12"));
                    Ellipse(cx, cy + 1, 13, 4.5f, Hx("#1E1E2A"));
                    Ellipse(cx, cy + 1, 6, 2.2f, Hx("#4A4A5C"));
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
