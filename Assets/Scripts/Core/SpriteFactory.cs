using UnityEngine;

namespace DuskDrift
{
    /// <summary>
    /// Makes chunky pixel-art sprites in code so the prototype runs with zero imported art.
    /// Swap these out for real sprites whenever you like.
    /// </summary>
    public static class SpriteFactory
    {
        static Material unlit;
        static Sprite circle;

        /// <summary>Unlit, vertex-coloured material that works in URP 2D and the Built-in pipeline.</summary>
        public static Material UnlitMaterial
        {
            get
            {
                if (unlit == null)
                {
                    var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                    if (shader == null) shader = Shader.Find("Sprites/Default");
                    unlit = new Material(shader) { name = "DuskDrift Unlit" };
                }
                return unlit;
            }
        }

        static Texture2D NewTexture(int w, int h, Color[] px)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
            {
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            tex.SetPixels(px);
            tex.Apply();
            return tex;
        }

        /// <summary>A 12x20 pixel top-down car facing +Y.</summary>
        public static Sprite Car(Color body, Color accent)
        {
            const int w = 12, h = 20;
            var px = new Color[w * h];
            void Set(int x, int y, Color c) { if (x >= 0 && x < w && y >= 0 && y < h) px[y * w + x] = c; }
            void Rect(int x0, int y0, int x1, int y1, Color c)
            {
                for (int y = y0; y <= y1; y++)
                    for (int x = x0; x <= x1; x++) Set(x, y, c);
            }

            Color tire  = new Color(0.07f, 0.06f, 0.10f);
            Color shade = Color.Lerp(body, Color.black, 0.35f);
            Color light = Color.Lerp(body, Color.white, 0.30f);
            Color glass = new Color(0.12f, 0.14f, 0.25f);
            Color head  = new Color(1f, 0.95f, 0.6f);
            Color tail  = new Color(1f, 0.25f, 0.3f);

            Rect(1, 1, 10, 18, body);          // body
            Rect(2, 0, 9, 19, body);           // rounded nose / tail
            Rect(1, 1, 1, 18, shade);          // side shading
            Rect(10, 1, 10, 18, shade);
            Rect(0, 2, 1, 5, tire);            // wheels
            Rect(10, 2, 11, 5, tire);
            Rect(0, 13, 1, 16, tire);
            Rect(10, 13, 11, 16, tire);
            Rect(5, 0, 6, 19, accent);         // racing stripe
            Rect(3, 6, 8, 10, light);          // roof
            Rect(5, 6, 6, 10, accent);
            Rect(3, 11, 8, 13, glass);         // windshield
            Rect(3, 4, 8, 5, glass);           // rear window
            Set(2, 19, head); Set(9, 19, head);
            Set(2, 0, tail);  Set(9, 0, tail);

            return Sprite.Create(NewTexture(w, h, px), new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 12f);
        }

        /// <summary>A 16x16 white pixel circle, 1 unit wide. Tint it with SpriteRenderer.color.</summary>
        public static Sprite Circle()
        {
            if (circle != null) return circle;
            const int s = 16;
            var px = new Color[s * s];
            float r = s / 2f;
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float dx = x + 0.5f - r, dy = y + 0.5f - r;
                    px[y * s + x] = dx * dx + dy * dy <= r * r ? Color.white : Color.clear;
                }
            circle = Sprite.Create(NewTexture(s, s, px), new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), s);
            return circle;
        }
    }
}
