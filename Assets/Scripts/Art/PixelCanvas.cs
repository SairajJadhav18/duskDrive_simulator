using UnityEngine;

namespace DuskDrift
{
    /// <summary>
    /// A tiny software pixel canvas. Drawing wraps around the edges, so anything painted on it
    /// tiles seamlessly. Used to paint parallax layers and prop sprites in code.
    /// </summary>
    public class PixelCanvas
    {
        public readonly int Size;
        public readonly Color[] Px;
        /// <summary>True: drawing off one edge reappears on the other (for tiling textures). False: it is clipped (for sprites).</summary>
        public bool Wrap = true;

        public PixelCanvas(int size)
        {
            Size = size;
            Px = new Color[size * size];
        }

        public void Fill(Color c)
        {
            for (int i = 0; i < Px.Length; i++) Px[i] = c;
        }

        static Color Over(Color s, Color d)
        {
            float a = s.a + d.a * (1f - s.a);
            if (a <= 0.0001f) return Color.clear;
            float k = d.a * (1f - s.a);
            return new Color((s.r * s.a + d.r * k) / a, (s.g * s.a + d.g * k) / a, (s.b * s.a + d.b * k) / a, a);
        }

        public void Plot(int x, int y, Color c)
        {
            int s = Size;
            if (!Wrap && (x < 0 || y < 0 || x >= s || y >= s)) return;
            x = ((x % s) + s) % s;
            y = ((y % s) + s) % s;
            int i = y * s + x;
            Px[i] = Over(c, Px[i]);
        }

        public Color Get(int x, int y)
        {
            int s = Size;
            x = ((x % s) + s) % s;
            y = ((y % s) + s) % s;
            return Px[y * s + x];
        }

        public void Disc(float cx, float cy, float r, Color c)
        {
            int x0 = Mathf.FloorToInt(cx - r), x1 = Mathf.CeilToInt(cx + r);
            int y0 = Mathf.FloorToInt(cy - r), y1 = Mathf.CeilToInt(cy + r);
            float r2 = r * r;
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                    if (dx * dx + dy * dy <= r2) Plot(x, y, c);
                }
        }

        public void Ellipse(float cx, float cy, float rx, float ry, float angleDeg, Color c)
        {
            float a = angleDeg * Mathf.Deg2Rad, cos = Mathf.Cos(a), sin = Mathf.Sin(a);
            int r = Mathf.CeilToInt(Mathf.Max(rx, ry)) + 1;
            for (int y = Mathf.FloorToInt(cy) - r; y <= Mathf.CeilToInt(cy) + r; y++)
                for (int x = Mathf.FloorToInt(cx) - r; x <= Mathf.CeilToInt(cx) + r; x++)
                {
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                    float lx = dx * cos + dy * sin, ly = -dx * sin + dy * cos;
                    if ((lx * lx) / (rx * rx) + (ly * ly) / (ry * ry) <= 1f) Plot(x, y, c);
                }
        }

        public void Poly(Vector2[] p, Color c)
        {
            float minX = p[0].x, maxX = p[0].x, minY = p[0].y, maxY = p[0].y;
            foreach (var v in p)
            {
                minX = Mathf.Min(minX, v.x); maxX = Mathf.Max(maxX, v.x);
                minY = Mathf.Min(minY, v.y); maxY = Mathf.Max(maxY, v.y);
            }
            for (int y = Mathf.FloorToInt(minY); y <= Mathf.CeilToInt(maxY); y++)
                for (int x = Mathf.FloorToInt(minX); x <= Mathf.CeilToInt(maxX); x++)
                    if (Inside(p, x + 0.5f, y + 0.5f)) Plot(x, y, c);
        }

        static bool Inside(Vector2[] p, float x, float y)
        {
            bool inside = false;
            for (int i = 0, j = p.Length - 1; i < p.Length; j = i++)
                if ((p[i].y > y) != (p[j].y > y) &&
                    x < (p[j].x - p[i].x) * (y - p[i].y) / (p[j].y - p[i].y) + p[i].x)
                    inside = !inside;
            return inside;
        }

        /// <summary>Rotate a local offset by angleDeg and move it to (cx, cy).</summary>
        public static Vector2 Rot(float cx, float cy, float lx, float ly, float angleDeg)
        {
            float a = angleDeg * Mathf.Deg2Rad, cos = Mathf.Cos(a), sin = Mathf.Sin(a);
            return new Vector2(cx + lx * cos - ly * sin, cy + lx * sin + ly * cos);
        }

        public void RotRect(float cx, float cy, float w, float h, float angleDeg, Color c)
        {
            Poly(new[]
            {
                Rot(cx, cy, -w / 2, -h / 2, angleDeg), Rot(cx, cy, w / 2, -h / 2, angleDeg),
                Rot(cx, cy, w / 2, h / 2, angleDeg), Rot(cx, cy, -w / 2, h / 2, angleDeg)
            }, c);
        }

        public void Rect(int x0, int y0, int x1, int y1, Color c)
        {
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++) Plot(x, y, c);
        }

        /// <summary>A line as a thin rotated rectangle.</summary>
        public void Line(float x0, float y0, float x1, float y1, float thickness, Color c)
        {
            float dx = x1 - x0, dy = y1 - y0;
            float len = Mathf.Sqrt(dx * dx + dy * dy);
            if (len < 0.001f) { Disc(x0, y0, thickness / 2f, c); return; }
            RotRect((x0 + x1) / 2f, (y0 + y1) / 2f, len, thickness, Mathf.Atan2(dy, dx) * Mathf.Rad2Deg, c);
        }

        public Texture2D ToTexture(bool repeat, bool smooth = false)
        {
            var tex = new Texture2D(Size, Size, TextureFormat.RGBA32, false)
            {
                filterMode = smooth ? FilterMode.Bilinear : FilterMode.Point,
                wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp
            };
            tex.SetPixels(Px);
            tex.Apply();
            return tex;
        }

#if PREVIEW_HARNESS
        /// <summary>Only used by the offline preview tool, which has no Unity runtime.</summary>
        public static PixelCanvas LastSprite;
        public float LastPpu;
        public Vector2 LastPivot;
        public Sprite ToSprite(float pixelsPerUnit, bool smooth = false, Vector2? pivot = null)
        {
            LastPpu = pixelsPerUnit;
            LastPivot = pivot ?? new Vector2(0.5f, 0.5f);
            LastSprite = this;
            return null;
        }
#else
        public Sprite ToSprite(float pixelsPerUnit, bool smooth = false, Vector2? pivot = null)
        {
            var tex = ToTexture(false, smooth);
            return Sprite.Create(tex, new Rect(0, 0, Size, Size), pivot ?? new Vector2(0.5f, 0.5f), pixelsPerUnit);
        }
#endif
    }
}
